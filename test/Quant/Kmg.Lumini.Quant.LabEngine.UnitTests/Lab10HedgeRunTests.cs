using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

// Values the run computes by the same IEEE operations as a test's reference are compared
// bitwise. Price, ModelValue and Delta against an independent call at relative 1e-12, or absolute
// 1e-12 near zero; Cash, Portfolio, Error and the error statistics at absolute 1e-11 max(S0, K),
// as they are cancelling sums over up to 252 rebalances (spec Q-034 Acceptance).
public class Lab10HedgeRunTests(Lab10HedgeRunTests.PoolFixture pool) : IClassFixture<Lab10HedgeRunTests.PoolFixture>
{
    private static readonly Lab10Parameters Defaults =
        Lab10Parameters.From(Lab10.Definition.Defaults()) with { Tab = Lab10Tab.Hedging };

    private static readonly Seed OtherSeed = new(0x5eed_0001);

    private static readonly Lab10Rebalancing[] Frequencies =
        [Lab10Rebalancing.Daily, Lab10Rebalancing.Weekly, Lab10Rebalancing.Monthly, Lab10Rebalancing.Quarterly];

    // The size rule (spec Q-034, Acceptance): M <= 50 and T <= 0.25 for the sequence, chunk and
    // retarget tests; 63 steps.
    private static readonly Lab10Parameters Small = Defaults with { Maturity = 0.25, HedgePaths = 50 };

    // A put with an own hedge volatility, a cost, a negative rate and a drift, at Small's size.
    private static readonly Lab10Parameters Costly = Small with
    {
        Type = OptionType.Put,
        Spot = 90,
        Rate = -0.01,
        Volatility = 0.3,
        Drift = 0.15,
        OwnHedgeVolatility = true,
        HedgeVolatility = 0.25,
        Cost = 0.002,
    };

    // The first pinned run: the defaults, every value set explicitly (spec Q-034, Acceptance).
    private static readonly Lab10Parameters GoldenDefaultsParameters = Defaults with
    {
        Type = OptionType.Call,
        Spot = 100,
        Strike = 100,
        Maturity = 1,
        Rate = 0.03,
        Volatility = 0.2,
        Drift = 0.08,
        HedgePaths = 500,
        Rebalancing = Lab10Rebalancing.Weekly,
        OwnHedgeVolatility = false,
        HedgeVolatility = 0.2,
        Cost = 0,
    };

    // The second pinned run.
    private static readonly Lab10Parameters GoldenPutParameters = Defaults with
    {
        Type = OptionType.Put,
        Spot = 90,
        Strike = 100,
        Maturity = 0.5,
        Rate = -0.01,
        Volatility = 0.3,
        Drift = 0.15,
        HedgePaths = 20,
        Rebalancing = Lab10Rebalancing.Weekly,
        OwnHedgeVolatility = true,
        HedgeVolatility = 0.25,
        Cost = 0.002,
    };

    // ---- Paths and the hedge ----

    [Fact]
    public void Normal_StepIOfPathJ_IsIthNormalOfLab10HedgeStreamItemJ()
    {
        var run = new Lab10HedgeRun(Small, Seed.Default);
        var other = new Lab10HedgeRun(Costly, Seed.Default);
        var reseeded = new Lab10HedgeRun(Small, OtherSeed);

        for (var j = 0; j < Small.HedgePaths; j++)
        {
            var generator = new Xoshiro256StarStar(StreamKey.Item(StreamKey.Base(Seed.Default, "lab10", "hedge"), (ulong)j));
            for (var i = 1; i <= run.Steps; i++)
            {
                var z = generator.NextNormal();
                Bits(run.Normal(j, i)).ShouldBe(Bits(z), $"path {j}, step {i}");

                // No model parameter enters the draw.
                Bits(other.Normal(j, i)).ShouldBe(Bits(z), $"path {j}, step {i}, other model");
            }
        }

        var first = new Xoshiro256StarStar(StreamKey.Item(StreamKey.Base(OtherSeed, "lab10", "hedge"), 0)).NextNormal();
        Bits(reseeded.Normal(0, 1)).ShouldBe(Bits(first));
        reseeded.Normal(0, 1).ShouldNotBe(run.Normal(0, 1));
    }

    [Fact]
    public void Price_IsExactGbmStepUnderP()
    {
        foreach (var parameters in new[] { Small, Costly })
        {
            var run = new Lab10HedgeRun(parameters, Seed.Default);
            var n = run.Steps;
            var dt = parameters.Maturity / n;
            var sigma = parameters.Volatility;

            run.Price(0).ShouldBe(parameters.Spot);
            var s = parameters.Spot;
            for (var i = 1; i <= n; i++)
            {
                s *= Math.Exp((parameters.Drift - 0.5 * sigma * sigma) * dt + sigma * Math.Sqrt(dt) * run.Normal(0, i));
                Bits(run.Price(i)).ShouldBe(Bits(s), $"step {i}");
            }
        }
    }

    [Fact]
    public void Hedge_StartCashIsValueMinusDeltaSpotMinusCost()
    {
        foreach (var parameters in new[] { Small, Costly, Costly with { Type = OptionType.Call, Cost = 0.01 } })
        {
            var run = Lab10HedgeRun.Unfilled(parameters, Seed.Default);
            var (type, spot, strike, maturity, rate, sigmaH, cost) = Inputs(parameters);
            var value = BlackScholes.Price(type, spot, strike, maturity, rate, sigmaH);
            var delta = BlackScholes.Delta(type, spot, strike, maturity, rate, sigmaH);
            var cash = value - delta * spot - cost * Math.Abs(delta) * spot;

            run.Price(0).ShouldBe(spot);
            run.ModelValue(0).ShouldBe(value);
            foreach (var f in Frequencies)
            {
                run.Delta(f, 0).ShouldBe(delta, f.ToString());
                AbsoluteClose(run.Cash(f, 0), cash, parameters, f.ToString());
                AbsoluteClose(run.Portfolio(f, 0), value - cost * Math.Abs(delta) * spot, parameters, f.ToString());
            }
        }
    }

    [Fact]
    public void Hedge_RebalancesOnlyOnDatesBelowSteps()
    {
        // T 0.27: 68 steps, not a multiple of 5, 21 or 63, so the last date is below n.
        var parameters = Costly with { Maturity = 0.27 };
        var run = new Lab10HedgeRun(parameters, Seed.Default);
        var n = run.Steps;
        var (type, _, strike, maturity, rate, sigmaH, _) = Inputs(parameters);

        foreach (var f in Frequencies)
        {
            var between = Lab10.StepsBetween(f);
            var trades = 0;
            for (var i = 1; i <= n; i++)
            {
                var what = $"{f}, step {i}";
                if (i < n && i % between == 0)
                {
                    var expected = BlackScholes.Delta(type, run.Price(i), strike, (n - i) * maturity / n, rate, sigmaH);
                    RelativeClose(run.Delta(f, i), expected, what);
                    trades += 1;
                }
                else
                {
                    Bits(run.Delta(f, i)).ShouldBe(Bits(run.Delta(f, i - 1)), what);
                }
            }

            (trades + 1).ShouldBe(Lab10HedgeTheory.For(parameters).RebalancesOf(f), f.ToString());
        }
    }

    [Fact]
    public void Hedge_SelfFinancing_CashChangeIsMinusShareChangeTimesSpotMinusCost()
    {
        // LAB10-5 at every date of every frequency: the trade is paid from the cash, with its cost.
        var run = new Lab10HedgeRun(Costly, Seed.Default);
        var n = run.Steps;
        var growth = Math.Exp(Costly.Rate * Costly.Maturity / n);

        foreach (var f in Frequencies)
        {
            var between = Lab10.StepsBetween(f);
            for (var i = between; i < n; i += between)
            {
                var what = $"{f}, date {i}";
                var s = run.Price(i);
                var traded = run.Delta(f, i) - run.Delta(f, i - 1);
                var cost = Costly.Cost * Math.Abs(traded) * s;
                var accrued = run.Cash(f, i - 1) * growth;
                AbsoluteClose(run.Cash(f, i), accrued - traded * s - cost, Costly, what);

                // The portfolio after the trade is the one held into the date, less the cost.
                AbsoluteClose(run.Portfolio(f, i), run.Delta(f, i - 1) * s + accrued - cost, Costly, what);
            }
        }
    }

    [Fact]
    public void Hedge_CashAccruesAtRateBetweenDates()
    {
        foreach (var parameters in new[] { Costly, Small with { Rate = 0.08 } })
        {
            var run = new Lab10HedgeRun(parameters, Seed.Default);
            var n = run.Steps;
            var growth = Math.Exp(parameters.Rate * parameters.Maturity / n);
            foreach (var f in Frequencies)
            {
                var between = Lab10.StepsBetween(f);
                for (var i = 1; i <= n; i++)
                {
                    if (i < n && i % between == 0)
                    {
                        continue;
                    }

                    var what = $"{f}, step {i}";
                    AbsoluteClose(run.Cash(f, i), run.Cash(f, i - 1) * growth, parameters, what);
                    AbsoluteClose(run.Portfolio(f, i), run.Delta(f, i) * run.Price(i) + run.Cash(f, i), parameters, what);
                }
            }
        }
    }

    [Fact]
    public void Error_AtMaturityIsPortfolioMinusPayoff()
    {
        foreach (var parameters in new[] { Small, Costly })
        {
            var run = new Lab10HedgeRun(parameters, Seed.Default);
            var n = run.Steps;
            var payoff = Payoff(parameters, run.Price(n));

            run.ModelValue(n).ShouldBe(payoff);
            foreach (var f in Frequencies)
            {
                AbsoluteClose(run.Error(f, 0, n), run.Portfolio(f, n) - payoff, parameters, f.ToString());
            }
        }
    }

    [Fact]
    public void Error_AtStepZeroIsMinusInitialCost()
    {
        foreach (var parameters in new[] { Costly, Costly with { Cost = 0 }, Small with { Cost = 0.01 } })
        {
            var run = Lab10HedgeRun.Unfilled(parameters, Seed.Default);
            var delta = Lab10HedgeTheory.For(parameters).InitialDelta;
            var expected = -parameters.Cost * Math.Abs(delta) * parameters.Spot;

            foreach (var f in Frequencies)
            {
                for (var j = 0; j < parameters.HedgePaths; j++)
                {
                    run.Error(f, j, 0).ShouldBe(expected, $"{f}, path {j}");
                }
            }

            var snapshot = run.Snapshot(0);
            snapshot.MeanError.Value.ShouldBe(expected);
            snapshot.ErrorStandardDeviation.Value.ShouldBe(0);
            snapshot.Errors.Total.ShouldBe(parameters.HedgePaths);
        }
    }

    [Fact]
    public void ModelValue_IsBlackScholesAtHedgeVolatilityAndPayoffAtMaturity()
    {
        foreach (var parameters in new[] { Small, Costly, Costly with { Type = OptionType.Call, HedgeVolatility = 0.4 } })
        {
            var run = new Lab10HedgeRun(parameters, Seed.Default);
            var n = run.Steps;
            var (type, spot, strike, maturity, rate, sigmaH, _) = Inputs(parameters);

            run.ModelValue(0).ShouldBe(BlackScholes.Price(type, spot, strike, maturity, rate, sigmaH));
            for (var i = 1; i < n; i++)
            {
                RelativeClose(
                    run.ModelValue(i),
                    BlackScholes.Price(type, run.Price(i), strike, (n - i) * maturity / n, rate, sigmaH),
                    $"step {i}");
            }

            run.ModelValue(n).ShouldBe(Payoff(parameters, run.Price(n)));
        }
    }

    [Fact]
    public void Hedge_RemainingTime_IsStepsLeftTimesMaturityOverSteps()
    {
        // At T 0.7 (176 steps) (n - i) T / n and T - i T / n differ in the last bits at some steps;
        // the run uses the first.
        var parameters = Costly with { Maturity = 0.7, HedgePaths = 3 };
        var run = new Lab10HedgeRun(parameters, Seed.Default);
        var n = run.Steps;
        var (type, _, strike, maturity, rate, sigmaH, _) = Inputs(parameters);

        var differing = 0;
        for (var i = 1; i < n; i++)
        {
            var remaining = (n - i) * maturity / n;
            if (Bits(remaining) != Bits(maturity - i * maturity / n))
            {
                differing += 1;
            }

            Bits(run.ModelValue(i)).ShouldBe(Bits(BlackScholes.Price(type, run.Price(i), strike, remaining, rate, sigmaH)), $"step {i}");
            Bits(run.Delta(Lab10Rebalancing.Daily, i))
                .ShouldBe(Bits(BlackScholes.Delta(type, run.Price(i), strike, remaining, rate, sigmaH)), $"step {i}");
        }

        differing.ShouldBeGreaterThan(0);
    }

    [Fact]
    public void Hedge_ModelValueAndDelta_EqualPublicPriceAndDeltaBitForBit()
    {
        foreach (var parameters in new[] { Costly, Costly with { Type = OptionType.Call } })
        {
            var run = new Lab10HedgeRun(parameters, Seed.Default);
            var n = run.Steps;
            var (type, _, strike, maturity, rate, sigmaH, _) = Inputs(parameters);

            for (var i = 1; i < n; i++)
            {
                var remaining = (n - i) * maturity / n;
                var what = $"{type}, step {i}";
                Bits(run.ModelValue(i)).ShouldBe(Bits(BlackScholes.Price(type, run.Price(i), strike, remaining, rate, sigmaH)), what);
                foreach (var f in Frequencies)
                {
                    if (i % Lab10.StepsBetween(f) == 0)
                    {
                        Bits(run.Delta(f, i))
                            .ShouldBe(Bits(BlackScholes.Delta(type, run.Price(i), strike, remaining, rate, sigmaH)), $"{what}, {f}");
                    }
                }
            }
        }
    }

    // ---- Snapshots ----

    [Fact]
    public void Snapshot_StatisticsUseAllPathsForTheSelectedFrequency()
    {
        var parameters = Costly with { Rebalancing = Lab10Rebalancing.Monthly };
        var run = new Lab10HedgeRun(parameters, Seed.Default);
        var m = parameters.HedgePaths;

        foreach (var k in new[] { 1, run.Steps / 2, run.Steps })
        {
            var what = $"k = {k}";
            var errors = Enumerable.Range(0, m).Select(j => run.Error(Lab10Rebalancing.Monthly, j, k)).ToArray();
            var (mean, variance) = TwoPass(errors);
            var snapshot = run.Snapshot(k);

            snapshot.Paths.ShouldBe(m, what);
            snapshot.Rebalancing.ShouldBe(Lab10Rebalancing.Monthly, what);
            AbsoluteClose(snapshot.MeanError.Value, mean, parameters, what);
            AbsoluteClose(snapshot.ErrorStandardDeviation.Value, Math.Sqrt(variance), parameters, what);
            AbsoluteClose(snapshot.ErrorStandardError.Value, Math.Sqrt(variance) / Math.Sqrt(m), parameters, what);

            var (lower, upper) = snapshot.Theory.ErrorRange;
            var expected = new ContinuousHistogram(lower, upper, 40);
            foreach (var e in errors)
            {
                expected.Add(e);
            }

            snapshot.Errors.Total.ShouldBe(m, what);
            snapshot.Errors.Counts.ToArray().ShouldBe(expected.Counts.ToArray(), what);
            snapshot.Errors.Below.ShouldBe(expected.Below, what);
            snapshot.Errors.Above.ShouldBe(expected.Above, what);
            snapshot.Errors.Edge(0).ShouldBe(lower, what);
            snapshot.Errors.Edge(40).ShouldBe(upper, what);
        }
    }

    [Fact]
    public void Snapshot_StandardDeviationByFrequency_HasFourInEnumOrder()
    {
        var run = new Lab10HedgeRun(Costly, Seed.Default);
        var k = run.Steps;
        var byFrequency = run.Snapshot(k).StandardDeviationByFrequency;
        var items = run.ItemsComputed;

        byFrequency.Count.ShouldBe(4);
        foreach (var f in Frequencies)
        {
            var errors = Enumerable.Range(0, Costly.HedgePaths).Select(j => run.Error(f, j, k)).ToArray();
            AbsoluteClose(byFrequency[(int)f].Value, Math.Sqrt(TwoPass(errors).Variance), Costly, f.ToString());

            // The same statistic as the selected frequency's, computed nothing again.
            run.Retarget(Costly with { Rebalancing = f }, Seed.Default);
            Bits(run.Snapshot(k).ErrorStandardDeviation.Value).ShouldBe(Bits(byFrequency[(int)f].Value), f.ToString());
            run.ItemsComputed.ShouldBe(items);
        }
    }

    [Fact]
    public void Snapshot_RebalancesSoFar_CountDatesUpToProgress()
    {
        foreach (var maturity in new[] { 0.25, 0.27 })
        {
            foreach (var selected in Frequencies)
            {
                var parameters = Small with { Maturity = maturity, HedgePaths = 2, Rebalancing = selected };
                var run = new Lab10HedgeRun(parameters, Seed.Default);
                var n = run.Steps;
                for (var k = 0; k <= n; k++)
                {
                    var snapshot = run.Snapshot(k);
                    foreach (var f in Frequencies)
                    {
                        var between = Lab10.StepsBetween(f);
                        var dates = 0;
                        for (var d = 0; d < n && d <= k; d += between)
                        {
                            dates += 1;
                        }

                        snapshot.RebalancesByFrequency[(int)f].ShouldBe(dates, $"T {maturity}, k {k}, {f}");
                    }

                    snapshot.RebalancesSoFar.ShouldBe(snapshot.RebalancesByFrequency[(int)selected]);
                }

                var theory = Lab10HedgeTheory.For(parameters);
                foreach (var f in Frequencies)
                {
                    run.Snapshot(n).RebalancesByFrequency[(int)f].ShouldBe(theory.RebalancesOf(f));
                }
            }
        }
    }

    [Fact]
    public void Snapshot_OnePath_VariancesNeedTwo()
    {
        var run = new Lab10HedgeRun(Costly with { HedgePaths = 1 }, Seed.Default);

        foreach (var k in new[] { 0, 1, run.Steps })
        {
            var snapshot = run.Snapshot(k);
            snapshot.MeanError.Value.ShouldBe(run.Error(Costly.Rebalancing, 0, k));
            snapshot.ErrorStandardDeviation.Reason.ShouldBe(new NeedsAtLeastObservations(2));
            snapshot.ErrorStandardError.Reason.ShouldBe(new NeedsAtLeastObservations(2));
            snapshot.StandardDeviationByFrequency.ShouldAllBe(e => e.Reason == new NeedsAtLeastObservations(2));
            snapshot.Errors.Total.ShouldBe(1);
        }
    }

    [Fact]
    public void Snapshot_Disabled_EveryEstimateUndefinedAndMaxZero()
    {
        foreach (var parameters in new[]
        {
            Costly with { Maturity = 0 },
            Small with { Volatility = 0, HedgeVolatility = 0 },
            Small with { Volatility = 5e-324, HedgeVolatility = 5e-324 },
        })
        {
            var run = new Lab10HedgeRun(parameters, Seed.Default);
            var what = $"T {parameters.Maturity}, sigma {parameters.Volatility}, sigma_h {parameters.HedgeVolatility}";

            run.Max.ShouldBe(0, what);
            run.Steps.ShouldBe(0, what);
            run.Ready.ShouldBe(0, what);
            run.IsComplete.ShouldBeTrue(what);
            run.Fill(10, int.MaxValue).ShouldBe(0, what);
            run.ItemsComputed.ShouldBe(0, what);
            run.NormalsDrawn.ShouldBe(0, what);

            var snapshot = run.Snapshot(0);
            snapshot.IsDisabled.ShouldBeTrue(what);
            snapshot.Theory.DisabledReason.ShouldBe(new NoTimeOrVolatility(), what);
            snapshot.MeanError.Reason.ShouldBe(new NoTimeOrVolatility(), what);
            snapshot.ErrorStandardDeviation.Reason.ShouldBe(new NoTimeOrVolatility(), what);
            snapshot.ErrorStandardError.Reason.ShouldBe(new NoTimeOrVolatility(), what);
            snapshot.StandardDeviationByFrequency.Count.ShouldBe(4, what);
            snapshot.StandardDeviationByFrequency.ShouldAllBe(e => e.Reason == new NoTimeOrVolatility(), what);
            snapshot.RebalancesByFrequency.ShouldBe([0, 0, 0, 0], what);
            snapshot.RebalancesSoFar.ShouldBe(0, what);
            snapshot.Time.ShouldBe(0, what);
            snapshot.Paths.ShouldBe(parameters.HedgePaths, what);
            snapshot.Errors.Total.ShouldBe(0, what);
            snapshot.Errors.Edge(0).ShouldBe(-1e-6 * parameters.Spot, what);
            snapshot.Errors.Edge(40).ShouldBe(1e-6 * parameters.Spot, what);
            Should.Throw<ArgumentOutOfRangeException>(() => run.Snapshot(1)).ParamName.ShouldBe("progress");
        }
    }

    [Fact]
    public void Snapshot_ProgressOutOfRangeOrBeyondReady_Throws()
    {
        var run = Lab10HedgeRun.Unfilled(Small, Seed.Default);
        var n = run.Steps;

        Should.Throw<ArgumentOutOfRangeException>(() => run.Snapshot(-1)).ParamName.ShouldBe("progress");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Snapshot(n + 1)).ParamName.ShouldBe("progress");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Provisional(-1)).ParamName.ShouldBe("progress");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Provisional(n + 1)).ParamName.ShouldBe("progress");
        Should.Throw<InvalidOperationException>(() => run.Snapshot(1));

        run.Fill(5, int.MaxValue);
        Should.NotThrow(() => run.Snapshot(5));
        Should.Throw<InvalidOperationException>(() => run.Snapshot(6));
    }

    [Fact]
    public void Accessors_PathOrStepOutOfRangeOrAboveReady_Throw()
    {
        var run = Lab10HedgeRun.Unfilled(Small, Seed.Default);
        var n = run.Steps;
        var m = Small.HedgePaths;
        run.Fill(5, int.MaxValue);
        var bad = (Lab10Rebalancing)4;

        foreach (var step in new[] { -1, n + 1 })
        {
            Should.Throw<ArgumentOutOfRangeException>(() => run.Price(step)).ParamName.ShouldBe("step");
            Should.Throw<ArgumentOutOfRangeException>(() => run.ModelValue(step)).ParamName.ShouldBe("step");
            Should.Throw<ArgumentOutOfRangeException>(() => run.Delta(Lab10Rebalancing.Daily, step)).ParamName.ShouldBe("step");
            Should.Throw<ArgumentOutOfRangeException>(() => run.Cash(Lab10Rebalancing.Daily, step)).ParamName.ShouldBe("step");
            Should.Throw<ArgumentOutOfRangeException>(() => run.Portfolio(Lab10Rebalancing.Daily, step)).ParamName.ShouldBe("step");
            Should.Throw<ArgumentOutOfRangeException>(() => run.Error(Lab10Rebalancing.Daily, 0, step)).ParamName.ShouldBe("step");
        }

        foreach (var path in new[] { -1, m })
        {
            Should.Throw<ArgumentOutOfRangeException>(() => run.Error(Lab10Rebalancing.Daily, path, 0)).ParamName.ShouldBe("path");
        }

        Should.Throw<ArgumentOutOfRangeException>(() => run.Delta(bad, 0)).ParamName.ShouldBe("rebalancing");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Cash(bad, 0)).ParamName.ShouldBe("rebalancing");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Portfolio(bad, 0)).ParamName.ShouldBe("rebalancing");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Error(bad, 0, 0)).ParamName.ShouldBe("rebalancing");

        // Above Ready: InvalidOperationException; at Ready every accessor reads.
        Should.Throw<InvalidOperationException>(() => run.Price(6));
        Should.Throw<InvalidOperationException>(() => run.ModelValue(6));
        Should.Throw<InvalidOperationException>(() => run.Delta(Lab10Rebalancing.Daily, 6));
        Should.Throw<InvalidOperationException>(() => run.Cash(Lab10Rebalancing.Daily, 6));
        Should.Throw<InvalidOperationException>(() => run.Portfolio(Lab10Rebalancing.Daily, 6));
        Should.Throw<InvalidOperationException>(() => run.Error(Lab10Rebalancing.Daily, m - 1, 6));
        Should.NotThrow(() => run.Error(Lab10Rebalancing.Quarterly, m - 1, 5));
    }

    [Fact]
    public void Snapshot_Time_IsStepTimesMaturityOverSteps()
    {
        var parameters = Small with { Maturity = 0.27, HedgePaths = 2 };
        var run = new Lab10HedgeRun(parameters, Seed.Default);

        for (var k = 0; k <= run.Steps; k++)
        {
            Bits(run.Snapshot(k).Time).ShouldBe(Bits(k * 0.27 / 68), $"k {k}");
        }

        run.Snapshot(run.Steps).Time.ShouldBe(0.27, 1e-15);
    }

    [Fact]
    public void Provisional_AboveReady_TakesValuesAtReady()
    {
        var run = Lab10HedgeRun.Unfilled(Costly, Seed.Default);
        run.Fill(10, int.MaxValue).ShouldBe(10);

        var provisional = run.Provisional(40);
        provisional.Progress.ShouldBe(40);
        provisional.Prefix.ShouldBe(10);
        provisional.IsProvisional.ShouldBeTrue();
        AssertValuesEqual(run.Snapshot(10), provisional);

        var atReady = run.Provisional(10);
        atReady.IsProvisional.ShouldBeFalse();
        AssertSnapshotEqual(run.Snapshot(10), atReady);
        AssertSnapshotEqual(run.Snapshot(4), run.Provisional(4));
    }

    // ---- Fill and Retarget ----

    [Fact]
    public void Fill_InChunksOfAnySize_EqualsUpdate()
    {
        var expected = new Lab10HedgeRun(Costly, Seed.Default);
        var m = Costly.HedgePaths;

        foreach (var chunk in new[] { m, m + 1, 2 * m - 1, 7 * m, 60 * m })
        {
            var run = Lab10HedgeRun.Unfilled(Costly, Seed.Default);
            var calls = 0;
            while (!run.IsComplete)
            {
                run.Fill(run.Max, chunk);
                calls += 1;
            }

            calls.ShouldBeGreaterThan(0);
            run.ItemsComputed.ShouldBe((long)run.Max * m, $"chunk {chunk}");
            AssertSameValues(expected, run);
        }
    }

    [Fact]
    public void Fill_MaxItemsBelowOneStepCost_ComputesNothing()
    {
        var run = Lab10HedgeRun.Unfilled(Small, Seed.Default);
        var m = Small.HedgePaths;

        run.Fill(run.Max, m - 1).ShouldBe(0);
        run.ItemsComputed.ShouldBe(0);
        run.NormalsDrawn.ShouldBe(0);

        run.Fill(run.Max, 2 * m - 1).ShouldBe(1);
        run.ItemsComputed.ShouldBe(m);
        run.Fill(3, int.MaxValue).ShouldBe(3);
        run.Fill(2, int.MaxValue).ShouldBe(3);
        run.ItemsComputed.ShouldBe(3 * m);
    }

    [Fact]
    public void Unfilled_ReadyIsZeroAndComputesNothing()
    {
        var run = Lab10HedgeRun.Unfilled(Costly, Seed.Default);

        run.Max.ShouldBe(63);
        run.Ready.ShouldBe(0);
        run.IsComplete.ShouldBeFalse();
        run.ItemsComputed.ShouldBe(0);
        run.NormalsDrawn.ShouldBe(0);
        Should.NotThrow(() => run.Snapshot(0));

        run.Fill(run.Max, int.MaxValue).ShouldBe(63);
        AssertSameValues(new Lab10HedgeRun(Costly, Seed.Default), run);
    }

    [Fact]
    public void Retarget_InvalidParameters_ThrowsAndLeavesRunUnchanged()
    {
        var run = new Lab10HedgeRun(Small, Seed.Default);
        var items = run.ItemsComputed;

        Should.Throw<ArgumentNullException>(() => run.Retarget(null!, Seed.Default));
        foreach (var invalid in new[]
        {
            Small with { HedgePaths = 0 },
            Small with { HedgePaths = 2_001 },
            Small with { Cost = 0.5 },
            Small with { Spot = -1 },
            Small with { Maturity = 4 },
        })
        {
            Should.Throw<ArgumentException>(() => run.Retarget(invalid, OtherSeed));
            Should.Throw<ArgumentException>(() => run.Update(invalid, OtherSeed));
        }

        run.Parameters.ShouldBe(Small);
        run.Seed.ShouldBe(Seed.Default);
        run.ItemsComputed.ShouldBe(items);
        AssertSameValues(new Lab10HedgeRun(Small, Seed.Default), run);
    }

    [Fact]
    public void Retarget_RebalancingChange_ComputesNothing()
    {
        var run = new Lab10HedgeRun(Small, Seed.Default);
        var items = run.ItemsComputed;
        var drawn = run.NormalsDrawn;
        var n = run.Steps;
        var weekly = run.Snapshot(n);

        // R2: rebal, tab, tab B's parameters and sigmah under hvol = same compute nothing.
        var sigmahUnderSame = Lab10Parameters.From(
            Small.ToValues().With(Lab10.HedgeVolatilityId, 0.5));
        sigmahUnderSame.ShouldBe(Small);
        foreach (var parameters in new[]
        {
            Small with { Rebalancing = Lab10Rebalancing.Daily },
            Small with { Tab = Lab10Tab.MonteCarlo, Paths = 7, Measure = Lab10Measure.P },
            sigmahUnderSame,
        })
        {
            run.Retarget(parameters, Seed.Default);
            run.Ready.ShouldBe(n);
            run.ItemsComputed.ShouldBe(items);
            run.NormalsDrawn.ShouldBe(drawn);
        }

        // The histogram morphs to the daily errors and range; the statistics are the daily ones.
        run.Retarget(Small with { Rebalancing = Lab10Rebalancing.Daily }, Seed.Default);
        var daily = run.Snapshot(n);
        daily.Rebalancing.ShouldBe(Lab10Rebalancing.Daily);
        daily.Theory.ShouldBe(Lab10HedgeTheory.For(Small with { Rebalancing = Lab10Rebalancing.Daily }));
        daily.Errors.Edge(0).ShouldNotBe(weekly.Errors.Edge(0));
        Bits(daily.ErrorStandardDeviation.Value).ShouldBe(Bits(weekly.StandardDeviationByFrequency[0].Value));
        AssertSnapshotEqual(
            new Lab10HedgeRun(Small with { Rebalancing = Lab10Rebalancing.Daily }, Seed.Default).Snapshot(n), daily);
        run.ItemsComputed.ShouldBe(items);
    }

    [Fact]
    public void Retarget_ModelChange_KeepsNormalsAndRefolds()
    {
        var run = new Lab10HedgeRun(Small, Seed.Default);
        var n = run.Steps;
        var m = Small.HedgePaths;
        var drawn = run.NormalsDrawn;
        drawn.ShouldBe((long)n * m);

        foreach (var parameters in new[]
        {
            Small with { Type = OptionType.Put },
            Small with { Spot = 95 },
            Small with { Strike = 110 },
            Small with { Rate = 0.05 },
            Small with { Volatility = 0.3, HedgeVolatility = 0.3 },
            Small with { Drift = 0.2 },
            Small with { OwnHedgeVolatility = true, HedgeVolatility = 0.2 },
            Small with { OwnHedgeVolatility = true, HedgeVolatility = 0.35 },
            Small with { Cost = 0.004 },
        })
        {
            var items = run.ItemsComputed;
            run.Retarget(parameters, Seed.Default);
            run.Ready.ShouldBe(0, parameters.ToString());
            run.Fill(run.Max, int.MaxValue);
            run.ItemsComputed.ShouldBe(items + (long)n * m, parameters.ToString());
            run.NormalsDrawn.ShouldBe(drawn, parameters.ToString());
            AssertSameValues(new Lab10HedgeRun(parameters, Seed.Default), run);
        }
    }

    [Fact]
    public void Retarget_MaturityChange_KeepsNormalsAndDrawsOnlyNewSteps()
    {
        var run = new Lab10HedgeRun(Costly, Seed.Default);
        var m = Costly.HedgePaths;
        var drawn = run.NormalsDrawn;
        drawn.ShouldBe(63L * m);

        // R3: fewer steps draw nothing and re-fold.
        var shorter = Costly with { Maturity = 0.2 };
        run.Retarget(shorter, Seed.Default);
        run.Max.ShouldBe(50);
        run.Ready.ShouldBe(0);
        run.Fill(run.Max, int.MaxValue);
        run.NormalsDrawn.ShouldBe(drawn);
        AssertSameValues(new Lab10HedgeRun(shorter, Seed.Default), run);

        // More steps draw only the new ones.
        var longer = Costly with { Maturity = 0.3 };
        run.Retarget(longer, Seed.Default);
        run.Max.ShouldBe(76);
        run.Ready.ShouldBe(0);
        run.Fill(run.Max, int.MaxValue);
        run.NormalsDrawn.ShouldBe(drawn + 13L * m);
        AssertSameValues(new Lab10HedgeRun(longer, Seed.Default), run);
    }

    [Fact]
    public void Retarget_SeedChange_ResetsReadyToZero()
    {
        var run = new Lab10HedgeRun(Small, Seed.Default);
        var drawn = run.NormalsDrawn;

        run.Retarget(Small, OtherSeed);
        run.Ready.ShouldBe(0);
        run.Seed.ShouldBe(OtherSeed);
        run.Fill(run.Max, int.MaxValue);
        run.NormalsDrawn.ShouldBe(2 * drawn);
        AssertSameValues(new Lab10HedgeRun(Small, OtherSeed), run);
    }

    [Fact]
    public void Retarget_DisabledAndBack_KeepsNormalsAndRefolds()
    {
        var run = new Lab10HedgeRun(Costly, Seed.Default);
        var drawn = run.NormalsDrawn;
        var items = run.ItemsComputed;

        foreach (var disabled in new[] { Costly with { Maturity = 0 }, Costly with { Volatility = 0 } })
        {
            run.Retarget(disabled, Seed.Default);
            run.Max.ShouldBe(0);
            run.Ready.ShouldBe(0);
            run.Snapshot(0).IsDisabled.ShouldBeTrue();

            run.Retarget(Costly, Seed.Default);
            run.Max.ShouldBe(63);
            run.Ready.ShouldBe(0);
            run.Fill(run.Max, int.MaxValue);
            items += 63L * Costly.HedgePaths;
            run.ItemsComputed.ShouldBe(items);
            run.NormalsDrawn.ShouldBe(drawn);
            AssertSameValues(new Lab10HedgeRun(Costly, Seed.Default), run);
        }
    }

    [Fact]
    public void Update_PathsGrownThenShrunk_RestoresIdenticalSnapshots()
    {
        var small = Costly with { HedgePaths = 30 };
        var run = new Lab10HedgeRun(small, Seed.Default);
        var n = run.Steps;
        var before = Enumerable.Range(0, n + 1).Select(run.Snapshot).ToArray();
        var drawn = run.NormalsDrawn;

        run.Update(Costly, Seed.Default);
        run.NormalsDrawn.ShouldBe(drawn + 20L * n);
        AssertSameValues(new Lab10HedgeRun(Costly, Seed.Default), run);

        // ENG-13: a shrink computes nothing and restores the smaller run exactly.
        var items = run.ItemsComputed;
        run.Update(small, Seed.Default);
        run.ItemsComputed.ShouldBe(items);
        for (var k = 0; k <= n; k++)
        {
            AssertSnapshotEqual(before[k], run.Snapshot(k));
        }

        // A regrow without another change finds the retained paths folded.
        run.Retarget(Costly, Seed.Default);
        run.Ready.ShouldBe(n);
        run.ItemsComputed.ShouldBe(items);
        AssertSameValues(new Lab10HedgeRun(Costly, Seed.Default), run);
    }

    [Fact]
    public void Update_AnySequenceOfChanges_EqualsNewRunWithFinalInputs()
    {
        var run = new Lab10HedgeRun(Small, Seed.Default);

        // Shrink M, change the model, regrow: the retained paths above M must re-fold.
        run.Update(Small with { HedgePaths = 20 }, Seed.Default);
        run.Update(Small with { HedgePaths = 20, Strike = 105 }, Seed.Default);
        run.Update(Small with { Strike = 105 }, Seed.Default);
        AssertSameValues(new Lab10HedgeRun(Small with { Strike = 105 }, Seed.Default), run);

        // A partial fill, a maturity change, a seed change and back, a rebalancing change.
        run.Retarget(Costly with { Maturity = 0.2 }, Seed.Default);
        run.Fill(17, int.MaxValue);
        run.Retarget(Costly with { Maturity = 0.2, HedgePaths = 10 }, OtherSeed);
        run.Fill(5, int.MaxValue);
        run.Retarget(Costly with { HedgePaths = 40 }, Seed.Default);
        run.Fill(30, int.MaxValue);
        var final = Costly with { HedgePaths = 40, Rebalancing = Lab10Rebalancing.Quarterly, Cost = 0.003 };
        run.Update(final, Seed.Default);

        var fresh = new Lab10HedgeRun(final, Seed.Default);
        AssertSameValues(fresh, run);
        foreach (var k in new[] { 0, 1, run.Steps / 2, run.Steps })
        {
            AssertSnapshotEqual(fresh.Snapshot(k), run.Snapshot(k));
        }
    }

    [Fact]
    public void Update_ParameterRangeCorners_ValuesFiniteOrUndefined()
    {
        var corners = new[]
        {
            Defaults with { Spot = 10, Strike = 300 },
            Defaults with { Spot = 300, Strike = 10 },
            Defaults with { Maturity = 0.01 },
            Defaults with { Maturity = 3 },
            Defaults with { Rate = -0.02, Drift = -0.2 },
            Defaults with { Rate = 0.1, Drift = 0.3 },
            Defaults with { Volatility = 0.01, HedgeVolatility = 0.01 },
            Defaults with { Volatility = 1, HedgeVolatility = 1, Maturity = 3 },
            Defaults with { OwnHedgeVolatility = true, HedgeVolatility = 0.01, Cost = 0.01 },
            Defaults with { OwnHedgeVolatility = true, HedgeVolatility = 1, Cost = 0.01, Maturity = 0.01 },
            Defaults with { Spot = 10, Strike = 300, Maturity = 0.01, Volatility = 1, HedgeVolatility = 1 },
        };

        foreach (var corner in corners)
        {
            foreach (var type in new[] { OptionType.Call, OptionType.Put })
            {
                var parameters = corner with { Type = type, HedgePaths = 5 };
                var what = $"{type} {parameters}";
                var run = new Lab10HedgeRun(parameters, Seed.Default);
                for (var i = 0; i <= run.Steps; i++)
                {
                    double.IsFinite(run.Price(i)).ShouldBeTrue(what);
                    double.IsFinite(run.ModelValue(i)).ShouldBeTrue(what);
                    foreach (var f in Frequencies)
                    {
                        double.IsFinite(run.Delta(f, i)).ShouldBeTrue(what);
                        double.IsFinite(run.Cash(f, i)).ShouldBeTrue(what);
                        double.IsFinite(run.Portfolio(f, i)).ShouldBeTrue(what);
                        for (var j = 0; j < parameters.HedgePaths; j++)
                        {
                            double.IsFinite(run.Error(f, j, i)).ShouldBeTrue(what);
                        }
                    }
                }

                foreach (var k in new[] { 0, 1, run.Steps })
                {
                    var snapshot = run.Snapshot(k);
                    AssertFiniteOrUndefined(snapshot.MeanError, what);
                    AssertFiniteOrUndefined(snapshot.ErrorStandardDeviation, what);
                    AssertFiniteOrUndefined(snapshot.ErrorStandardError, what);
                    foreach (var deviation in snapshot.StandardDeviationByFrequency)
                    {
                        AssertFiniteOrUndefined(deviation, what);
                    }
                }
            }
        }
    }

    [Fact]
    public void Accessors_DoNotAllocate()
    {
        var run = new Lab10HedgeRun(Costly, Seed.Default);

        var sum = 0.0;
        Allocations.Minimum(() => sum += Read(run)).ShouldBe(0L);
        double.IsFinite(sum).ShouldBeTrue();

        static double Read(Lab10HedgeRun run)
        {
            var total = 0.0;
            for (var i = 0; i <= run.Steps; i++)
            {
                total += run.Price(i) + run.ModelValue(i);
                for (var f = Lab10Rebalancing.Daily; f <= Lab10Rebalancing.Quarterly; f++)
                {
                    total += run.Delta(f, i) + run.Cash(f, i) + run.Portfolio(f, i);
                    for (var j = 0; j < run.Paths; j++)
                    {
                        total += run.Error(f, j, i);
                    }
                }
            }

            return total;
        }
    }

    [Fact]
    public void Memory_MaxSizes_RetainsUnderSeventyMegabytes()
    {
        // ENG-65: buffer capacities at M 2 000 x 756 steps with tab B's run at N 200 000 retained
        // beside it; exempt from the size rule by name. Not a heap measurement.
        var run = new Lab10Run(Defaults with { Tab = Lab10Tab.MonteCarlo, Paths = 200_000 }, Seed.Default);
        run.Update(Defaults with { Maturity = 3, HedgePaths = 2_000, Rebalancing = Lab10Rebalancing.Daily }, Seed.Default);

        run.Max.ShouldBe(756);
        run.IsComplete.ShouldBeTrue();
        var hedge = run.HedgeRun!.BufferBytes;
        var monteCarlo = run.MonteCarloRun!.BufferBytes;
        hedge.ShouldBeGreaterThanOrEqualTo(2_000L * 756 * 5 * sizeof(double));
        hedge.ShouldBeLessThan(61_000_000L);
        monteCarlo.ShouldBeLessThan(6_500_000L);
        run.BufferBytes.ShouldBe(hedge + monteCarlo);
        run.BufferBytes.ShouldBeLessThan(70_000_000L, $"{run.BufferBytes} bytes");
    }

    // ---- Pinned v1 values ----

    // Engine v1, seed 3f9a01c2, generated once by this implementation and pinned (spec Q-034).
    // Price, ModelValue and Delta at relative 1e-12 (absolute near zero); Cash, Portfolio, Error
    // and the statistics at absolute 1e-11 max(S0, K), as cancelling sums; counts exactly after a
    // golden-margin assert (no e_k within 1e-9 of a histogram edge at progress 1, n/2 and n).
    [Fact]
    public void Snapshot_Defaults_MatchesPinnedV1GoldenValues() =>
        AssertMatchesGolden(GoldenDefaultsParameters, GoldenDefaults);

    [Fact]
    public void Snapshot_PutWithCostsAndOwnVolatility_MatchesPinnedV1GoldenValues() =>
        AssertMatchesGolden(GoldenPutParameters, GoldenPut);

    // ---- Statistical tests (LAB10-6) ----

    // sigma_h = sigma, kappa = 0, M 496, seeds 0..7 pooled at T = 1: 999 936 path-steps.
    [Fact]
    public void Snapshot_PooledMeanErrorWithinFourStandardErrorsOfZero()
    {
        foreach (var f in Frequencies)
        {
            var (mean, sd, count) = pool.Pooled.Value[(int)f];
            var se = sd / Math.Sqrt(count);
            Math.Abs(mean).ShouldBeLessThanOrEqualTo(4 * se, $"{f}: mean {mean:R}, se {se:R}");
        }
    }

    [Fact]
    public void Snapshot_PooledErrorSpreadFallsWithFrequency()
    {
        var pooled = pool.Pooled.Value;
        var spreads = pooled.Select(p => p.StandardDeviation).ToArray();
        for (var f = 0; f < 3; f++)
        {
            spreads[f].ShouldBeLessThan(spreads[f + 1], $"sd {string.Join(", ", spreads.Select(s => s.ToString("R")))}");
        }
    }

    // A smoke check of the Kamal-Derman approximation (labelled so): measured ratios 0.984,
    // 0.956, 0.946 and 0.913 daily to quarterly; a ratio outside 0.75-1.25 is investigated first.
    [Fact]
    public void Snapshot_PooledSpreadWithinFactorTwoOfReference()
    {
        var theory = Lab10HedgeTheory.For(PoolFixture.Parameters);
        var pooled = pool.Pooled.Value;
        var ratios = Frequencies
            .Select(f => pooled[(int)f].StandardDeviation / theory.ReferenceStandardDeviation(f).Value)
            .ToArray();
        var message = $"sd / reference, daily to quarterly: {string.Join(", ", ratios.Select(r => r.ToString("F4")))}";
        foreach (var ratio in ratios)
        {
            ratio.ShouldBeInRange(0.5, 2.0, message);
        }
    }

    /// <summary>The LAB10-6 pool, paid once for the three pooled tests.</summary>
    public sealed class PoolFixture
    {
        internal static readonly Lab10Parameters Parameters = Defaults with { HedgePaths = 496 };

        private const int Seeds = 8;

        // Per frequency: the two-pass mean and sample standard deviation of e_n over the pool.
        internal Lazy<(double Mean, double StandardDeviation, int Count)[]> Pooled { get; } = new(Run);

        private static (double Mean, double StandardDeviation, int Count)[] Run()
        {
            var run = Lab10HedgeRun.Unfilled(Parameters, new Seed(0));
            var errors = new double[Frequencies.Length][];
            var m = Parameters.HedgePaths;
            for (var f = 0; f < errors.Length; f++)
            {
                errors[f] = new double[Seeds * m];
            }

            for (var s = 0; s < Seeds; s++)
            {
                run.Update(Parameters, new Seed((uint)s));
                for (var f = 0; f < errors.Length; f++)
                {
                    for (var j = 0; j < m; j++)
                    {
                        errors[f][s * m + j] = run.Error((Lab10Rebalancing)f, j, run.Steps);
                    }
                }
            }

            return errors.Select(e =>
            {
                var (mean, variance) = TwoPass(e);
                return (mean, Math.Sqrt(variance), e.Length);
            }).ToArray();
        }
    }

    // ---- Pinned-value helpers ----

    // Path 1's values at a step, per frequency in enum order, and the errors of paths 0, 1 and M - 1.
    private sealed record GoldenStep(
        int Step, double Price, double ModelValue, double[] Delta, double[] Cash, double[] Portfolio, double[][] Errors);

    // Every snapshot value at progress P; null for an undefined value (needing 2 paths).
    private sealed record GoldenAt(
        int P, double Time, int RebalancesSoFar, double Mean, double? StandardDeviation, double? StandardError,
        long[] Counts, long Below, long Above, double?[] StandardDeviationByFrequency, int[] RebalancesByFrequency);

    private sealed record GoldenTheory(double InitialValue, double InitialDelta, double Lower, double Upper);

    private sealed record Golden(GoldenStep[] Steps, GoldenAt[] At, GoldenTheory Theory);

    private static void AssertMatchesGolden(Lab10Parameters parameters, Golden golden)
    {
        var run = new Lab10HedgeRun(parameters, Seed.Default);
        var n = run.Steps;
        var m = parameters.HedgePaths;
        int[] paths = [0, 1, m - 1];

        golden.Steps.Select(g => g.Step).ShouldBe([0, 1, 5, n / 2, n]);
        foreach (var step in golden.Steps)
        {
            var i = step.Step;
            var what = $"step {i}";
            RelativeClose(run.Price(i), step.Price, $"{what}, price");
            RelativeClose(run.ModelValue(i), step.ModelValue, $"{what}, model value");
            foreach (var f in Frequencies)
            {
                var x = (int)f;
                RelativeClose(run.Delta(f, i), step.Delta[x], $"{what}, {f}, delta");
                AbsoluteClose(run.Cash(f, i), step.Cash[x], parameters, $"{what}, {f}, cash");
                AbsoluteClose(run.Portfolio(f, i), step.Portfolio[x], parameters, $"{what}, {f}, portfolio");
                for (var p = 0; p < paths.Length; p++)
                {
                    AbsoluteClose(run.Error(f, paths[p], i), step.Errors[p][x], parameters, $"{what}, {f}, error of path {paths[p]}");
                }
            }
        }

        var theory = run.Snapshot(0).Theory;
        RelativeClose(theory.InitialValue, golden.Theory.InitialValue, "V0");
        RelativeClose(theory.InitialDelta, golden.Theory.InitialDelta, "delta_0");
        AbsoluteClose(theory.ErrorRange.Lower, golden.Theory.Lower, parameters, "range lower");
        AbsoluteClose(theory.ErrorRange.Upper, golden.Theory.Upper, parameters, "range upper");

        // Golden margin: no error of the selected frequency near a histogram edge (progress 0 is
        // exempt: e_0 is exact and may sit on the middle edge; its counts are asserted alone).
        var edges = run.Snapshot(0).Errors;
        foreach (var k in new[] { 1, n / 2, n })
        {
            for (var j = 0; j < m; j++)
            {
                var e = run.Error(parameters.Rebalancing, j, k);
                for (var b = 0; b <= 40; b++)
                {
                    (Math.Abs(e - edges.Edge(b)) > 1e-9).ShouldBeTrue($"e {e:R} near edge {b} at k {k}");
                }
            }
        }

        golden.At.Select(g => g.P).ShouldBe([0, 1, n / 2, n]);
        foreach (var at in golden.At)
        {
            var snapshot = run.Snapshot(at.P);
            var what = $"k = {at.P}";
            snapshot.Prefix.ShouldBe(at.P, what);
            snapshot.Paths.ShouldBe(m, what);
            snapshot.Rebalancing.ShouldBe(parameters.Rebalancing, what);
            snapshot.IsDisabled.ShouldBeFalse(what);
            RelativeClose(snapshot.Time, at.Time, $"{what}, time");
            snapshot.RebalancesSoFar.ShouldBe(at.RebalancesSoFar, what);
            AbsoluteClose(snapshot.MeanError.Value, at.Mean, parameters, $"{what}, mean");
            CloseOrUndefined(snapshot.ErrorStandardDeviation, at.StandardDeviation, parameters, $"{what}, sd");
            CloseOrUndefined(snapshot.ErrorStandardError, at.StandardError, parameters, $"{what}, se");
            snapshot.Errors.Counts.ToArray().ShouldBe(at.Counts, $"{what}, counts");
            snapshot.Errors.Below.ShouldBe(at.Below, $"{what}, below");
            snapshot.Errors.Above.ShouldBe(at.Above, $"{what}, above");
            snapshot.Errors.Total.ShouldBe(m, $"{what}, total");
            for (var f = 0; f < 4; f++)
            {
                CloseOrUndefined(snapshot.StandardDeviationByFrequency[f], at.StandardDeviationByFrequency[f], parameters, $"{what}, sd {f}");
            }

            snapshot.RebalancesByFrequency.ShouldBe(at.RebalancesByFrequency, what);
        }
    }

    private static void CloseOrUndefined(Estimate actual, double? expected, Lab10Parameters parameters, string what)
    {
        if (expected is { } value)
        {
            AbsoluteClose(actual.Value, value, parameters, what);
        }
        else
        {
            actual.Reason.ShouldBe(new NeedsAtLeastObservations(2), what);
        }
    }

    // ---- Helpers ----

    private static (OptionType Type, double Spot, double Strike, double Maturity, double Rate, double HedgeVolatility, double Cost)
        Inputs(Lab10Parameters p) => (p.Type, p.Spot, p.Strike, p.Maturity, p.Rate, p.HedgeVolatility, p.Cost);

    private static double Payoff(Lab10Parameters p, double s) =>
        p.Type == OptionType.Call ? Math.Max(s - p.Strike, 0.0) : Math.Max(p.Strike - s, 0.0);

    private static void AssertFiniteOrUndefined(Estimate estimate, string what)
    {
        if (estimate.IsDefined)
        {
            double.IsFinite(estimate.Value).ShouldBeTrue(what);
        }
        else
        {
            estimate.Reason.ShouldNotBeNull(what);
        }
    }

    // The same inputs, ready prefix and every ready value of every path and step, bitwise.
    private static void AssertSameValues(Lab10HedgeRun expected, Lab10HedgeRun actual)
    {
        actual.Parameters.ShouldBe(expected.Parameters);
        actual.Seed.ShouldBe(expected.Seed);
        actual.Paths.ShouldBe(expected.Paths);
        actual.Max.ShouldBe(expected.Max);
        actual.Ready.ShouldBe(expected.Ready);
        for (var i = 0; i <= expected.Ready; i++)
        {
            Bits(actual.Price(i)).ShouldBe(Bits(expected.Price(i)), $"price {i}");
            Bits(actual.ModelValue(i)).ShouldBe(Bits(expected.ModelValue(i)), $"model value {i}");
            foreach (var f in Frequencies)
            {
                Bits(actual.Delta(f, i)).ShouldBe(Bits(expected.Delta(f, i)), $"delta {f} {i}");
                Bits(actual.Cash(f, i)).ShouldBe(Bits(expected.Cash(f, i)), $"cash {f} {i}");
                Bits(actual.Portfolio(f, i)).ShouldBe(Bits(expected.Portfolio(f, i)), $"portfolio {f} {i}");
                for (var j = 0; j < expected.Paths; j++)
                {
                    Bits(actual.Error(f, j, i)).ShouldBe(Bits(expected.Error(f, j, i)), $"error {f} path {j} step {i}");
                }
            }
        }

        AssertSnapshotEqual(expected.Snapshot(expected.Ready), actual.Snapshot(actual.Ready));
    }

    // Every value of two snapshots, bitwise, with their progress and prefix.
    private static void AssertSnapshotEqual(Lab10HedgeSnapshot expected, Lab10HedgeSnapshot actual)
    {
        actual.Progress.ShouldBe(expected.Progress);
        actual.Prefix.ShouldBe(expected.Prefix);
        actual.IsProvisional.ShouldBe(expected.IsProvisional);
        AssertValuesEqual(expected, actual);
    }

    // Every value of two snapshots, bitwise, whatever their progress.
    private static void AssertValuesEqual(Lab10HedgeSnapshot expected, Lab10HedgeSnapshot actual)
    {
        actual.Paths.ShouldBe(expected.Paths, "paths");
        actual.Rebalancing.ShouldBe(expected.Rebalancing, "rebalancing");
        Bits(actual.Time).ShouldBe(Bits(expected.Time), "time");
        actual.RebalancesSoFar.ShouldBe(expected.RebalancesSoFar, "rebalances so far");
        AssertEstimateEqual(expected.MeanError, actual.MeanError, "mean");
        AssertEstimateEqual(expected.ErrorStandardDeviation, actual.ErrorStandardDeviation, "sd");
        AssertEstimateEqual(expected.ErrorStandardError, actual.ErrorStandardError, "se");
        actual.Errors.Counts.ToArray().ShouldBe(expected.Errors.Counts.ToArray(), "counts");
        Bits(actual.Errors.Edge(0)).ShouldBe(Bits(expected.Errors.Edge(0)), "lower");
        Bits(actual.Errors.Edge(40)).ShouldBe(Bits(expected.Errors.Edge(40)), "upper");
        actual.Errors.Below.ShouldBe(expected.Errors.Below, "below");
        actual.Errors.Above.ShouldBe(expected.Errors.Above, "above");
        actual.StandardDeviationByFrequency.Count.ShouldBe(4);
        for (var f = 0; f < 4; f++)
        {
            AssertEstimateEqual(expected.StandardDeviationByFrequency[f], actual.StandardDeviationByFrequency[f], $"sd {f}");
        }

        actual.RebalancesByFrequency.ShouldBe(expected.RebalancesByFrequency, "rebalances");
        actual.IsDisabled.ShouldBe(expected.IsDisabled, "disabled");
        actual.Theory.ShouldBe(expected.Theory, "theory");
    }

    private static void AssertEstimateEqual(Estimate expected, Estimate actual, string what)
    {
        actual.IsDefined.ShouldBe(expected.IsDefined, what);
        if (expected.IsDefined)
        {
            Bits(actual.Value).ShouldBe(Bits(expected.Value), what);
        }
        else
        {
            actual.Reason.ShouldBe(expected.Reason, what);
        }
    }

    private static long Bits(double x) => BitConverter.DoubleToInt64Bits(x);

    // Relative 1e-12, or absolute 1e-12 near zero.
    private static void RelativeClose(double actual, double expected, string what)
    {
        var tolerance = Math.Abs(expected) < 1 ? 1e-12 : 1e-12 * Math.Abs(expected);
        actual.ShouldBe(expected, tolerance, what);
    }

    // Absolute 1e-11 max(S0, K): a cancelling sum over up to 252 rebalances.
    private static void AbsoluteClose(double actual, double expected, Lab10Parameters p, string what) =>
        actual.ShouldBe(expected, 1e-11 * Math.Max(p.Spot, p.Strike), what);

    // The two-pass mean and sample variance (divisor n - 1).
    private static (double Mean, double Variance) TwoPass(double[] values)
    {
        var mean = values.Average();
        var squares = values.Sum(x => (x - mean) * (x - mean));
        return (mean, squares / (values.Length - 1));
    }

    // Defaults on tab C (call, s0 100, strike 100, T 1, r 0.03, sigma 0.2, mu 0.08, M 500, weekly,
    // hvol same, kappa 0): 252 steps.
    private static readonly Golden GoldenDefaults = new(
        [
            new GoldenStep(0, 100, 9.413403383853016,
                [0.5987063256829237, 0.5987063256829237, 0.5987063256829237, 0.5987063256829237],
                [-50.457229184439356, -50.457229184439356, -50.457229184439356, -50.457229184439356],
                [9.413403383853016, 9.413403383853016, 9.413403383853016, 9.413403383853016],
                [[0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]]),
            new GoldenStep(1, 100.40892595255471, 9.638399183708813,
                [0.6064001350740287, 0.5987063256829237, 0.5987063256829237, 0.5987063256829237],
                [-51.23576349244461, -50.463236355000085, -50.463236355000085, -50.463236355000085],
                [9.652222767822707, 9.652222767822707, 9.652222767822707, 9.652222767822707],
                [
                    [0.013823584113893617, 0.013823584113893617, 0.013823584113893617, 0.013823584113893617],
                    [0.007302798306795921, 0.007302798306788816, 0.007302798306788816, 0.007302798306788816],
                    [-0.020294217810587156, -0.02029421781059426, -0.02029421781059426, -0.02029421781059426],
                ]),
            new GoldenStep(5, 100.93585737687688, 9.874135160699318,
                [0.6158318300864967, 0.6158318300864967, 0.5987063256829237, 0.5987063256829237],
                [-52.24684452824389, -52.21584965989984, -50.48727218991372, -50.48727218991372],
                [9.912669241507814, 9.943664109851866, 9.943664109851866, 9.943664109851866],
                [
                    [0.038534080808496185, 0.06952894915254859, 0.06952894915254859, 0.06952894915254859],
                    [-0.04291283927705791, -0.4096250065247915, -0.4096250065247844, -0.4096250065247844],
                    [-0.013387167318256843, -0.23300717371134283, -0.23300717371133572, -0.23300717371133572],
                ]),
            new GoldenStep(126, 87.34784932616539, 1.4393299403589914,
                [0.21777220873368716, 0.2701009994846676, 0.21777220873368716, 0.21777220873368716],
                [-17.311791685262357, -21.954219127080403, -17.014308307071868, -16.830993731773223],
                [1.7101423906339868, 1.6385222787530154, 2.007625768824475, 2.1909403441231206],
                [
                    [0.27081245027499534, 0.19919233839402395, 0.5682958284654838, 0.7516104037641291],
                    [0.28342004891857187, 0.19845604755954582, 0.8545974018641687, 0.005534215723187685],
                    [-0.14577151299304347, -0.7349727908521047, -3.1958581234149435, 2.030396857259504],
                ]),
            new GoldenStep(252, 74.39699843585126, 0,
                [1.04649172641349E-121, 5.675546781873536E-63, 1.4039200723515412E-05, 0.0231772645482329],
                [0.38163692307194, 0.5178057944261988, 0.9771296161607216, -1.220288583945992],
                [0.38163692307194, 0.5178057944261988, 0.9781740905549896, 0.5040303303962019],
                [
                    [0.38163692307194, 0.5178057944261988, 0.9781740905549896, 0.5040303303962019],
                    [0.400013377090886, 0.3449039204269013, 1.2321441945709353, 0.45723428830302737],
                    [-0.24097010867555546, -0.28945575053511363, -6.068946355161472, 4.106044545275942],
                ]),
        ],
        [
            new GoldenAt(0, 0, 1, 0, 0, 0,
                [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 500, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0], 0, 0,
                [0, 0, 0, 0], [1, 1, 1, 1]),
            new GoldenAt(1, 0.003968253968253968, 1, -0.000553141338042195, 0.023735471800085322, 0.0010614825684604015,
                [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 160, 339, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0], 0, 0,
                [0.023735471800085357, 0.023735471800085322, 0.023735471800085322, 0.023735471800085322], [2, 1, 1, 1]),
            new GoldenAt(126, 0.5, 26, -0.0297718046607312, 0.559548977717966, 0.02502379101835774,
                [0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 3, 4, 3, 11, 22, 30, 38, 55, 78, 68, 78, 50, 21, 27, 7, 1, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0], 0, 0,
                [0.25410381160338696, 0.559548977717966, 1.1405946098244555, 2.014713886227923], [127, 26, 7, 3]),
            new GoldenAt(252, 1, 51, -0.045167875723908936, 0.989234022970732, 0.0442398904203629,
                [0, 0, 2, 1, 0, 1, 0, 4, 3, 7, 4, 3, 13, 15, 16, 21, 37, 40, 40, 51, 48, 43, 41, 20, 24, 17, 15, 9, 5, 6, 4, 4, 2, 1, 1, 1, 0, 0, 0, 0], 1, 0,
                [0.40227327267005586, 0.989234022970732, 1.8960577583590117, 3.127632063061621], [252, 51, 12, 4]),
        ],
        new GoldenTheory(9.413403383853016, 0.5987063256829237, -3.9556425271140347, 3.9556425271140347));

    // Put, s0 90, strike 100, T 0.5, r -0.01, sigma 0.3, mu 0.15, M 20, weekly, hvol own,
    // sigma_h 0.25, kappa 0.002: 126 steps.
    private static readonly Golden GoldenPut = new(
        [
            new GoldenStep(0, 90, 13.220895471628666,
                [-0.7039878971545401, -0.7039878971545401, -0.7039878971545401, -0.7039878971545401],
                [76.45308839404946, 76.45308839404946, 76.45308839404946, 76.45308839404946],
                [13.09417765014085, 13.09417765014085, 13.09417765014085, 13.09417765014085],
                [
                    [-0.1267178214878172, -0.1267178214878172, -0.1267178214878172, -0.1267178214878172],
                    [-0.1267178214878172, -0.1267178214878172, -0.1267178214878172, -0.1267178214878172],
                    [-0.1267178214878172, -0.1267178214878172, -0.1267178214878172, -0.1267178214878172],
                ]),
            new GoldenStep(1, 90.55800421783245, 12.80608109633257,
                [-0.6926652169249155, -0.7039878971545401, -0.7039878971545401, -0.7039878971545401],
                [75.42264455889061, 76.45005460153011, 76.45005460153011, 76.45005460153011],
                [12.696264923058287, 12.698315641706273, 12.698315641706273, 12.698315641706273],
                [
                    [-0.10981617327428239, -0.10776545462629628, -0.10776545462629628, -0.10776545462629628],
                    [-0.12600104120900824, -0.12110132129133433, -0.12110132129133433, -0.12110132129133433],
                    [-0.19588567535009815, -0.18577087581728335, -0.18577087581728335, -0.18577087581728335],
                ]),
            new GoldenStep(5, 91.2935254365651, 12.197872833349024,
                [-0.6797227971089226, -0.6797227971089226, -0.7039878971545401, -0.7039878971545401],
                [74.13632863117445, 74.21824361397512, 76.43792063526698, 76.43792063526698],
                [12.082038163497842, 12.16395314629851, 12.168383639354985, 12.168383639354985],
                [
                    [-0.11583466985118207, -0.0339196870505134, -0.029489193994038487, -0.029489193994038487],
                    [-0.3375267581084529, -1.1963392806051445, -1.1502470740192692, -1.1502470740192692],
                    [-0.3678771977456705, -0.17962581282442613, -0.16413298380694386, -0.16413298380694386],
                ]),
            new GoldenStep(63, 83.14418448141181, 17.442592254074327,
                [-0.9242497306829884, -0.8707949702457358, -0.9242497306829884, -0.9242497306829884],
                [93.7045482568682, 89.92803247033441, 94.69003071296531, 94.53905793005468],
                [16.858558142066613, 17.526494818737447, 17.84404059816373, 17.6930678152531],
                [
                    [-0.5840341120077142, 0.08390256466311996, 0.40144834408940255, 0.25047556117877434],
                    [-1.382365527954807, -1.787297655130569, 0.5298308802668004, -1.5988883482532579],
                    [-1.1939785865523902, -0.014930058591183126, 1.293516371827181, 1.297625224274995],
                ]),
            new GoldenStep(126, 74.02493632147092, 25.975063678529082,
                [-1, -1, -0.9999999130310527, -0.9242497306829884],
                [99.35362925539532, 99.77918536404988, 100.21578893277945, 94.30300547374424],
                [25.3286929339244, 25.754249042578962, 26.19085904917931, 25.885478014799375],
                [
                    [-0.6463707446046811, -0.22081463595011996, 0.21579537065022691, -0.08958566372970722],
                    [-1.3343841242645222, -1.3882297251482532, -0.010061962957448156, -2.8776065404508167],
                    [-3.3151472948694476, 0.08022208477778747, 1.4618918392960012, 1.9879991746938828],
                ]),
        ],
        [
            new GoldenAt(0, 0, 1, -0.1267178214878172, 0, 0,
                [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 20, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0], 0, 0,
                [0, 0, 0, 0], [1, 1, 1, 1]),
            new GoldenAt(1, 0.003968253968253968, 1, -0.13846853258132483, 0.04624134523377448, 0.010339879131375565,
                [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 20, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0], 0, 0,
                [0.05020955861071053, 0.04624134523377448, 0.04624134523377448, 0.04624134523377448], [2, 1, 1, 1]),
            new GoldenAt(63, 0.25, 13, -0.795282763639243, 1.129185001759288, 0.25249344231069876,
                [0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 1, 0, 0, 1, 1, 0, 0, 2, 2, 5, 2, 3, 2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0], 0, 0,
                [0.5253995516477544, 1.129185001759288, 1.0906640155330412, 1.3844999371977733], [64, 13, 4, 2]),
            new GoldenAt(126, 0.5, 26, -1.6272625662846147, 1.3727326473893593, 0.30695235144958566,
                [0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 2, 1, 1, 1, 0, 0, 2, 0, 2, 5, 1, 1, 1, 1, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0], 0, 0,
                [0.7075089369278782, 1.3727326473893593, 2.348559209750588, 3.7035851828783466], [126, 26, 6, 2]),
        ],
        new GoldenTheory(13.220895471628666, -0.7039878971545401, -6.607517045466665, 4.835655558496774));
}
