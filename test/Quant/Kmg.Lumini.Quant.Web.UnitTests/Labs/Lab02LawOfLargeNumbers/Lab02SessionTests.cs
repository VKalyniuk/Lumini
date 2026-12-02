using System.Buffers.Binary;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// A LAB02 session (spec Q-011, task 9): Q-009's fill, holds, the bounded fill before live
// (DEC-54), transitions, the work warning, query and Share.
public class Lab02SessionTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const string BaseUri = "https://quant.example/";

    // 100 000 draws: at or below the level at any retune (DEC-53's floor), above the hold cap.
    private const string Large = "n=20000&t=20000";

    // n x M exactly at the level, and one observation per sequence above it (M = 50).
    private static readonly int AtLevelObservations = Lab02.WorkWarningLevel / 50;
    private static readonly string AtLevel = $"seqs=50&n={AtLevelObservations}&t={AtLevelObservations}";
    private static readonly string AboveLevel = $"seqs=50&n={AtLevelObservations + 1}&t={AtLevelObservations + 1}";

    // An affine model drag per affine family (Q-010 item 4).
    public static TheoryData<string, string, double> AffineDragData { get; } = new()
    {
        { "dist=normal", Lab02.MuId, 1.5 },
        { "dist=uniform", Lab02.BId, 2 },
        { "dist=exp", Lab02.ExponentialRateId, 2 },
        { "dist=cauchy", Lab02.CauchyLocationId, 1 },
    };

    private static Seed FakeNewSeed(uint value) =>
        Seed.New(bytes => BinaryPrimitives.WriteUInt32LittleEndian(bytes, value));

    private static FillPolicy Policy() =>
        new(Lab02Session.PreviewItemsPerFrame, Lab02Session.HoldItemsPerFrame, Lab02Session.RefillItemsPerFrame);

    // Frames 16 ms apart until the result is final (at most limit frames); returns the last.
    private static LabFrameFill FramesUntilFinal(Lab02Session session, FillPolicy policy, ref double timestampMs, int limit = 200)
    {
        LabFrameFill fill = default;
        for (var i = 0; i < limit; i++)
        {
            timestampMs += 16;
            fill = session.Refresh(policy, timestampMs);
            if (fill.View == FillView.Final)
            {
                return fill;
            }
        }

        return fill;
    }

    [Fact]
    public void FromLink_OpensParsedState()
    {
        var link = LabLink.Parse(
            Lab02.Definition, "v=1&s=0000abcd&dist=binom&m=50&p=0.25&n=3000&seqs=7&x=lin&band=off&t=300");

        var session = Lab02Session.FromLink(En, link);

        session.Parameters.Distribution.ShouldBe(Lab02Distribution.Binomial);
        session.Parameters.Trials.ShouldBe(50);
        session.Parameters.Probability.ShouldBe(0.25);
        session.Parameters.Observations.ShouldBe(3_000);
        session.Parameters.Sequences.ShouldBe(7);
        session.Parameters.XAxis.ShouldBe(Lab02XAxis.Linear);
        session.Parameters.ShowBand.ShouldBeFalse();
        session.Seed.ShouldBe(new Seed(0xabcd));
        session.Playback.Progress.ShouldBe(300);
        session.Playback.Max.ShouldBe(3_000);
        session.Playback.State.ShouldBe(PlaybackState.Paused);
        session.HasResult.ShouldBeTrue();
        session.Shown!.Snapshot.Progress.ShouldBe(300);
        session.Shown.Snapshot.Means.Count.ShouldBe(7);
        session.Notices.ShouldBeEmpty();
    }

    [Fact]
    public void FromLink_ProgressAboveObservations_ClampsSilentlyToCompleted()
    {
        var session = Lab02Session.Open(En, "n=100&t=5000");

        session.Playback.Progress.ShouldBe(100);
        session.Playback.State.ShouldBe(PlaybackState.Completed);
        session.Notices.ShouldBeEmpty();
        session.CanonicalQuery.ShouldEndWith("&t=100");
        session.Shown!.Snapshot.Progress.ShouldBe(100);
    }

    [Fact]
    public void Open_AtOrBelowLevel_FillsSynchronously()
    {
        var computation = new WatchedComputation();

        var session = Lab02Session.Open(En, AtLevel, computation);

        session.IsLive.ShouldBeFalse();
        computation.Ready.ShouldBe(AtLevelObservations);
        computation.Max.ShouldBe(AtLevelObservations);
        computation.FillRequests.ShouldBe([(AtLevelObservations, int.MaxValue)]);
        session.HasResult.ShouldBeTrue();
        session.DrawState.ShouldBe(LabDrawState.Result);
        session.Complete!.Snapshot.Progress.ShouldBe(AtLevelObservations);
        session.Shown.ShouldBeSameAs(session.Complete);
    }

    [Fact]
    public void Open_AboveLevel_DoesNotFillSynchronously()
    {
        var computation = new WatchedComputation();

        var session = Lab02Session.Open(En, AboveLevel, computation);

        session.Shown.ShouldBeNull();
        session.Complete.ShouldBeNull();
        session.HasResult.ShouldBeFalse();
        session.IsProvisional.ShouldBeFalse();
        session.Prefix.ShouldBe(0);
        computation.Retargets.ShouldBe(0);
        computation.FillRequests.ShouldBeEmpty();
        computation.Ready.ShouldBe(0);
        session.Playback.State.ShouldBe(PlaybackState.Completed);
    }

    [Fact]
    public void Reopen_AboveLevel_DoesNotFillSynchronously()
    {
        var computation = new WatchedComputation();
        var session = Lab02Session.Open(En, null, computation);
        session.HasResult.ShouldBeTrue();
        var fills = computation.FillRequests.Count;

        session.Reopen(AboveLevel).ShouldBeTrue();

        session.HasResult.ShouldBeFalse();
        session.Shown.ShouldBeNull();
        session.Complete.ShouldBeNull();
        session.DrawState.ShouldBe(LabDrawState.NotComputed);
        computation.FillRequests.Count.ShouldBe(fills);
        session.Parameters.Observations.ShouldBe(AtLevelObservations + 1);
    }

    [Fact]
    public void AboveLevel_BeforeFirstCompleteFrame_DrawReadoutsShowComputing()
    {
        var session = Lab02Session.Open(En, AboveLevel);

        // The prerender: nothing computed, the theory readouts from Lab02Theory.For.
        session.DrawState.ShouldBe(LabDrawState.NotComputed);
        session.DrawPendingReason.ShouldBe(En.Lab.AboveLevelReason);
        session.Theory.StandardDeviation.Value.ShouldBe(Lab02Theory.For(session.Parameters).StandardDeviation.Value);
        session.Theory.Mean.Value.ShouldBe(1);

        var fill = session.Refresh(Policy(), 0);

        fill.View.ShouldBe(FillView.Hold);
        session.HasResult.ShouldBeFalse();
        session.DrawState.ShouldBe(LabDrawState.Computing);
        session.DrawPendingReason.ShouldBe(En.Lab.Computing);
    }

    [Fact]
    public void HasResult_FalseUntilFirstCompleteFrame()
    {
        var session = Lab02Session.Open(En, AboveLevel);
        var policy = Policy();
        session.ApplySeed(FakeNewSeed(9));
        var timestampMs = 0.0;

        LabFrameFill fill = default;
        for (var i = 0; i < 200; i++)
        {
            fill = session.Refresh(policy, timestampMs += 16);
            if (fill.View == FillView.Final)
            {
                break;
            }

            fill.View.ShouldBeOneOf(FillView.Hold, FillView.Updating);
            session.HasResult.ShouldBeFalse();
            session.Shown.ShouldBeNull();
        }

        fill.View.ShouldBe(FillView.Final);
        fill.ShownChanged.ShouldBeTrue();
        session.HasResult.ShouldBeTrue();
        session.DrawState.ShouldBe(LabDrawState.Result);
        session.Shown!.Snapshot.Progress.ShouldBe(AtLevelObservations + 1);
        session.Shown.Snapshot.Means.Count.ShouldBe(50);

        // The first complete frame is drawn with no morph: the seed's cross-fade was dropped.
        session.TakePendingTransition().ShouldBe(Transition.None);
    }

    [Fact]
    public void AboveLevel_FirstLiveComputationFails_SetsFailedAndKeepsPrerenderState()
    {
        var computation = new WatchedComputation { ThrowOnFill = true };
        var session = Lab02Session.Open(En, AboveLevel, computation);

        var fill = Should.NotThrow(() => session.Refresh(Policy(), 0));
        var again = session.Refresh(Policy(), 16);

        fill.Failed.ShouldBeTrue();
        again.Failed.ShouldBeTrue();
        session.Playback.State.ShouldBe(PlaybackState.Failed);
        session.Playback.FailureReason.ShouldBe(Lab02Session.ComputationErrorReason);
        session.HasResult.ShouldBeFalse();
        session.Shown.ShouldBeNull();
        session.IsPartial.ShouldBeFalse();
        session.DrawState.ShouldBe(LabDrawState.NotComputed);
        session.DrawPendingReason.ShouldBe(En.Lab.AboveLevelReason);
        session.LastError.ShouldBeOfType<InvalidOperationException>();
    }

    [Theory]
    [MemberData(nameof(AffineDragData))]
    public void ModelDrag_AffineFamily_DrawsExactWithoutFill(string query, string id, double value)
    {
        var computation = new WatchedComputation();
        var session = Lab02Session.Open(En, query + "&" + Large, computation);
        var policy = Policy();
        session.Refresh(policy, 0).View.ShouldBe(FillView.Final);
        var fills = computation.FillRequests.Count;

        session.ApplyParameter(id, value, drag: true).Transition.ShouldBe(Transition.None);
        var fill = session.Refresh(policy, 16);

        session.IsContinuousMove.ShouldBeTrue();
        fill.View.ShouldBe(FillView.Final);
        fill.ShownChanged.ShouldBeTrue();
        computation.FillRequests.Count.ShouldBe(fills);
        session.IsProvisional.ShouldBeFalse();
        session.Shown!.Parameters.ShouldBe(session.Parameters);
        var fresh = new Lab02Run(session.Parameters, session.Seed);
        for (var j = 0; j < 5; j++)
        {
            session.Shown.Snapshot.Means[j].Value.ShouldBe(fresh.RunningMean(j, 20_000), 1e-12);
        }
    }

    [Theory]
    [MemberData(nameof(AffineDragData))]
    public void ModelDrag_AffineFamily_ReleaseNeverReachesAfterMove(string query, string id, double value)
    {
        var session = Lab02Session.Open(En, query + "&" + Large);
        var policy = Policy();
        session.Refresh(policy, 0);
        session.ApplyParameter(id, value, drag: true);
        session.Refresh(policy, 16);

        session.DragEnd().ShouldBeTrue();

        session.Change.ShouldBe(FillChange.Discrete);
        session.Refresh(policy, 32).View.ShouldBe(FillView.Final);
        session.Change.ShouldBe(FillChange.Discrete);
    }

    [Fact]
    public void ModelDrag_Binomial_IsProvisionalUntilFilled()
    {
        var session = Lab02Session.Open(En, "dist=binom&" + Large);
        var policy = Policy();
        session.Refresh(policy, 0).View.ShouldBe(FillView.Final);

        session.ApplyParameter(Lab02.ProbabilityId, 0.5, drag: true);
        var fill = session.Refresh(policy, 16);

        fill.View.ShouldBe(FillView.Provisional);
        session.IsProvisional.ShouldBeTrue();
        session.Prefix.ShouldBe(Lab02Session.PreviewItemsPerFrame / 5);
        session.Shown!.Parameters.Probability.ShouldBe(0.5);
        session.Refresh(policy, 32).View.ShouldBe(FillView.Provisional);
        session.Prefix.ShouldBe(Lab02Session.PreviewItemsPerFrame / 5);

        session.DragEnd();
        var timestampMs = 32.0;
        FramesUntilFinal(session, policy, ref timestampMs).View.ShouldBe(FillView.Final);

        session.IsProvisional.ShouldBeFalse();
        session.Shown!.Snapshot.Progress.ShouldBe(20_000);
        session.Shown.Parameters.Probability.ShouldBe(0.5);
    }

    [Fact]
    public void ModelDrag_BinomialRelease_UsesRefillCap()
    {
        var computation = new WatchedComputation();
        var session = Lab02Session.Open(En, "dist=binom&" + Large, computation);
        var policy = new FillPolicy(10_000, 16_000, 32_000);
        session.Refresh(policy, 0).View.ShouldBe(FillView.Final);
        session.ApplyParameter(Lab02.ProbabilityId, 0.5, drag: true);
        session.Refresh(policy, 16);

        session.DragEnd().ShouldBeTrue();
        session.Change.ShouldBe(FillChange.AfterMove);
        session.Refresh(policy, 32);

        computation.FillRequests[^1].MaxItems.ShouldBe(32_000);
    }

    [Theory]
    [InlineData(Lab02.ObservationsId, 30_000)]
    [InlineData(Lab02.SequencesId, 10)]
    public void ModelDrag_SizeGrewDuringMove_ReleaseUsesHoldCap(string sizeId, double size)
    {
        var computation = new WatchedComputation();
        var session = Lab02Session.Open(En, "dist=binom&" + Large, computation);
        var policy = new FillPolicy(10_000, 16_000, 32_000);
        session.Refresh(policy, 0).View.ShouldBe(FillView.Final);
        session.ApplyParameter(Lab02.ProbabilityId, 0.5, drag: true);
        session.Refresh(policy, 16);
        session.ApplyParameter(sizeId, size, drag: true);
        session.IsContinuousMove.ShouldBeTrue();

        session.DragEnd().ShouldBeTrue();
        session.Change.ShouldBe(FillChange.Discrete);
        session.Refresh(policy, 32);

        computation.FillRequests[^1].MaxItems.ShouldBe(16_000);
    }

    [Fact]
    public void SequencesDrag_Holds_NeverRetractsExistingPaths()
    {
        var session = Lab02Session.Open(En, "n=2000&t=2000");
        var policy = Policy();
        session.Refresh(policy, 0).View.ShouldBe(FillView.Final);
        var before = session.Shown!;

        var change = session.ApplyParameter(Lab02.SequencesId, 50, drag: true);

        change.Transition.ShouldBe(Transition.None);
        session.IsContinuousMove.ShouldBeFalse();
        session.Change.ShouldBe(FillChange.Held);
        session.Refresh(policy, 16).View.ShouldBe(FillView.Hold);
        session.Shown.ShouldBeSameAs(before);
        session.Shown!.Snapshot.Means.Count.ShouldBe(5);

        var timestampMs = 16.0;
        FramesUntilFinal(session, policy, ref timestampMs).View.ShouldBe(FillView.Final);
        var after = session.Shown!.Snapshot.Means;
        after.Count.ShouldBe(50);
        for (var j = 0; j < 5; j++)
        {
            after[j].Value.ShouldBe(before.Snapshot.Means[j].Value);
        }
    }

    [Fact]
    public void SequencesKeyPress_Holds()
    {
        var session = Lab02Session.Open(En, "n=2000&t=2000");
        var policy = Policy();
        session.Refresh(policy, 0);
        var before = session.Shown;

        session.ApplyParameter(Lab02.SequencesId, 50).Transition.ShouldBe(Transition.Grow);

        session.Change.ShouldBe(FillChange.Discrete);
        var fill = session.Refresh(policy, 16);
        fill.View.ShouldBe(FillView.Hold);
        session.Shown.ShouldBeSameAs(before);
    }

    [Fact]
    public void SequencesTypedValue_Holds()
    {
        var session = Lab02Session.Open(En, "n=2000&t=2000");
        var policy = Policy();
        session.Refresh(policy, 0);
        var before = session.Shown;

        session.ApplyTypedValue(Lab02.SequencesId, "50").Applied.ShouldBeTrue();

        session.Parameters.Sequences.ShouldBe(50);
        session.Change.ShouldBe(FillChange.Discrete);
        session.Refresh(policy, 16).View.ShouldBe(FillView.Hold);
        session.Shown.ShouldBeSameAs(before);
    }

    [Fact]
    public void ApplyTypedValue_CommaDecimal_RefusedWithCommaDecimalMessage()
    {
        var session = Lab02Session.Open(En, null);
        var before = session.Parameters;

        var change = session.ApplyTypedValue(Lab02.MuId, "1,5");

        change.Applied.ShouldBeFalse();
        change.Message.ShouldBe(En.Lab.CommaDecimalMessage);
        session.Parameters.ShouldBe(before);
    }

    [Fact]
    public void ApplyTypedValue_NotANumber_RefusedWithNumberMessage()
    {
        var session = Lab02Session.Open(En, null);
        var before = session.Parameters;

        var change = session.ApplyTypedValue(Lab02.MuId, "abc");

        change.Applied.ShouldBeFalse();
        change.Message.ShouldBe(En.Lab.NumberMessage("μ", -10, 10));
        session.Parameters.ShouldBe(before);
    }

    [Fact]
    public void ApplyTypedValue_WholeNumberParameterWithComma_RefusedWithWholeNumberMessage()
    {
        var session = Lab02Session.Open(En, null);
        var before = session.Parameters;

        var change = session.ApplyTypedValue(Lab02.SequencesId, "2,5");

        change.Applied.ShouldBeFalse();
        change.Message.ShouldBe(En.Lab.WholeNumberMessage("M", 1, 50));
        session.Parameters.ShouldBe(before);
    }

    [Fact]
    public void ObservationsDrag_Holds()
    {
        var session = Lab02Session.Open(En, "n=2000&t=2000");
        var policy = Policy();
        session.Refresh(policy, 0);
        var before = session.Shown;

        var change = session.ApplyParameter(Lab02.ObservationsId, 20_000, drag: true);
        session.Playback.Seek(20_000);

        change.Transition.ShouldBe(Transition.None);
        session.IsContinuousMove.ShouldBeFalse();
        session.Change.ShouldBe(FillChange.Held);
        var fill = session.Refresh(policy, 16);
        fill.View.ShouldBe(FillView.Hold);
        session.Shown.ShouldBeSameAs(before);

        var timestampMs = 16.0;
        for (var i = 0; i < 200 && fill.View != FillView.Final; i++)
        {
            fill = session.Refresh(policy, timestampMs += 16);
            fill.View.ShouldNotBe(FillView.Provisional);
        }

        fill.View.ShouldBe(FillView.Final);
        session.Shown!.Snapshot.Progress.ShouldBe(20_000);
    }

    [Fact]
    public void XAxisOrBandChange_RedrawsWithoutFill()
    {
        var computation = new WatchedComputation();
        var session = Lab02Session.Open(En, Large, computation);
        var policy = Policy();
        session.Refresh(policy, 0).View.ShouldBe(FillView.Final);
        var fills = computation.FillRequests.Count;

        session.ApplyParameter(Lab02.XAxisId, (int)Lab02XAxis.Linear);
        var xAxis = session.Refresh(policy, 16);
        session.ApplyParameter(Lab02.BandId, 1).Transition.ShouldBe(Transition.None);
        var band = session.Refresh(policy, 32);

        xAxis.View.ShouldBe(FillView.Final);
        xAxis.ShownChanged.ShouldBeTrue();
        band.View.ShouldBe(FillView.Final);
        band.ShownChanged.ShouldBeTrue();
        session.Shown!.Parameters.XAxis.ShouldBe(Lab02XAxis.Linear);
        session.Shown.Parameters.ShowBand.ShouldBeFalse();
        computation.FillRequests.Count.ShouldBe(fills);
    }

    [Fact]
    public void XAxisChange_CrossFades()
    {
        var session = Lab02Session.Open(En, "t=1000");

        var change = session.ApplyParameter(Lab02.XAxisId, (int)Lab02XAxis.Linear);

        change.Transition.ShouldBe(Transition.CrossFade);
        session.TakePendingTransition().ShouldBe(Transition.CrossFade);
        session.Playback.Progress.ShouldBe(1_000);
    }

    [Fact]
    public void ObservationsChange_CrossFadesAndClampsProgress()
    {
        var session = Lab02Session.Open(En, "t=2000");

        var shrink = session.ApplyParameter(Lab02.ObservationsId, 1_000);

        shrink.Transition.ShouldBe(Transition.CrossFade);
        session.Playback.Max.ShouldBe(1_000);
        session.Playback.Progress.ShouldBe(1_000);
        session.Playback.State.ShouldBe(PlaybackState.Completed);
        session.Shown!.Snapshot.Progress.ShouldBe(1_000);

        var grow = session.ApplyParameter(Lab02.ObservationsId, 5_000);

        grow.Transition.ShouldBe(Transition.CrossFade);
        session.Playback.Max.ShouldBe(5_000);
        session.Playback.Progress.ShouldBe(1_000);
        session.TakePendingTransition().ShouldBe(Transition.CrossFade);
    }

    [Fact]
    public void SequencesChange_Grows()
    {
        var session = Lab02Session.Open(En, "t=1000");

        session.ApplyParameter(Lab02.SequencesId, 10).Transition.ShouldBe(Transition.Grow);
        session.ApplyParameter(Lab02.SequencesId, 2).Transition.ShouldBe(Transition.Grow);

        session.TakePendingTransition().ShouldBe(Transition.Grow);
        session.Shown!.Snapshot.Means.Count.ShouldBe(2);
        session.Playback.Progress.ShouldBe(1_000);
    }

    [Fact]
    public void StructureOrSeedChange_CrossFadesAndKeepsProgress()
    {
        var session = Lab02Session.Open(En, "t=1000");

        var structure = session.ApplyParameter(Lab02.DistributionId, (int)Lab02Distribution.Poisson);

        structure.Transition.ShouldBe(Transition.CrossFade);
        session.Playback.Progress.ShouldBe(1_000);
        session.Shown!.Parameters.Distribution.ShouldBe(Lab02Distribution.Poisson);

        var seed = session.ApplySeed(FakeNewSeed(0x12345678));

        seed.Transition.ShouldBe(Transition.CrossFade);
        session.Seed.ShouldBe(new Seed(0x12345678));
        session.Playback.Progress.ShouldBe(1_000);
        session.Shown!.Snapshot.Progress.ShouldBe(1_000);
    }

    [Fact]
    public void Playback_OneX_AddsHundredObservationsPerSecond()
    {
        var session = Lab02Session.Open(En, null);
        session.Playback.Speed.ShouldBe(1);
        session.Playback.Play().ShouldBeTrue();

        var added = session.Advance(0);
        for (var timestampMs = 10.0; timestampMs <= 1_000; timestampMs += 10)
        {
            added += session.Advance(timestampMs);
        }

        Lab02Session.ObservationsPerSecond.ShouldBe(100);
        added.ShouldBe(100);
        session.Playback.Progress.ShouldBe(100);
    }

    [Fact]
    public void Step_AddsOneObservationToEverySequence()
    {
        var session = Lab02Session.Open(En, null);

        session.Playback.Step().ShouldBeTrue();

        var snapshot = session.Shown!.Snapshot;
        snapshot.Progress.ShouldBe(1);
        snapshot.Means.Count.ShouldBe(5);
        var fresh = new Lab02Run(session.Parameters, session.Seed);
        for (var j = 0; j < 5; j++)
        {
            snapshot.Means[j].IsDefined.ShouldBeTrue();
            snapshot.Means[j].Value.ShouldBe(fresh.Observation(j, 0));
        }
    }

    [Fact]
    public void Preset_AppliesDistributionKeepsSizesSeedAndProgress()
    {
        var session = Lab02Session.Open(En, "s=0000abcd&n=5000&seqs=10&t=3000");

        var change = session.ApplyPreset("coin-flips");

        change.Transition.ShouldBe(Transition.CrossFade);
        session.Parameters.Distribution.ShouldBe(Lab02Distribution.Binomial);
        session.Parameters.Trials.ShouldBe(20);
        session.Parameters.Probability.ShouldBe(0.5);
        session.Parameters.Observations.ShouldBe(5_000);
        session.Parameters.Sequences.ShouldBe(10);
        session.Seed.ShouldBe(new Seed(0xabcd));
        session.Playback.Progress.ShouldBe(3_000);
    }

    [Fact]
    public void TryThis_End_SetsProgressToNewObservations()
    {
        var session = Lab02Session.Open(En, "n=500&t=100");

        session.ApplyTryThis("try-more-sequences").Applied.ShouldBeTrue();

        session.Parameters.Observations.ShouldBe(2_000);
        session.Parameters.Sequences.ShouldBe(50);
        session.Playback.Progress.ShouldBe(2_000);
        session.Playback.State.ShouldBe(PlaybackState.Completed);
    }

    [Fact]
    public void ShownValues_DuringHold_KeepThePreviousResult()
    {
        var session = Lab02Session.Open(En, Large);
        var policy = Policy();
        session.Refresh(policy, 0).View.ShouldBe(FillView.Final);
        var held = session.Shown!;

        session.ApplyParameter(Lab02.DistributionId, (int)Lab02Distribution.Normal);
        var fill = session.Refresh(policy, 16);

        fill.View.ShouldBe(FillView.Hold);
        fill.ShownChanged.ShouldBeFalse();
        session.Shown.ShouldBeSameAs(held);
        session.Shown!.Parameters.Distribution.ShouldBe(Lab02Distribution.Exponential);
        session.Parameters.Distribution.ShouldBe(Lab02Distribution.Normal);
        session.Complete.ShouldBeSameAs(held);
    }

    [Fact]
    public void CanonicalQuery_IsLabLinkFormatOfCurrentState()
    {
        var session = Lab02Session.Open(En, "s=0badcafe&dist=normal&mu=1.5&seqs=7&t=10");

        session.CanonicalQuery.ShouldBe(LabLink.Format(Lab02.Definition, session.Values, session.Seed, 10));
        session.CanonicalQuery.ShouldBe("v=1&s=0badcafe&dist=normal&mu=1.5&seqs=7&t=10");
    }

    [Fact]
    public void ShareUrl_TranslatedPage_CarriesLanguagePrefix()
    {
        var spanish = Lab02Session.Open(QuantText.For(QuantLanguage.Es), "s=12345678&n=3000&t=700");
        var ukrainian = Lab02Session.Open(QuantText.For(QuantLanguage.Uk), "s=12345678&n=3000&t=700");

        spanish.ShareUrl(BaseUri).ShouldBe("https://quant.example/es/labs/law-of-large-numbers?v=1&s=12345678&n=3000&t=700");
        ukrainian.ShareUrl(BaseUri).ShouldBe("https://quant.example/uk/labs/law-of-large-numbers?v=1&s=12345678&n=3000&t=700");
    }

    [Fact]
    public void ShareUrl_IsAbsoluteLawOfLargeNumbersLink()
    {
        var session = Lab02Session.Open(En, "s=12345678&n=3000&t=700");

        session.ShareUrl(BaseUri).ShouldBe("https://quant.example/labs/law-of-large-numbers?v=1&s=12345678&n=3000&t=700");
        session.ShareUrl("https://quant.example").ShouldBe(session.ShareUrl(BaseUri));
    }

    [Fact]
    public void ComputationError_SetsFailedAndKeepsLastSnapshot()
    {
        var computation = new WatchedComputation();
        var session = Lab02Session.Open(En, "t=500", computation);
        var last = session.Complete;
        computation.ThrowOnFill = true;

        session.ApplyParameter(Lab02.DistributionId, (int)Lab02Distribution.Normal);

        session.Complete.ShouldBeSameAs(last);
        session.Shown.ShouldBeSameAs(last);
        session.Playback.State.ShouldBe(PlaybackState.Failed);
        session.Playback.FailureReason.ShouldBe(Lab02Session.ComputationErrorReason);
        session.Playback.Progress.ShouldBe(500);
        session.IsPartial.ShouldBeTrue();
        session.LastError.ShouldBeOfType<InvalidOperationException>();
    }

    [Fact]
    public void WorkWarning_AboveLevel_IsShown()
    {
        var session = Lab02Session.Open(En, AboveLevel);

        session.WorkTotal.ShouldBe((long)(AtLevelObservations + 1) * 50);
        session.WorkTotal.ShouldBeGreaterThan(Lab02.WorkWarningLevel);
        session.ShowsWorkWarning.ShouldBeTrue();
        session.WorkWarning.ShouldBe(En.Lab02.WorkWarning(AtLevelObservations + 1, 50));
    }

    [Fact]
    public void WorkWarning_AtOrBelowLevel_IsHidden()
    {
        var atLevel = Lab02Session.Open(En, AtLevel);
        var byDefault = Lab02Session.Open(En, null);

        atLevel.WorkTotal.ShouldBe(Lab02.WorkWarningLevel);
        atLevel.ShowsWorkWarning.ShouldBeFalse();
        atLevel.WorkWarning.ShouldBeNull();
        byDefault.ShowsWorkWarning.ShouldBeFalse();
        byDefault.WorkWarning.ShouldBeNull();
    }

    [Fact]
    public void Caps_PreviewAtLeastDefaultWork()
    {
        var defaults = Lab02Parameters.From(Lab02.Definition.Defaults());

        Lab02Session.PreviewItemsPerFrame.ShouldBeGreaterThanOrEqualTo(10_000);
        Lab02Session.PreviewItemsPerFrame.ShouldBeGreaterThanOrEqualTo(defaults.Observations * defaults.Sequences);
    }

    [Fact]
    public void Caps_HoldAtLeastPlaybackAdvanceAtFiftySequences()
    {
        var advance = Playback.Speeds.Max() * Lab02Session.ObservationsPerSecond * Playback.MaxFrameMs / 1000 * 50;

        advance.ShouldBe(16_000);
        Lab02Session.HoldItemsPerFrame.ShouldBeGreaterThanOrEqualTo((int)advance);
    }

    [Fact]
    public void Caps_RefillAtLeastHold()
    {
        Lab02Session.RefillItemsPerFrame.ShouldBeGreaterThanOrEqualTo(Lab02Session.HoldItemsPerFrame);
    }

    // The default computation, watched: every fill request, and failures on demand.
    private sealed class WatchedComputation : ILab02Computation
    {
        private readonly Lab02RunComputation _inner = new();

        public bool ThrowOnFill { get; set; }

        public int Retargets { get; private set; }

        public List<(int Target, int MaxItems)> FillRequests { get; } = [];

        public int Ready => _inner.Ready;

        public int Max => _inner.Max;

        public int Sequences => _inner.Sequences;

        public void Retarget(Lab02Parameters parameters, Seed seed)
        {
            Retargets++;
            _inner.Retarget(parameters, seed);
        }

        public int Fill(int target, int maxItems)
        {
            FillRequests.Add((target, maxItems));
            if (ThrowOnFill)
            {
                throw new InvalidOperationException("Simulated fill failure.");
            }

            return _inner.Fill(target, maxItems);
        }

        public Lab02Snapshot Snapshot(int progress) => _inner.Snapshot(progress);

        public Lab02Snapshot Provisional(int progress) => _inner.Provisional(progress);

        public double RunningMean(int sequence, int k) => _inner.RunningMean(sequence, k);
    }
}
