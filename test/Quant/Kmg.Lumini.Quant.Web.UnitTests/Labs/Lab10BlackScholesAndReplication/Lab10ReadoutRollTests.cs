using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB10's readouts on the Price and Monte Carlo tabs, their marks, reasons, badges and captions
// (spec Q-035 copy, *Readouts* and the post-wave-1 block; DEC-45, DEC-54, DEC-276, DEC-296,
// DEC-315). Sizes stay small (N <= 500).
public class Lab10ReadoutRollTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private static readonly Lab10Readout[] Greeks =
    [
        Lab10Readout.Delta, Lab10Readout.Gamma, Lab10Readout.Vega, Lab10Readout.Theta, Lab10Readout.ThetaPerDay,
    ];

    private static Lab10Parameters ParametersOf(params (string Id, double Value)[] values)
    {
        var parameterValues = Lab10.Definition.Defaults();
        foreach (var (id, value) in values)
        {
            parameterValues = parameterValues.With(id, value);
        }

        return Lab10Parameters.From(parameterValues);
    }

    private static Lab10Parameters MonteCarloOf(params (string Id, double Value)[] values) =>
        ParametersOf([(Lab10.TabId, (int)Lab10Tab.MonteCarlo), (Lab10.PathsId, 500), .. values]);

    private static Lab10Snapshot SnapshotOf(Lab10Parameters parameters, int progress, uint seed = 1) =>
        new Lab10Run(parameters, new Seed(seed)).Snapshot(progress);

    // A small Hedging state: M = 20 paths over T = 0.25, 63 steps, rebalanced weekly (13 dates).
    private static Lab10Parameters HedgingOf(params (string Id, double Value)[] values) =>
        ParametersOf([(Lab10.TabId, (int)Lab10Tab.Hedging), (Lab10.HedgePathsId, 20), (Lab10.MaturityId, 0.25), .. values]);

    private static readonly Lab10Readout[] HedgeReadouts =
    [
        Lab10Readout.Time, Lab10Readout.Step, Lab10Readout.Rebalances, Lab10Readout.Premium, Lab10Readout.MeanHedgeError,
        Lab10Readout.MeanHedgeErrorStandardError, Lab10Readout.HedgeErrorSpread, Lab10Readout.ReferenceSpread,
    ];

    private static readonly Lab10Readout[] HedgeEmpirical =
        [Lab10Readout.MeanHedgeError, Lab10Readout.MeanHedgeErrorStandardError, Lab10Readout.HedgeErrorSpread];

    [Fact]
    public void PriceReadouts_PriceGreeksAndParity()
    {
        var parameters = ParametersOf();
        var snapshot = SnapshotOf(parameters, 1);
        var pricing = snapshot.Pricing;

        var roll = new Lab10ReadoutRoll(snapshot, parameters, En.Lab10);

        roll.Target(Lab10Readout.Price).ShouldBe(pricing.Price);
        roll.Target(Lab10Readout.Price)!.Value.ShouldBe(BlackScholes.Price(OptionType.Call, 100, 100, 1, 0.03, 0.2), 1e-12);
        roll.Target(Lab10Readout.Delta).ShouldBe(pricing.Delta.Value);
        roll.Target(Lab10Readout.Gamma).ShouldBe(pricing.Gamma.Value);
        roll.Target(Lab10Readout.ParityLeft).ShouldBe(pricing.CallPrice - pricing.PutPrice);
        roll.Target(Lab10Readout.ParityRight)!.Value.ShouldBe(100 - (100 * Math.Exp(-0.03)), 1e-12);
        roll.Target(Lab10Readout.ParityDifference).ShouldBe(pricing.ParityDifference);
        Math.Abs(roll.Target(Lab10Readout.ParityDifference)!.Value).ShouldBeLessThan(1e-9);
        roll.ParityDifferenceLine(0).ShouldBe(En.Lab10.ParityDifference(NumberFormat.Real(pricing.ParityDifference)));

        foreach (var readout in Lab10ReadoutRoll.ReadoutsOf(Lab10Tab.Price, Lab10Measure.Q).Concat(Greeks))
        {
            roll.Reason(readout).ShouldBeNull(readout.ToString());
            roll.IsProvisional(readout).ShouldBeFalse(readout.ToString());
            Lab10ReadoutRoll.CanBeProvisional(readout).ShouldBeFalse(readout.ToString());
        }

        // The Monte Carlo readouts are not shown on Price.
        roll.Target(Lab10Readout.Estimate).ShouldBeNull();
        roll.Reason(Lab10Readout.Estimate).ShouldBeNull();
        Lab10ReadoutRoll.ReadoutsOf(Lab10Tab.Price, Lab10Measure.P).ShouldBe(
        [
            Lab10Readout.Price, Lab10Readout.Delta, Lab10Readout.Gamma, Lab10Readout.Vega, Lab10Readout.Theta,
            Lab10Readout.ParityLeft,
        ]);
        Lab10ReadoutRoll.Name(Lab10Readout.Price, En.Lab10).ShouldBe("Price");
        Lab10ReadoutRoll.Tooltip(Lab10Readout.Price, En.Lab10).ShouldBe("Black–Scholes value at S₀.");
        Lab10ReadoutRoll.Name(Lab10Readout.ParityLeft, En.Lab10).ShouldBe("Put–call parity");
        Lab10ReadoutRoll.Name(Lab10Readout.Vega, En.Lab10).ShouldBe("Vega (per 1 % of σ)");
    }

    [Fact]
    public void PriceReadouts_GreeksUndefinedAtExpiryOrNoDiffusion()
    {
        foreach (var parameters in new[]
                 {
                     ParametersOf((Lab10.MaturityId, 0)),
                     ParametersOf((Lab10.VolatilityId, 0)),
                     ParametersOf((Lab10.MaturityId, 0), (Lab10.VolatilityId, 0)),
                 })
        {
            var roll = new Lab10ReadoutRoll(SnapshotOf(parameters, 1), parameters, En.Lab10);

            foreach (var readout in Greeks)
            {
                roll.Target(readout).ShouldBeNull(readout.ToString());
                roll.Reason(readout).ShouldBe("Needs T > 0 and σ > 0.", readout.ToString());
                roll.Shown(readout, 0).ShouldBe(new Lab10ReadoutValue(null, false, "Needs T > 0 and σ > 0."));
            }

            roll.ThetaPerDayLine(0).ShouldBeNull();
            roll.Target(Lab10Readout.Price).ShouldNotBeNull();
            roll.Reason(Lab10Readout.Price).ShouldBeNull();
            roll.Target(Lab10Readout.ParityDifference).ShouldNotBeNull();
        }

        // The DEC-54 state reads the same reason from the parameters alone.
        var expired = Lab10ReadoutRoll.AboveLevel(ParametersOf((Lab10.MaturityId, 0)), 1, En.Lab, En.Lab10);
        expired.Reason(Lab10Readout.Delta).ShouldBe(En.Lab10.NeedsTimeAndVolatility);
    }

    [Fact]
    public void PriceReadouts_VegaPerPercentPoint()
    {
        var parameters = ParametersOf();
        var roll = new Lab10ReadoutRoll(SnapshotOf(parameters, 1), parameters, En.Lab10);
        var vega = Lab10Pricing.For(parameters).Vega.Value;

        roll.Target(Lab10Readout.Vega).ShouldBe(vega / 100);

        // One percentage point of σ moves the price by about the vega shown.
        var up = Lab10Pricing.For(ParametersOf((Lab10.VolatilityId, 0.205))).Price;
        var down = Lab10Pricing.For(ParametersOf((Lab10.VolatilityId, 0.195))).Price;
        roll.Target(Lab10Readout.Vega)!.Value.ShouldBe(up - down, 1e-4);
    }

    [Fact]
    public void PriceReadouts_ThetaPerYearAndPerDay()
    {
        var parameters = ParametersOf((Lab10.TypeId, (int)OptionType.Put));
        var roll = new Lab10ReadoutRoll(SnapshotOf(parameters, 1), parameters, En.Lab10);
        var theta = Lab10Pricing.For(parameters).Theta.Value;

        roll.Target(Lab10Readout.Theta).ShouldBe(theta);
        roll.Target(Lab10Readout.ThetaPerDay).ShouldBe(theta / 365);
        Lab10ReadoutRoll.DaysPerYear.ShouldBe(365);
        roll.ThetaPerDayLine(0).ShouldBe(En.Lab10.ThetaPerCalendarDay(NumberFormat.Real(theta / 365)));
        roll.ThetaPerDayLine(0)!.ShouldEndWith(" per calendar day");
        Lab10ReadoutRoll.Name(Lab10Readout.Theta, En.Lab10).ShouldBe("Theta Θ (per year)");
    }

    [Fact]
    public void MonteCarloReadouts_EstimateSeAndErrorAgainstTheory()
    {
        var parameters = MonteCarloOf();
        var snapshot = SnapshotOf(parameters, 500);
        var monteCarlo = snapshot.MonteCarlo!;
        var theory = monteCarlo.Theory;

        var roll = new Lab10ReadoutRoll(snapshot, parameters, En.Lab10);

        roll.Target(Lab10Readout.Paths).ShouldBe(500);
        roll.PathsLine(0).ShouldBe(NumberFormat.Progress(500, 500));
        roll.Target(Lab10Readout.Estimate).ShouldBe(monteCarlo.Estimate.Value);
        roll.Target(Lab10Readout.StandardError).ShouldBe(monteCarlo.StandardError.Value);
        roll.Target(Lab10Readout.MonteCarloPrice).ShouldBe(theory.Price);
        roll.Target(Lab10Readout.TheoryStandardError).ShouldBe(theory.StandardErrorAt(500));
        roll.Target(Lab10Readout.Error)!.Value.ShouldBe(Math.Abs(monteCarlo.Estimate.Value - theory.Price), 1e-12);
        roll.Target(Lab10Readout.ErrorInStandardErrors).ShouldBe(monteCarlo.ErrorInStandardErrors.Value);
        roll.StandardErrorsLine(0).ShouldBe(
            En.Lab10.StandardErrors(NumberFormat.Real(monteCarlo.ErrorInStandardErrors.Value)));
        roll.Target(Lab10Readout.ExpectedUnderP).ShouldBeNull();
        roll.TotalPaths.ShouldBe(500);
        Lab10ReadoutRoll.ReadoutsOf(Lab10Tab.MonteCarlo, Lab10Measure.Q).ShouldNotContain(Lab10Readout.ExpectedUnderP);
        Lab10ReadoutRoll.ReadoutsOf(Lab10Tab.MonteCarlo, Lab10Measure.Q).ShouldNotContain(Lab10Readout.Delta);

        // A provisional snapshot marks only the values taken at its prefix.
        var run = Lab10Run.Unfilled(parameters, new Seed(1));
        run.Fill(200, int.MaxValue);
        var provisional = new Lab10ReadoutRoll(run.Provisional(500), parameters, En.Lab10);

        foreach (var readout in new[] { Lab10Readout.Estimate, Lab10Readout.StandardError, Lab10Readout.Error, Lab10Readout.ErrorInStandardErrors })
        {
            provisional.IsProvisional(readout).ShouldBeTrue(readout.ToString());
            Lab10ReadoutRoll.CanBeProvisional(readout).ShouldBeTrue(readout.ToString());
        }

        provisional.IsProvisional(Lab10Readout.Paths).ShouldBeFalse();
        provisional.IsProvisional(Lab10Readout.MonteCarloPrice).ShouldBeFalse();
        provisional.IsProvisional(Lab10Readout.TheoryStandardError).ShouldBeFalse();
        provisional.Target(Lab10Readout.Paths).ShouldBe(500);
        provisional.Target(Lab10Readout.Estimate).ShouldBe(SnapshotOf(parameters, 200).MonteCarlo!.Estimate.Value);
    }

    [Fact]
    public void MonteCarloReadouts_UnderP_ShowExpectedUnderP()
    {
        var parameters = MonteCarloOf((Lab10.MeasureId, (int)Lab10Measure.P), (Lab10.DriftId, 0.2));
        var snapshot = SnapshotOf(parameters, 500);
        var monteCarlo = snapshot.MonteCarlo!;
        var theory = monteCarlo.Theory;

        var roll = new Lab10ReadoutRoll(snapshot, parameters, En.Lab10);

        roll.Target(Lab10Readout.ExpectedUnderP).ShouldBe(theory.Expected);
        roll.Target(Lab10Readout.MonteCarloPrice).ShouldBe(theory.Price);
        theory.Expected.ShouldBeGreaterThan(theory.Price);
        roll.Target(Lab10Readout.Error)!.Value.ShouldBe(Math.Abs(monteCarlo.Estimate.Value - theory.Expected), 1e-12);
        Lab10ReadoutRoll.ReadoutsOf(Lab10Tab.MonteCarlo, Lab10Measure.P).ShouldBe(
        [
            Lab10Readout.Paths, Lab10Readout.Estimate, Lab10Readout.MonteCarloPrice, Lab10Readout.ExpectedUnderP,
            Lab10Readout.StandardError, Lab10Readout.TheoryStandardError, Lab10Readout.Error,
        ]);
        Lab10ReadoutRoll.Name(Lab10Readout.ExpectedUnderP, En.Lab10).ShouldBe("Expected under P");
        Lab10ReadoutRoll.Name(Lab10Readout.MonteCarloPrice, En.Lab10).ShouldBe("Price");

        // The DEC-54 state shows the theory under P too, the estimate "—".
        var above = Lab10ReadoutRoll.AboveLevel(parameters, 500, En.Lab, En.Lab10);
        above.Target(Lab10Readout.ExpectedUnderP).ShouldBe(theory.Expected);
        above.Target(Lab10Readout.Estimate).ShouldBeNull();
        above.Reason(Lab10Readout.Estimate).ShouldBe(En.Lab.AboveLevelReason);
        Lab10ReadoutRoll.AboveLevel(parameters, 500, En.Lab, En.Lab10, computing: true).Reason(Lab10Readout.Estimate).ShouldBe(En.Lab.Computing);
    }

    [Fact]
    public void MonteCarloReadouts_AtZeroOrOnePath_Undefined()
    {
        var parameters = MonteCarloOf();

        var none = new Lab10ReadoutRoll(SnapshotOf(parameters, 0), parameters, En.Lab10);

        none.Target(Lab10Readout.Paths).ShouldBe(0);
        none.Target(Lab10Readout.MonteCarloPrice).ShouldNotBeNull();
        foreach (var readout in new[] { Lab10Readout.Estimate, Lab10Readout.Error, Lab10Readout.TheoryStandardError })
        {
            none.Target(readout).ShouldBeNull(readout.ToString());
            none.Reason(readout).ShouldBe("Needs at least 1 path.", readout.ToString());
        }

        none.Reason(Lab10Readout.StandardError).ShouldBe("Needs at least 2 paths.");
        none.Reason(Lab10Readout.ErrorInStandardErrors).ShouldBe("Needs at least 2 paths.");
        none.StandardErrorsLine(0).ShouldBeNull();

        var one = new Lab10ReadoutRoll(SnapshotOf(parameters, 1), parameters, En.Lab10);

        one.Target(Lab10Readout.Estimate).ShouldNotBeNull();
        one.Target(Lab10Readout.Error).ShouldNotBeNull();
        one.Target(Lab10Readout.TheoryStandardError).ShouldNotBeNull();
        one.Reason(Lab10Readout.StandardError).ShouldBe("Needs at least 2 paths.");
        one.Reason(Lab10Readout.ErrorInStandardErrors).ShouldBe("Needs at least 2 paths.");

        // The DEC-54 state names the same reasons, which hold whatever the draws.
        var aboveNone = Lab10ReadoutRoll.AboveLevel(parameters, 0, En.Lab, En.Lab10);
        aboveNone.Reason(Lab10Readout.Estimate).ShouldBe(En.Lab10.NeedsOnePath);
        aboveNone.Reason(Lab10Readout.StandardError).ShouldBe(En.Lab10.NeedsTwoPaths);
        Lab10ReadoutRoll.AboveLevel(parameters, 1, En.Lab, En.Lab10).Reason(Lab10Readout.ErrorInStandardErrors).ShouldBe(En.Lab10.NeedsTwoPaths);

        // Every path pays the same without volatility: z has no spread.
        var flat = MonteCarloOf((Lab10.VolatilityId, 0));
        var noSpread = new Lab10ReadoutRoll(SnapshotOf(flat, 10), flat, En.Lab10);
        noSpread.Reason(Lab10Readout.ErrorInStandardErrors).ShouldBe(
            "The discounted payoffs have no spread: every path pays the same.");
    }

    [Fact]
    public void Badges_QOnPriceAndByMeasureOnMonteCarlo()
    {
        Lab10ReadoutRoll.BadgeOf(Lab10Tab.Price, Lab10Measure.Q).ShouldBe(LabMeasure.Q);
        Lab10ReadoutRoll.BadgeOf(Lab10Tab.Price, Lab10Measure.P).ShouldBe(LabMeasure.Q);
        Lab10ReadoutRoll.BadgeOf(Lab10Tab.MonteCarlo, Lab10Measure.Q).ShouldBe(LabMeasure.Q);
        Lab10ReadoutRoll.BadgeOf(Lab10Tab.MonteCarlo, Lab10Measure.P).ShouldBe(LabMeasure.P);

        var underP = MonteCarloOf((Lab10.MeasureId, (int)Lab10Measure.P));
        var roll = new Lab10ReadoutRoll(SnapshotOf(underP, 10), underP, En.Lab10);
        roll.Badge.ShouldBe(LabMeasure.P);

        var price = ParametersOf((Lab10.MeasureId, (int)Lab10Measure.P));
        roll.Set(SnapshotOf(price, 1), price, 0, ReadoutChange.Discrete, reducedMotion: true);
        roll.Tab.ShouldBe(Lab10Tab.Price);
        roll.Badge.ShouldBe(LabMeasure.Q);
    }

    [Fact]
    public void Caption_LeadsWithUnderQOrUnderP()
    {
        Lab10ReadoutRoll.CaptionOf(Lab10Tab.Price, Lab10Measure.P, En.Lab10)
            .ShouldBe("Under Q (risk-neutral): Black–Scholes price, Greeks and put–call parity");
        Lab10ReadoutRoll.CaptionOf(Lab10Tab.MonteCarlo, Lab10Measure.Q, En.Lab10)
            .ShouldBe("Under Q (risk-neutral): Monte Carlo paths, estimate, standard error and error");
        Lab10ReadoutRoll.CaptionOf(Lab10Tab.MonteCarlo, Lab10Measure.P, En.Lab10)
            .ShouldBe("Under P (real world): Monte Carlo paths, estimate, standard error and error");

        var underP = MonteCarloOf((Lab10.MeasureId, (int)Lab10Measure.P));
        new Lab10ReadoutRoll(SnapshotOf(underP, 10), underP, En.Lab10).Caption.ShouldStartWith(En.Lab.UnderP);
        var price = ParametersOf();
        new Lab10ReadoutRoll(SnapshotOf(price, 1), price, En.Lab10).Caption.ShouldStartWith(En.Lab.UnderQ);
    }

    // The Hedging readouts (spec Q-036 copy, *Readouts*; DEC-45, DEC-54, DEC-296, DEC-317).

    [Fact]
    public void HedgeReadouts_TimeRebalancesPremiumMeanAndSpread()
    {
        var parameters = HedgingOf();
        var snapshot = SnapshotOf(parameters, 50);
        var hedge = snapshot.Hedge!;
        var theory = hedge.Theory;

        var roll = new Lab10ReadoutRoll(snapshot, parameters, En.Lab10);

        roll.Target(Lab10Readout.Time).ShouldBe(hedge.Time);
        roll.Target(Lab10Readout.Time)!.Value.ShouldBe(50 * 0.25 / 63, 1e-12);
        roll.TimeLine(0).ShouldBe(En.Lab10.TimeProgress(hedge.Time, 0.25));
        roll.Target(Lab10Readout.Step).ShouldBe(50);
        roll.StepLine(0).ShouldBe(En.Lab10.StepOfSteps(50, 63));
        roll.Target(Lab10Readout.Rebalances).ShouldBe(hedge.RebalancesSoFar);
        roll.Target(Lab10Readout.Rebalances).ShouldBe(11);
        roll.RebalancesLine(0).ShouldBe(NumberFormat.Progress(11, 13));
        (roll.Maturity, roll.TotalSteps, roll.TotalRebalances).ShouldBe((0.25, 63, 13));
        roll.Target(Lab10Readout.Premium).ShouldBe(theory.InitialValue);
        roll.Target(Lab10Readout.MeanHedgeError).ShouldBe(hedge.MeanError.Value);
        roll.Target(Lab10Readout.MeanHedgeErrorStandardError).ShouldBe(hedge.ErrorStandardError.Value);
        roll.Target(Lab10Readout.HedgeErrorSpread).ShouldBe(hedge.ErrorStandardDeviation.Value);
        roll.Target(Lab10Readout.ReferenceSpread).ShouldBe(theory.ReferenceStandardDeviation(Lab10Rebalancing.Weekly).Value);
        foreach (var readout in HedgeReadouts)
        {
            roll.Reason(readout).ShouldBeNull(readout.ToString());
            roll.IsProvisional(readout).ShouldBeFalse(readout.ToString());
        }

        // The Price readouts come from the pricing on every tab; the Monte Carlo ones are not shown.
        roll.Target(Lab10Readout.Price).ShouldBe(snapshot.Pricing.Price);
        roll.Target(Lab10Readout.Estimate).ShouldBeNull();
        roll.Reason(Lab10Readout.Estimate).ShouldBeNull();

        foreach (var measure in new[] { Lab10Measure.Q, Lab10Measure.P })
        {
            Lab10ReadoutRoll.ReadoutsOf(Lab10Tab.Hedging, measure).ShouldBe(
            [
                Lab10Readout.Time, Lab10Readout.Rebalances, Lab10Readout.Premium, Lab10Readout.MeanHedgeError,
                Lab10Readout.HedgeErrorSpread,
            ]);
            Lab10ReadoutRoll.CaptionOf(Lab10Tab.Hedging, measure, En.Lab10).ShouldBe(En.Lab10.HedgingReadoutCaption);
        }

        roll.Caption.ShouldStartWith(En.Lab.UnderP);
        Lab10ReadoutRoll.Name(Lab10Readout.Time, En.Lab10).ShouldBe("Time");
        Lab10ReadoutRoll.Name(Lab10Readout.Rebalances, En.Lab10).ShouldBe("Rebalances");
        Lab10ReadoutRoll.Name(Lab10Readout.Premium, En.Lab10).ShouldBe("Premium V₀");
        Lab10ReadoutRoll.Name(Lab10Readout.MeanHedgeError, En.Lab10).ShouldBe("Mean hedge error");
        Lab10ReadoutRoll.Name(Lab10Readout.HedgeErrorSpread, En.Lab10).ShouldBe("Spread of hedge error");
        Lab10ReadoutRoll.Tooltip(Lab10Readout.Premium, En.Lab10).ShouldBe("The model price at σₕ received for the option.");
        Should.Throw<ArgumentOutOfRangeException>(() => Lab10ReadoutRoll.Name(Lab10Readout.ReferenceSpread, En.Lab10));
        Lab10ReadoutRoll.Format(Lab10Readout.Rebalances, 11).ShouldBe("11");
        Lab10ReadoutRoll.Format(Lab10Readout.Time, hedge.Time).ShouldBe(Lab08Text.Years(hedge.Time));

        // The DEC-54 state shows the time, the rebalances and the theory; the empirical values "—".
        var above = Lab10ReadoutRoll.AboveLevel(parameters, 50, En.Lab, En.Lab10);
        above.Target(Lab10Readout.Time)!.Value.ShouldBe(hedge.Time, 1e-12);
        above.Target(Lab10Readout.Rebalances).ShouldBe(11);
        above.Target(Lab10Readout.Premium).ShouldBe(theory.InitialValue);
        above.Target(Lab10Readout.ReferenceSpread).ShouldBe(roll.Target(Lab10Readout.ReferenceSpread));
        above.Reason(Lab10Readout.Premium).ShouldBeNull();
        foreach (var readout in HedgeEmpirical)
        {
            above.Target(readout).ShouldBeNull(readout.ToString());
            above.Reason(readout).ShouldBe(En.Lab.AboveLevelReason, readout.ToString());
        }

        Lab10ReadoutRoll.AboveLevel(parameters, 50, En.Lab, En.Lab10, computing: true).Reason(Lab10Readout.MeanHedgeError).ShouldBe(En.Lab.Computing);
        Should.Throw<ArgumentOutOfRangeException>(() => Lab10ReadoutRoll.AboveLevel(parameters, 64, En.Lab, En.Lab10));
    }

    [Fact]
    public void HedgeReadouts_OnePath_SpreadNeedsTwo()
    {
        var parameters = HedgingOf((Lab10.HedgePathsId, 1));

        var roll = new Lab10ReadoutRoll(SnapshotOf(parameters, 30), parameters, En.Lab10);

        roll.Target(Lab10Readout.MeanHedgeError).ShouldNotBeNull();
        roll.Reason(Lab10Readout.MeanHedgeError).ShouldBeNull();
        foreach (var readout in new[] { Lab10Readout.MeanHedgeErrorStandardError, Lab10Readout.HedgeErrorSpread })
        {
            roll.Target(readout).ShouldBeNull(readout.ToString());
            roll.Reason(readout).ShouldBe("Needs at least 2 paths.", readout.ToString());
            roll.Shown(readout, 0).ShouldBe(new Lab10ReadoutValue(null, false, "Needs at least 2 paths."));
        }

        roll.Target(Lab10Readout.ReferenceSpread).ShouldNotBeNull();

        // The DEC-54 state names the same reason, which holds whatever the draws.
        var above = Lab10ReadoutRoll.AboveLevel(parameters, 30, En.Lab, En.Lab10);
        above.Reason(Lab10Readout.HedgeErrorSpread).ShouldBe(En.Lab10.NeedsTwoPaths);
        above.Reason(Lab10Readout.MeanHedgeErrorStandardError).ShouldBe(En.Lab10.NeedsTwoPaths);
        above.Reason(Lab10Readout.MeanHedgeError).ShouldBe(En.Lab.AboveLevelReason);
    }

    [Fact]
    public void HedgeReadouts_Disabled_SayWhy()
    {
        foreach (var parameters in new[] { HedgingOf((Lab10.MaturityId, 0)), HedgingOf((Lab10.VolatilityId, 0)) })
        {
            foreach (var roll in new[]
                     {
                         new Lab10ReadoutRoll(SnapshotOf(parameters, 0), parameters, En.Lab10),
                         Lab10ReadoutRoll.AboveLevel(parameters, 0, En.Lab, En.Lab10),
                     })
            {
                foreach (var readout in HedgeReadouts.Where(r => r != Lab10Readout.Premium))
                {
                    roll.Target(readout).ShouldBeNull(readout.ToString());
                    roll.Reason(readout).ShouldBe("Needs T > 0 and σ > 0.", readout.ToString());
                    roll.IsProvisional(readout).ShouldBeFalse(readout.ToString());
                }

                En.Lab10.HedgingDisabledReason.ShouldBe("Needs T > 0 and σ > 0.");
                roll.Target(Lab10Readout.Premium).ShouldBe(Lab10HedgeTheory.For(parameters).InitialValue);
                roll.Reason(Lab10Readout.Premium).ShouldBeNull();
                roll.TimeLine(0).ShouldBeNull();
                roll.StepLine(0).ShouldBeNull();
                roll.RebalancesLine(0).ShouldBeNull();
                (roll.TotalSteps, roll.TotalRebalances).ShouldBe((0, 0));
                roll.Badge.ShouldBe(LabMeasure.P);
            }
        }
    }

    [Fact]
    public void HedgeReadouts_Preview_EmpiricalProvisionalTheoryUnmarked()
    {
        var parameters = HedgingOf();
        var run = Lab10Run.Unfilled(parameters, new Seed(1));
        run.Fill(20, int.MaxValue);
        var preview = run.Provisional(50);
        var theory = preview.Hedge!.Theory;

        var roll = new Lab10ReadoutRoll(preview, parameters, En.Lab10);

        var prefix = SnapshotOf(parameters, 20).Hedge!;
        roll.Target(Lab10Readout.MeanHedgeError).ShouldBe(prefix.MeanError.Value);
        roll.Target(Lab10Readout.HedgeErrorSpread).ShouldBe(prefix.ErrorStandardDeviation.Value);
        foreach (var readout in HedgeEmpirical)
        {
            roll.IsProvisional(readout).ShouldBeTrue(readout.ToString());
            Lab10ReadoutRoll.CanBeProvisional(readout).ShouldBeTrue(readout.ToString());
        }

        // The time, its step and the rebalances are the progress's, the theory values unmarked.
        roll.Target(Lab10Readout.Time)!.Value.ShouldBe(50 * theory.TimeStep, 1e-12);
        roll.Target(Lab10Readout.Step).ShouldBe(50);
        roll.Target(Lab10Readout.Rebalances).ShouldBe(11);
        roll.Target(Lab10Readout.Premium).ShouldBe(theory.InitialValue);
        foreach (var readout in new[]
                 {
                     Lab10Readout.Time, Lab10Readout.Step, Lab10Readout.Rebalances, Lab10Readout.Premium,
                     Lab10Readout.ReferenceSpread,
                 })
        {
            roll.IsProvisional(readout).ShouldBeFalse(readout.ToString());
            Lab10ReadoutRoll.CanBeProvisional(readout).ShouldBeFalse(readout.ToString());
        }

        // The final frame clears the marks in the same set.
        roll.Set(SnapshotOf(parameters, 50), parameters, 0, ReadoutChange.Discrete, reducedMotion: true);
        foreach (var readout in HedgeEmpirical)
        {
            roll.IsProvisional(readout).ShouldBeFalse(readout.ToString());
        }
    }

    [Fact]
    public void Badges_POnPathsAndErrorQOnModelValueAndPremium()
    {
        foreach (var measure in new[] { Lab10Measure.Q, Lab10Measure.P })
        {
            Lab10ReadoutRoll.BadgeOf(Lab10Tab.Hedging, measure).ShouldBe(LabMeasure.P);
            Lab10ReadoutRoll.BadgeOf(Lab10Readout.Premium, measure).ShouldBe(LabMeasure.Q);
            foreach (var readout in HedgeReadouts.Where(r => r != Lab10Readout.Premium))
            {
                Lab10ReadoutRoll.BadgeOf(readout, measure).ShouldBe(LabMeasure.P, readout.ToString());
            }

            Lab10ReadoutRoll.BadgeOf(Lab10Readout.Price, measure).ShouldBe(LabMeasure.Q);
            Lab10ReadoutRoll.BadgeOf(Lab10Readout.Estimate, measure).ShouldBe(measure.ToLabMeasure());
        }

        // The table's badge follows the shown tab: P on Hedging even under Q, Q again on Price.
        var hedging = HedgingOf((Lab10.MeasureId, (int)Lab10Measure.Q));
        var roll = new Lab10ReadoutRoll(SnapshotOf(hedging, 10), hedging, En.Lab10);
        roll.Badge.ShouldBe(LabMeasure.P);

        var price = ParametersOf();
        roll.Set(SnapshotOf(price, 1), price, 0, ReadoutChange.Discrete, reducedMotion: true);
        roll.Badge.ShouldBe(LabMeasure.Q);
    }
}
