using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB02's readouts and their marks from the shown snapshot (spec Q-011, Readouts; DEC-45, DEC-54).
public class Lab02ReadoutRollTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const string NeedsOne = "Needs at least 1 observation.";
    private const string NoMean = "Undefined - LLN does not apply.";

    private static readonly Lab02Readout[] DrawDependent =
        [Lab02Readout.RunningMean, Lab02Readout.Error, Lab02Readout.InsideBandShare];

    private static Lab02Parameters ParametersOf(params (string Id, double Value)[] values)
    {
        var parameterValues = Lab02.Definition.Defaults();
        foreach (var (id, value) in values)
        {
            parameterValues = parameterValues.With(id, value);
        }

        return Lab02Parameters.From(parameterValues);
    }

    private static Lab02Snapshot SnapshotOf(int progress, params (string Id, double Value)[] values) =>
        new Lab02Run(ParametersOf(values), Seed.Default).Snapshot(progress);

    private static readonly (string, double) Cauchy = (Lab02.DistributionId, (int)Lab02Distribution.Cauchy);

    [Fact]
    public void Readouts_AreSequenceOneAtCurrentK()
    {
        var parameters = ParametersOf((Lab02.SequencesId, 5));
        var run = new Lab02Run(parameters, Seed.Default);
        var snapshot = run.Snapshot(1_000);

        var roll = new Lab02ReadoutRoll(snapshot, En.Lab);

        roll.Target(Lab02Readout.Progress).ShouldBe(1_000);
        roll.Target(Lab02Readout.RunningMean).ShouldBe(run.RunningMean(0, 1_000));
        roll.Target(Lab02Readout.RunningMean).ShouldBe(snapshot.Means[0].Value);
        roll.Target(Lab02Readout.Mean).ShouldBe(1); // Exponential, rate 1
        roll.Target(Lab02Readout.Error).ShouldBe(Math.Abs(run.RunningMean(0, 1_000) - 1));
        roll.Target(Lab02Readout.Error).ShouldBe(snapshot.Errors[0].Value);
        roll.Target(Lab02Readout.StandardError).ShouldBe(1 / Math.Sqrt(1_000));
        roll.Target(Lab02Readout.StandardError).ShouldBe(snapshot.StandardError.Value);
        roll.Target(Lab02Readout.InsideBandShare).ShouldBe(snapshot.InsideBandShare.Value);
        foreach (var readout in Enum.GetValues<Lab02Readout>())
        {
            roll.Reason(readout).ShouldBeNull();
            roll.IsProvisional(readout).ShouldBeFalse();
        }

        // Another k moves every readout to that k.
        roll.Set(run.Snapshot(10), 0, ReadoutChange.Playback, reducedMotion: false);
        roll.Target(Lab02Readout.Progress).ShouldBe(10);
        roll.Target(Lab02Readout.RunningMean).ShouldBe(run.RunningMean(0, 10));
        roll.Target(Lab02Readout.StandardError).ShouldBe(1 / Math.Sqrt(10));
    }

    [Fact]
    public void Readouts_Cauchy_AreUndefinedWithNoFiniteMeanReason()
    {
        var run = new Lab02Run(ParametersOf(Cauchy), Seed.Default);
        var roll = new Lab02ReadoutRoll(run.Snapshot(500), En.Lab);

        foreach (var readout in new[] { Lab02Readout.Mean, Lab02Readout.Error, Lab02Readout.StandardError, Lab02Readout.InsideBandShare })
        {
            roll.Target(readout).ShouldBeNull();
            roll.Reason(readout).ShouldBe(NoMean);
            roll.IsProvisional(readout).ShouldBeFalse();
        }

        // The running mean itself is drawn and shown under Cauchy.
        roll.Target(Lab02Readout.RunningMean).ShouldBe(run.RunningMean(0, 500));
        roll.Target(Lab02Readout.Progress).ShouldBe(500);

        // No finite mean takes precedence over "needs one observation" at k = 0.
        var empty = new Lab02ReadoutRoll(run.Snapshot(0), En.Lab);
        empty.Reason(Lab02Readout.Error).ShouldBe(NoMean);
        empty.Reason(Lab02Readout.StandardError).ShouldBe(NoMean);
        empty.Reason(Lab02Readout.InsideBandShare).ShouldBe(NoMean);
        empty.Reason(Lab02Readout.RunningMean).ShouldBe(NeedsOne);
    }

    [Fact]
    public void Readouts_ProgressZero_AreUndefinedNeedingOne()
    {
        var roll = new Lab02ReadoutRoll(SnapshotOf(0), En.Lab);

        foreach (var readout in new[] { Lab02Readout.RunningMean, Lab02Readout.Error, Lab02Readout.StandardError, Lab02Readout.InsideBandShare })
        {
            roll.Target(readout).ShouldBeNull();
            roll.Reason(readout).ShouldBe(NeedsOne);
            roll.Shown(readout, 0).ShouldBe(new Lab02ReadoutValue(null, false, NeedsOne));
        }

        roll.Target(Lab02Readout.Progress).ShouldBe(0);
        roll.Target(Lab02Readout.Mean).ShouldBe(1);
        roll.Reason(Lab02Readout.Mean).ShouldBeNull();
    }

    [Fact]
    public void Readouts_Provisional_MarksEmpiricalValuesOnly()
    {
        var run = Lab02Run.Unfilled(ParametersOf(), Seed.Default);
        run.Fill(100, int.MaxValue);
        var provisional = run.Provisional(1_000);
        provisional.IsProvisional.ShouldBeTrue();

        var roll = new Lab02ReadoutRoll(provisional, En.Lab);

        foreach (var readout in DrawDependent)
        {
            roll.Target(readout).ShouldNotBeNull();
            roll.IsProvisional(readout).ShouldBeTrue();
            Lab02ReadoutRoll.CanBeProvisional(readout).ShouldBeTrue();
        }

        foreach (var readout in new[] { Lab02Readout.Progress, Lab02Readout.Mean, Lab02Readout.StandardError })
        {
            roll.IsProvisional(readout).ShouldBeFalse();
            Lab02ReadoutRoll.CanBeProvisional(readout).ShouldBeFalse();
        }

        // The empirical values are at the prefix; the theory and the progress at k.
        roll.Target(Lab02Readout.RunningMean).ShouldBe(run.RunningMean(0, 100));
        roll.Target(Lab02Readout.Progress).ShouldBe(1_000);
        roll.Target(Lab02Readout.StandardError).ShouldBe(1 / Math.Sqrt(1_000));

        // An undefined value is never marked: a provisional frame with nothing ready shows "—".
        var none = Lab02Run.Unfilled(ParametersOf(), Seed.Default).Provisional(1_000);
        var dashes = new Lab02ReadoutRoll(none, En.Lab);
        foreach (var readout in DrawDependent)
        {
            dashes.Target(readout).ShouldBeNull();
            dashes.IsProvisional(readout).ShouldBeFalse();
        }

        // The first complete snapshot clears every mark in the same set.
        run.Fill(1_000, int.MaxValue);
        roll.Set(run.Snapshot(1_000), 0, ReadoutChange.Drag, reducedMotion: false);
        foreach (var readout in Enum.GetValues<Lab02Readout>())
        {
            roll.IsProvisional(readout).ShouldBeFalse();
        }

        roll.Target(Lab02Readout.RunningMean).ShouldBe(run.RunningMean(0, 1_000));
    }

    [Fact]
    public void Readouts_AboveLevelPrerender_DrawDependentDashWithReasonTheoryShown()
    {
        var parameters = ParametersOf((Lab02.ObservationsId, 100_000), (Lab02.SequencesId, 50));
        var theory = Lab02Theory.For(parameters);

        var roll = Lab02ReadoutRoll.AboveLevel(parameters, 400, En.Lab);

        foreach (var readout in DrawDependent)
        {
            roll.Shown(readout, 0).ShouldBe(new Lab02ReadoutValue(null, false, En.Lab.AboveLevelReason));
        }

        roll.Target(Lab02Readout.Progress).ShouldBe(400);
        roll.Target(Lab02Readout.Mean).ShouldBe(theory.Mean.Value);
        roll.Target(Lab02Readout.StandardError).ShouldBe(theory.StandardDeviation.Value / 20);
        roll.Reason(Lab02Readout.Mean).ShouldBeNull();
        roll.Reason(Lab02Readout.StandardError).ShouldBeNull();

        // Live, until the first complete frame, the reason is "Computing…".
        var live = Lab02ReadoutRoll.AboveLevel(parameters, 400, En.Lab, computing: true);
        foreach (var readout in DrawDependent)
        {
            live.Reason(readout).ShouldBe(En.Lab.Computing);
        }

        // Cauchy keeps its own reason for every readout that depends on E[X] or σ.
        var cauchy = Lab02ReadoutRoll.AboveLevel(
            ParametersOf(Cauchy, (Lab02.ObservationsId, 100_000), (Lab02.SequencesId, 50)), 400, En.Lab);
        cauchy.Reason(Lab02Readout.Mean).ShouldBe(NoMean);
        cauchy.Reason(Lab02Readout.StandardError).ShouldBe(NoMean);
        cauchy.Reason(Lab02Readout.Error).ShouldBe(NoMean);
        cauchy.Reason(Lab02Readout.InsideBandShare).ShouldBe(NoMean);
        cauchy.Reason(Lab02Readout.RunningMean).ShouldBe(En.Lab.AboveLevelReason);
        cauchy.Target(Lab02Readout.Progress).ShouldBe(400);

        // SetAboveLevel brings a roll back to the same state.
        var reopened = new Lab02ReadoutRoll(SnapshotOf(10), En.Lab);
        reopened.SetAboveLevel(parameters, 400, computing: false, 0, ReadoutChange.Discrete, reducedMotion: true);
        foreach (var readout in Enum.GetValues<Lab02Readout>())
        {
            reopened.Shown(readout, 0).ShouldBe(roll.Shown(readout, 0));
        }
    }

    [Fact]
    public void InsideBandShare_ShownAgainstNinetyFivePercent()
    {
        var snapshot = SnapshotOf(2_000, (Lab02.SequencesId, 50));

        var roll = new Lab02ReadoutRoll(snapshot, En.Lab);

        var share = roll.Target(Lab02Readout.InsideBandShare)!.Value;
        share.ShouldBe(snapshot.InsideBandShare.Value);
        (share * 50).ShouldBe(Math.Round(share * 50), 1e-9);
        Lab02ReadoutRoll.InsideBandReference.ShouldBe(0.95);
        Lab02Text.InsideBandTarget.ShouldBe("≈ " + NumberFormat.Plain(Lab02ReadoutRoll.InsideBandReference));
    }

    // The theory cell beside Inside the band (spec Q-025, F16; DEC-185): "—" with the reason
    // under Cauchy, the target otherwise, following live changes.
    [Fact]
    public void InsideBandTargetReason_Cauchy_IsNoFiniteMeanText()
    {
        var roll = new Lab02ReadoutRoll(SnapshotOf(10, Cauchy), En.Lab);

        roll.InsideBandTargetReason.ShouldBe(NoMean);
    }

    [Fact]
    public void InsideBandTargetReason_Normal_IsNull()
    {
        var roll = new Lab02ReadoutRoll(SnapshotOf(10, (Lab02.DistributionId, (int)Lab02Distribution.Normal)), En.Lab);

        roll.InsideBandTargetReason.ShouldBeNull();
    }

    [Fact]
    public void InsideBandTargetReason_CauchyAboveLevel_IsNoFiniteMeanText()
    {
        var roll = Lab02ReadoutRoll.AboveLevel(ParametersOf(Cauchy), 10, En.Lab);

        roll.InsideBandTargetReason.ShouldBe(NoMean);
    }

    [Fact]
    public void InsideBandTargetReason_NormalAboveLevel_IsNull()
    {
        var roll = Lab02ReadoutRoll.AboveLevel(ParametersOf((Lab02.DistributionId, (int)Lab02Distribution.Normal)), 10, En.Lab);

        roll.InsideBandTargetReason.ShouldBeNull();
    }

    [Fact]
    public void Set_NormalToCauchy_InsideBandTargetReasonIsNoFiniteMeanText()
    {
        var roll = new Lab02ReadoutRoll(SnapshotOf(10, (Lab02.DistributionId, (int)Lab02Distribution.Normal)), En.Lab);

        roll.Set(SnapshotOf(10, Cauchy), 0, ReadoutChange.Discrete, reducedMotion: true);

        roll.InsideBandTargetReason.ShouldBe(NoMean);
    }

    [Fact]
    public void SetAboveLevel_CauchyToNormal_InsideBandTargetReasonIsNull()
    {
        var roll = Lab02ReadoutRoll.AboveLevel(ParametersOf(Cauchy), 10, En.Lab);

        roll.SetAboveLevel(
            ParametersOf((Lab02.DistributionId, (int)Lab02Distribution.Normal)), 10, computing: false, 0, ReadoutChange.Discrete, reducedMotion: true);

        roll.InsideBandTargetReason.ShouldBeNull();
    }

    [Fact]
    public void Set_DiscreteChange_RollsTheMeanToItsTarget()
    {
        var roll = new Lab02ReadoutRoll(SnapshotOf(1_000), En.Lab);
        var next = SnapshotOf(1_000, (Lab02.ExponentialRateId, 0.5));

        roll.Set(next, 1_000, ReadoutChange.Discrete, reducedMotion: false);

        roll.IsRolling(1_000).ShouldBeTrue();
        roll.Target(Lab02Readout.Mean).ShouldBe(2);
        roll.ValueAt(Lab02Readout.Mean, 1_000).ShouldBe(1);
        roll.ValueAt(Lab02Readout.Mean, 1_000 + ReadoutTween.DurationMs).ShouldBe(2);
        roll.IsRolling(1_000 + ReadoutTween.DurationMs).ShouldBeFalse();
    }
}
