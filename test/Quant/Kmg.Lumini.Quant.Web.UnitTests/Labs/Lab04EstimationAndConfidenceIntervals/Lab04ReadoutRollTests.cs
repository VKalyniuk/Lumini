using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB04's readouts and their marks from the shown snapshot (spec Q-017, rule 5; DEC-45, DEC-54, DEC-89).
public class Lab04ReadoutRollTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private static readonly Lab04Readout[] Empirical =
    [
        Lab04Readout.Coverage, Lab04Readout.Covered, Lab04Readout.Completed,
        Lab04Readout.MeanWidth, Lab04Readout.MeanUnbiasedVariance, Lab04Readout.MeanBiasedVariance,
    ];

    private static readonly Lab04Readout[] TheoryAndReplicates =
    [
        Lab04Readout.Replicates, Lab04Readout.TheoreticalCoverage, Lab04Readout.ExpectedWidth,
        Lab04Readout.Variance, Lab04Readout.ExpectedBiasedVariance,
    ];

    private static Lab04Parameters ParametersOf(params (string Id, double Value)[] values)
    {
        var parameterValues = Lab04.Definition.Defaults();
        foreach (var (id, value) in values)
        {
            parameterValues = parameterValues.With(id, value);
        }

        return Lab04Parameters.From(parameterValues);
    }

    // The defaults: mu 0, sigma 1, n 10, conf 0.95, Student t, R 200.
    private static Lab04Run DefaultRun() => new(ParametersOf(), Seed.Default);

    [Fact]
    public void Readouts_CoverageWithBothCountsAgainstTheoreticalCoverage()
    {
        var run = DefaultRun();
        var snapshot = run.Snapshot(120);
        var covered = Enumerable.Range(0, 120).Count(i => run.Interval(i).Covered);

        var roll = new Lab04ReadoutRoll(snapshot, En.Lab04);

        roll.Target(Lab04Readout.Covered).ShouldBe(covered);
        roll.Target(Lab04Readout.Completed).ShouldBe(120);
        roll.Target(Lab04Readout.Coverage)!.Value.ShouldBe(covered / 120.0, 1e-12);
        roll.Target(Lab04Readout.Coverage).ShouldBe(snapshot.Coverage.Value);
        roll.Target(Lab04Readout.TheoreticalCoverage)!.Value.ShouldBe(0.95, 1e-12);

        // Under naive z the theory is the true coverage of the z interval, below 1 - alpha.
        var naive = new Lab04ReadoutRoll(
            new Lab04Run(ParametersOf((Lab04.MethodId, (int)Lab04Method.NaiveZ), (Lab04.ObservationsId, 3)), Seed.Default)
                .Snapshot(10), En.Lab04);
        naive.Target(Lab04Readout.TheoreticalCoverage)!.Value.ShouldBeLessThan(0.95);

        foreach (var readout in Enum.GetValues<Lab04Readout>())
        {
            roll.Reason(readout).ShouldBeNull(readout.ToString());
            roll.IsProvisional(readout).ShouldBeFalse(readout.ToString());
        }
    }

    [Fact]
    public void Readouts_MeanWidthAgainstExpectedWidth()
    {
        var run = DefaultRun();
        var snapshot = run.Snapshot(50);

        var roll = new Lab04ReadoutRoll(snapshot, En.Lab04);

        var widths = Enumerable.Range(0, 50).Select(i => run.Interval(i)).Select(i => i.Upper - i.Lower);
        roll.Target(Lab04Readout.MeanWidth)!.Value.ShouldBe(widths.Average(), 1e-9);
        roll.Target(Lab04Readout.MeanWidth).ShouldBe(snapshot.MeanWidth.Value);
        roll.Target(Lab04Readout.ExpectedWidth).ShouldBe(snapshot.Theory.ExpectedWidth);
    }

    [Fact]
    public void Readouts_VarianceMeansAgainstSigmaSquaredAndBiasedExpectation()
    {
        var snapshot = new Lab04Run(ParametersOf((Lab04.SigmaId, 2), (Lab04.ObservationsId, 4)), Seed.Default).Snapshot(30);

        var roll = new Lab04ReadoutRoll(snapshot, En.Lab04);

        roll.Target(Lab04Readout.MeanUnbiasedVariance).ShouldBe(snapshot.MeanUnbiasedVariance.Value);
        roll.Target(Lab04Readout.MeanBiasedVariance).ShouldBe(snapshot.MeanBiasedVariance.Value);

        // s^2_n = (n - 1) / n * s^2_(n-1) replicate by replicate, so their means too.
        roll.Target(Lab04Readout.MeanBiasedVariance)!.Value.ShouldBe(
            0.75 * roll.Target(Lab04Readout.MeanUnbiasedVariance)!.Value, 1e-9);
        roll.Target(Lab04Readout.Variance)!.Value.ShouldBe(4, 1e-12);
        roll.Target(Lab04Readout.ExpectedBiasedVariance)!.Value.ShouldBe(3, 1e-12);
    }

    [Fact]
    public void Readouts_AtZeroReplicates_UndefinedNeedingOne()
    {
        var none = new Lab04ReadoutRoll(DefaultRun().Snapshot(0), En.Lab04);

        foreach (var readout in Empirical)
        {
            none.Shown(readout, 0).ShouldBe(
                new Lab04ReadoutValue(null, false, "Needs at least 1 replicate."), readout.ToString());
        }

        none.Target(Lab04Readout.Replicates).ShouldBe(0);
        foreach (var readout in TheoryAndReplicates)
        {
            none.Target(readout).ShouldNotBeNull(readout.ToString());
            none.Reason(readout).ShouldBeNull(readout.ToString());
        }

        // From 1 replicate every value and both counts are defined.
        var one = new Lab04ReadoutRoll(DefaultRun().Snapshot(1), En.Lab04);
        foreach (var readout in Empirical)
        {
            one.Target(readout).ShouldNotBeNull(readout.ToString());
            one.Reason(readout).ShouldBeNull(readout.ToString());
        }

        one.Target(Lab04Readout.Completed).ShouldBe(1);
    }

    [Fact]
    public void Readouts_Provisional_MarksEmpiricalValuesOnly()
    {
        var parameters = ParametersOf();
        var run = Lab04Run.Unfilled(parameters, Seed.Default);
        run.Fill(40, int.MaxValue);
        var provisional = run.Provisional(150);
        provisional.IsProvisional.ShouldBeTrue();

        var roll = new Lab04ReadoutRoll(provisional, En.Lab04);

        foreach (var readout in Empirical)
        {
            roll.Target(readout).ShouldNotBeNull(readout.ToString());
            roll.IsProvisional(readout).ShouldBeTrue(readout.ToString());
            Lab04ReadoutRoll.CanBeProvisional(readout).ShouldBeTrue(readout.ToString());
        }

        foreach (var readout in TheoryAndReplicates)
        {
            roll.IsProvisional(readout).ShouldBeFalse(readout.ToString());
            Lab04ReadoutRoll.CanBeProvisional(readout).ShouldBeFalse(readout.ToString());
        }

        // The empirical values are at the prefix; Replicates at the progress.
        roll.Target(Lab04Readout.Coverage).ShouldBe(run.Snapshot(40).Coverage.Value);
        roll.Target(Lab04Readout.Completed).ShouldBe(40);
        roll.Target(Lab04Readout.Replicates).ShouldBe(150);

        // An undefined value is never marked: a provisional frame with nothing ready shows "—".
        var dashes = new Lab04ReadoutRoll(Lab04Run.Unfilled(parameters, Seed.Default).Provisional(150), En.Lab04);
        foreach (var readout in Empirical)
        {
            dashes.Target(readout).ShouldBeNull(readout.ToString());
            dashes.IsProvisional(readout).ShouldBeFalse(readout.ToString());
        }

        // The first complete snapshot clears every mark in the same set.
        run.Fill(150, int.MaxValue);
        roll.Set(run.Snapshot(150), 0, ReadoutChange.Drag, reducedMotion: false);
        foreach (var readout in Enum.GetValues<Lab04Readout>())
        {
            roll.IsProvisional(readout).ShouldBeFalse(readout.ToString());
        }

        roll.Target(Lab04Readout.Completed).ShouldBe(150);
    }

    [Fact]
    public void Readouts_AboveLevelPrerender_DashWithReasonTheoryShown()
    {
        // The roll takes the DEC-54 state from its caller; the level itself is the session's.
        var parameters = ParametersOf((Lab04.ObservationsId, 200), (Lab04.ReplicatesId, 2_000));
        var theory = Lab04Theory.For(parameters);

        var roll = Lab04ReadoutRoll.AboveLevel(parameters, 2_000, En.Lab, En.Lab04);

        foreach (var readout in Empirical)
        {
            roll.Shown(readout, 0).ShouldBe(new Lab04ReadoutValue(null, false, En.Lab.AboveLevelReason), readout.ToString());
        }

        roll.Target(Lab04Readout.Replicates).ShouldBe(2_000);
        roll.Target(Lab04Readout.TheoreticalCoverage).ShouldBe(theory.Coverage);
        roll.Target(Lab04Readout.ExpectedWidth).ShouldBe(theory.ExpectedWidth);
        roll.Target(Lab04Readout.Variance).ShouldBe(theory.Variance);
        roll.Target(Lab04Readout.ExpectedBiasedVariance).ShouldBe(theory.ExpectedBiasedVariance);
        foreach (var readout in TheoryAndReplicates)
        {
            roll.Reason(readout).ShouldBeNull(readout.ToString());
            roll.IsProvisional(readout).ShouldBeFalse(readout.ToString());
        }

        // Live, until the first complete frame, the reason is "Computing…"; at every progress, 0 included.
        foreach (var progress in new[] { 0, 2, 2_000 })
        {
            var live = Lab04ReadoutRoll.AboveLevel(parameters, progress, En.Lab, En.Lab04, computing: true);
            foreach (var readout in Empirical)
            {
                live.Shown(readout, 0).ShouldBe(new Lab04ReadoutValue(null, false, En.Lab.Computing), $"{readout} at {progress}");
            }

            live.Target(Lab04Readout.Replicates).ShouldBe(progress);
        }

        // SetAboveLevel brings a roll back to the same state.
        var reopened = new Lab04ReadoutRoll(DefaultRun().Snapshot(10), En.Lab04);
        reopened.SetAboveLevel(parameters, 2_000, computing: false, En.Lab, 0, ReadoutChange.Discrete, reducedMotion: true);
        foreach (var readout in Enum.GetValues<Lab04Readout>())
        {
            reopened.Shown(readout, 0).ShouldBe(roll.Shown(readout, 0), readout.ToString());
        }

        Should.Throw<ArgumentOutOfRangeException>(() => Lab04ReadoutRoll.AboveLevel(parameters, 2_001, En.Lab, En.Lab04));
    }

    [Fact]
    public void Readouts_Replicates()
    {
        var run = DefaultRun();
        var roll = new Lab04ReadoutRoll(run.Snapshot(200), En.Lab04);
        roll.Target(Lab04Readout.Replicates).ShouldBe(200);

        // A later progress moves Replicates and the counts in one set.
        roll.Set(run.Snapshot(10), 0, ReadoutChange.Playback, reducedMotion: true);
        roll.Target(Lab04Readout.Replicates).ShouldBe(10);
        roll.Target(Lab04Readout.Completed).ShouldBe(10);
        roll.IsRolling(0).ShouldBeFalse();
    }

    [Fact]
    public void PhoneStrip_IsReplicatesCoverageWidth()
    {
        Lab04ReadoutRoll.PhoneStrip(En.Lab04).ShouldBe(
        [
            new Lab04StripEntry("Replicates", Lab04Readout.Replicates, null),
            new Lab04StripEntry("Coverage | theory", Lab04Readout.Coverage, Lab04Readout.TheoreticalCoverage),
            new Lab04StripEntry("Width | E[width]", Lab04Readout.MeanWidth, Lab04Readout.ExpectedWidth),
        ]);
    }
}
