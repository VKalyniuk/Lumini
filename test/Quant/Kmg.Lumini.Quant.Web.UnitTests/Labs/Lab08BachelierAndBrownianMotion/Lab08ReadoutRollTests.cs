using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB08's readouts and their marks from the shown snapshot (spec Q-029, *LAB08 copy*, Readouts;
// DEC-45, DEC-54, DEC-207, DEC-224).
public class Lab08ReadoutRollTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private static readonly Lab08Readout[] Empirical =
    [
        Lab08Readout.MeanPrice, Lab08Readout.VarianceOfPrices, Lab08Readout.MeanOfW, Lab08Readout.VarianceOfW,
        Lab08Readout.ShareBelowZero, Lab08Readout.PathsBelowZero,
    ];

    private static readonly Lab08Readout[] TheoryAndTime =
    [
        Lab08Readout.Time, Lab08Readout.Step, Lab08Readout.ExpectedPrice, Lab08Readout.PriceVariance,
        Lab08Readout.ExpectedW, Lab08Readout.WVariance, Lab08Readout.NegativeProbability,
    ];

    private static Lab08Parameters ParametersOf(params (string Id, double Value)[] values)
    {
        var parameterValues = Lab08.Definition.Defaults();
        foreach (var (id, value) in values)
        {
            parameterValues = parameterValues.With(id, value);
        }

        return Lab08Parameters.From(parameterValues);
    }

    // Small sizes: K 100, M 40, the default model unless given.
    private static Lab08Parameters Small(params (string Id, double Value)[] values) =>
        ParametersOf([(Lab08.StepsId, 100), (Lab08.PathsId, 40), .. values]);

    private static Lab08Run RunOf(Lab08Parameters parameters) => new(parameters, Seed.Default);

    private static double SampleVariance(double[] values)
    {
        var mean = values.Average();
        return values.Sum(x => (x - mean) * (x - mean)) / (values.Length - 1);
    }

    [Fact]
    public void Readouts_ArePriceAndBrownianMomentsAndShareAgainstTheory()
    {
        // Near zero, so some paths are below 0 at step 60.
        var parameters = Small((Lab08.InitialPriceId, 10), (Lab08.DriftId, 5), (Lab08.HorizonId, 2));
        var run = RunOf(parameters);
        var snapshot = run.Snapshot(60);
        var prices = Enumerable.Range(0, 40).Select(j => run.Price(j, 60)).ToArray();
        var brownian = Enumerable.Range(0, 40).Select(j => run.Brownian(j, 60)).ToArray();

        var roll = new Lab08ReadoutRoll(snapshot, En.Lab08);

        // The time and the theory at k = 60: t = 60 x 2 / 100 = 1.2.
        roll.Target(Lab08Readout.Time)!.Value.ShouldBe(1.2, 1e-12);
        roll.Target(Lab08Readout.ExpectedPrice)!.Value.ShouldBe(10 + (5 * 1.2), 1e-12);
        roll.Target(Lab08Readout.PriceVariance)!.Value.ShouldBe(20 * 20 * 1.2, 1e-9);
        roll.Target(Lab08Readout.ExpectedW).ShouldBe(0);
        roll.Target(Lab08Readout.WVariance)!.Value.ShouldBe(1.2, 1e-12);
        roll.Target(Lab08Readout.NegativeProbability).ShouldBe(snapshot.Theory.NegativeShareAt(60));

        // The empirical values over all M paths.
        roll.Target(Lab08Readout.MeanPrice).ShouldBe(snapshot.PriceMean.Value);
        roll.Target(Lab08Readout.MeanPrice)!.Value.ShouldBe(prices.Average(), 1e-9);
        roll.Target(Lab08Readout.VarianceOfPrices).ShouldBe(snapshot.PriceVariance.Value);
        roll.Target(Lab08Readout.VarianceOfPrices)!.Value.ShouldBe(SampleVariance(prices), 1e-6);
        roll.Target(Lab08Readout.MeanOfW).ShouldBe(snapshot.BrownianMean.Value);
        roll.Target(Lab08Readout.MeanOfW)!.Value.ShouldBe(brownian.Average(), 1e-12);
        roll.Target(Lab08Readout.VarianceOfW).ShouldBe(snapshot.BrownianVariance.Value);
        roll.Target(Lab08Readout.VarianceOfW)!.Value.ShouldBe(SampleVariance(brownian), 1e-9);
        roll.Target(Lab08Readout.ShareBelowZero).ShouldBe(snapshot.NegativeShare.Value);
        roll.Target(Lab08Readout.ShareBelowZero)!.Value.ShouldBe(prices.Count(p => p < 0) / 40.0, 1e-12);

        foreach (var readout in Enum.GetValues<Lab08Readout>())
        {
            roll.Reason(readout).ShouldBeNull(readout.ToString());
            roll.IsProvisional(readout).ShouldBeFalse(readout.ToString());
        }

        // Each empirical value sits beside its theory, with the copy's names, tooltips and units.
        Lab08ReadoutRoll.Name(Lab08Readout.Time, En.Lab08).ShouldBe("Time");
        Lab08ReadoutRoll.Name(Lab08Readout.MeanPrice, En.Lab08).ShouldBe("Mean price");
        Lab08ReadoutRoll.Name(Lab08Readout.ExpectedPrice, En.Lab08).ShouldBe("E[Sₜ]");
        Lab08ReadoutRoll.Name(Lab08Readout.VarianceOfPrices, En.Lab08).ShouldBe("Variance of prices");
        Lab08ReadoutRoll.Name(Lab08Readout.PriceVariance, En.Lab08).ShouldBe("Var(Sₜ)");
        Lab08ReadoutRoll.Name(Lab08Readout.MeanOfW, En.Lab08).ShouldBe("Mean of W");
        Lab08ReadoutRoll.Name(Lab08Readout.ExpectedW, En.Lab08).ShouldBe("E[Wₜ]");
        Lab08ReadoutRoll.Name(Lab08Readout.VarianceOfW, En.Lab08).ShouldBe("Variance of W");
        Lab08ReadoutRoll.Name(Lab08Readout.WVariance, En.Lab08).ShouldBe("Var(Wₜ)");
        Lab08ReadoutRoll.Name(Lab08Readout.ShareBelowZero, En.Lab08).ShouldBe("Share below 0");
        Lab08ReadoutRoll.Name(Lab08Readout.NegativeProbability, En.Lab08).ShouldBe("P(Sₜ < 0)");
        Lab08ReadoutRoll.Tooltip(Lab08Readout.VarianceOfPrices, En.Lab08).ShouldBe(En.Lab08.VarianceOfPricesTooltip);
        Lab08ReadoutRoll.Tooltip(Lab08Readout.NegativeProbability, En.Lab08).ShouldBe(En.Lab08.NegativeProbabilityTooltip);
        Lab08ReadoutRoll.Unit(Lab08Readout.VarianceOfPrices, En.Lab08).ShouldBe("price²");
        Lab08ReadoutRoll.Unit(Lab08Readout.VarianceOfW, En.Lab08).ShouldBe("years");
        Lab08ReadoutRoll.Unit(Lab08Readout.MeanPrice, En.Lab08).ShouldBeNull();
        Should.Throw<ArgumentOutOfRangeException>(() => Lab08ReadoutRoll.Name(Lab08Readout.PathsBelowZero, En.Lab08));
        Should.Throw<ArgumentOutOfRangeException>(() => Lab08ReadoutRoll.Name(Lab08Readout.Step, En.Lab08));
    }

    [Fact]
    public void Readouts_AtZeroSteps_UndefinedNeedingOneStep()
    {
        var roll = new Lab08ReadoutRoll(RunOf(Small()).Snapshot(0), En.Lab08);

        foreach (var readout in Empirical)
        {
            roll.Shown(readout, 0).ShouldBe(new Lab08ReadoutValue(null, false, "Needs at least 1 step."), readout.ToString());
        }

        // The second line is not shown at k = 0; the time and the theory are defined.
        roll.SecondLine(0).ShouldBeNull();
        roll.Target(Lab08Readout.Time).ShouldBe(0);
        roll.Target(Lab08Readout.Step).ShouldBe(0);
        roll.Target(Lab08Readout.ExpectedPrice).ShouldBe(100);
        roll.Target(Lab08Readout.PriceVariance).ShouldBe(0);
        roll.Target(Lab08Readout.ExpectedW).ShouldBe(0);
        roll.Target(Lab08Readout.WVariance).ShouldBe(0);
        roll.Target(Lab08Readout.NegativeProbability).ShouldBe(0);
        foreach (var readout in TheoryAndTime)
        {
            roll.Reason(readout).ShouldBeNull(readout.ToString());
        }

        // With one path k = 0 still takes precedence.
        var onePath = new Lab08ReadoutRoll(RunOf(Small((Lab08.PathsId, 1))).Snapshot(0), En.Lab08);
        onePath.Reason(Lab08Readout.VarianceOfPrices).ShouldBe(En.Lab08.NeedsOneStep);
        onePath.Reason(Lab08Readout.VarianceOfW).ShouldBe(En.Lab08.NeedsOneStep);
    }

    [Fact]
    public void Readouts_OnePath_VariancesNeedTwoPaths()
    {
        var roll = new Lab08ReadoutRoll(RunOf(Small((Lab08.PathsId, 1))).Snapshot(50), En.Lab08);

        roll.Shown(Lab08Readout.VarianceOfPrices, 0)
            .ShouldBe(new Lab08ReadoutValue(null, false, "Needs at least 2 paths."));
        roll.Shown(Lab08Readout.VarianceOfW, 0)
            .ShouldBe(new Lab08ReadoutValue(null, false, "Needs at least 2 paths."));

        // The means, the share and its count are defined with one path; the theory is shown.
        roll.Target(Lab08Readout.MeanPrice).ShouldNotBeNull();
        roll.Target(Lab08Readout.MeanOfW).ShouldNotBeNull();
        roll.Target(Lab08Readout.ShareBelowZero).ShouldNotBeNull();
        roll.Target(Lab08Readout.PathsBelowZero).ShouldNotBeNull();
        roll.Target(Lab08Readout.PriceVariance)!.Value.ShouldBe(20 * 20 * 0.5, 1e-9);
        roll.Target(Lab08Readout.WVariance)!.Value.ShouldBe(0.5, 1e-12);
    }

    [Fact]
    public void Readouts_TimeShowsYearsAndStep()
    {
        var parameters = Small((Lab08.HorizonId, 2));
        var roll = new Lab08ReadoutRoll(RunOf(parameters).Snapshot(25), En.Lab08);

        roll.Target(Lab08Readout.Time)!.Value.ShouldBe(0.5, 1e-12);
        roll.Target(Lab08Readout.Step).ShouldBe(25);
        roll.Horizon.ShouldBe(2);
        roll.TotalSteps.ShouldBe(100);
        roll.TimeLine(0).ShouldBe("0.500 / 2.000 years");
        roll.StepLine(0).ShouldBe("step 25 of 100");
        Lab08ReadoutRoll.Format(Lab08Readout.Time, 0.5).ShouldBe("0.500");
        Lab08ReadoutRoll.FormatSpoken(Lab08Readout.Time, 0.5, En.Lab08).ShouldBe("0.500");
        Lab08ReadoutRoll.Format(Lab08Readout.Step, 25).ShouldBe("25");

        // In a provisional snapshot the time and its step are at the progress, not the prefix.
        var run = Lab08Run.Unfilled(parameters, Seed.Default);
        run.Fill(30, int.MaxValue);
        var provisional = new Lab08ReadoutRoll(run.Provisional(80), En.Lab08);

        provisional.Target(Lab08Readout.Time)!.Value.ShouldBe(1.6, 1e-12);
        provisional.StepLine(0).ShouldBe("step 80 of 100");
        provisional.IsProvisional(Lab08Readout.Time).ShouldBeFalse();
        provisional.IsProvisional(Lab08Readout.Step).ShouldBeFalse();
        provisional.Target(Lab08Readout.ExpectedPrice).ShouldBe(Lab08Theory.For(parameters).PriceMeanAt(80));
        provisional.Target(Lab08Readout.MeanPrice).ShouldBe(RunOf(parameters).Snapshot(30).PriceMean.Value);
        provisional.IsProvisional(Lab08Readout.MeanPrice).ShouldBeTrue();
    }

    [Fact]
    public void Readouts_ShareSecondLineCountsPathsBelowZero()
    {
        var parameters = Small((Lab08.InitialPriceId, 10), (Lab08.HorizonId, 2));
        var run = RunOf(parameters);
        var snapshot = run.Snapshot(75);
        var below = Enumerable.Range(0, 40).Count(j => run.Price(j, 75) < 0);
        below.ShouldBeGreaterThan(0);

        var roll = new Lab08ReadoutRoll(snapshot, En.Lab08);

        roll.Target(Lab08Readout.PathsBelowZero).ShouldBe(below);
        roll.Target(Lab08Readout.PathsBelowZero).ShouldBe(snapshot.NegativeCount);
        roll.Target(Lab08Readout.ShareBelowZero)!.Value.ShouldBe(below / 40.0, 1e-12);
        roll.Paths.ShouldBe(40);
        roll.SecondLine(0).ShouldBe($"{below} / 40 paths below 0");
        Lab08ReadoutRoll.Format(Lab08Readout.PathsBelowZero, below)
            .ShouldBe(below.ToString(System.Globalization.CultureInfo.InvariantCulture));

        // One path: the singular noun.
        var single = RunOf(Small((Lab08.PathsId, 1)));
        var count = single.Price(0, 10) < 0 ? 1 : 0;
        new Lab08ReadoutRoll(single.Snapshot(10), En.Lab08).SecondLine(0).ShouldBe($"{count} / 1 path below 0");
    }

    [Fact]
    public void Readouts_AboveLevelPrerender_DashWithReasonTheoryShown()
    {
        // The roll takes the DEC-54 state from its caller; the level itself is the session's.
        var parameters = ParametersOf((Lab08.StepsId, 1_000), (Lab08.PathsId, 5_000));
        var theory = Lab08Theory.For(parameters);

        var roll = Lab08ReadoutRoll.AboveLevel(parameters, 600, En.Lab, En.Lab08);

        foreach (var readout in Empirical)
        {
            roll.Shown(readout, 0).ShouldBe(new Lab08ReadoutValue(null, false, En.Lab.AboveLevelReason), readout.ToString());
        }

        roll.SecondLine(0).ShouldBeNull();
        roll.Target(Lab08Readout.Time).ShouldBe(theory.TimeAt(600));
        roll.Target(Lab08Readout.Step).ShouldBe(600);
        roll.TotalSteps.ShouldBe(1_000);
        roll.Horizon.ShouldBe(1);
        roll.Target(Lab08Readout.ExpectedPrice).ShouldBe(theory.PriceMeanAt(600));
        roll.Target(Lab08Readout.PriceVariance).ShouldBe(theory.PriceVarianceAt(600));
        roll.Target(Lab08Readout.ExpectedW).ShouldBe(0);
        roll.Target(Lab08Readout.WVariance).ShouldBe(theory.BrownianVarianceAt(600));
        roll.Target(Lab08Readout.NegativeProbability).ShouldBe(theory.NegativeShareAt(600));
        foreach (var readout in TheoryAndTime)
        {
            roll.Reason(readout).ShouldBeNull(readout.ToString());
            roll.IsProvisional(readout).ShouldBeFalse(readout.ToString());
        }

        // Live, until the first complete frame, the reason is "Computing…".
        var live = Lab08ReadoutRoll.AboveLevel(parameters, 1_000, En.Lab, En.Lab08, computing: true);
        foreach (var readout in Empirical)
        {
            live.Shown(readout, 0).ShouldBe(new Lab08ReadoutValue(null, false, En.Lab.Computing), readout.ToString());
        }

        // A reason that holds whatever the draws comes first: no step at k = 0, one path for the variances.
        Lab08ReadoutRoll.AboveLevel(parameters, 0, En.Lab, En.Lab08).Reason(Lab08Readout.MeanPrice).ShouldBe(En.Lab08.NeedsOneStep);
        var onePath = Lab08ReadoutRoll.AboveLevel(ParametersOf((Lab08.StepsId, 1_000), (Lab08.PathsId, 1)), 600, En.Lab, En.Lab08);
        onePath.Reason(Lab08Readout.VarianceOfPrices).ShouldBe(En.Lab08.NeedsTwoPaths);
        onePath.Reason(Lab08Readout.VarianceOfW).ShouldBe(En.Lab08.NeedsTwoPaths);
        onePath.Reason(Lab08Readout.MeanPrice).ShouldBe(En.Lab.AboveLevelReason);

        // SetAboveLevel brings a roll back to the same state.
        var reopened = new Lab08ReadoutRoll(RunOf(Small()).Snapshot(10), En.Lab08);
        reopened.SetAboveLevel(parameters, 600, computing: false, En.Lab, 0, ReadoutChange.Discrete, reducedMotion: true);
        foreach (var readout in Enum.GetValues<Lab08Readout>())
        {
            reopened.Shown(readout, 0).ShouldBe(roll.Shown(readout, 0), readout.ToString());
        }

        reopened.Paths.ShouldBe(5_000);
        Should.Throw<ArgumentOutOfRangeException>(() => Lab08ReadoutRoll.AboveLevel(parameters, 1_001, En.Lab, En.Lab08));
    }

    [Fact]
    public void PhoneStrip_IsTimeMeanShare()
    {
        Lab08ReadoutRoll.PhoneStrip(En.Lab08).ShouldBe(
        [
            new Lab08StripEntry("Time", Lab08Readout.Time, null),
            new Lab08StripEntry("Mean | theory", Lab08Readout.MeanPrice, Lab08Readout.ExpectedPrice),
            new Lab08StripEntry("Below 0 | theory", Lab08Readout.ShareBelowZero, Lab08Readout.NegativeProbability),
        ]);
    }
}
