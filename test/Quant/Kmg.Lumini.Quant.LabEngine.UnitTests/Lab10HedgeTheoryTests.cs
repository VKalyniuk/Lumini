using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

public class Lab10HedgeTheoryTests
{
    // Tab C at the defaults: call, S0 100, K 100, T 1, r 0.03, sigma 0.2, hvol same, kappa 0, weekly.
    private static readonly Lab10Parameters Defaults =
        Lab10Parameters.From(Lab10.Definition.Defaults()) with { Tab = Lab10Tab.Hedging };

    private static readonly Lab10Rebalancing[] Frequencies =
        [Lab10Rebalancing.Daily, Lab10Rebalancing.Weekly, Lab10Rebalancing.Monthly, Lab10Rebalancing.Quarterly];

    private static Lab10Parameters Own(double hedgeVolatility) =>
        Defaults with { OwnHedgeVolatility = true, HedgeVolatility = hedgeVolatility };

    // Under hvol = same the hedge volatility is sigma, as Lab10Parameters.From reads it.
    private static Lab10Parameters Same(Lab10Parameters parameters) =>
        parameters with { HedgeVolatility = parameters.Volatility };

    [Theory]
    [InlineData(1.0, 252)]
    [InlineData(0.5, 126)]
    [InlineData(3.0, 756)]
    [InlineData(0.01, 3)]
    [InlineData(0.25, 63)]
    [InlineData(0.001, 1)]
    public void Steps_IsRoundedTwoFiftyTwoTimesMaturityAtLeastOne(double maturity, int steps)
    {
        var theory = Lab10HedgeTheory.For(Defaults with { Maturity = maturity });

        theory.Steps.ShouldBe(steps);
        theory.Steps.ShouldBe(Lab10.HedgeSteps(maturity));
        theory.TimeStep.ShouldBe(maturity / steps);
    }

    [Theory]
    [InlineData(1.0, 252, 51, 12, 4)]
    [InlineData(0.5, 126, 26, 6, 2)]
    [InlineData(3.0, 756, 152, 36, 12)]
    [InlineData(0.01, 3, 1, 1, 1)]
    public void RebalancesOf_IsCeilingOfStepsOverInterval(double maturity, int daily, int weekly, int monthly, int quarterly)
    {
        var theory = Lab10HedgeTheory.For(Defaults with { Maturity = maturity });

        theory.RebalancesOf(Lab10Rebalancing.Daily).ShouldBe(daily);
        theory.RebalancesOf(Lab10Rebalancing.Weekly).ShouldBe(weekly);
        theory.RebalancesOf(Lab10Rebalancing.Monthly).ShouldBe(monthly);
        theory.RebalancesOf(Lab10Rebalancing.Quarterly).ShouldBe(quarterly);
        foreach (var f in Frequencies)
        {
            var between = Lab10.StepsBetween(f);
            theory.RebalancesOf(f).ShouldBe((int)Math.Ceiling(theory.Steps / (double)between), f.ToString());
        }

        Should.Throw<ArgumentOutOfRangeException>(() => theory.RebalancesOf((Lab10Rebalancing)4));
    }

    [Theory]
    [InlineData(OptionType.Call, 100, 100, 1, 0.03, 0.2, false, 0.2)]
    [InlineData(OptionType.Call, 100, 100, 1, 0.03, 0.2, true, 0.3)]
    [InlineData(OptionType.Put, 90, 100, 0.5, -0.01, 0.3, true, 0.25)]
    public void InitialValueAndDelta_AreBlackScholesAtHedgeVolatility(
        OptionType type, double spot, double strike, double maturity, double rate, double volatility,
        bool own, double hedgeVolatility)
    {
        var parameters = Defaults with
        {
            Type = type, Spot = spot, Strike = strike, Maturity = maturity, Rate = rate, Volatility = volatility,
            OwnHedgeVolatility = own, HedgeVolatility = hedgeVolatility,
        };

        var theory = Lab10HedgeTheory.For(parameters);

        theory.IsDisabled.ShouldBeFalse();
        theory.DisabledReason.ShouldBeNull();
        theory.InitialValue.ShouldBe(BlackScholes.Price(type, spot, strike, maturity, rate, hedgeVolatility));
        theory.InitialDelta.ShouldBe(BlackScholes.Delta(type, spot, strike, maturity, rate, hedgeVolatility));
    }

    [Fact]
    public void ReferenceStandardDeviation_IsKamalDermanWithTrueSigmaAtMaturity()
    {
        // The reference uses the true sigma whatever sigma_h and kappa, valued at T by e^(rT).
        foreach (var parameters in new[]
        {
            Defaults,
            Own(0.3) with { Cost = 0.005 },
            Same(Defaults with { Type = OptionType.Put, Spot = 90, Maturity = 0.5, Rate = -0.01, Volatility = 0.3 }),
        })
        {
            var theory = Lab10HedgeTheory.For(parameters);
            var vega = BlackScholes.Vega(
                parameters.Type, parameters.Spot, parameters.Strike, parameters.Maturity, parameters.Rate, parameters.Volatility);
            foreach (var f in Frequencies)
            {
                var expected = Math.Exp(parameters.Rate * parameters.Maturity) * Math.Sqrt(Math.PI / 4)
                    * parameters.Volatility * vega / Math.Sqrt(theory.RebalancesOf(f));
                var reference = theory.ReferenceStandardDeviation(f);
                reference.IsDefined.ShouldBeTrue(f.ToString());
                reference.Value.ShouldBe(expected, 1e-12 * expected, f.ToString());
            }
        }

        var defaults = Lab10HedgeTheory.For(Defaults);
        Lab10HedgeTheory.For(Own(0.3) with { Cost = 0.005 }).ReferenceStandardDeviation(Lab10Rebalancing.Weekly).Value
            .ShouldBe(defaults.ReferenceStandardDeviation(Lab10Rebalancing.Weekly).Value);
    }

    [Fact]
    public void ErrorRange_HedgeAtTrueSigmaNoCost_IsFourReferenceDeviations()
    {
        foreach (var f in Frequencies)
        {
            var theory = Lab10HedgeTheory.For(Defaults with { Rebalancing = f });
            var reference = theory.ReferenceStandardDeviation(f).Value;

            theory.ErrorRange.Lower.ShouldBe(-4 * reference, 1e-12 * reference, f.ToString());
            theory.ErrorRange.Upper.ShouldBe(4 * reference, 1e-12 * reference, f.ToString());
        }
    }

    [Fact]
    public void ErrorRange_ContainsZeroAndShiftsWithHedgeVolatilityAndCost()
    {
        const double g = 1.0304545339535169; // e^(0.03)
        Math.Exp(0.03).ShouldBe(g, 1e-15);
        var price = BlackScholes.Price(OptionType.Call, 100, 100, 1, 0.03, 0.2);

        foreach (var hedgeVolatility in new[] { 0.1, 0.2, 0.3 })
        {
            foreach (var cost in new[] { 0.0, 0.002, 0.01 })
            {
                foreach (var f in Frequencies)
                {
                    var parameters = Own(hedgeVolatility) with { Cost = cost, Rebalancing = f };
                    var theory = Lab10HedgeTheory.For(parameters);
                    var label = $"sigma_h {hedgeVolatility}, kappa {cost}, {f}";

                    var spread = 4 * theory.ReferenceStandardDeviation(f).Value;
                    var drift = g * (BlackScholes.Price(OptionType.Call, 100, 100, 1, 0.03, hedgeVolatility) - price);
                    var delta = BlackScholes.Delta(OptionType.Call, 100, 100, 1, 0.03, hedgeVolatility);
                    var gamma = BlackScholes.Gamma(OptionType.Call, 100, 100, 1, 0.03, hedgeVolatility);
                    var costEstimate = g * cost * 100
                        * (Math.Abs(delta) + Math.Sqrt(2 / Math.PI) * gamma * 100 * 0.2 * Math.Sqrt(theory.RebalancesOf(f)));

                    theory.ErrorRange.Lower.ShouldBe(Math.Min(0, drift) - 1.5 * costEstimate - spread, 1e-12, label);
                    theory.ErrorRange.Upper.ShouldBe(Math.Max(0, drift) + spread, 1e-12, label);
                    theory.ErrorRange.Lower.ShouldBeLessThan(0, label);
                    theory.ErrorRange.Upper.ShouldBeGreaterThan(0, label);

                    // kappa > 0 moves the lower edge by exactly -1.5 C and leaves the upper edge.
                    var free = Lab10HedgeTheory.For(parameters with { Cost = 0 }).ErrorRange;
                    theory.ErrorRange.Lower.ShouldBe(free.Lower - 1.5 * costEstimate, 1e-12, label);
                    theory.ErrorRange.Upper.ShouldBe(free.Upper, label);
                }
            }
        }

        // A higher sigma_h overprices (c > 0) and moves the upper edge; a lower one the lower edge;
        // a cost moves only the lower edge.
        var same = Lab10HedgeTheory.For(Defaults).ErrorRange;
        var high = Lab10HedgeTheory.For(Own(0.3)).ErrorRange;
        var low = Lab10HedgeTheory.For(Own(0.1)).ErrorRange;
        var costly = Lab10HedgeTheory.For(Defaults with { Cost = 0.005 }).ErrorRange;
        high.Upper.ShouldBeGreaterThan(same.Upper);
        low.Lower.ShouldBeLessThan(same.Lower);
        costly.Lower.ShouldBeLessThan(same.Lower);
        costly.Upper.ShouldBe(same.Upper);
    }

    [Fact]
    public void ErrorRange_DeepOutOfTheMoney_IsFlooredAndStrictlyIncreasing()
    {
        var parameters = Same(Defaults with { Spot = 10, Strike = 300, Maturity = 0.01, Volatility = 1 });

        var theory = Lab10HedgeTheory.For(parameters);

        theory.IsDisabled.ShouldBeFalse();
        (4 * theory.ReferenceStandardDeviation(parameters.Rebalancing).Value).ShouldBeLessThan(1e-6 * 10);
        theory.ErrorRange.ShouldBe((-(1e-6 * 10), 1e-6 * 10));
        Should.NotThrow(() => new ContinuousHistogram(theory.ErrorRange.Lower, theory.ErrorRange.Upper, 40));
    }

    // Each curated state's parameters (the default on tab C and every Hedging Try this) with M at the
    // hpaths maximum, 2 000, not the curated M (DEC-320); seed 3f9a01c2, the selected frequency at
    // maturity, DEC-289's range unchanged.
    [Fact]
    public void ErrorRange_CuratedParametersAtMaxPaths_HoldOver99PercentOfFinalErrors()
    {
        var states = Lab10.Definition.TryThis
            .Select(t => (t.Id, Parameters: Lab10Parameters.From(t.ApplyTo(Lab10.Definition.Defaults()))))
            .Where(s => s.Parameters.Tab == Lab10Tab.Hedging)
            .Prepend((Id: "default", Parameters: Defaults))
            .ToArray();
        states.Select(s => s.Id).ShouldBe(
            ["default", "try-hedge-weekly", "try-hedge-daily", "try-wrong-hedge-volatility", "try-costs"]);

        var shares = states.Select(s =>
        {
            var run = new Lab10HedgeRun(s.Parameters with { HedgePaths = 2_000 }, Seed.Default);
            var errors = run.Snapshot(run.Max).Errors;
            return (s.Id, Share: 100.0 * (errors.Total - errors.Below - errors.Above) / errors.Total);
        }).ToArray();

        var message = string.Join(", ", shares.Select(s => $"{s.Id} {s.Share:F1} %"));
        foreach (var (_, share) in shares)
        {
            share.ShouldBeGreaterThan(99.0, message);
        }
    }

    [Fact]
    public void For_EqualsSnapshotTheory()
    {
        foreach (var parameters in new[]
        {
            Defaults with { HedgePaths = 5 },
            Own(0.3) with { Cost = 0.005, HedgePaths = 5, Rebalancing = Lab10Rebalancing.Daily },
            Same(Defaults with { Type = OptionType.Put, Spot = 90, Maturity = 0.27, Rate = -0.01, Volatility = 0.3, HedgePaths = 3 }),
            Defaults with { Maturity = 0, HedgePaths = 5 },
            Same(Defaults with { Volatility = 0, HedgePaths = 5 }),
        })
        {
            var run = new Lab10HedgeRun(parameters, Seed.Default);

            run.Snapshot(0).Theory.ShouldBe(Lab10HedgeTheory.For(parameters));
            run.Snapshot(run.Max).Theory.ShouldBe(Lab10HedgeTheory.For(parameters));
        }

        Should.Throw<ArgumentNullException>(() => Lab10HedgeTheory.For(null!));
        Should.Throw<ArgumentException>(() => Lab10HedgeTheory.For(Defaults with { HedgePaths = 0 }));
    }

    [Fact]
    public void NoDiffusion_IsDisabledWithReasonAndFixedRange()
    {
        // sigma 5e-324 at T 1: sigma sqrt(T) is above 0, sigma_h sqrt(T / 252) underflows to 0.
        BlackScholes.HasDiffusion(1, 5e-324).ShouldBeTrue();
        BlackScholes.HasDiffusion(1.0 / 252, 5e-324).ShouldBeFalse();

        foreach (var parameters in new[]
        {
            Defaults with { Maturity = 0 },
            Same(Defaults with { Volatility = 0 }),
            Same(Defaults with { Volatility = 5e-324 }),
            Defaults with { Type = OptionType.Put, Spot = 90, Maturity = 0, Cost = 0.005 },
        })
        {
            var theory = Lab10HedgeTheory.For(parameters);
            var label = $"T {parameters.Maturity}, sigma {parameters.Volatility}";

            theory.IsDisabled.ShouldBeTrue(label);
            theory.DisabledReason.ShouldBe(new NoTimeOrVolatility(), label);
            theory.Steps.ShouldBe(0, label);
            theory.TimeStep.ShouldBe(0.0, label);
            theory.InitialValue.ShouldBe(
                BlackScholes.Price(
                    parameters.Type, parameters.Spot, parameters.Strike, parameters.Maturity, parameters.Rate,
                    parameters.HedgeVolatility),
                label);
            double.IsNaN(theory.InitialDelta).ShouldBeTrue(label);
            theory.ErrorRange.ShouldBe((-(1e-6 * parameters.Spot), 1e-6 * parameters.Spot), label);
            foreach (var f in Frequencies)
            {
                theory.RebalancesOf(f).ShouldBe(0, label);
                var reference = theory.ReferenceStandardDeviation(f);
                reference.IsDefined.ShouldBeFalse(label);
                reference.Reason.ShouldBe(new NoTimeOrVolatility(), label);
            }
        }
    }
}
