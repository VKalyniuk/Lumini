using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB06's readouts and their marks from the shown snapshot (spec Q-022, rule 5; DEC-45, DEC-54, DEC-134, DEC-145).
public class Lab06ReadoutRollTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private static readonly Lab06Readout[] Empirical =
    [
        Lab06Readout.MeanPosition, Lab06Readout.VarianceOfPositions, Lab06Readout.ShareAboveZero,
        Lab06Readout.PathsAboveZero,
    ];

    private static readonly Lab06Readout[] TheoryAndSteps =
    [
        Lab06Readout.Steps, Lab06Readout.ExpectedPosition, Lab06Readout.PositionVariance,
        Lab06Readout.PositiveProbability,
    ];

    private static Lab06Parameters ParametersOf(params (string Id, double Value)[] values)
    {
        var parameterValues = Lab06.Definition.Defaults();
        foreach (var (id, value) in values)
        {
            parameterValues = parameterValues.With(id, value);
        }

        return Lab06Parameters.From(parameterValues);
    }

    // Small sizes: K 100, M 40, p 0.5 unless given.
    private static Lab06Parameters Small(params (string Id, double Value)[] values) =>
        ParametersOf([(Lab06.StepsId, 100), (Lab06.PathsId, 40), .. values]);

    private static Lab06Run RunOf(Lab06Parameters parameters) => new(parameters, Seed.Default);

    [Fact]
    public void Readouts_AreMeanVarianceAndShareAgainstTheory()
    {
        var parameters = Small((Lab06.UpProbabilityId, 0.55));
        var run = RunOf(parameters);
        var snapshot = run.Snapshot(60);
        var positions = Enumerable.Range(0, 40).Select(j => (double)run.Position(j, 60)).ToArray();
        var mean = positions.Average();
        var variance = positions.Sum(x => (x - mean) * (x - mean)) / 39;

        var roll = new Lab06ReadoutRoll(snapshot, En.Lab06);

        roll.Target(Lab06Readout.Steps).ShouldBe(60);
        roll.TotalSteps.ShouldBe(100);
        roll.Target(Lab06Readout.MeanPosition).ShouldBe(snapshot.Mean.Value);
        roll.Target(Lab06Readout.MeanPosition)!.Value.ShouldBe(mean, 1e-12);
        roll.Target(Lab06Readout.VarianceOfPositions).ShouldBe(snapshot.Variance.Value);
        roll.Target(Lab06Readout.VarianceOfPositions)!.Value.ShouldBe(variance, 1e-9);
        roll.Target(Lab06Readout.ShareAboveZero).ShouldBe(snapshot.PositiveShare.Value);
        roll.Target(Lab06Readout.ExpectedPosition)!.Value.ShouldBe(60 * 0.1, 1e-12);
        roll.Target(Lab06Readout.PositionVariance)!.Value.ShouldBe(4 * 60 * 0.55 * 0.45, 1e-12);
        roll.Target(Lab06Readout.PositiveProbability).ShouldBe(snapshot.Theory.PositiveShareAt(60));

        foreach (var readout in Enum.GetValues<Lab06Readout>())
        {
            roll.Reason(readout).ShouldBeNull(readout.ToString());
            roll.IsProvisional(readout).ShouldBeFalse(readout.ToString());
        }

        // Each empirical value sits beside its theory, with the copy's names and tooltips.
        Lab06ReadoutRoll.Name(Lab06Readout.Steps, En.Lab06).ShouldBe("Steps");
        Lab06ReadoutRoll.Name(Lab06Readout.MeanPosition, En.Lab06).ShouldBe("Mean position");
        Lab06ReadoutRoll.Name(Lab06Readout.ExpectedPosition, En.Lab06).ShouldBe("E[Sₖ]");
        Lab06ReadoutRoll.Name(Lab06Readout.VarianceOfPositions, En.Lab06).ShouldBe("Variance of positions");
        Lab06ReadoutRoll.Name(Lab06Readout.PositionVariance, En.Lab06).ShouldBe("Var(Sₖ)");
        Lab06ReadoutRoll.Name(Lab06Readout.ShareAboveZero, En.Lab06).ShouldBe("Share above 0");
        Lab06ReadoutRoll.Name(Lab06Readout.PositiveProbability, En.Lab06).ShouldBe("P(Sₖ > 0)");
        Lab06ReadoutRoll.Tooltip(Lab06Readout.VarianceOfPositions, En.Lab06).ShouldBe(En.Lab06.VarianceOfPositionsTooltip);
        Should.Throw<ArgumentOutOfRangeException>(() => Lab06ReadoutRoll.Name(Lab06Readout.PathsAboveZero, En.Lab06));
        Lab06ReadoutRoll.Format(Lab06Readout.Steps, 60).ShouldBe("60");
    }

    [Fact]
    public void Readouts_AtZeroSteps_UndefinedNeedingOneStep()
    {
        var roll = new Lab06ReadoutRoll(RunOf(Small()).Snapshot(0), En.Lab06);

        foreach (var readout in Empirical)
        {
            roll.Shown(readout, 0).ShouldBe(new Lab06ReadoutValue(null, false, "Needs at least 1 step."), readout.ToString());
        }

        // The second line is not shown at k = 0; Steps and the theory are defined.
        roll.SecondLine(0).ShouldBeNull();
        roll.Target(Lab06Readout.Steps).ShouldBe(0);
        roll.Target(Lab06Readout.ExpectedPosition).ShouldBe(0);
        roll.Target(Lab06Readout.PositionVariance).ShouldBe(0);
        roll.Target(Lab06Readout.PositiveProbability).ShouldBe(0);
        foreach (var readout in TheoryAndSteps)
        {
            roll.Reason(readout).ShouldBeNull(readout.ToString());
        }
    }

    [Fact]
    public void Readouts_OnePath_VarianceNeedsTwoPaths()
    {
        var roll = new Lab06ReadoutRoll(RunOf(Small((Lab06.PathsId, 1))).Snapshot(50), En.Lab06);

        roll.Shown(Lab06Readout.VarianceOfPositions, 0)
            .ShouldBe(new Lab06ReadoutValue(null, false, "Needs at least 2 paths."));

        // The mean, the share and its count are defined with one path.
        roll.Target(Lab06Readout.MeanPosition).ShouldNotBeNull();
        roll.Target(Lab06Readout.ShareAboveZero).ShouldNotBeNull();
        roll.Target(Lab06Readout.PathsAboveZero).ShouldNotBeNull();
        roll.Target(Lab06Readout.PositionVariance).ShouldBe(50);
    }

    [Fact]
    public void Readouts_AtZeroStepsOnePath_VarianceNeedsOneStep()
    {
        var roll = new Lab06ReadoutRoll(RunOf(Small((Lab06.PathsId, 1))).Snapshot(0), En.Lab06);

        // k = 0 takes precedence over M = 1.
        roll.Reason(Lab06Readout.VarianceOfPositions).ShouldBe("Needs at least 1 step.");
        foreach (var readout in Empirical)
        {
            roll.Reason(readout).ShouldBe(En.Lab06.NeedsOneStep, readout.ToString());
        }
    }

    [Fact]
    public void Readouts_Provisional_TheoryAndStepsAtProgress()
    {
        var parameters = Small((Lab06.UpProbabilityId, 0.6));
        var run = Lab06Run.Unfilled(parameters, Seed.Default);
        run.Fill(30, int.MaxValue);
        var provisional = run.Provisional(80);
        provisional.Prefix.ShouldBe(30);

        var roll = new Lab06ReadoutRoll(provisional, En.Lab06);

        // Steps and every theory value at the progress, 80, not the prefix.
        var theory = Lab06Theory.For(parameters);
        roll.Target(Lab06Readout.Steps).ShouldBe(80);
        roll.Target(Lab06Readout.ExpectedPosition).ShouldBe(theory.MeanAt(80));
        roll.Target(Lab06Readout.PositionVariance).ShouldBe(theory.VarianceAt(80));
        roll.Target(Lab06Readout.PositiveProbability).ShouldBe(theory.PositiveShareAt(80));

        // The empirical values at the prefix, 30.
        var final30 = RunOf(parameters).Snapshot(30);
        roll.Target(Lab06Readout.MeanPosition).ShouldBe(final30.Mean.Value);
        roll.Target(Lab06Readout.VarianceOfPositions).ShouldBe(final30.Variance.Value);
        roll.Target(Lab06Readout.ShareAboveZero).ShouldBe(final30.PositiveShare.Value);
        roll.Target(Lab06Readout.PathsAboveZero).ShouldBe(final30.PositiveCount);
    }

    [Fact]
    public void Readouts_ShareSecondLineCountsPathsAboveZero()
    {
        var run = RunOf(Small());
        var snapshot = run.Snapshot(75);
        var above = Enumerable.Range(0, 40).Count(j => run.Position(j, 75) > 0);

        var roll = new Lab06ReadoutRoll(snapshot, En.Lab06);

        roll.Target(Lab06Readout.PathsAboveZero).ShouldBe(above);
        roll.Target(Lab06Readout.PathsAboveZero).ShouldBe(snapshot.PositiveCount);
        roll.Target(Lab06Readout.ShareAboveZero)!.Value.ShouldBe(above / 40.0, 1e-12);
        roll.Paths.ShouldBe(40);
        roll.SecondLine(0).ShouldBe($"{above} / 40 paths above 0");
        Lab06ReadoutRoll.Format(Lab06Readout.PathsAboveZero, above).ShouldBe(above.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Readouts_Provisional_MarksEmpiricalValuesOnly()
    {
        var parameters = Small();
        var run = Lab06Run.Unfilled(parameters, Seed.Default);
        run.Fill(20, int.MaxValue);
        var provisional = run.Provisional(90);
        provisional.IsProvisional.ShouldBeTrue();

        var roll = new Lab06ReadoutRoll(provisional, En.Lab06);

        foreach (var readout in Empirical)
        {
            roll.Target(readout).ShouldNotBeNull(readout.ToString());
            roll.IsProvisional(readout).ShouldBeTrue(readout.ToString());
            Lab06ReadoutRoll.CanBeProvisional(readout).ShouldBeTrue(readout.ToString());
        }

        foreach (var readout in TheoryAndSteps)
        {
            roll.IsProvisional(readout).ShouldBeFalse(readout.ToString());
            Lab06ReadoutRoll.CanBeProvisional(readout).ShouldBeFalse(readout.ToString());
        }

        // An undefined value is never marked: a provisional frame with nothing ready shows "—".
        var dashes = new Lab06ReadoutRoll(Lab06Run.Unfilled(parameters, Seed.Default).Provisional(90), En.Lab06);
        foreach (var readout in Empirical)
        {
            dashes.Target(readout).ShouldBeNull(readout.ToString());
            dashes.IsProvisional(readout).ShouldBeFalse(readout.ToString());
            dashes.Reason(readout).ShouldBe(En.Lab06.NeedsOneStep, readout.ToString());
        }

        // The first complete snapshot clears every mark in the same set.
        run.Fill(90, int.MaxValue);
        roll.Set(run.Snapshot(90), 0, ReadoutChange.Drag, reducedMotion: false);
        foreach (var readout in Enum.GetValues<Lab06Readout>())
        {
            roll.IsProvisional(readout).ShouldBeFalse(readout.ToString());
        }

        roll.Target(Lab06Readout.Steps).ShouldBe(90);
    }

    [Fact]
    public void Readouts_AboveLevelPrerender_DashWithReasonTheoryShown()
    {
        // The roll takes the DEC-54 state from its caller; the level itself is the session's.
        var parameters = ParametersOf((Lab06.UpProbabilityId, 0.55), (Lab06.StepsId, 2_000), (Lab06.PathsId, 500));
        var theory = Lab06Theory.For(parameters);

        var roll = Lab06ReadoutRoll.AboveLevel(parameters, 1_200, En.Lab, En.Lab06);

        foreach (var readout in Empirical)
        {
            roll.Shown(readout, 0).ShouldBe(new Lab06ReadoutValue(null, false, En.Lab.AboveLevelReason), readout.ToString());
        }

        roll.SecondLine(0).ShouldBeNull();
        roll.Target(Lab06Readout.Steps).ShouldBe(1_200);
        roll.TotalSteps.ShouldBe(2_000);
        roll.Target(Lab06Readout.ExpectedPosition).ShouldBe(theory.MeanAt(1_200));
        roll.Target(Lab06Readout.PositionVariance).ShouldBe(theory.VarianceAt(1_200));
        roll.Target(Lab06Readout.PositiveProbability).ShouldBe(theory.PositiveShareAt(1_200));
        foreach (var readout in TheoryAndSteps)
        {
            roll.Reason(readout).ShouldBeNull(readout.ToString());
            roll.IsProvisional(readout).ShouldBeFalse(readout.ToString());
        }

        // Live, until the first complete frame, the reason is "Computing…".
        var live = Lab06ReadoutRoll.AboveLevel(parameters, 2_000, En.Lab, En.Lab06, computing: true);
        foreach (var readout in Empirical)
        {
            live.Shown(readout, 0).ShouldBe(new Lab06ReadoutValue(null, false, En.Lab.Computing), readout.ToString());
        }

        // At k = 0 the reason that holds whatever the draws comes first.
        Lab06ReadoutRoll.AboveLevel(parameters, 0, En.Lab, En.Lab06).Reason(Lab06Readout.MeanPosition).ShouldBe(En.Lab06.NeedsOneStep);

        // SetAboveLevel brings a roll back to the same state.
        var reopened = new Lab06ReadoutRoll(RunOf(Small()).Snapshot(10), En.Lab06);
        reopened.SetAboveLevel(parameters, 1_200, computing: false, En.Lab, 0, ReadoutChange.Discrete, reducedMotion: true);
        foreach (var readout in Enum.GetValues<Lab06Readout>())
        {
            reopened.Shown(readout, 0).ShouldBe(roll.Shown(readout, 0), readout.ToString());
        }

        reopened.Paths.ShouldBe(500);
        Should.Throw<ArgumentOutOfRangeException>(() => Lab06ReadoutRoll.AboveLevel(parameters, 2_001, En.Lab, En.Lab06));
    }

    [Fact]
    public void PhoneStrip_IsStepsMeanShare()
    {
        Lab06ReadoutRoll.PhoneStrip(En.Lab06).ShouldBe(
        [
            new Lab06StripEntry("Steps", Lab06Readout.Steps, null),
            new Lab06StripEntry("Mean | theory", Lab06Readout.MeanPosition, Lab06Readout.ExpectedPosition),
            new Lab06StripEntry("Above 0 | theory", Lab06Readout.ShareAboveZero, Lab06Readout.PositiveProbability),
        ]);
    }

    [Fact]
    public void FormatSpoken_EsENotation_SpeaksSpanishWords()
    {
        // A roll speaks E notation with the templates of the text it is given (spec Q-061, R4, R5).
        var es = QuantText.For(QuantLanguage.Es).Lab06;

        Lab06ReadoutRoll.FormatSpoken(Lab06Readout.PositiveProbability, 2.972e-6, es)
            .ShouldBe("2.972 por 10 elevado a menos 6");
        Lab06ReadoutRoll.FormatSpoken(Lab06Readout.PositionVariance, 1.234e7, es)
            .ShouldBe("1.234 por 10 elevado a 7");
        Lab06ReadoutRoll.FormatSpoken(Lab06Readout.PositiveProbability, 2.972e-6, En.Lab06)
            .ShouldBe("2.972 times 10 to the power minus 6");
    }
}
