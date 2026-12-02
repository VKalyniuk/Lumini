using System.Buffers.Binary;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// A LAB04 session (spec Q-017, task 5): the fill with n + 1 items per replicate (R2), the exact
// model drags, holds, the held stack axis (DEC-87), the bounded fill before live through the level
// seam (DEC-54), transitions, the work warning, query and Share. Sizes stay small (n <= 20,
// R <= 300); the above-level state is reached through an injected level.
public class Lab04SessionTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const string BaseUri = "https://quant.example/";

    // The injected level: the default work n x R = 10 x 200 sits exactly at it; R 201 is above.
    private const int Level = 2_000;
    private const string AboveLevel = "reps=201&t=201";

    // Small caps for the tests that need several frames to fill at small sizes.
    private static FillPolicy SmallPolicy() => new(105, 210, 210);

    private static Seed FakeNewSeed(uint value) =>
        Seed.New(bytes => BinaryPrimitives.WriteUInt32LittleEndian(bytes, value));

    private static FillPolicy Policy() =>
        new(Lab04Session.PreviewItemsPerFrame, Lab04Session.HoldItemsPerFrame, Lab04Session.RefillItemsPerFrame);

    // Frames 16 ms apart until the result is final (at most limit frames); returns the last.
    private static LabFrameFill FramesUntilFinal(Lab04Session session, FillPolicy policy, ref double timestampMs, int limit = 200)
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

    // The exact result: a new run with the session's final inputs.
    private static Lab04Snapshot Fresh(Lab04Session session) =>
        new Lab04Run(session.Parameters, session.Seed).Snapshot(session.Playback.Progress);

    [Fact]
    public void FromLink_OpensParsedState()
    {
        var link = LabLink.Parse(
            Lab04.Definition, "v=1&s=0000abcd&mu=1.5&sigma=2&n=20&conf=0.9&method=z&reps=300&t=120");

        var session = Lab04Session.FromLink(En, link);

        session.Parameters.ShouldBe(new Lab04Parameters(1.5, 2, 20, 0.9, Lab04Method.NaiveZ, 300));
        session.Seed.ShouldBe(new Seed(0xabcd));
        session.Playback.Progress.ShouldBe(120);
        session.Playback.Max.ShouldBe(300);
        session.Playback.State.ShouldBe(PlaybackState.Paused);
        session.WorkWarningLevel.ShouldBe(Lab04.WorkWarningLevel);
        session.HasResult.ShouldBeTrue();
        session.Shown!.Snapshot.Progress.ShouldBe(120);
        session.Shown.Snapshot.Completed.ShouldBe(120);
        session.Shown.Parameters.ShouldBe(session.Parameters);
        session.HeldStackRange.ShouldBeNull();
        session.Notices.ShouldBeEmpty();
    }

    [Fact]
    public void FromLink_InvalidKey_OpensDefaultWithNotice()
    {
        var link = LabLink.Parse(Lab04.Definition, "conf=2&n=5&t=50");

        var session = Lab04Session.FromLink(En, link);

        session.Parameters.Confidence.ShouldBe(0.95);
        session.Parameters.Observations.ShouldBe(5);
        session.Playback.Progress.ShouldBe(50);
        session.Notices.ShouldBe(Lab04LinkNotices.For(link, En.Lab, En.Lab04));
        var notice = session.Notices.ShouldHaveSingleItem();
        notice.Kind.ShouldBe(LabNoticeKind.Rejected);
        notice.Text.ShouldContain("Confidence 1 − α");
    }

    [Fact]
    public void Open_AtOrBelowLevel_FillsSynchronously()
    {
        var computation = new WatchedComputation();

        var session = Lab04Session.Open(En, "t=200", computation, Level);

        session.WorkTotal.ShouldBe(Level);
        session.WorkWarningLevel.ShouldBe(Level);
        session.IsLive.ShouldBeFalse();
        computation.Ready.ShouldBe(200);
        computation.Max.ShouldBe(200);
        computation.FillRequests.ShouldBe([(200, int.MaxValue)]);
        session.HasResult.ShouldBeTrue();
        session.DrawState.ShouldBe(LabDrawState.Result);
        session.DrawPendingReason.ShouldBeNull();
        session.Complete!.Snapshot.Progress.ShouldBe(200);
        session.Shown.ShouldBeSameAs(session.Complete);
    }

    [Fact]
    public void Open_AboveLevel_DoesNotFillSynchronously()
    {
        var computation = new WatchedComputation();

        var session = Lab04Session.Open(En, AboveLevel, computation, Level);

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
        session.Theory.ShouldBe(Lab04Theory.For(session.Parameters));
    }

    [Fact]
    public void Reopen_AboveLevel_DoesNotFillSynchronously()
    {
        var computation = new WatchedComputation();
        var session = Lab04Session.Open(En, null, computation, Level);
        session.HasResult.ShouldBeTrue();
        var fills = computation.FillRequests.Count;

        session.Reopen(AboveLevel).ShouldBeTrue();

        session.HasResult.ShouldBeFalse();
        session.Shown.ShouldBeNull();
        session.Complete.ShouldBeNull();
        session.DrawState.ShouldBe(LabDrawState.NotComputed);
        computation.FillRequests.Count.ShouldBe(fills);
        session.Parameters.Replicates.ShouldBe(201);
    }

    [Fact]
    public void HasResult_FalseUntilFirstCompleteFrame()
    {
        // 50 replicates a fill: the first result takes several frames.
        var session = Lab04Session.Open(En, AboveLevel, new WatchedComputation { MaxReplicatesPerFill = 50 }, Level);
        var policy = Policy();
        session.ApplySeed(FakeNewSeed(9));
        var timestampMs = 0.0;
        var holds = 0;

        LabFrameFill fill = default;
        for (var i = 0; i < 200; i++)
        {
            fill = session.Refresh(policy, timestampMs += 16);
            if (fill.View == FillView.Final)
            {
                break;
            }

            holds++;
            fill.View.ShouldBeOneOf(FillView.Hold, FillView.Updating);
            session.HasResult.ShouldBeFalse();
            session.Shown.ShouldBeNull();
            session.DrawState.ShouldBe(LabDrawState.Computing);
            session.DrawPendingReason.ShouldBe(En.Lab.Computing);
        }

        holds.ShouldBeGreaterThan(0);
        fill.View.ShouldBe(FillView.Final);
        fill.ShownChanged.ShouldBeTrue();
        session.HasResult.ShouldBeTrue();
        session.DrawState.ShouldBe(LabDrawState.Result);
        session.Shown!.Snapshot.Progress.ShouldBe(201);

        // The first complete frame is drawn with no morph: the seed's cross-fade was dropped.
        session.TakePendingTransition().ShouldBe(Transition.None);
    }

    [Fact]
    public void AboveLevel_FirstLiveComputationFails_SetsFailedAndKeepsPrerenderState()
    {
        var computation = new WatchedComputation { ThrowOnFill = true };
        var session = Lab04Session.Open(En, AboveLevel, computation, Level);

        var fill = Should.NotThrow(() => session.Refresh(Policy(), 0));
        var again = session.Refresh(Policy(), 16);

        fill.Failed.ShouldBeTrue();
        again.Failed.ShouldBeTrue();
        session.Playback.State.ShouldBe(PlaybackState.Failed);
        session.Playback.FailureReason.ShouldBe(Lab04Session.ComputationErrorReason);
        session.HasResult.ShouldBeFalse();
        session.Shown.ShouldBeNull();
        session.IsPartial.ShouldBeFalse();
        session.DrawState.ShouldBe(LabDrawState.NotComputed);
        session.DrawPendingReason.ShouldBe(En.Lab.AboveLevelReason);
        session.LastError.ShouldBeOfType<InvalidOperationException>();
    }

    [Fact]
    public void ConfidenceDrag_DrawsExactEveryFrameWithoutFill()
    {
        var computation = new WatchedComputation();
        var session = Lab04Session.Open(En, "t=200", computation);
        var policy = Policy();
        session.Refresh(policy, 0).View.ShouldBe(FillView.Final);
        var fills = computation.FillRequests.Count;
        var timestampMs = 0.0;

        foreach (var conf in new[] { 0.9, 0.7, 0.5, 0.995, 0.999 })
        {
            session.ApplyParameter(Lab04.ConfidenceId, conf, drag: true).Transition.ShouldBe(Transition.None);
            var fill = session.Refresh(policy, timestampMs += 16);

            session.IsContinuousMove.ShouldBeTrue();
            fill.View.ShouldBe(FillView.Final);
            fill.ShownChanged.ShouldBeTrue();
            session.IsProvisional.ShouldBeFalse();
            var shown = session.Shown!;
            shown.Parameters.Confidence.ShouldBe(conf);
            var fresh = Fresh(session);
            shown.Snapshot.Covered.ShouldBe(fresh.Covered);
            shown.Snapshot.RecentIntervals.ShouldBe(fresh.RecentIntervals);
            shown.Snapshot.Coverage.Value.ShouldBe(fresh.Coverage.Value);
            shown.Snapshot.Theory.ShouldBe(fresh.Theory);
        }

        computation.FillRequests.Count.ShouldBe(fills);
    }

    [Fact]
    public void MethodChange_RecountsWithoutFillAndMorphs()
    {
        var computation = new WatchedComputation();
        var session = Lab04Session.Open(En, "n=3&t=200", computation);
        var policy = Policy();
        session.Refresh(policy, 0).View.ShouldBe(FillView.Final);
        var before = session.Shown!.Snapshot;
        var fills = computation.FillRequests.Count;

        var change = session.ApplyParameter(Lab04.MethodId, (int)Lab04Method.NaiveZ);
        var fill = session.Refresh(policy, 16);

        change.Transition.ShouldBe(Transition.Morph);
        session.TakePendingTransition().ShouldBe(Transition.Morph);
        session.Change.ShouldBe(FillChange.Discrete);
        fill.View.ShouldBe(FillView.Final);
        fill.ShownChanged.ShouldBeTrue();
        computation.FillRequests.Count.ShouldBe(fills);
        var shown = session.Shown!.Snapshot;
        var fresh = Fresh(session);
        shown.RecentIntervals.ShouldBe(fresh.RecentIntervals);
        shown.Covered.ShouldBe(fresh.Covered);

        // At n = 3 the naive z interval is narrower and covers less often.
        shown.Covered.ShouldBeLessThan(before.Covered);
    }

    [Theory]
    [InlineData(Lab04.MuId, 1.5)]
    [InlineData(Lab04.SigmaId, 2.5)]
    public void MuOrSigmaDrag_DrawsExactWithoutFillAndKeepsEveryCoveredFlag(string id, double value)
    {
        var computation = new WatchedComputation();
        var session = Lab04Session.Open(En, "n=5&t=200", computation);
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
        var shown = session.Shown!.Snapshot;
        shown.Covered.ShouldBe(before.Covered);
        shown.RecentIntervals.Select(i => i.Covered).ShouldBe(before.RecentIntervals.Select(i => i.Covered));
        shown.RecentIntervals.ShouldNotBe(before.RecentIntervals);
        var fresh = Fresh(session);
        shown.RecentIntervals.Count.ShouldBe(fresh.RecentIntervals.Count);
        for (var i = 0; i < fresh.RecentIntervals.Count; i++)
        {
            shown.RecentIntervals[i].Lower.ShouldBe(fresh.RecentIntervals[i].Lower, 1e-12);
            shown.RecentIntervals[i].Upper.ShouldBe(fresh.RecentIntervals[i].Upper, 1e-12);
            shown.RecentIntervals[i].Covered.ShouldBe(fresh.RecentIntervals[i].Covered);
        }
    }

    [Theory]
    [InlineData(Lab04.MuId, new[] { 0.5, 1.0, 1.5 })]
    [InlineData(Lab04.SigmaId, new[] { 1.5, 2.0, 0.5 })]
    public void MuOrSigmaDrag_HoldsTheStackAxisUntilRelease(string id, double[] values)
    {
        var session = Lab04Session.Open(En, "t=200");
        var policy = Policy();
        session.Refresh(policy, 0);
        var start = Lab04ChartModel.StackRange(session.Parameters);
        start.ShouldBe((-4.0, 4.0));
        var timestampMs = 0.0;

        foreach (var value in values)
        {
            session.ApplyParameter(id, value, drag: true);
            session.Refresh(policy, timestampMs += 16);

            session.HeldStackRange.ShouldBe(start);
            Lab04ChartModel.StackRange(session.Parameters).ShouldNotBe(start);
        }

        session.DragEnd().ShouldBeTrue();

        session.HeldStackRange.ShouldBeNull();
    }

    [Fact]
    public void MuOrSigmaDragEnd_AsksForMorph()
    {
        var session = Lab04Session.Open(En, "t=200");
        session.ApplyParameter(Lab04.MuId, 1, drag: true);
        session.TakePendingTransition().ShouldBe(Transition.None);

        session.SliderKeyEnd().ShouldBeTrue();

        session.Change.ShouldBe(FillChange.Discrete);
        session.TakePendingTransition().ShouldBe(Transition.Morph);

        // A drag that ends where it began has no range to morph to.
        session.ApplyParameter(Lab04.SigmaId, 2, drag: true);
        session.ApplyParameter(Lab04.SigmaId, 1, drag: true);
        session.DragEnd().ShouldBeTrue();
        session.HeldStackRange.ShouldBeNull();
        session.TakePendingTransition().ShouldBe(Transition.None);
    }

    [Fact]
    public void ConfidenceDrag_HoldsNoStackRange()
    {
        var session = Lab04Session.Open(En, "t=200");

        session.ApplyParameter(Lab04.ConfidenceId, 0.8, drag: true);

        session.IsContinuousMove.ShouldBeTrue();
        session.HeldStackRange.ShouldBeNull();
        session.DragEnd().ShouldBeTrue();
        session.TakePendingTransition().ShouldBe(Transition.None);
    }

    [Fact]
    public void MuKeyPress_IsDiscreteMorphWithoutHold()
    {
        var session = Lab04Session.Open(En, "t=200");

        var change = session.ApplyParameter(Lab04.MuId, 0.1);

        change.Transition.ShouldBe(Transition.Morph);
        session.HeldStackRange.ShouldBeNull();
        session.IsContinuousMove.ShouldBeFalse();
        session.Change.ShouldBe(FillChange.Discrete);
        session.TakePendingTransition().ShouldBe(Transition.Morph);
    }

    [Fact]
    public void ConfidenceDrag_CanonicalQueryHasShortConf()
    {
        // Dragged from 0.9 through the ladder: every rung is the double nearest its literal.
        var session = Lab04Session.Open(En, "conf=0.9&t=200");

        foreach (var (conf, query) in new[] { (0.93, "conf=0.93"), (0.995, "conf=0.995"), (0.999, "conf=0.999") })
        {
            var value = Lab04Controls.DragValue(Lab04.ConfidenceId, Lab04Controls.PositionOf(Lab04.ConfidenceId, conf));
            session.ApplyParameter(Lab04.ConfidenceId, value, drag: true).Applied.ShouldBeTrue();

            session.Parameters.Confidence.ShouldBe(conf);
            session.CanonicalQuery.ShouldContain(query + "&");
        }

        // 0.95 is the default, which the link leaves out: the drag reaches it exactly.
        var at95 = Lab04Controls.DragValue(Lab04.ConfidenceId, Lab04Controls.PositionOf(Lab04.ConfidenceId, 0.95));
        session.ApplyParameter(Lab04.ConfidenceId, at95, drag: true);
        session.Parameters.Confidence.ShouldBe(0.95);
        session.CanonicalQuery.ShouldNotContain("conf=");
    }

    [Fact]
    public void TypedConfidence_OffLadder_IsAppliedUnsnapped()
    {
        var session = Lab04Session.Open(En, "t=200");

        var change = session.ApplyTypedValue(Lab04.ConfidenceId, "0.9371");

        change.Applied.ShouldBeTrue();
        change.Transition.ShouldBe(Transition.Morph);
        session.Parameters.Confidence.ShouldBe(0.9371);
        session.CanonicalQuery.ShouldContain("conf=0.9371&");
    }

    [Fact]
    public void Reopen_KeepsInjectedLevel()
    {
        var session = Lab04Session.Open(En, null, workWarningLevel: Level);
        session.ShowsWorkWarning.ShouldBeFalse();
        session.HasResult.ShouldBeTrue();

        session.Reopen(AboveLevel).ShouldBeTrue();

        session.WorkWarningLevel.ShouldBe(Level);
        session.ShowsWorkWarning.ShouldBeTrue();
        session.HasResult.ShouldBeFalse();
        session.DrawState.ShouldBe(LabDrawState.NotComputed);
    }

    [Theory]
    [InlineData(Lab04.MuId, 1.5)]
    [InlineData(Lab04.SigmaId, 2)]
    [InlineData(Lab04.ConfidenceId, 0.8)]
    public void ModelDrag_ReleaseNeverReachesAfterMove(string id, double value)
    {
        var session = Lab04Session.Open(En, "t=200");
        var policy = Policy();
        session.Refresh(policy, 0);
        session.ApplyParameter(id, value, drag: true);
        session.Change.ShouldBe(FillChange.Continuous);
        session.Refresh(policy, 16);

        session.DragEnd().ShouldBeTrue();

        session.Change.ShouldBe(FillChange.Discrete);
        session.Refresh(policy, 32).View.ShouldBe(FillView.Final);
        session.Change.ShouldBe(FillChange.Discrete);
    }

    [Fact]
    public void ModelDrag_WhileFilling_IsProvisionalUntilFilled()
    {
        var computation = new WatchedComputation();
        var session = Lab04Session.Open(En, "reps=300&t=300", computation);
        var policy = SmallPolicy();
        session.Refresh(policy, 0).View.ShouldBe(FillView.Final);

        // An n release: the run refills from 0, and one hold frame of 210 items fills 19 replicates
        // of their 10 missing observations plus one fold each.
        session.ApplyParameter(Lab04.ObservationsId, 20).Transition.ShouldBe(Transition.Morph);
        session.Refresh(policy, 16).View.ShouldBe(FillView.Hold);
        session.Ready.ShouldBe(19);

        // A conf drag before the fill has caught up previews the ready prefix (DEC-44).
        session.ApplyParameter(Lab04.ConfidenceId, 0.9, drag: true);
        var fill = session.Refresh(policy, 32);

        fill.View.ShouldBe(FillView.Provisional);
        session.IsProvisional.ShouldBeTrue();
        session.Prefix.ShouldBe(19);
        session.Shown!.Parameters.Confidence.ShouldBe(0.9);
        session.Shown.Snapshot.Progress.ShouldBe(300);

        session.DragEnd();
        var timestampMs = 32.0;
        FramesUntilFinal(session, policy, ref timestampMs).View.ShouldBe(FillView.Final);

        session.IsProvisional.ShouldBeFalse();
        session.Shown!.Snapshot.Progress.ShouldBe(300);
        session.Shown.Snapshot.RecentIntervals.ShouldBe(Fresh(session).RecentIntervals);
    }

    [Fact]
    public void ObservationsDrag_Holds_UpdatesPerReadyRung()
    {
        var computation = new WatchedComputation();
        var session = Lab04Session.Open(En, "reps=300&t=300", computation);
        var policy = SmallPolicy();
        session.Refresh(policy, 0).View.ShouldBe(FillView.Final);
        var before = session.Shown;
        var timestampMs = 0.0;

        foreach (var n in new[] { 11, 12 })
        {
            var change = session.ApplyParameter(Lab04.ObservationsId, n, drag: true);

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
            session.Shown.Snapshot.Progress.ShouldBe(300);
            before = session.Shown;
        }

        computation.FillRequests.Skip(1).ShouldAllBe(request => request.MaxItems <= 210);
        session.DragEnd().ShouldBeFalse();
        session.Change.ShouldBe(FillChange.Discrete);
    }

    [Fact]
    public void ReplicatesDrag_Holds()
    {
        var session = Lab04Session.Open(En, "reps=100&t=100");
        var policy = SmallPolicy();
        session.Refresh(policy, 0).View.ShouldBe(FillView.Final);
        var before = session.Shown!;

        var change = session.ApplyParameter(Lab04.ReplicatesId, 300, drag: true);
        session.Playback.Seek(300);

        change.Transition.ShouldBe(Transition.None);
        session.IsContinuousMove.ShouldBeFalse();
        session.Change.ShouldBe(FillChange.Held);
        session.Refresh(policy, 16).View.ShouldBe(FillView.Hold);
        session.Shown.ShouldBeSameAs(before);

        var timestampMs = 16.0;
        FramesUntilFinal(session, policy, ref timestampMs).View.ShouldBe(FillView.Final);
        session.Shown!.Snapshot.Progress.ShouldBe(300);
        session.Shown.Snapshot.Completed.ShouldBe(300);
    }

    [Fact]
    public void ObservationsChange_Morphs()
    {
        var session = Lab04Session.Open(En, "t=100");

        var change = session.ApplyParameter(Lab04.ObservationsId, 5);

        change.Transition.ShouldBe(Transition.Morph);
        session.TakePendingTransition().ShouldBe(Transition.Morph);
        session.Playback.Progress.ShouldBe(100);
        session.Shown!.Parameters.Observations.ShouldBe(5);
    }

    [Fact]
    public void ReplicatesChange_Grows()
    {
        var session = Lab04Session.Open(En, "t=100");

        session.ApplyParameter(Lab04.ReplicatesId, 300).Transition.ShouldBe(Transition.Grow);
        session.ApplyParameter(Lab04.ReplicatesId, 150).Transition.ShouldBe(Transition.Grow);

        session.TakePendingTransition().ShouldBe(Transition.Grow);
        session.Shown!.Snapshot.Progress.ShouldBe(100);
        session.Playback.Progress.ShouldBe(100);
    }

    [Fact]
    public void Drag_AsksForNoTransition()
    {
        var session = Lab04Session.Open(En, "t=100");

        session.ApplyParameter(Lab04.ObservationsId, 5, drag: true).Transition.ShouldBe(Transition.None);
        session.ApplyParameter(Lab04.ReplicatesId, 300, drag: true).Transition.ShouldBe(Transition.None);
        session.ApplyParameter(Lab04.MuId, 2, drag: true).Transition.ShouldBe(Transition.None);
        session.ApplyParameter(Lab04.SigmaId, 2, drag: true).Transition.ShouldBe(Transition.None);
        session.ApplyParameter(Lab04.ConfidenceId, 0.9, drag: true).Transition.ShouldBe(Transition.None);

        session.TakePendingTransition().ShouldBe(Transition.None);
    }

    [Fact]
    public void SeedChange_CrossFadesAndKeepsProgress()
    {
        var session = Lab04Session.Open(En, "t=100");

        var seed = session.ApplySeed(FakeNewSeed(0x12345678));

        seed.Transition.ShouldBe(Transition.CrossFade);
        session.TakePendingTransition().ShouldBe(Transition.CrossFade);
        session.Seed.ShouldBe(new Seed(0x12345678));
        session.Playback.Progress.ShouldBe(100);
        session.Shown!.Snapshot.Progress.ShouldBe(100);
        session.Shown.Snapshot.RecentIntervals.ShouldBe(Fresh(session).RecentIntervals);
    }

    [Fact]
    public void ReplicatesChange_ClampsProgress()
    {
        var session = Lab04Session.Open(En, "t=200");

        session.ApplyParameter(Lab04.ReplicatesId, 100).Applied.ShouldBeTrue();

        session.Playback.Max.ShouldBe(100);
        session.Playback.Progress.ShouldBe(100);
        session.Playback.State.ShouldBe(PlaybackState.Completed);
        session.Shown!.Snapshot.Progress.ShouldBe(100);

        session.ApplyParameter(Lab04.ReplicatesId, 300).Applied.ShouldBeTrue();

        session.Playback.Max.ShouldBe(300);
        session.Playback.Progress.ShouldBe(100);
        session.Playback.State.ShouldBe(PlaybackState.Paused);
    }

    [Fact]
    public void Playback_OneX_AddsTenReplicatesPerSecond()
    {
        var session = Lab04Session.Open(En, null);
        session.Playback.Speed.ShouldBe(1);
        session.Playback.Play().ShouldBeTrue();

        var added = session.Advance(0);
        for (var timestampMs = 10.0; timestampMs <= 1_000; timestampMs += 10)
        {
            added += session.Advance(timestampMs);
        }

        Lab04Session.ReplicatesPerSecond.ShouldBe(10);
        added.ShouldBe(10);
        session.Playback.Progress.ShouldBe(10);
    }

    [Fact]
    public void Step_AddsOneReplicate()
    {
        var session = Lab04Session.Open(En, "n=5");
        session.Playback.Progress.ShouldBe(0);

        session.Playback.Step().ShouldBeTrue();

        var snapshot = session.Shown!.Snapshot;
        snapshot.Progress.ShouldBe(1);
        snapshot.Completed.ShouldBe(1);
        var fresh = new Lab04Run(session.Parameters, session.Seed);
        snapshot.RecentIntervals.ShouldHaveSingleItem().ShouldBe(fresh.Interval(0));
    }

    [Fact]
    public void Preset_SetsOnlyConfidenceKeepsSeedAndProgress()
    {
        var session = Lab04Session.Open(En, "s=0000abcd&mu=1&sigma=2&n=20&conf=0.9&method=z&reps=300&t=150");

        var change = session.ApplyPreset("conf-99");

        change.Transition.ShouldBe(Transition.Morph);
        session.Parameters.ShouldBe(new Lab04Parameters(1, 2, 20, 0.99, Lab04Method.NaiveZ, 300));
        session.Seed.ShouldBe(new Seed(0xabcd));
        session.Playback.Progress.ShouldBe(150);
    }

    [Fact]
    public void TryThis_End_SetsProgressToNewReplicates()
    {
        var session = Lab04Session.Open(En, "n=7&reps=100&t=10");

        session.ApplyTryThis("try-drag-confidence").Applied.ShouldBeTrue();

        session.Parameters.Observations.ShouldBe(10);
        session.Parameters.Replicates.ShouldBe(200);
        session.Playback.Max.ShouldBe(200);
        session.Playback.Progress.ShouldBe(200);
        session.Playback.State.ShouldBe(PlaybackState.Completed);
        session.Playback.State.ShouldNotBe(PlaybackState.Playing);
    }

    [Fact]
    public void TypedValue_OutOfRange_IsRefusedKeepingLastValid()
    {
        var session = Lab04Session.Open(En, "conf=0.9");

        var conf = session.ApplyTypedValue(Lab04.ConfidenceId, "1.5");
        var n = session.ApplyTypedValue(Lab04.ObservationsId, "1");
        var unparsed = session.ApplyTypedValue(Lab04.SigmaId, "abc");

        conf.Applied.ShouldBeFalse();
        conf.Message.ShouldBe(En.Lab.RangeMessage("1 − α", 0.5, 0.999));
        n.Applied.ShouldBeFalse();
        n.Message.ShouldBe(En.Lab.WholeNumberMessage("n", 2, 200));
        unparsed.Applied.ShouldBeFalse();
        unparsed.Message.ShouldBe(En.Lab.NumberMessage("σ", 0.1, 5));
        session.Parameters.Confidence.ShouldBe(0.9);
        session.Parameters.Observations.ShouldBe(10);
        session.Parameters.Sigma.ShouldBe(1);
        Should.Throw<ArgumentException>(() => session.ApplyTypedValue(Lab04.MethodId, "1"));
    }

    [Fact]
    public void ApplyTypedValue_NotANumber_RefusedWithNumberMessageNamingSymbol()
    {
        var session = Lab04Session.Open(En, null);
        var before = session.Parameters;

        var change = session.ApplyTypedValue(Lab04.ConfidenceId, "abc");

        change.Applied.ShouldBeFalse();
        change.Message.ShouldBe(En.Lab.NumberMessage("1 − α", 0.5, 0.999));
        session.Parameters.ShouldBe(before);
    }

    [Fact]
    public void WorkWarning_AboveLevel_IsShown()
    {
        var session = Lab04Session.Open(En, AboveLevel, workWarningLevel: Level);

        session.WorkTotal.ShouldBe(10L * 201);
        session.WorkTotal.ShouldBeGreaterThan(Level);
        session.ShowsWorkWarning.ShouldBeTrue();
        session.WorkWarning.ShouldBe(En.Lab04.WorkWarning(10, 201));
    }

    [Fact]
    public void WorkWarning_AtOrBelowLevel_IsHidden()
    {
        var atLevel = Lab04Session.Open(En, null, workWarningLevel: Level);
        var byDefault = Lab04Session.Open(En, null);

        atLevel.WorkTotal.ShouldBe(Level);
        atLevel.ShowsWorkWarning.ShouldBeFalse();
        atLevel.WorkWarning.ShouldBeNull();
        byDefault.WorkWarningLevel.ShouldBe(Lab04.WorkWarningLevel);
        byDefault.ShowsWorkWarning.ShouldBeFalse();
        byDefault.WorkWarning.ShouldBeNull();
    }

    [Fact]
    public void CanonicalQuery_IsLabLinkFormatOfCurrentState()
    {
        var session = Lab04Session.Open(En, "s=0badcafe&mu=1.5&n=20&method=z&t=10");

        session.CanonicalQuery.ShouldBe(LabLink.Format(Lab04.Definition, session.Values, session.Seed, 10));
        session.CanonicalQuery.ShouldBe("v=1&s=0badcafe&mu=1.5&n=20&method=z&t=10");
    }

    [Fact]
    public void ShareUrl_IsAbsoluteEstimationAndConfidenceIntervalsLink()
    {
        var session = Lab04Session.Open(En, "s=12345678&n=20&t=70");

        session.ShareUrl(BaseUri).ShouldBe(
            "https://quant.example/labs/estimation-and-confidence-intervals?v=1&s=12345678&n=20&t=70");
        session.ShareUrl("https://quant.example").ShouldBe(session.ShareUrl(BaseUri));
    }

    [Fact]
    public void ComputationError_SetsFailedAndKeepsLastSnapshot()
    {
        var computation = new WatchedComputation();
        var session = Lab04Session.Open(En, "t=50", computation);
        var last = session.Complete;
        computation.ThrowOnFill = true;

        session.ApplyParameter(Lab04.ObservationsId, 5);

        session.Complete.ShouldBeSameAs(last);
        session.Shown.ShouldBeSameAs(last);
        session.Playback.State.ShouldBe(PlaybackState.Failed);
        session.Playback.FailureReason.ShouldBe(Lab04Session.ComputationErrorReason);
        session.Playback.Progress.ShouldBe(50);
        session.IsPartial.ShouldBeTrue();
        session.LastError.ShouldBeOfType<InvalidOperationException>();
    }

    [Fact]
    public void ItemsPerReplicate_IsObservationsPlusOne()
    {
        var computation = new WatchedComputation();
        var session = Lab04Session.Open(En, "n=6&reps=300&t=300", computation);
        session.ItemsPerReplicate.ShouldBe(7);
        session.ApplySeed(FakeNewSeed(3));

        // 300 replicates x (6 + 1) = 2 100 items, below the hold cap: the plan's cap is the remaining items.
        session.Refresh(Policy(), 0).View.ShouldBe(FillView.Final);

        computation.FillRequests[^1].ShouldBe((300, 2_100));
        session.ApplyParameter(Lab04.ObservationsId, 20);
        session.ItemsPerReplicate.ShouldBe(21);
    }

    [Fact]
    public void Caps_PreviewAtLeastDefaultWork()
    {
        var defaults = Lab04Parameters.From(Lab04.Definition.Defaults());
        var defaultWork = defaults.Replicates * (defaults.Observations + 1);

        defaultWork.ShouldBe(2_200);
        Lab04Session.PreviewItemsPerFrame.ShouldBeGreaterThanOrEqualTo(defaultWork);
        Lab04Session.PreviewItemsPerFrame.ShouldBe(10_000);
    }

    [Fact]
    public void Caps_HoldAtLeastPlaybackAdvanceAtMaxObservations()
    {
        var maxObservations = (int)Lab04.Definition.Parameter(Lab04.ObservationsId).Max;
        var replicates = Playback.Speeds.Max() * Lab04Session.ReplicatesPerSecond * Playback.MaxFrameMs / 1000;
        var advance = replicates * (maxObservations + 1);

        replicates.ShouldBe(32);
        advance.ShouldBe(6_432);
        Lab04Session.HoldItemsPerFrame.ShouldBeGreaterThanOrEqualTo((int)advance);
        Lab04Session.HoldItemsPerFrame.ShouldBe(20_000);
        Lab04Session.RefillItemsPerFrame.ShouldBe(Lab04Session.HoldItemsPerFrame);
    }

    // The default computation, watched: every fill request, failures on demand, and an optional
    // limit on the replicates one fill adds, so a small run takes several frames to fill.
    internal sealed class WatchedComputation : ILab04Computation
    {
        private readonly Lab04RunComputation _inner = new();

        public bool ThrowOnFill { get; set; }

        public int? MaxReplicatesPerFill { get; set; }

        public int Retargets { get; private set; }

        public List<(int Target, int MaxItems)> FillRequests { get; } = [];

        public int Ready => _inner.Ready;

        public int Max => _inner.Max;

        public void Retarget(Lab04Parameters parameters, Seed seed)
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

            var limited = MaxReplicatesPerFill is { } most ? Math.Min(target, _inner.Ready + most) : target;
            return _inner.Fill(limited, maxItems);
        }

        public Lab04Snapshot Snapshot(int progress) => _inner.Snapshot(progress);

        public Lab04Snapshot Provisional(int progress) => _inner.Provisional(progress);

        public double RunningCoverage(int k) => _inner.RunningCoverage(k);

        public double RunningUnbiasedVariance(int k) => _inner.RunningUnbiasedVariance(k);

        public double RunningBiasedVariance(int k) => _inner.RunningBiasedVariance(k);
    }
}
