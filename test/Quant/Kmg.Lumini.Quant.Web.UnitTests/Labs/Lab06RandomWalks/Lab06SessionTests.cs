using System.Buffers.Binary;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// A LAB06 session (spec Q-022, task 4): the fill with M items per step (R2), the previewed p drag
// over held axes with the AfterMove release (rule 1, DEC-141), holds, the product stop and refusal
// (R4), the bounded fill before live through the level seam (DEC-54), transitions, the work
// warning, query and Share. Sizes stay small (K <= 300, M <= 50) or the defaults; the above-level
// state is reached through an injected level, or by sizes that are never computed.
public class Lab06SessionTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const string BaseUri = "https://quant.example/";

    // The injected level: K x M = 40 x 50 sits exactly at it; K 41 is above.
    private const int Level = 2_000;
    private const string AtLevel = "steps=40&paths=50";
    private const string AboveLevel = "steps=41&paths=50&t=41";

    // A small complete run.
    private const string Small = "steps=300&paths=50&t=300";

    // Small caps for the tests that need several frames at small sizes: a preview of 10 steps of
    // 50 paths, a hold of 20 steps, a refill of 40 steps.
    private static FillPolicy SmallPolicy() => new(500, 1_000, 2_000);

    private static Seed FakeNewSeed(uint value) =>
        Seed.New(bytes => BinaryPrimitives.WriteUInt32LittleEndian(bytes, value));

    private static FillPolicy Policy() =>
        new(Lab06Session.PreviewItemsPerFrame, Lab06Session.HoldItemsPerFrame, Lab06Session.RefillItemsPerFrame);

    // Frames 16 ms apart until the result is final (at most limit frames); returns the last.
    private static LabFrameFill FramesUntilFinal(Lab06Session session, FillPolicy policy, ref double timestampMs, int limit = 200)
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
    private static Lab06Snapshot Fresh(Lab06Session session) =>
        new Lab06Run(session.Parameters, session.Seed).Snapshot(session.Playback.Progress);

    private static void ShouldEqualEstimate(Estimate shown, Estimate fresh)
    {
        shown.IsDefined.ShouldBe(fresh.IsDefined);
        shown.Reason.ShouldBe(fresh.Reason);
        if (fresh.IsDefined)
        {
            shown.Value.ShouldBe(fresh.Value);
        }
    }

    private static void ShouldEqualFresh(Lab06Snapshot shown, Lab06Snapshot fresh)
    {
        shown.Progress.ShouldBe(fresh.Progress);
        shown.Prefix.ShouldBe(fresh.Prefix);
        shown.Paths.ShouldBe(fresh.Paths);
        ShouldEqualEstimate(shown.Mean, fresh.Mean);
        ShouldEqualEstimate(shown.Variance, fresh.Variance);
        shown.PositiveCount.ShouldBe(fresh.PositiveCount);
        shown.Positions.Counts.ToArray().ShouldBe(fresh.Positions.Counts.ToArray());
        shown.Positions.Below.ShouldBe(fresh.Positions.Below);
        shown.Positions.Above.ShouldBe(fresh.Positions.Above);
        shown.PositionMasses.ToArray().ShouldBe(fresh.PositionMasses.ToArray());
        shown.TimeAboveCounts.ToArray().ShouldBe(fresh.TimeAboveCounts.ToArray());
        shown.Theory.ShouldBe(fresh.Theory);
    }

    [Fact]
    public void FromLink_OpensParsedState()
    {
        var link = LabLink.Parse(Lab06.Definition, "v=1&s=0000abcd&p=0.6&steps=200&paths=30&t=120");

        var session = Lab06Session.FromLink(En, link);

        session.Parameters.ShouldBe(new Lab06Parameters(0.6, 200, 30));
        session.Seed.ShouldBe(new Seed(0xabcd));
        session.Playback.Progress.ShouldBe(120);
        session.Playback.Max.ShouldBe(200);
        session.Playback.State.ShouldBe(PlaybackState.Paused);
        session.WorkWarningLevel.ShouldBe(Lab06.WorkWarningLevel);
        session.HasResult.ShouldBeTrue();
        session.Shown!.Snapshot.Progress.ShouldBe(120);
        session.Shown.Snapshot.Prefix.ShouldBe(120);
        session.Shown.Snapshot.Paths.ShouldBe(30);
        session.Shown.Parameters.ShouldBe(session.Parameters);
        session.HeldAxes.ShouldBeNull();
        session.Notices.ShouldBeEmpty();
    }

    [Fact]
    public void FromLink_InvalidKey_OpensDefaultWithNotice()
    {
        var link = LabLink.Parse(Lab06.Definition, "p=2&steps=50&paths=20&t=10");

        var session = Lab06Session.FromLink(En, link);

        session.Parameters.UpProbability.ShouldBe(0.5);
        session.Parameters.Steps.ShouldBe(50);
        session.Parameters.Paths.ShouldBe(20);
        session.Playback.Progress.ShouldBe(10);
        session.Notices.ShouldBe(Lab06LinkNotices.For(link, En.Lab, En.Lab06));
        var notice = session.Notices.ShouldHaveSingleItem();
        notice.Kind.ShouldBe(LabNoticeKind.Rejected);
        notice.Text.ShouldContain("Up-probability p");
    }

    [Fact]
    public void FromLink_OverProductLimit_DropsPathsWithNotice()
    {
        // K x M = 10 000 x 1 000 is over 5 000 000: paths is dropped to its default, 200 (DEC-151;
        // above the level, so nothing is computed).
        var link = LabLink.Parse(Lab06.Definition, "steps=10000&paths=1000&t=10000");

        var session = Lab06Session.FromLink(En, link);

        session.Parameters.Steps.ShouldBe(10_000);
        session.Parameters.Paths.ShouldBe(200);
        session.Playback.Max.ShouldBe(10_000);
        session.Playback.Progress.ShouldBe(10_000);
        session.HasResult.ShouldBeFalse();
        session.Notices.ShouldBe(Lab06LinkNotices.For(link, En.Lab, En.Lab06));
        var notice = session.Notices.ShouldHaveSingleItem();
        notice.Kind.ShouldBe(LabNoticeKind.Rejected);
        notice.Text.ShouldContain("Paths M");
    }

    [Fact]
    public void FromLink_StepsAloneAtTheMaximum_IsKeptWithoutNotice()
    {
        // 10 000 x the default 200 = 2 000 000, under the limit since DEC-151 (Q-022 *Open questions*
        // 13); above the level, so nothing is computed.
        var link = LabLink.Parse(Lab06.Definition, "steps=10000");

        var session = Lab06Session.FromLink(En, link);

        session.Parameters.Steps.ShouldBe(10_000);
        session.Parameters.Paths.ShouldBe(200);
        session.WorkTotal.ShouldBe(2_000_000);
        session.Notices.ShouldBeEmpty();
        session.HasResult.ShouldBeFalse();
    }

    [Fact]
    public void Open_AtOrBelowLevel_FillsSynchronously()
    {
        var computation = new WatchedComputation();

        var session = Lab06Session.Open(En, AtLevel + "&t=40", computation, Level);

        session.WorkTotal.ShouldBe(Level);
        session.WorkWarningLevel.ShouldBe(Level);
        session.IsLive.ShouldBeFalse();
        computation.Ready.ShouldBe(40);
        computation.Max.ShouldBe(40);
        computation.FillRequests.ShouldBe([(40, int.MaxValue)]);
        session.HasResult.ShouldBeTrue();
        session.DrawState.ShouldBe(LabDrawState.Result);
        session.DrawPendingReason.ShouldBeNull();
        session.Complete!.Snapshot.Progress.ShouldBe(40);
        session.Shown.ShouldBeSameAs(session.Complete);
    }

    [Fact]
    public void Open_AboveLevel_DoesNotFillSynchronously()
    {
        var computation = new WatchedComputation();

        var session = Lab06Session.Open(En, AboveLevel, computation, Level);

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
        session.Theory.ShouldBe(Lab06Theory.For(session.Parameters));
    }

    [Fact]
    public void Reopen_AboveLevel_DoesNotFillSynchronously()
    {
        var computation = new WatchedComputation();
        var session = Lab06Session.Open(En, AtLevel, computation, Level);
        session.HasResult.ShouldBeTrue();
        var fills = computation.FillRequests.Count;

        session.Reopen(AboveLevel).ShouldBeTrue();

        session.HasResult.ShouldBeFalse();
        session.Shown.ShouldBeNull();
        session.Complete.ShouldBeNull();
        session.DrawState.ShouldBe(LabDrawState.NotComputed);
        computation.FillRequests.Count.ShouldBe(fills);
        session.Parameters.Steps.ShouldBe(41);
    }

    [Fact]
    public void Reopen_KeepsInjectedLevel()
    {
        var session = Lab06Session.Open(En, AtLevel, workWarningLevel: Level);
        session.ShowsWorkWarning.ShouldBeFalse();
        session.HasResult.ShouldBeTrue();

        session.Reopen(AboveLevel).ShouldBeTrue();

        session.WorkWarningLevel.ShouldBe(Level);
        session.ShowsWorkWarning.ShouldBeTrue();
        session.HasResult.ShouldBeFalse();
        session.DrawState.ShouldBe(LabDrawState.NotComputed);
    }

    [Fact]
    public void HasResult_FalseUntilFirstCompleteFrame()
    {
        // 5 steps a fill: the first result takes several frames.
        var session = Lab06Session.Open(En, AboveLevel, new WatchedComputation { MaxStepsPerFill = 5 }, Level);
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
        session.Shown!.Snapshot.Progress.ShouldBe(41);

        // The first complete frame is drawn with no morph: the seed's cross-fade was dropped.
        session.TakePendingTransition().ShouldBe(Transition.None);
    }

    [Fact]
    public void AboveLevel_FirstLiveComputationFails_SetsFailedAndKeepsPrerenderState()
    {
        var computation = new WatchedComputation { ThrowOnFill = true };
        var session = Lab06Session.Open(En, AboveLevel, computation, Level);

        var fill = Should.NotThrow(() => session.Refresh(Policy(), 0));
        var again = session.Refresh(Policy(), 16);

        fill.Failed.ShouldBeTrue();
        again.Failed.ShouldBeTrue();
        session.Playback.State.ShouldBe(PlaybackState.Failed);
        session.Playback.FailureReason.ShouldBe(Lab06Session.ComputationErrorReason);
        session.HasResult.ShouldBeFalse();
        session.Shown.ShouldBeNull();
        session.IsPartial.ShouldBeFalse();
        session.DrawState.ShouldBe(LabDrawState.NotComputed);
        session.DrawPendingReason.ShouldBe(En.Lab.AboveLevelReason);
        session.LastError.ShouldBeOfType<InvalidOperationException>();
    }

    [Fact]
    public void PDrag_IsContinuousPreviewsAndHoldsTheDragStartAxes()
    {
        // The defaults, K 500 and M 200 (DEC-151): a p frame previews 10 000 / 200 = 50 steps (rule 1).
        var session = Lab06Session.Open(En, "t=500");
        var policy = Policy();
        session.Refresh(policy, 0).View.ShouldBe(FillView.Final);
        var start = Lab06ChartModel.AxesFor(session.Parameters);
        var timestampMs = 0.0;

        foreach (var p in new[] { 0.55, 0.6, 0.45 })
        {
            session.ApplyParameter(Lab06.UpProbabilityId, p, drag: true).Transition.ShouldBe(Transition.None);

            session.IsContinuousMove.ShouldBeTrue();
            session.Change.ShouldBe(FillChange.Continuous);
            session.HeldAxes.ShouldBe(start);
            Lab06ChartModel.AxesFor(session.Parameters).ShouldNotBe(start);

            // Every input replays every walk: the ready prefix restarts and the frame previews.
            var fill = session.Refresh(policy, timestampMs += 16);
            fill.View.ShouldBe(FillView.Provisional);
            fill.ShownChanged.ShouldBeTrue();
            session.IsProvisional.ShouldBeTrue();
            session.Prefix.ShouldBe(Lab06Session.PreviewItemsPerFrame / 200);
            session.Prefix.ShouldBe(50);
            session.Shown!.Parameters.UpProbability.ShouldBe(p);
            session.Shown.Snapshot.Progress.ShouldBe(500);

            // The preview is drawn: the next frame fills nothing until the next input.
            session.Refresh(policy, timestampMs += 16).View.ShouldBe(FillView.Provisional);
            session.Prefix.ShouldBe(50);
        }

        session.DragEnd().ShouldBeTrue();

        session.HeldAxes.ShouldBeNull();
    }

    [Fact]
    public void PDrag_WhileFilling_IsProvisionalUntilFilled()
    {
        var session = Lab06Session.Open(En, Small);
        var policy = SmallPolicy();
        session.Refresh(policy, 0).View.ShouldBe(FillView.Final);

        session.ApplyParameter(Lab06.UpProbabilityId, 0.7, drag: true);
        var fill = session.Refresh(policy, 16);

        fill.View.ShouldBe(FillView.Provisional);
        session.IsProvisional.ShouldBeTrue();
        session.Prefix.ShouldBe(10);
        session.Shown!.Parameters.UpProbability.ShouldBe(0.7);
        session.Shown.Snapshot.Progress.ShouldBe(300);

        session.DragEnd();
        var timestampMs = 16.0;
        FramesUntilFinal(session, policy, ref timestampMs).View.ShouldBe(FillView.Final);

        session.IsProvisional.ShouldBeFalse();
        session.Shown!.Parameters.UpProbability.ShouldBe(0.7);
        ShouldEqualFresh(session.Shown.Snapshot, Fresh(session));
    }

    [Fact]
    public void PDragEnd_FromCompleteWithoutGrowth_IsAfterMove()
    {
        var computation = new WatchedComputation();
        var session = Lab06Session.Open(En, Small, computation);
        var policy = SmallPolicy();
        session.Refresh(policy, 0).View.ShouldBe(FillView.Final);
        session.ApplyParameter(Lab06.UpProbabilityId, 0.6, drag: true);
        session.Refresh(policy, 16);

        session.DragEnd().ShouldBeTrue();
        session.Change.ShouldBe(FillChange.AfterMove);
        session.Refresh(policy, 32);

        // The refill cap, 2 000 items: 40 steps of 50 paths.
        computation.FillRequests[^1].MaxItems.ShouldBe(2_000);
        var timestampMs = 32.0;
        FramesUntilFinal(session, policy, ref timestampMs).View.ShouldBe(FillView.Final);
        session.Change.ShouldBe(FillChange.Discrete);
        ShouldEqualFresh(session.Shown!.Snapshot, Fresh(session));
    }

    [Fact]
    public void PDragEnd_AfterStepsGrew_IsDiscrete()
    {
        var computation = new WatchedComputation();
        var session = Lab06Session.Open(En, Small, computation);
        var policy = SmallPolicy();
        session.Refresh(policy, 0).View.ShouldBe(FillView.Final);
        session.ApplyParameter(Lab06.UpProbabilityId, 0.6, drag: true);
        session.Refresh(policy, 16);
        session.ApplyParameter(Lab06.StepsId, 400, drag: true);
        session.IsContinuousMove.ShouldBeTrue();

        session.DragEnd().ShouldBeTrue();
        session.Change.ShouldBe(FillChange.Discrete);
        session.Refresh(policy, 32);

        // The hold cap, 1 000 items, not the refill cap.
        computation.FillRequests[^1].MaxItems.ShouldBe(1_000);
    }

    [Fact]
    public void PDragEnd_AsksForMorphWhenAxisMoved()
    {
        var session = Lab06Session.Open(En, Small);
        session.ApplyParameter(Lab06.UpProbabilityId, 0.6, drag: true);
        session.HeldAxes.ShouldNotBeNull();
        session.TakePendingTransition().ShouldBe(Transition.None);

        session.SliderKeyEnd().ShouldBeTrue();

        session.HeldAxes.ShouldBeNull();
        session.TakePendingTransition().ShouldBe(Transition.Morph);

        // A drag that ends where it began has no axes to morph to.
        var back = Lab06Session.Open(En, Small);
        back.ApplyParameter(Lab06.UpProbabilityId, 0.7, drag: true);
        back.ApplyParameter(Lab06.UpProbabilityId, 0.5, drag: true);
        back.DragEnd().ShouldBeTrue();
        back.HeldAxes.ShouldBeNull();
        back.TakePendingTransition().ShouldBe(Transition.None);

        // A K or M drag holds no axes.
        var sizes = Lab06Session.Open(En, Small);
        sizes.ApplyParameter(Lab06.StepsId, 200, drag: true);
        sizes.ApplyParameter(Lab06.PathsId, 20, drag: true);
        sizes.HeldAxes.ShouldBeNull();
        sizes.DragEnd().ShouldBeFalse();
        sizes.TakePendingTransition().ShouldBe(Transition.None);
    }

    [Fact]
    public void Reopen_ClearsHeldAxes()
    {
        var session = Lab06Session.Open(En, Small);
        session.ApplyParameter(Lab06.UpProbabilityId, 0.6, drag: true);
        session.HeldAxes.ShouldNotBeNull();

        session.Reopen("p=0.6&steps=200&paths=20").ShouldBeTrue();

        session.HeldAxes.ShouldBeNull();
        session.Change.ShouldBe(FillChange.Discrete);
    }

    [Fact]
    public void StepsDrag_Holds_UpdatesPerReadyRung()
    {
        var computation = new WatchedComputation();
        var session = Lab06Session.Open(En, "steps=100&paths=50&t=100", computation);
        var policy = SmallPolicy();
        session.Refresh(policy, 0).View.ShouldBe(FillView.Final);
        var before = session.Shown;
        var timestampMs = 0.0;

        foreach (var k in new[] { 200, 300 })
        {
            var change = session.ApplyParameter(Lab06.StepsId, k, drag: true);
            session.Playback.Seek(k);

            change.Transition.ShouldBe(Transition.None);
            session.IsContinuousMove.ShouldBeFalse();
            session.Change.ShouldBe(FillChange.Held);
            session.HeldAxes.ShouldBeNull();
            var fill = session.Refresh(policy, timestampMs += 16);
            fill.View.ShouldBe(FillView.Hold);
            session.Shown.ShouldBeSameAs(before);

            // The rung is drawn once it is ready, while the drag goes on.
            FramesUntilFinal(session, policy, ref timestampMs).View.ShouldBe(FillView.Final);
            session.Change.ShouldBe(FillChange.Held);
            session.Shown!.Parameters.Steps.ShouldBe(k);
            session.Shown.Snapshot.Progress.ShouldBe(k);
            ShouldEqualFresh(session.Shown.Snapshot, Fresh(session));
            before = session.Shown;
        }

        // M items per step (R2): a hold frame fills 20 steps of 50 paths.
        computation.FillRequests.Skip(1).ShouldAllBe(request => request.MaxItems <= 1_000);
        session.DragEnd().ShouldBeFalse();
        session.Change.ShouldBe(FillChange.Discrete);
    }

    [Fact]
    public void PathsDrag_Holds()
    {
        var session = Lab06Session.Open(En, "steps=100&paths=10&t=100");
        var policy = SmallPolicy();
        session.Refresh(policy, 0).View.ShouldBe(FillView.Final);
        var before = session.Shown!;

        var change = session.ApplyParameter(Lab06.PathsId, 50, drag: true);

        change.Transition.ShouldBe(Transition.None);
        session.IsContinuousMove.ShouldBeFalse();
        session.Change.ShouldBe(FillChange.Held);
        session.HeldAxes.ShouldBeNull();
        session.Refresh(policy, 16).View.ShouldBe(FillView.Hold);
        session.Shown.ShouldBeSameAs(before);

        var timestampMs = 16.0;
        FramesUntilFinal(session, policy, ref timestampMs).View.ShouldBe(FillView.Final);
        session.Shown!.Snapshot.Progress.ShouldBe(100);
        session.Shown.Snapshot.Paths.ShouldBe(50);
        ShouldEqualFresh(session.Shown.Snapshot, Fresh(session));
    }

    [Fact]
    public void StepsChange_CrossFades()
    {
        var session = Lab06Session.Open(En, "steps=200&paths=20&t=100");

        session.ApplyParameter(Lab06.StepsId, 300).Transition.ShouldBe(Transition.CrossFade);

        session.TakePendingTransition().ShouldBe(Transition.CrossFade);
        session.Playback.Progress.ShouldBe(100);
        session.Shown!.Parameters.Steps.ShouldBe(300);
    }

    [Fact]
    public void PathsChange_Grows()
    {
        var session = Lab06Session.Open(En, "steps=200&paths=20&t=100");

        session.ApplyParameter(Lab06.PathsId, 50).Transition.ShouldBe(Transition.Grow);
        session.ApplyParameter(Lab06.PathsId, 10).Transition.ShouldBe(Transition.Grow);

        session.TakePendingTransition().ShouldBe(Transition.Grow);
        session.Shown!.Snapshot.Paths.ShouldBe(10);
        session.Playback.Progress.ShouldBe(100);

        // p morphs.
        session.ApplyParameter(Lab06.UpProbabilityId, 0.3).Transition.ShouldBe(Transition.Morph);
    }

    [Fact]
    public void Drag_AsksForNoTransition()
    {
        var session = Lab06Session.Open(En, "steps=200&paths=20&t=100");

        session.ApplyParameter(Lab06.StepsId, 100, drag: true).Transition.ShouldBe(Transition.None);
        session.ApplyParameter(Lab06.PathsId, 30, drag: true).Transition.ShouldBe(Transition.None);
        session.ApplyParameter(Lab06.UpProbabilityId, 0.6, drag: true).Transition.ShouldBe(Transition.None);

        session.TakePendingTransition().ShouldBe(Transition.None);
    }

    [Fact]
    public void SeedChange_CrossFadesAndKeepsProgress()
    {
        var session = Lab06Session.Open(En, "steps=200&paths=20&t=100");

        var seed = session.ApplySeed(FakeNewSeed(0x12345678));

        seed.Transition.ShouldBe(Transition.CrossFade);
        session.TakePendingTransition().ShouldBe(Transition.CrossFade);
        session.Seed.ShouldBe(new Seed(0x12345678));
        session.Playback.Progress.ShouldBe(100);
        session.Shown!.Snapshot.Progress.ShouldBe(100);
        ShouldEqualFresh(session.Shown.Snapshot, Fresh(session));
    }

    [Fact]
    public void StepsChange_ClampsProgress()
    {
        var session = Lab06Session.Open(En, "steps=200&paths=20&t=200");

        session.ApplyParameter(Lab06.StepsId, 100).Applied.ShouldBeTrue();

        session.Playback.Max.ShouldBe(100);
        session.Playback.Progress.ShouldBe(100);
        session.Playback.State.ShouldBe(PlaybackState.Completed);
        session.Shown!.Snapshot.Progress.ShouldBe(100);

        session.ApplyParameter(Lab06.StepsId, 300).Applied.ShouldBeTrue();

        session.Playback.Max.ShouldBe(300);
        session.Playback.Progress.ShouldBe(100);
        session.Playback.State.ShouldBe(PlaybackState.Paused);
    }

    [Fact]
    public void Playback_OneX_AddsTwentyFiveStepsPerSecond()
    {
        var session = Lab06Session.Open(En, "steps=100&paths=10");
        session.Playback.Speed.ShouldBe(1);
        session.Playback.Play().ShouldBeTrue();

        var added = session.Advance(0);
        for (var timestampMs = 10.0; timestampMs <= 1_000; timestampMs += 10)
        {
            added += session.Advance(timestampMs);
        }

        Lab06Session.StepsPerSecond.ShouldBe(25);
        added.ShouldBe(25);
        session.Playback.Progress.ShouldBe(25);
    }

    [Fact]
    public void Step_AddsOneStep()
    {
        var session = Lab06Session.Open(En, "steps=50&paths=10");
        session.Playback.Progress.ShouldBe(0);

        session.Playback.Step().ShouldBeTrue();

        var snapshot = session.Shown!.Snapshot;
        snapshot.Progress.ShouldBe(1);
        snapshot.Prefix.ShouldBe(1);
        var fresh = new Lab06Run(session.Parameters, session.Seed);
        var above = Enumerable.Range(0, 10).Count(j => fresh.Position(j, 1) > 0);
        snapshot.PositiveCount.ShouldBe(above);
        snapshot.Mean.Value.ShouldBe(Enumerable.Range(0, 10).Sum(j => fresh.Position(j, 1)) / 10.0);
    }

    [Fact]
    public void Preset_SetsPOnlyKeepsSizesSeedAndProgress()
    {
        var session = Lab06Session.Open(En, "s=0000abcd&p=0.3&steps=200&paths=30&t=150");

        var change = session.ApplyPreset("strong-drift");

        change.Transition.ShouldBe(Transition.Morph);
        session.Parameters.ShouldBe(new Lab06Parameters(0.75, 200, 30));
        session.Seed.ShouldBe(new Seed(0xabcd));
        session.Playback.Progress.ShouldBe(150);
    }

    [Fact]
    public void TryThis_End_SetsProgressToNewSteps()
    {
        var session = Lab06Session.Open(En, "steps=100&paths=20&t=10");

        session.ApplyTryThis("try-one-vs-crowd").Applied.ShouldBeTrue();

        session.Parameters.ShouldBe(new Lab06Parameters(0.5, 500, 1));
        session.Playback.Max.ShouldBe(500);
        session.Playback.Progress.ShouldBe(500);
        session.Playback.State.ShouldBe(PlaybackState.Completed);
        session.Playback.State.ShouldNotBe(PlaybackState.Playing);
    }

    [Fact]
    public void TypedValue_OutOfRange_IsRefusedKeepingLastValid()
    {
        var session = Lab06Session.Open(En, "p=0.4&steps=100&paths=20");

        var p = session.ApplyTypedValue(Lab06.UpProbabilityId, "1.5");
        var steps = session.ApplyTypedValue(Lab06.StepsId, "0");
        var paths = session.ApplyTypedValue(Lab06.PathsId, "2.5");
        var unparsed = session.ApplyTypedValue(Lab06.UpProbabilityId, "abc");

        p.Applied.ShouldBeFalse();
        p.Message.ShouldBe(En.Lab.RangeMessage("p", 0, 1));
        steps.Applied.ShouldBeFalse();
        steps.Message.ShouldBe(En.Lab.WholeNumberMessage("K", 1, 10_000));
        paths.Applied.ShouldBeFalse();
        paths.Message.ShouldBe(En.Lab.WholeNumberMessage("M", 1, 5_000));
        unparsed.Applied.ShouldBeFalse();
        unparsed.Message.ShouldBe(En.Lab.NumberMessage("p", 0, 1));
        session.Parameters.ShouldBe(new Lab06Parameters(0.4, 100, 20));
    }

    [Fact]
    public void TypedValue_CommaDecimal_IsRefusedWithCommaMessage()
    {
        var session = Lab06Session.Open(En, "p=0.4&steps=100&paths=20");

        var p = session.ApplyTypedValue(Lab06.UpProbabilityId, "0,5");

        p.Applied.ShouldBeFalse();
        p.Message.ShouldBe(En.Lab.CommaDecimalMessage);
        session.Parameters.ShouldBe(new Lab06Parameters(0.4, 100, 20));
    }

    [Fact]
    public void ProductLimit_TypedValueRefusedWithProductLimitMessage()
    {
        // Above the level throughout and never read, so nothing is computed.
        var session = Lab06Session.Open(En, "steps=10000");

        var paths = session.ApplyTypedValue(Lab06.PathsId, "501");

        paths.Applied.ShouldBeFalse();
        paths.Message.ShouldBe(En.Lab06.ProductLimitMessage(Lab06.PathsId, 10_000, 500));
        session.Parameters.Paths.ShouldBe(200);

        session.ApplyTypedValue(Lab06.StepsId, "1000").Applied.ShouldBeTrue();
        session.ApplyTypedValue(Lab06.PathsId, "5000").Applied.ShouldBeTrue();
        var steps = session.ApplyTypedValue(Lab06.StepsId, "1001");

        steps.Applied.ShouldBeFalse();
        steps.Message.ShouldBe(En.Lab06.ProductLimitMessage(Lab06.StepsId, 5_000, 1_000));
        session.Parameters.Steps.ShouldBe(1_000);
        session.Parameters.Paths.ShouldBe(5_000);
    }

    [Fact]
    public void StopAt_StepsAndPaths_StopAtEffectiveMax()
    {
        // K 10 000, M 500 sits at the product limit and above the level: nothing is computed.
        var session = Lab06Session.Open(En, "steps=10000");

        session.EffectiveMax(Lab06.StepsId).ShouldBe(10_000);
        session.EffectiveMax(Lab06.PathsId).ShouldBe(500);

        // A drag or key move stops at it with the boundary cue, End included.
        session.StopAt(Lab06.PathsId, 100, 5_000).ShouldBe(new ControlStop(500, true));
        var end = Lab06Controls.NextValue(Lab06.PathsId, 100, "End")!.Value;
        session.StopAt(Lab06.PathsId, 100, end).ShouldBe(new ControlStop(500, true));
        session.StopAt(Lab06.PathsId, 100, 300).ShouldBe(new ControlStop(300, false));

        // At M 600 the K stop is the largest rung at or below 8 333: 8 000.
        session.ApplyParameter(Lab06.StepsId, 8_000).Applied.ShouldBeTrue();
        session.ApplyParameter(Lab06.PathsId, 600).Applied.ShouldBeTrue();

        session.EffectiveMax(Lab06.StepsId).ShouldBe(8_333);
        session.StopAt(Lab06.StepsId, 5_000, 10_000).ShouldBe(new ControlStop(8_000, true));

        // p, outside the product limit, moves unchanged.
        session.StopAt(Lab06.UpProbabilityId, 0.5, 1).ShouldBe(new ControlStop(1, false));
    }

    [Fact]
    public void WorkWarning_AboveLevel_IsShown()
    {
        var session = Lab06Session.Open(En, AboveLevel, workWarningLevel: Level);

        session.WorkTotal.ShouldBe(41L * 50);
        session.WorkTotal.ShouldBeGreaterThan(Level);
        session.ShowsWorkWarning.ShouldBeTrue();
        session.WorkWarning.ShouldBe(En.Lab06.WorkWarning(41, 50));
    }

    [Fact]
    public void WorkWarning_AtOrBelowLevel_IsHidden()
    {
        var atLevel = Lab06Session.Open(En, AtLevel, workWarningLevel: Level);
        var byDefault = Lab06Session.Open(En, null);

        atLevel.WorkTotal.ShouldBe(Level);
        atLevel.ShowsWorkWarning.ShouldBeFalse();
        atLevel.WorkWarning.ShouldBeNull();
        byDefault.WorkWarningLevel.ShouldBe(Lab06.WorkWarningLevel);
        byDefault.ShowsWorkWarning.ShouldBeFalse();
        byDefault.WorkWarning.ShouldBeNull();
    }

    [Fact]
    public void CanonicalQuery_IsLabLinkFormatOfCurrentState()
    {
        var session = Lab06Session.Open(En, "s=0badcafe&p=0.55&steps=200&paths=20&t=10");

        session.CanonicalQuery.ShouldBe(LabLink.Format(Lab06.Definition, session.Values, session.Seed, 10));
        session.CanonicalQuery.ShouldBe("v=1&s=0badcafe&p=0.55&steps=200&paths=20&t=10");
    }

    [Fact]
    public void ShareUrl_IsAbsoluteRandomWalksLink()
    {
        var session = Lab06Session.Open(En, "s=12345678&steps=200&paths=20&t=70");

        session.ShareUrl(BaseUri).ShouldBe(
            "https://quant.example/labs/random-walks?v=1&s=12345678&steps=200&paths=20&t=70");
        session.ShareUrl("https://quant.example").ShouldBe(session.ShareUrl(BaseUri));
    }

    [Fact]
    public void ComputationError_SetsFailedAndKeepsLastSnapshot()
    {
        var computation = new WatchedComputation();
        var session = Lab06Session.Open(En, "steps=100&paths=20&t=50", computation);
        var last = session.Complete;
        computation.ThrowOnFill = true;

        session.ApplyParameter(Lab06.UpProbabilityId, 0.3);

        session.Complete.ShouldBeSameAs(last);
        session.Shown.ShouldBeSameAs(last);
        session.Playback.State.ShouldBe(PlaybackState.Failed);
        session.Playback.FailureReason.ShouldBe(Lab06Session.ComputationErrorReason);
        session.Playback.Progress.ShouldBe(50);
        session.IsPartial.ShouldBeTrue();
        session.LastError.ShouldBeOfType<InvalidOperationException>();
    }

    [Fact]
    public void ItemsPerUnit_IsPaths()
    {
        var computation = new WatchedComputation();
        var session = Lab06Session.Open(En, "steps=100&paths=30&t=100", computation);
        session.ApplySeed(FakeNewSeed(3));

        // 100 steps x 30 paths = 3 000 items, below the hold cap: the plan's cap is the remaining items.
        session.Refresh(Policy(), 0).View.ShouldBe(FillView.Final);

        computation.FillRequests[^1].ShouldBe((100, 3_000));

        session.ApplyParameter(Lab06.PathsId, 50);
        session.ApplySeed(FakeNewSeed(4));
        session.Refresh(Policy(), 16).View.ShouldBe(FillView.Final);

        computation.FillRequests[^1].ShouldBe((100, 5_000));
    }

    [Fact]
    public void Caps_PreviewAtLeastOneStepOfMaxPaths()
    {
        var maxPaths = (int)Lab06.Definition.Parameter(Lab06.PathsId).Max;

        maxPaths.ShouldBe(5_000);
        Lab06Session.PreviewItemsPerFrame.ShouldBeGreaterThanOrEqualTo(maxPaths);
        Lab06Session.PreviewItemsPerFrame.ShouldBe(10_000);
    }

    [Fact]
    public void Caps_HoldAtLeastPlaybackAdvanceAtDefaultPaths()
    {
        var defaults = Lab06Parameters.From(Lab06.Definition.Defaults());
        var steps = Playback.Speeds.Max() * Lab06Session.StepsPerSecond * Playback.MaxFrameMs / 1000;
        var advance = steps * defaults.Paths;

        // At the default M 200 (DEC-151) the 64x advance is 16 000; the cap stays 40 000 (M 500's advance).
        steps.ShouldBe(80);
        advance.ShouldBe(16_000);
        Lab06Session.HoldItemsPerFrame.ShouldBeGreaterThanOrEqualTo((int)advance);
        Lab06Session.HoldItemsPerFrame.ShouldBe(40_000);
        Lab06Session.RefillItemsPerFrame.ShouldBe(Lab06Session.HoldItemsPerFrame);
    }

    // The default computation, watched: every fill request, failures on demand, and an optional
    // limit on the steps one fill adds, so a small run takes several frames to fill.
    internal sealed class WatchedComputation : ILab06Computation
    {
        private readonly Lab06RunComputation _inner = new();

        public bool ThrowOnFill { get; set; }

        public int? MaxStepsPerFill { get; set; }

        public int Retargets { get; private set; }

        public List<(int Target, int MaxItems)> FillRequests { get; } = [];

        public int Ready => _inner.Ready;

        public int Max => _inner.Max;

        public void Retarget(Lab06Parameters parameters, Seed seed)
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

            var limited = MaxStepsPerFill is { } most ? Math.Min(target, _inner.Ready + most) : target;
            return _inner.Fill(limited, maxItems);
        }

        public Lab06Snapshot Snapshot(int progress) => _inner.Snapshot(progress);

        public Lab06Snapshot Provisional(int progress) => _inner.Provisional(progress);

        public int Position(int path, int step) => _inner.Position(path, step);
    }
}
