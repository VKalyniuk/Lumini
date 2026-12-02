using System.Buffers.Binary;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// A LAB03 session (spec Q-014, task 5): the fill with n + 1 items per replicate, holds, the
// bounded fill before live (DEC-54), transitions (rule 1a), the product stop and refusal (rule 4),
// the work warning, query and Share.
public class Lab03SessionTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const string BaseUri = "https://quant.example/";

    // n x R = 100 000 draws: at or below the level at any 1-2-5 retune (N* is bisected from
    // 100 000 up), above every cap (120 000 items).
    private const string Large = "n=5&reps=20000&t=20000";

    // n x R exactly at the level, and one replicate above it, at n = 500 (the level is a 1-2-5
    // value below the product limit, so it divides by 500 and R + 1 stays within the limit).
    private const int LevelObservations = 500;
    private static readonly int AtLevelReplicates = Lab03.WorkWarningLevel / LevelObservations;
    private static readonly string AtLevel = $"n={LevelObservations}&reps={AtLevelReplicates}&t={AtLevelReplicates}";
    private static readonly string AboveLevel = $"n={LevelObservations}&reps={AtLevelReplicates + 1}&t={AtLevelReplicates + 1}";

    // An affine model drag per affine source (Q-013: Z does not move).
    public static TheoryData<string, string, double> AffineDragData { get; } = new()
    {
        { "dist=normal", Lab03.MuId, 1.5 },
        { "dist=uniform", Lab03.BId, 2 },
        { "dist=exp", Lab03.ExponentialRateId, 2 },
    };

    private static Seed FakeNewSeed(uint value) =>
        Seed.New(bytes => BinaryPrimitives.WriteUInt32LittleEndian(bytes, value));

    private static FillPolicy Policy() =>
        new(Lab03Session.PreviewItemsPerFrame, Lab03Session.HoldItemsPerFrame, Lab03Session.RefillItemsPerFrame);

    // Frames 16 ms apart until the result is final (at most limit frames); returns the last.
    private static LabFrameFill FramesUntilFinal(Lab03Session session, FillPolicy policy, ref double timestampMs, int limit = 200)
    {
        LabFrameFill fill = default;
        for (var i = 0; i < limit; i++)
        {
            timestampMs += 16;
            fill = session.Refresh(policy, timestampMs);
            fill.View.ShouldNotBe(FillView.Provisional);
            if (fill.View == FillView.Final)
            {
                return fill;
            }
        }

        return fill;
    }

    [Fact]
    public void FromLink_SpanishBundle_TextIsThatBundle()
    {
        var spanish = QuantText.Create(QuantLanguage.Es, [() => new SpanishLab03Text()]);
        var link = LabLink.Parse(Lab03.Definition, "v=1&" + AboveLevel);

        var session = Lab03Session.FromLink(spanish, link);

        session.WorkWarning.ShouldBe($"Aviso: {LevelObservations} x {AtLevelReplicates + 1}");
        Lab03Session.FromLink(En, link).WorkWarning.ShouldBe(En.Lab03.WorkWarning(LevelObservations, AtLevelReplicates + 1));
    }

    [Fact]
    public void FromLink_OpensParsedState()
    {
        var link = LabLink.Parse(
            Lab03.Definition, "v=1&s=0000abcd&dist=binom&m=50&p=0.25&n=30&reps=2000&show=mean&t=300");

        var session = Lab03Session.FromLink(En, link);

        session.Parameters.Distribution.ShouldBe(Lab03Distribution.Binomial);
        session.Parameters.Trials.ShouldBe(50);
        session.Parameters.Probability.ShouldBe(0.25);
        session.Parameters.Observations.ShouldBe(30);
        session.Parameters.Replicates.ShouldBe(2_000);
        session.Parameters.Show.ShouldBe(Lab03Show.Mean);
        session.Seed.ShouldBe(new Seed(0xabcd));
        session.Playback.Progress.ShouldBe(300);
        session.Playback.Max.ShouldBe(2_000);
        session.Playback.State.ShouldBe(PlaybackState.Paused);
        session.HasResult.ShouldBeTrue();
        session.Shown!.Snapshot.Progress.ShouldBe(300);
        session.Shown.Snapshot.Histogram.Total.ShouldBe(300);
        session.Shown.Parameters.ShouldBe(session.Parameters);
        session.Notices.ShouldBeEmpty();
    }

    [Fact]
    public void FromLink_OverTheProductLimit_OpensDefaultRepsWithNotice()
    {
        var link = LabLink.Parse(Lab03.Definition, "n=500&reps=20000&t=20000");

        var session = Lab03Session.FromLink(En, link);

        session.Parameters.Observations.ShouldBe(500);
        session.Parameters.Replicates.ShouldBe(4_000);
        session.Playback.Max.ShouldBe(4_000);
        session.Playback.Progress.ShouldBe(4_000);
        session.Notices.ShouldBe(Lab03LinkNotices.For(link, En.Lab, En.Lab03));
        session.Notices.Single().Kind.ShouldBe(LabNoticeKind.Rejected);
        session.Notices.Single().Text.ShouldContain("Replicates R");
    }

    [Fact]
    public void Open_AtOrBelowLevel_FillsSynchronously()
    {
        var computation = new WatchedComputation();

        var session = Lab03Session.Open(En, AtLevel, computation);

        session.WorkTotal.ShouldBe(Lab03.WorkWarningLevel);
        session.IsLive.ShouldBeFalse();
        computation.Ready.ShouldBe(AtLevelReplicates);
        computation.Max.ShouldBe(AtLevelReplicates);
        computation.FillRequests.ShouldBe([(AtLevelReplicates, int.MaxValue)]);
        session.HasResult.ShouldBeTrue();
        session.DrawState.ShouldBe(LabDrawState.Result);
        session.Complete!.Snapshot.Progress.ShouldBe(AtLevelReplicates);
        session.Shown.ShouldBeSameAs(session.Complete);
    }

    [Fact]
    public void Open_AboveLevel_DoesNotFillSynchronously()
    {
        var computation = new WatchedComputation();

        var session = Lab03Session.Open(En, AboveLevel, computation);

        session.Shown.ShouldBeNull();
        session.Complete.ShouldBeNull();
        session.HasResult.ShouldBeFalse();
        session.IsProvisional.ShouldBeFalse();
        session.Prefix.ShouldBe(0);
        session.DrawState.ShouldBe(LabDrawState.NotComputed);
        session.DrawPendingReason.ShouldBe(En.Lab.AboveLevelReason);
        computation.Retargets.ShouldBe(0);
        computation.FillRequests.ShouldBeEmpty();
        computation.Ready.ShouldBe(0);
        session.Playback.State.ShouldBe(PlaybackState.Completed);

        // The theory parts are drawn with no run (rule 3).
        session.Theory.ZSkewness.ShouldBe(Lab03Theory.For(session.Parameters).ZSkewness);
        session.Theory.MeanStandardError.ShouldBe(Lab03Theory.For(session.Parameters).MeanStandardError);
        session.Bins.ShouldBe(Lab03Bins.For(session.Parameters));
    }

    [Fact]
    public void Reopen_AboveLevel_DoesNotFillSynchronously()
    {
        var computation = new WatchedComputation();
        var session = Lab03Session.Open(En, null, computation);
        session.HasResult.ShouldBeTrue();
        var fills = computation.FillRequests.Count;

        session.Reopen(AboveLevel).ShouldBeTrue();

        session.HasResult.ShouldBeFalse();
        session.Shown.ShouldBeNull();
        session.Complete.ShouldBeNull();
        session.DrawState.ShouldBe(LabDrawState.NotComputed);
        computation.FillRequests.Count.ShouldBe(fills);
        session.Parameters.Replicates.ShouldBe(AtLevelReplicates + 1);
    }

    [Fact]
    public void HasResult_FalseUntilFirstCompleteFrame()
    {
        var session = Lab03Session.Open(En, AboveLevel);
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
            session.DrawState.ShouldBe(LabDrawState.Computing);
            session.DrawPendingReason.ShouldBe(En.Lab.Computing);
        }

        fill.View.ShouldBe(FillView.Final);
        fill.ShownChanged.ShouldBeTrue();
        session.HasResult.ShouldBeTrue();
        session.DrawState.ShouldBe(LabDrawState.Result);
        session.Shown!.Snapshot.Progress.ShouldBe(AtLevelReplicates + 1);

        // The first complete frame is drawn with no morph: the seed's cross-fade was dropped.
        session.TakePendingTransition().ShouldBe(Transition.None);
    }

    [Fact]
    public void AboveLevel_FirstLiveComputationFails_SetsFailedAndKeepsPrerenderState()
    {
        var computation = new WatchedComputation { ThrowOnFill = true };
        var session = Lab03Session.Open(En, AboveLevel, computation);

        var fill = Should.NotThrow(() => session.Refresh(Policy(), 0));
        var again = session.Refresh(Policy(), 16);

        fill.Failed.ShouldBeTrue();
        again.Failed.ShouldBeTrue();
        session.Playback.State.ShouldBe(PlaybackState.Failed);
        session.Playback.FailureReason.ShouldBe(Lab03Session.ComputationErrorReason);
        session.HasResult.ShouldBeFalse();
        session.Shown.ShouldBeNull();
        session.IsPartial.ShouldBeFalse();
        session.DrawState.ShouldBe(LabDrawState.NotComputed);
        session.DrawPendingReason.ShouldBe(En.Lab.AboveLevelReason);
        session.LastError.ShouldBeOfType<InvalidOperationException>();
    }

    [Theory]
    [MemberData(nameof(AffineDragData))]
    public void ModelDrag_AffineSource_DrawsExactWithoutFill(string query, string id, double value)
    {
        var computation = new WatchedComputation();
        var session = Lab03Session.Open(En, query + "&" + Large, computation);
        var policy = Policy();
        session.Refresh(policy, 0).View.ShouldBe(FillView.Final);
        var before = session.Shown!.Snapshot;
        var fills = computation.FillRequests.Count;

        session.ApplyParameter(id, value, drag: true).Transition.ShouldBe(Transition.None);
        var fill = session.Refresh(policy, 16);

        session.IsContinuousMove.ShouldBeTrue();
        fill.View.ShouldBe(FillView.Final);
        fill.ShownChanged.ShouldBeTrue();
        computation.FillRequests.Count.ShouldBe(fills);
        session.IsProvisional.ShouldBeFalse();
        var shown = session.Shown!;
        shown.Parameters.ShouldBe(session.Parameters);

        // Z does not move; the theory and the raw mapping are the new parameters', exactly.
        shown.Snapshot.Histogram.Counts.ToArray().ShouldBe(before.Histogram.Counts.ToArray());
        shown.Snapshot.Z.Mean.Value.ShouldBe(before.Z.Mean.Value);
        var theory = Lab03Theory.For(session.Parameters);
        shown.Snapshot.Theory.SourceMean.ShouldBe(theory.SourceMean);
        shown.Snapshot.Theory.MeanStandardError.ShouldBe(theory.MeanStandardError);
        shown.Snapshot.Theory.SourceMean.ShouldNotBe(before.Theory.SourceMean);
        shown.Snapshot.Bins.ShouldBe(Lab03Bins.For(session.Parameters));
        var fresh = new Lab03Run(session.Parameters, session.Seed).Snapshot(20_000);
        shown.Snapshot.Z.Mean.Value.ShouldBe(fresh.Z.Mean.Value, 1e-12);
        shown.Snapshot.RawMeans.Mean.Value.ShouldBe(fresh.RawMeans.Mean.Value, 1e-12);
    }

    [Theory]
    [MemberData(nameof(AffineDragData))]
    public void ModelDrag_AffineSource_ReleaseNeverReachesAfterMove(string query, string id, double value)
    {
        var session = Lab03Session.Open(En, query + "&" + Large);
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
        // n = 4: a replicate costs n + 1 = 5 items after a model change, so one preview cap is
        // exactly PreviewItemsPerFrame / 5 replicates.
        var session = Lab03Session.Open(En, "dist=binom&n=4&reps=20000&t=20000");
        var policy = Policy();
        session.Refresh(policy, 0).View.ShouldBe(FillView.Final);

        session.ApplyParameter(Lab03.ProbabilityId, 0.5, drag: true);
        var fill = session.Refresh(policy, 16);

        fill.View.ShouldBe(FillView.Provisional);
        session.IsProvisional.ShouldBeTrue();
        session.Prefix.ShouldBe(Lab03Session.PreviewItemsPerFrame / 5);
        session.Shown!.Parameters.Probability.ShouldBe(0.5);
        session.Shown.Snapshot.Progress.ShouldBe(20_000);
        session.Refresh(policy, 32).View.ShouldBe(FillView.Provisional);
        session.Prefix.ShouldBe(Lab03Session.PreviewItemsPerFrame / 5);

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
        var session = Lab03Session.Open(En, "dist=binom&n=4&reps=20000&t=20000", computation);
        var policy = new FillPolicy(10_000, 16_000, 32_000);
        session.Refresh(policy, 0).View.ShouldBe(FillView.Final);
        session.ApplyParameter(Lab03.ProbabilityId, 0.5, drag: true);
        session.Refresh(policy, 16);

        session.DragEnd().ShouldBeTrue();
        session.Change.ShouldBe(FillChange.AfterMove);
        session.Refresh(policy, 32);

        computation.FillRequests[^1].MaxItems.ShouldBe(32_000);
    }

    [Fact]
    public void ObservationsDrag_Holds_UpdatesPerReadyRung()
    {
        var computation = new WatchedComputation();
        var session = Lab03Session.Open(En, "reps=20000&t=20000", computation);
        var policy = Policy();
        session.Refresh(policy, 0).View.ShouldBe(FillView.Final);
        var before = session.Shown;
        var timestampMs = 0.0;

        foreach (var n in new[] { 2, 3 })
        {
            var change = session.ApplyParameter(Lab03.ObservationsId, n, drag: true);

            change.Transition.ShouldBe(Transition.None);
            session.IsContinuousMove.ShouldBeFalse();
            session.Change.ShouldBe(FillChange.Held);
            session.ItemsPerReplicate.ShouldBe(n + 1);
            var fill = session.Refresh(policy, timestampMs += 16);
            fill.View.ShouldBe(FillView.Hold);
            session.Shown.ShouldBeSameAs(before);

            // The rung is drawn once it is ready, while the drag goes on.
            FramesUntilFinal(session, policy, ref timestampMs).View.ShouldBe(FillView.Final);
            session.Change.ShouldBe(FillChange.Held);
            session.Shown!.Parameters.Observations.ShouldBe(n);
            session.Shown.Snapshot.Progress.ShouldBe(20_000);
            before = session.Shown;
        }

        computation.FillRequests.Skip(1).ShouldAllBe(request => request.MaxItems <= Lab03Session.HoldItemsPerFrame);
        session.DragEnd().ShouldBeFalse();
        session.Change.ShouldBe(FillChange.Discrete);
    }

    [Fact]
    public void ReplicatesDrag_Holds()
    {
        var session = Lab03Session.Open(En, "reps=1000&t=1000");
        var policy = Policy();
        session.Refresh(policy, 0).View.ShouldBe(FillView.Final);
        var before = session.Shown!;

        var change = session.ApplyParameter(Lab03.ReplicatesId, 20_000, drag: true);
        session.Playback.Seek(20_000);

        change.Transition.ShouldBe(Transition.None);
        session.IsContinuousMove.ShouldBeFalse();
        session.Change.ShouldBe(FillChange.Held);
        session.Refresh(policy, 16).View.ShouldBe(FillView.Hold);
        session.Shown.ShouldBeSameAs(before);

        var timestampMs = 16.0;
        FramesUntilFinal(session, policy, ref timestampMs).View.ShouldBe(FillView.Final);
        session.Shown!.Snapshot.Progress.ShouldBe(20_000);
        session.Shown.Snapshot.Histogram.Total.ShouldBe(20_000);
    }

    [Fact]
    public void ShowChange_RedrawsWithoutFill()
    {
        var computation = new WatchedComputation();
        var session = Lab03Session.Open(En, Large, computation);
        var policy = Policy();
        session.Refresh(policy, 0).View.ShouldBe(FillView.Final);
        var before = session.Shown!;
        var fills = computation.FillRequests.Count;

        session.ApplyParameter(Lab03.ShowId, (int)Lab03Show.Mean);
        var fill = session.Refresh(policy, 16);

        fill.View.ShouldBe(FillView.Final);
        fill.ShownChanged.ShouldBeTrue();
        computation.FillRequests.Count.ShouldBe(fills);
        session.Shown!.Parameters.Show.ShouldBe(Lab03Show.Mean);
        session.Shown.Snapshot.Histogram.Counts.ToArray().ShouldBe(before.Snapshot.Histogram.Counts.ToArray());
    }

    [Fact]
    public void ShowChange_Morphs()
    {
        var session = Lab03Session.Open(En, "t=1000");

        var change = session.ApplyParameter(Lab03.ShowId, (int)Lab03Show.Mean);

        change.Transition.ShouldBe(Transition.Morph);
        session.TakePendingTransition().ShouldBe(Transition.Morph);
        session.Playback.Progress.ShouldBe(1_000);
    }

    [Fact]
    public void NChange_Continuous_Morphs()
    {
        var session = Lab03Session.Open(En, "t=1000");
        var bins = session.Bins;

        var change = session.ApplyParameter(Lab03.ObservationsId, 5);

        change.Transition.ShouldBe(Transition.Morph);
        session.TakePendingTransition().ShouldBe(Transition.Morph);

        // The 40 bins of 0.2 are fixed: the module morphs bar for bar.
        session.Bins.Count.ShouldBe(bins.Count);
        session.Bins.Count.ShouldBe(Lab03.ContinuousBinCount);
        session.Playback.Progress.ShouldBe(1_000);
    }

    [Fact]
    public void NChange_Discrete_AsksForMorphModuleCrossFadesByShape()
    {
        var session = Lab03Session.Open(En, "dist=binom&t=1000");
        var bins = session.Bins;

        var change = session.ApplyParameter(Lab03.ObservationsId, 5);

        change.Transition.ShouldBe(Transition.Morph);
        session.TakePendingTransition().ShouldBe(Transition.Morph);

        // The lattice bins change in count, so the module's sameShape fails and it cross-fades.
        session.Bins.Count.ShouldNotBe(bins.Count);
    }

    [Fact]
    public void ReplicatesChange_Grows()
    {
        var session = Lab03Session.Open(En, "t=1000");

        session.ApplyParameter(Lab03.ReplicatesId, 10_000).Transition.ShouldBe(Transition.Grow);
        session.ApplyParameter(Lab03.ReplicatesId, 2_000).Transition.ShouldBe(Transition.Grow);

        session.TakePendingTransition().ShouldBe(Transition.Grow);
        session.Shown!.Snapshot.Progress.ShouldBe(1_000);
        session.Playback.Progress.ShouldBe(1_000);
    }

    [Fact]
    public void Drag_AsksForNoTransition()
    {
        var session = Lab03Session.Open(En, "t=1000");

        session.ApplyParameter(Lab03.ObservationsId, 5, drag: true).Transition.ShouldBe(Transition.None);
        session.ApplyParameter(Lab03.ReplicatesId, 2_000, drag: true).Transition.ShouldBe(Transition.None);
        session.ApplyParameter(Lab03.ExponentialRateId, 2, drag: true).Transition.ShouldBe(Transition.None);

        session.TakePendingTransition().ShouldBe(Transition.None);
    }

    [Fact]
    public void StructureOrSeedChange_CrossFadesAndKeepsProgress()
    {
        var session = Lab03Session.Open(En, "t=1000");

        var structure = session.ApplyParameter(Lab03.DistributionId, (int)Lab03Distribution.Poisson);

        structure.Transition.ShouldBe(Transition.CrossFade);
        session.Playback.Progress.ShouldBe(1_000);
        session.Shown!.Parameters.Distribution.ShouldBe(Lab03Distribution.Poisson);

        var seed = session.ApplySeed(FakeNewSeed(0x12345678));

        seed.Transition.ShouldBe(Transition.CrossFade);
        session.Seed.ShouldBe(new Seed(0x12345678));
        session.Playback.Progress.ShouldBe(1_000);
        session.Shown!.Snapshot.Progress.ShouldBe(1_000);
    }

    [Fact]
    public void ReplicatesChange_ClampsProgress()
    {
        var session = Lab03Session.Open(En, "t=3000");

        session.ApplyParameter(Lab03.ReplicatesId, 1_000).Applied.ShouldBeTrue();

        session.Playback.Max.ShouldBe(1_000);
        session.Playback.Progress.ShouldBe(1_000);
        session.Playback.State.ShouldBe(PlaybackState.Completed);
        session.Shown!.Snapshot.Progress.ShouldBe(1_000);

        session.ApplyParameter(Lab03.ReplicatesId, 5_000).Applied.ShouldBeTrue();

        session.Playback.Max.ShouldBe(5_000);
        session.Playback.Progress.ShouldBe(1_000);
        session.Playback.State.ShouldBe(PlaybackState.Paused);
    }

    [Fact]
    public void Playback_OneX_AddsTwoHundredReplicatesPerSecond()
    {
        var session = Lab03Session.Open(En, null);
        session.Playback.Speed.ShouldBe(1);
        session.Playback.Play().ShouldBeTrue();

        var added = session.Advance(0);
        for (var timestampMs = 10.0; timestampMs <= 1_000; timestampMs += 10)
        {
            added += session.Advance(timestampMs);
        }

        Lab03Session.ReplicatesPerSecond.ShouldBe(200);
        added.ShouldBe(200);
        session.Playback.Progress.ShouldBe(200);
    }

    [Fact]
    public void Step_AddsOneReplicate()
    {
        var session = Lab03Session.Open(En, "n=5");

        session.Playback.Step().ShouldBeTrue();

        var snapshot = session.Shown!.Snapshot;
        snapshot.Progress.ShouldBe(1);
        snapshot.Histogram.Total.ShouldBe(1);
        var fresh = new Lab03Run(session.Parameters, session.Seed);
        snapshot.Z.Mean.IsDefined.ShouldBeTrue();
        snapshot.Z.Mean.Value.ShouldBe(fresh.Z(0));
    }

    [Fact]
    public void Preset_AppliesSourceKeepsSizesShowSeedAndProgress()
    {
        var session = Lab03Session.Open(En, "s=0000abcd&n=30&reps=2000&show=mean&t=1500");

        var change = session.ApplyPreset("coin-flips");

        change.Transition.ShouldBe(Transition.CrossFade);
        session.Parameters.Distribution.ShouldBe(Lab03Distribution.Binomial);
        session.Parameters.Trials.ShouldBe(20);
        session.Parameters.Probability.ShouldBe(0.5);
        session.Parameters.Observations.ShouldBe(30);
        session.Parameters.Replicates.ShouldBe(2_000);
        session.Parameters.Show.ShouldBe(Lab03Show.Mean);
        session.Seed.ShouldBe(new Seed(0xabcd));
        session.Playback.Progress.ShouldBe(1_500);
    }

    [Fact]
    public void TryThis_End_SetsProgressToNewReplicates()
    {
        var session = Lab03Session.Open(En, "n=7&reps=1000&t=100");

        session.ApplyTryThis("try-drag-n").Applied.ShouldBeTrue();

        session.Parameters.Observations.ShouldBe(1);
        session.Parameters.Replicates.ShouldBe(4_000);
        session.Playback.Max.ShouldBe(4_000);
        session.Playback.Progress.ShouldBe(4_000);
        session.Playback.State.ShouldBe(PlaybackState.Completed);
    }

    [Fact]
    public void TypedValue_OverTheProductLimit_IsRefusedWithMessageKeepingLastValid()
    {
        var session = Lab03Session.Open(En, "n=500");

        var reps = session.ApplyTypedValue(Lab03.ReplicatesId, "5000");

        reps.Applied.ShouldBeFalse();
        reps.Message.ShouldBe(En.Lab03.ProductLimitMessage(Lab03.ReplicatesId, 500, 4_000));
        reps.Message.ShouldBe("n × R must be at most 2 000 000: with n = 500, R can be at most 4 000.");
        session.Parameters.Replicates.ShouldBe(4_000);

        session.ApplyTypedValue(Lab03.ObservationsId, "100").Applied.ShouldBeTrue();
        session.ApplyTypedValue(Lab03.ReplicatesId, "20000").Applied.ShouldBeTrue();
        var n = session.ApplyTypedValue(Lab03.ObservationsId, "101");

        n.Applied.ShouldBeFalse();
        n.Message.ShouldBe(En.Lab03.ProductLimitMessage(Lab03.ObservationsId, 20_000, 100));
        session.Parameters.Observations.ShouldBe(100);
        session.Parameters.Replicates.ShouldBe(20_000);
    }

    [Fact]
    public void ApplyTypedValue_NotANumber_RefusedWithNumberMessageNamingSymbol()
    {
        var session = Lab03Session.Open(En, null);
        var before = session.Parameters;

        var change = session.ApplyTypedValue(Lab03.MuId, "abc");

        change.Applied.ShouldBeFalse();
        change.Message.ShouldBe(En.Lab.NumberMessage("μ", -10, 10));
        session.Parameters.ShouldBe(before);
    }

    [Fact]
    public void EffectiveMax_FollowsTheOtherSize()
    {
        var session = Lab03Session.Open(En, null);

        session.EffectiveMax(Lab03.ObservationsId).ShouldBe(500);
        session.EffectiveMax(Lab03.ReplicatesId).ShouldBe(20_000);

        session.ApplyParameter(Lab03.ReplicatesId, 20_000);

        session.EffectiveMax(Lab03.ObservationsId).ShouldBe(100);

        // A drag or key move stops at it with the boundary cue, End included.
        session.StopAt(Lab03.ObservationsId, 50, 500).ShouldBe(new ControlStop(100, true));
        var end = Lab03Controls.NextValue(Lab03.ObservationsId, 50, "End")!.Value;
        session.StopAt(Lab03.ObservationsId, 50, end).ShouldBe(new ControlStop(100, true));
        session.StopAt(Lab03.ObservationsId, 50, 80).ShouldBe(new ControlStop(80, false));

        session.ApplyParameter(Lab03.ObservationsId, 100);

        session.EffectiveMax(Lab03.ReplicatesId).ShouldBe(20_000);
        session.ApplyParameter(Lab03.ObservationsId, 500);
        session.EffectiveMax(Lab03.ReplicatesId).ShouldBe(20_000);
        session.Parameters.Observations.ShouldBe(100);
        session.ApplyParameter(Lab03.ReplicatesId, 4_000);
        session.ApplyParameter(Lab03.ObservationsId, 500);
        session.EffectiveMax(Lab03.ReplicatesId).ShouldBe(4_000);
        session.StopAt(Lab03.ReplicatesId, 2_000, 20_000).ShouldBe(new ControlStop(4_000, true));
    }

    [Fact]
    public void WorkWarning_AboveLevel_IsShown()
    {
        var session = Lab03Session.Open(En, AboveLevel);

        session.WorkTotal.ShouldBe((long)LevelObservations * (AtLevelReplicates + 1));
        session.WorkTotal.ShouldBeGreaterThan(Lab03.WorkWarningLevel);
        session.ShowsWorkWarning.ShouldBeTrue();
        session.WorkWarning.ShouldBe(En.Lab03.WorkWarning(LevelObservations, AtLevelReplicates + 1));
    }

    [Fact]
    public void WorkWarning_AtOrBelowLevel_IsHidden()
    {
        var atLevel = Lab03Session.Open(En, AtLevel);
        var byDefault = Lab03Session.Open(En, null);

        atLevel.WorkTotal.ShouldBe(Lab03.WorkWarningLevel);
        atLevel.ShowsWorkWarning.ShouldBeFalse();
        atLevel.WorkWarning.ShouldBeNull();
        byDefault.ShowsWorkWarning.ShouldBeFalse();
        byDefault.WorkWarning.ShouldBeNull();
    }

    [Fact]
    public void CanonicalQuery_IsLabLinkFormatOfCurrentState()
    {
        var session = Lab03Session.Open(En, "s=0badcafe&dist=normal&mu=1.5&n=30&show=mean&t=10");

        session.CanonicalQuery.ShouldBe(LabLink.Format(Lab03.Definition, session.Values, session.Seed, 10));
        session.CanonicalQuery.ShouldBe("v=1&s=0badcafe&dist=normal&mu=1.5&n=30&show=mean&t=10");
    }

    [Fact]
    public void ShareUrl_IsAbsoluteCentralLimitTheoremLink()
    {
        var session = Lab03Session.Open(En, "s=12345678&n=30&t=700");

        session.ShareUrl(BaseUri).ShouldBe("https://quant.example/labs/central-limit-theorem?v=1&s=12345678&n=30&t=700");
        session.ShareUrl("https://quant.example").ShouldBe(session.ShareUrl(BaseUri));
    }

    [Fact]
    public void ComputationError_SetsFailedAndKeepsLastSnapshot()
    {
        var computation = new WatchedComputation();
        var session = Lab03Session.Open(En, "t=500", computation);
        var last = session.Complete;
        computation.ThrowOnFill = true;

        session.ApplyParameter(Lab03.DistributionId, (int)Lab03Distribution.Normal);

        session.Complete.ShouldBeSameAs(last);
        session.Shown.ShouldBeSameAs(last);
        session.Playback.State.ShouldBe(PlaybackState.Failed);
        session.Playback.FailureReason.ShouldBe(Lab03Session.ComputationErrorReason);
        session.Playback.Progress.ShouldBe(500);
        session.IsPartial.ShouldBeTrue();
        session.LastError.ShouldBeOfType<InvalidOperationException>();
    }

    [Fact]
    public void Caps_PreviewAtLeastDefaultWork()
    {
        var defaults = Lab03Parameters.From(Lab03.Definition.Defaults());
        var defaultWork = defaults.Replicates * (defaults.Observations + 1);

        defaultWork.ShouldBe(8_000);
        Lab03Session.PreviewItemsPerFrame.ShouldBeGreaterThanOrEqualTo(defaultWork);
    }

    [Fact]
    public void Caps_HoldAtLeastPlaybackAdvanceAtThirty()
    {
        var replicates = Playback.Speeds.Max() * Lab03Session.ReplicatesPerSecond * Playback.MaxFrameMs / 1000;
        var advance = replicates * (30 + 1);

        replicates.ShouldBe(640);
        advance.ShouldBe(19_840);
        Lab03Session.HoldItemsPerFrame.ShouldBeGreaterThanOrEqualTo((int)advance);
    }

    [Fact]
    public void Caps_RefillAtLeastHold()
    {
        Lab03Session.RefillItemsPerFrame.ShouldBeGreaterThanOrEqualTo(Lab03Session.HoldItemsPerFrame);
    }

    // The default computation, watched: every fill request, and failures on demand.
    // A Lab03Text that words the work warning, so a session reading the bundle shows it.
    private sealed class SpanishLab03Text : Lab03Text
    {
        public override string WorkWarning(long observations, long replicates) => $"Aviso: {observations} x {replicates}";
    }

    private sealed class WatchedComputation : ILab03Computation
    {
        private readonly Lab03RunComputation _inner = new();

        public bool ThrowOnFill { get; set; }

        public int Retargets { get; private set; }

        public List<(int Target, int MaxItems)> FillRequests { get; } = [];

        public int Ready => _inner.Ready;

        public int Max => _inner.Max;

        public void Retarget(Lab03Parameters parameters, Seed seed)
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

        public Lab03Snapshot Snapshot(int progress) => _inner.Snapshot(progress);

        public Lab03Snapshot Provisional(int progress) => _inner.Provisional(progress);
    }
}
