using System.Buffers.Binary;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// A LAB07 session (spec Q-024, task 5): the fill with R items per point (R2), the estimator switch
// that fills nothing, the held n and reps drags, the held convergence axis (DEC-166), the product
// stop and refusal (R5), the bounded fill before live through the level seam (DEC-54),
// transitions, the work warning, query and Share. Sizes stay small (N <= 2 000, R <= 20); the
// above-level state is reached through an injected level, or by sizes that are never computed.
public class Lab07SessionTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const string BaseUri = "https://quant.example/";

    // The injected level: N x R = 400 x 5 sits exactly at it; N 401 is above.
    private const int Level = 2_000;
    private const string AtLevel = "n=400&reps=5";
    private const string AboveLevel = "n=401&reps=5&t=401";

    // A small complete run.
    private const string Small = "n=1000&reps=5&t=1000";

    // Small caps for the tests that need several frames at small sizes: a hold of 200 points of
    // 5 replicates.
    private static FillPolicy SmallPolicy() => new(500, 1_000, 1_000);

    private static Seed FakeNewSeed(uint value) =>
        Seed.New(bytes => BinaryPrimitives.WriteUInt32LittleEndian(bytes, value));

    private static FillPolicy Policy() =>
        new(Lab07Session.PreviewItemsPerFrame, Lab07Session.HoldItemsPerFrame, Lab07Session.RefillItemsPerFrame);

    // Frames 16 ms apart until the result is final (at most limit frames); returns the last.
    private static LabFrameFill FramesUntilFinal(Lab07Session session, FillPolicy policy, ref double timestampMs, int limit = 200)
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
    private static Lab07Snapshot Fresh(Lab07Session session) =>
        new Lab07Run(session.Parameters, session.Seed).Snapshot(session.Playback.Progress);

    private static void ShouldEqualEstimate(Estimate shown, Estimate fresh)
    {
        shown.IsDefined.ShouldBe(fresh.IsDefined);
        shown.Reason.ShouldBe(fresh.Reason);
        if (fresh.IsDefined)
        {
            shown.Value.ShouldBe(fresh.Value);
        }
    }

    private static void ShouldEqualFresh(Lab07Snapshot shown, Lab07Snapshot fresh)
    {
        shown.Progress.ShouldBe(fresh.Progress);
        shown.Prefix.ShouldBe(fresh.Prefix);
        shown.Hits.ShouldBe(fresh.Hits);
        ShouldEqualEstimate(shown.Estimate, fresh.Estimate);
        ShouldEqualEstimate(shown.AbsoluteError, fresh.AbsoluteError);
        ShouldEqualEstimate(shown.ReplicateMean, fresh.ReplicateMean);
        ShouldEqualEstimate(shown.ReplicateStandardDeviation, fresh.ReplicateStandardDeviation);
        shown.SpreadScale.ShouldBe(fresh.SpreadScale);
        shown.Spread.Counts.ToArray().ShouldBe(fresh.Spread.Counts.ToArray());
        shown.Spread.Below.ShouldBe(fresh.Spread.Below);
        shown.Spread.Above.ShouldBe(fresh.Spread.Above);
        shown.Theory.ShouldBe(fresh.Theory);
    }

    [Fact]
    public void FromLink_OpensParsedState()
    {
        var link = LabLink.Parse(Lab07.Definition, "v=1&s=0000abcd&n=200&est=mean&reps=10&t=120");

        var session = Lab07Session.FromLink(En, link);

        session.Parameters.ShouldBe(new Lab07Parameters(200, Lab07Estimator.MeanValue, 10));
        session.Seed.ShouldBe(new Seed(0xabcd));
        session.Playback.Progress.ShouldBe(120);
        session.Playback.Max.ShouldBe(200);
        session.Playback.State.ShouldBe(PlaybackState.Paused);
        session.WorkWarningLevel.ShouldBe(Lab07.WorkWarningLevel);
        session.HasResult.ShouldBeTrue();
        session.Shown!.Snapshot.Progress.ShouldBe(120);
        session.Shown.Snapshot.Prefix.ShouldBe(120);
        session.Shown.Parameters.ShouldBe(session.Parameters);
        session.HeldAxes.ShouldBeNull();
        session.Notices.ShouldBeEmpty();
    }

    [Fact]
    public void FromLink_InvalidKey_OpensDefaultWithNotice()
    {
        var link = LabLink.Parse(Lab07.Definition, "est=other&n=50&reps=2&t=10");

        var session = Lab07Session.FromLink(En, link);

        session.Parameters.Estimator.ShouldBe(Lab07Estimator.HitOrMiss);
        session.Parameters.Points.ShouldBe(50);
        session.Parameters.Replicates.ShouldBe(2);
        session.Playback.Progress.ShouldBe(10);
        session.Notices.ShouldBe(Lab07LinkNotices.For(link, En.Lab, En.Lab07));
        var notice = session.Notices.ShouldHaveSingleItem();
        notice.Kind.ShouldBe(LabNoticeKind.Rejected);
        notice.Text.ShouldContain("Estimator");
    }

    [Fact]
    public void FromLink_OverProductLimit_DropsRepsWithNotice()
    {
        // N x R = 10 000 x 1 000 is over 5 000 000: reps is dropped to its default, 5 (above the
        // injected level, so nothing is computed).
        var link = LabLink.Parse(Lab07.Definition, "n=10000&reps=1000&t=10000");

        var session = Lab07Session.FromLink(En, link, workWarningLevel: Level);

        session.Parameters.Points.ShouldBe(10_000);
        session.Parameters.Replicates.ShouldBe(5);
        session.Playback.Max.ShouldBe(10_000);
        session.Playback.Progress.ShouldBe(10_000);
        session.HasResult.ShouldBeFalse();
        session.Notices.ShouldBe(Lab07LinkNotices.For(link, En.Lab, En.Lab07));
        var notice = session.Notices.ShouldHaveSingleItem();
        notice.Kind.ShouldBe(LabNoticeKind.Rejected);
        notice.Text.ShouldContain("Replicates R");
    }

    [Fact]
    public void FromLink_PointsAloneAtTheMaximum_IsKeptWithoutNotice()
    {
        // 1 000 000 x the default 5 = 5 000 000, at the limit (Q-023's lone-n note); above the
        // level, so nothing is computed.
        var link = LabLink.Parse(Lab07.Definition, "n=1000000");

        var session = Lab07Session.FromLink(En, link);

        session.Parameters.Points.ShouldBe(1_000_000);
        session.Parameters.Replicates.ShouldBe(5);
        session.WorkTotal.ShouldBe(Lab07.WorkLimit);
        session.Notices.ShouldBeEmpty();
        session.HasResult.ShouldBeFalse();
    }

    [Fact]
    public void Open_AtOrBelowLevel_FillsSynchronously()
    {
        var computation = new WatchedComputation();

        var session = Lab07Session.Open(En, AtLevel + "&t=400", computation, Level);

        session.WorkTotal.ShouldBe(Level);
        session.WorkWarningLevel.ShouldBe(Level);
        session.IsLive.ShouldBeFalse();
        computation.Ready.ShouldBe(400);
        computation.Max.ShouldBe(400);
        computation.FillRequests.ShouldBe([(400, int.MaxValue)]);
        session.HasResult.ShouldBeTrue();
        session.DrawState.ShouldBe(LabDrawState.Result);
        session.DrawPendingReason.ShouldBeNull();
        session.Complete!.Snapshot.Progress.ShouldBe(400);
        session.Shown.ShouldBeSameAs(session.Complete);
    }

    [Fact]
    public void Open_AboveLevel_DoesNotFillSynchronously()
    {
        var computation = new WatchedComputation();

        var session = Lab07Session.Open(En, AboveLevel, computation, Level);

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
        session.Theory.ShouldBe(Lab07Theory.For(session.Parameters));
    }

    [Fact]
    public void Reopen_AboveLevel_DoesNotFillSynchronously()
    {
        var computation = new WatchedComputation();
        var session = Lab07Session.Open(En, AtLevel, computation, Level);
        session.HasResult.ShouldBeTrue();
        var fills = computation.FillRequests.Count;

        session.Reopen(AboveLevel).ShouldBeTrue();

        session.HasResult.ShouldBeFalse();
        session.Shown.ShouldBeNull();
        session.Complete.ShouldBeNull();
        session.DrawState.ShouldBe(LabDrawState.NotComputed);
        computation.FillRequests.Count.ShouldBe(fills);
        session.Parameters.Points.ShouldBe(401);
    }

    [Fact]
    public void Reopen_KeepsInjectedLevel()
    {
        var session = Lab07Session.Open(En, AtLevel, workWarningLevel: Level);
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
        // 50 points a fill: the first result takes several frames.
        var session = Lab07Session.Open(En, AboveLevel, new WatchedComputation { MaxPointsPerFill = 50 }, Level);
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
        session.Shown!.Snapshot.Progress.ShouldBe(401);

        // The first complete frame is drawn with no morph: the seed's cross-fade was dropped.
        session.TakePendingTransition().ShouldBe(Transition.None);
    }

    [Fact]
    public void AboveLevel_FirstLiveComputationFails_SetsFailedAndKeepsPrerenderState()
    {
        var computation = new WatchedComputation { ThrowOnFill = true };
        var session = Lab07Session.Open(En, AboveLevel, computation, Level);

        var fill = Should.NotThrow(() => session.Refresh(Policy(), 0));
        var again = session.Refresh(Policy(), 16);

        fill.Failed.ShouldBeTrue();
        again.Failed.ShouldBeTrue();
        session.Playback.State.ShouldBe(PlaybackState.Failed);
        session.Playback.FailureReason.ShouldBe(Lab07Session.ComputationErrorReason);
        session.HasResult.ShouldBeFalse();
        session.Shown.ShouldBeNull();
        session.IsPartial.ShouldBeFalse();
        session.DrawState.ShouldBe(LabDrawState.NotComputed);
        session.DrawPendingReason.ShouldBe(En.Lab.AboveLevelReason);
        session.LastError.ShouldBeOfType<InvalidOperationException>();
    }

    [Fact]
    public void EstimatorSwitch_KeepsReadyFillsNothingAndMorphs()
    {
        var computation = new WatchedComputation();
        var session = Lab07Session.Open(En, Small, computation);
        var policy = Policy();
        session.Refresh(policy, 0).View.ShouldBe(FillView.Final);
        var fills = computation.FillRequests.Count;
        var timestampMs = 0.0;

        foreach (var estimator in new[] { Lab07Estimator.MeanValue, Lab07Estimator.HitOrMiss })
        {
            var change = session.ApplyParameter(Lab07.EstimatorId, (int)estimator);

            change.Transition.ShouldBe(Transition.Morph);
            session.TakePendingTransition().ShouldBe(Transition.Morph);
            session.Change.ShouldBe(FillChange.Discrete);
            session.IsContinuousMove.ShouldBeFalse();

            // Both estimators come from the same points: the ready prefix stays, and the first
            // frame draws the exact result.
            var fill = session.Refresh(policy, timestampMs += 16);
            fill.View.ShouldBe(FillView.Final);
            computation.Ready.ShouldBe(1_000);
            session.Shown!.Parameters.Estimator.ShouldBe(estimator);
            ShouldEqualFresh(session.Shown.Snapshot, Fresh(session));
        }

        computation.FillRequests.Count.ShouldBe(fills);
    }

    [Fact]
    public void PointsDrag_HoldsTheConvergenceAxis()
    {
        var session = Lab07Session.Open(En, Small);
        var policy = Policy();
        session.Refresh(policy, 0);
        var start = Lab07ChartModel.AxesFor(session.Parameters);
        var timestampMs = 0.0;

        foreach (var n in new[] { 1_500, 2_000, 500 })
        {
            session.ApplyParameter(Lab07.PointsId, n, drag: true).Transition.ShouldBe(Transition.None);
            FramesUntilFinal(session, policy, ref timestampMs);

            session.IsContinuousMove.ShouldBeFalse();
            session.Change.ShouldBe(FillChange.Held);
            session.HeldAxes.ShouldBe(start);
            Lab07ChartModel.AxesFor(session.Parameters).ShouldNotBe(start);
        }

        session.DragEnd().ShouldBeFalse();

        session.HeldAxes.ShouldBeNull();

        // A reps drag holds nothing: no axis depends on R.
        session.ApplyParameter(Lab07.ReplicatesId, 10, drag: true);
        session.HeldAxes.ShouldBeNull();
    }

    [Fact]
    public void PointsDragEnd_AsksForMorphWhenAxisMoved()
    {
        var session = Lab07Session.Open(En, Small);
        session.ApplyParameter(Lab07.PointsId, 2_000, drag: true);
        session.HeldAxes.ShouldNotBeNull();
        session.TakePendingTransition().ShouldBe(Transition.None);

        session.DragEnd().ShouldBeFalse();

        session.Change.ShouldBe(FillChange.Discrete);
        session.HeldAxes.ShouldBeNull();
        session.TakePendingTransition().ShouldBe(Transition.Morph);

        // A drag that ends where it began has no axis to morph to.
        var back = Lab07Session.Open(En, Small);
        back.ApplyParameter(Lab07.PointsId, 2_000, drag: true);
        back.ApplyParameter(Lab07.PointsId, 1_000, drag: true);
        back.SliderKeyEnd().ShouldBeFalse();
        back.HeldAxes.ShouldBeNull();
        back.TakePendingTransition().ShouldBe(Transition.None);

        // Below 10 points the axis ends at 10 either way: nothing moves.
        var tiny = Lab07Session.Open(En, "n=5&reps=5&t=5");
        tiny.ApplyParameter(Lab07.PointsId, 2, drag: true);
        tiny.HeldAxes.ShouldBe(new Lab07Axes(10));
        tiny.DragEnd().ShouldBeFalse();
        tiny.TakePendingTransition().ShouldBe(Transition.None);

        // A reps drag holds nothing and asks for nothing.
        var reps = Lab07Session.Open(En, Small);
        reps.ApplyParameter(Lab07.ReplicatesId, 10, drag: true);
        reps.HeldAxes.ShouldBeNull();
        reps.DragEnd().ShouldBeFalse();
        reps.TakePendingTransition().ShouldBe(Transition.None);
    }

    [Fact]
    public void Reopen_ClearsHeldAxes()
    {
        var session = Lab07Session.Open(En, Small);
        session.ApplyParameter(Lab07.PointsId, 2_000, drag: true);
        session.HeldAxes.ShouldNotBeNull();

        session.Reopen("n=200&reps=2").ShouldBeTrue();

        session.HeldAxes.ShouldBeNull();
        session.Change.ShouldBe(FillChange.Discrete);
    }

    [Fact]
    public void PointsDrag_Holds_UpdatesPerReadyRung()
    {
        var computation = new WatchedComputation();
        var session = Lab07Session.Open(En, "n=500&reps=5&t=500", computation);
        var policy = SmallPolicy();
        session.Refresh(policy, 0).View.ShouldBe(FillView.Final);
        var before = session.Shown;
        var timestampMs = 0.0;

        foreach (var n in new[] { 1_000, 2_000 })
        {
            var change = session.ApplyParameter(Lab07.PointsId, n, drag: true);
            session.Playback.Seek(n);

            change.Transition.ShouldBe(Transition.None);
            session.IsContinuousMove.ShouldBeFalse();
            session.Change.ShouldBe(FillChange.Held);
            var fill = session.Refresh(policy, timestampMs += 16);
            fill.View.ShouldBe(FillView.Hold);
            session.Shown.ShouldBeSameAs(before);

            // The rung is drawn once it is ready, while the drag goes on.
            FramesUntilFinal(session, policy, ref timestampMs).View.ShouldBe(FillView.Final);
            session.Change.ShouldBe(FillChange.Held);
            session.Shown!.Parameters.Points.ShouldBe(n);
            session.Shown.Snapshot.Progress.ShouldBe(n);
            ShouldEqualFresh(session.Shown.Snapshot, Fresh(session));
            before = session.Shown;
        }

        // R items per point (R2): a hold frame fills 200 points of 5 replicates.
        computation.FillRequests.Skip(1).ShouldAllBe(request => request.MaxItems <= 1_000);
        session.DragEnd().ShouldBeFalse();
        session.Change.ShouldBe(FillChange.Discrete);
    }

    [Fact]
    public void ReplicatesDrag_Holds()
    {
        var session = Lab07Session.Open(En, "n=500&reps=2&t=500");
        var policy = SmallPolicy();
        session.Refresh(policy, 0).View.ShouldBe(FillView.Final);
        var before = session.Shown!;

        var change = session.ApplyParameter(Lab07.ReplicatesId, 10, drag: true);

        change.Transition.ShouldBe(Transition.None);
        session.IsContinuousMove.ShouldBeFalse();
        session.Change.ShouldBe(FillChange.Held);
        session.HeldAxes.ShouldBeNull();
        session.Refresh(policy, 16).View.ShouldBe(FillView.Hold);
        session.Shown.ShouldBeSameAs(before);

        var timestampMs = 16.0;
        FramesUntilFinal(session, policy, ref timestampMs).View.ShouldBe(FillView.Final);
        session.Shown!.Snapshot.Progress.ShouldBe(500);
        session.Shown.Parameters.Replicates.ShouldBe(10);
        ShouldEqualFresh(session.Shown.Snapshot, Fresh(session));
    }

    [Fact]
    public void ReplicatesChange_Grows()
    {
        var session = Lab07Session.Open(En, "n=200&reps=5&t=100");

        session.ApplyParameter(Lab07.ReplicatesId, 10).Transition.ShouldBe(Transition.Grow);
        session.ApplyParameter(Lab07.ReplicatesId, 2).Transition.ShouldBe(Transition.Grow);

        session.TakePendingTransition().ShouldBe(Transition.Grow);
        session.Shown!.Parameters.Replicates.ShouldBe(2);
        session.Shown.Snapshot.Progress.ShouldBe(100);
        session.Playback.Progress.ShouldBe(100);

        // n grows too; the estimator morphs; a drag asks for nothing.
        session.ApplyParameter(Lab07.PointsId, 500).Transition.ShouldBe(Transition.Grow);
        session.ApplyParameter(Lab07.EstimatorId, (int)Lab07Estimator.MeanValue).Transition.ShouldBe(Transition.Morph);
        session.ApplyParameter(Lab07.ReplicatesId, 5, drag: true).Transition.ShouldBe(Transition.None);
    }

    [Fact]
    public void SeedChange_CrossFadesAndKeepsProgress()
    {
        var session = Lab07Session.Open(En, "n=200&reps=5&t=100");

        var seed = session.ApplySeed(FakeNewSeed(0x12345678));

        seed.Transition.ShouldBe(Transition.CrossFade);
        session.TakePendingTransition().ShouldBe(Transition.CrossFade);
        session.Seed.ShouldBe(new Seed(0x12345678));
        session.Playback.Progress.ShouldBe(100);
        session.Shown!.Snapshot.Progress.ShouldBe(100);
        ShouldEqualFresh(session.Shown.Snapshot, Fresh(session));
    }

    [Fact]
    public void PointsChange_ClampsProgress()
    {
        var session = Lab07Session.Open(En, "n=200&reps=5&t=200");

        session.ApplyParameter(Lab07.PointsId, 100).Applied.ShouldBeTrue();

        session.Playback.Max.ShouldBe(100);
        session.Playback.Progress.ShouldBe(100);
        session.Playback.State.ShouldBe(PlaybackState.Completed);
        session.Shown!.Snapshot.Progress.ShouldBe(100);

        session.ApplyParameter(Lab07.PointsId, 500).Applied.ShouldBeTrue();

        session.Playback.Max.ShouldBe(500);
        session.Playback.Progress.ShouldBe(100);
        session.Playback.State.ShouldBe(PlaybackState.Paused);
    }

    [Fact]
    public void Playback_OneX_AddsAThousandPointsPerSecond()
    {
        var session = Lab07Session.Open(En, "n=2000&reps=1");
        session.Playback.Speed.ShouldBe(1);
        session.Playback.Play().ShouldBeTrue();

        var added = session.Advance(0);
        for (var timestampMs = 10.0; timestampMs <= 1_000; timestampMs += 10)
        {
            added += session.Advance(timestampMs);
        }

        Lab07Session.PointsPerSecond.ShouldBe(1_000);
        added.ShouldBe(1_000);
        session.Playback.Progress.ShouldBe(1_000);
    }

    [Fact]
    public void Step_AddsOnePoint()
    {
        var session = Lab07Session.Open(En, "n=50&reps=5");
        session.Playback.Progress.ShouldBe(0);

        session.Playback.Step().ShouldBeTrue();

        var snapshot = session.Shown!.Snapshot;
        snapshot.Progress.ShouldBe(1);
        snapshot.Prefix.ShouldBe(1);
        var hits = new Lab07Run(session.Parameters, session.Seed).Point(0).Hit ? 1 : 0;
        snapshot.Hits.ShouldBe(hits);
        snapshot.Estimate.Value.ShouldBe(4.0 * hits);
    }

    [Fact]
    public void Preset_SetsOnlyItsValuesKeepsSeedAndProgress()
    {
        var session = Lab07Session.Open(En, "s=0000abcd&n=2000&reps=10&t=150");

        var mean = session.ApplyPreset("mean-value");

        mean.Transition.ShouldBe(Transition.Morph);
        session.Parameters.ShouldBe(new Lab07Parameters(2_000, Lab07Estimator.MeanValue, 10));
        session.Seed.ShouldBe(new Seed(0xabcd));
        session.Playback.Progress.ShouldBe(150);

        var few = session.ApplyPreset("few-points");

        few.Transition.ShouldBe(Transition.Grow);
        session.Parameters.ShouldBe(new Lab07Parameters(1_000, Lab07Estimator.MeanValue, 10));
        session.Seed.ShouldBe(new Seed(0xabcd));
        session.Playback.Progress.ShouldBe(150);
    }

    [Fact]
    public void TryThis_End_SetsProgressToNewPoints()
    {
        // Every Try this is above the injected level, so nothing is computed.
        var session = Lab07Session.Open(En, "est=mean&n=100&reps=2&t=10", workWarningLevel: Level);

        session.ApplyTryThis("try-four-times-n").Applied.ShouldBeTrue();

        session.Parameters.ShouldBe(new Lab07Parameters(500, Lab07Estimator.HitOrMiss, 50));
        session.Playback.Max.ShouldBe(500);
        session.Playback.Progress.ShouldBe(500);
        session.Playback.State.ShouldBe(PlaybackState.Completed);
        session.Playback.State.ShouldNotBe(PlaybackState.Playing);
    }

    [Fact]
    public void TypedValue_OutOfRange_IsRefusedKeepingLastValid()
    {
        var session = Lab07Session.Open(En, "n=100&reps=2");

        var n = session.ApplyTypedValue(Lab07.PointsId, "0");
        var reps = session.ApplyTypedValue(Lab07.ReplicatesId, "2.5");
        var unparsed = session.ApplyTypedValue(Lab07.PointsId, "abc");

        n.Applied.ShouldBeFalse();
        n.Message.ShouldBe(En.Lab.WholeNumberMessage("N", 1, 1_000_000));
        reps.Applied.ShouldBeFalse();
        reps.Message.ShouldBe(En.Lab.WholeNumberMessage("R", 1, 1_000));
        unparsed.Applied.ShouldBeFalse();
        unparsed.Message.ShouldBe(En.Lab.WholeNumberMessage("N", 1, 1_000_000));
        session.Parameters.ShouldBe(new Lab07Parameters(100, Lab07Estimator.HitOrMiss, 2));
    }

    [Fact]
    public void ProductLimit_TypedValueRefusedWithProductLimitMessage()
    {
        // Above the level throughout and never read, so nothing is computed.
        var session = Lab07Session.Open(En, "n=1000000");

        var reps = session.ApplyTypedValue(Lab07.ReplicatesId, "6");

        reps.Applied.ShouldBeFalse();
        reps.Message.ShouldBe(En.Lab07.ProductLimitMessage(Lab07.ReplicatesId, 1_000_000, 5));
        session.Parameters.Replicates.ShouldBe(5);

        session.ApplyTypedValue(Lab07.PointsId, "1000").Applied.ShouldBeTrue();
        session.ApplyTypedValue(Lab07.ReplicatesId, "1000").Applied.ShouldBeTrue();
        var n = session.ApplyTypedValue(Lab07.PointsId, "5001");

        n.Applied.ShouldBeFalse();
        n.Message.ShouldBe(En.Lab07.ProductLimitMessage(Lab07.PointsId, 1_000, 5_000));
        session.Parameters.Points.ShouldBe(1_000);
        session.Parameters.Replicates.ShouldBe(1_000);
    }

    [Fact]
    public void StopAt_PointsAndReplicates_StopAtEffectiveMax()
    {
        // N 1 000 000, R 5 sits at the product limit and above the level: nothing is computed.
        var session = Lab07Session.Open(En, "n=1000000");

        session.EffectiveMax(Lab07.PointsId).ShouldBe(1_000_000);
        session.EffectiveMax(Lab07.ReplicatesId).ShouldBe(5);

        // A drag or key move stops at it with the boundary cue, End included.
        session.StopAt(Lab07.ReplicatesId, 2, 1_000).ShouldBe(new ControlStop(5, true));
        var end = Lab07Controls.NextValue(Lab07.ReplicatesId, 2, "End")!.Value;
        session.StopAt(Lab07.ReplicatesId, 2, end).ShouldBe(new ControlStop(5, true));
        session.StopAt(Lab07.ReplicatesId, 1, 2).ShouldBe(new ControlStop(2, false));

        // At R 200 the N stop is the largest rung at or below 25 000: 20 000.
        session.ApplyParameter(Lab07.PointsId, 25_000).Applied.ShouldBeTrue();
        session.ApplyParameter(Lab07.ReplicatesId, 200).Applied.ShouldBeTrue();

        session.EffectiveMax(Lab07.PointsId).ShouldBe(25_000);
        session.StopAt(Lab07.PointsId, 10_000, 1_000_000).ShouldBe(new ControlStop(20_000, true));

        // The estimator, outside the product limit, moves unchanged.
        session.StopAt(Lab07.EstimatorId, 0, 1).ShouldBe(new ControlStop(1, false));
    }

    [Fact]
    public void WorkWarning_AboveLevel_IsShown()
    {
        var session = Lab07Session.Open(En, AboveLevel, workWarningLevel: Level);

        session.WorkTotal.ShouldBe(401L * 5);
        session.WorkTotal.ShouldBeGreaterThan(Level);
        session.ShowsWorkWarning.ShouldBeTrue();
        session.WorkWarning.ShouldBe(En.Lab07.WorkWarning(401, 5));
    }

    [Fact]
    public void WorkWarning_AtOrBelowLevel_IsHidden()
    {
        var atLevel = Lab07Session.Open(En, AtLevel, workWarningLevel: Level);
        var byDefault = Lab07Session.Open(En, "n=200");

        atLevel.WorkTotal.ShouldBe(Level);
        atLevel.ShowsWorkWarning.ShouldBeFalse();
        atLevel.WorkWarning.ShouldBeNull();
        byDefault.WorkWarningLevel.ShouldBe(Lab07.WorkWarningLevel);
        byDefault.ShowsWorkWarning.ShouldBeFalse();
        byDefault.WorkWarning.ShouldBeNull();

        // The defaults sit at or below the level (DEC-56), checked without computing them.
        var defaults = Lab07Parameters.From(Lab07.Definition.Defaults());
        ((long)defaults.Points * defaults.Replicates).ShouldBeLessThanOrEqualTo(Lab07.WorkWarningLevel);
    }

    [Fact]
    public void CanonicalQuery_IsLabLinkFormatOfCurrentState()
    {
        var session = Lab07Session.Open(En, "s=0badcafe&n=200&est=mean&reps=10&t=10");

        session.CanonicalQuery.ShouldBe(LabLink.Format(Lab07.Definition, session.Values, session.Seed, 10));
        session.CanonicalQuery.ShouldBe("v=1&s=0badcafe&n=200&est=mean&reps=10&t=10");
    }

    [Fact]
    public void ShareUrl_IsAbsoluteMonteCarloLink()
    {
        var session = Lab07Session.Open(En, "s=12345678&n=200&reps=10&t=70");

        session.ShareUrl(BaseUri).ShouldBe(
            "https://quant.example/labs/monte-carlo?v=1&s=12345678&n=200&reps=10&t=70");
        session.ShareUrl("https://quant.example").ShouldBe(session.ShareUrl(BaseUri));
    }

    [Fact]
    public void ComputationError_SetsFailedAndKeepsLastSnapshot()
    {
        var computation = new WatchedComputation();
        var session = Lab07Session.Open(En, "n=200&reps=5&t=50", computation);
        var last = session.Complete;
        computation.ThrowOnFill = true;

        session.ApplyParameter(Lab07.PointsId, 100);

        session.Complete.ShouldBeSameAs(last);
        session.Shown.ShouldBeSameAs(last);
        session.Playback.State.ShouldBe(PlaybackState.Failed);
        session.Playback.FailureReason.ShouldBe(Lab07Session.ComputationErrorReason);
        session.Playback.Progress.ShouldBe(50);
        session.IsPartial.ShouldBeTrue();
        session.LastError.ShouldBeOfType<InvalidOperationException>();
    }

    [Fact]
    public void ItemsPerPoint_IsReplicates()
    {
        var computation = new WatchedComputation();
        var session = Lab07Session.Open(En, "n=200&reps=10&t=200", computation);
        session.ItemsPerPoint.ShouldBe(10);
        session.ApplySeed(FakeNewSeed(3));

        // 200 points x 10 replicates = 2 000 items, below the hold cap: the plan's cap is the remaining items.
        session.Refresh(Policy(), 0).View.ShouldBe(FillView.Final);

        computation.FillRequests[^1].ShouldBe((200, 2_000));

        session.ApplyParameter(Lab07.ReplicatesId, 20);
        session.ApplySeed(FakeNewSeed(4));
        session.ItemsPerPoint.ShouldBe(20);
        session.Refresh(Policy(), 16).View.ShouldBe(FillView.Final);

        computation.FillRequests[^1].ShouldBe((200, 4_000));
    }

    [Fact]
    public void Caps_HoldAtLeastOneXAdvanceAtDefaultReplicates()
    {
        var defaults = Lab07Parameters.From(Lab07.Definition.Defaults());
        var points = Lab07Session.PointsPerSecond * Playback.MaxFrameMs / 1000;
        var floor = points * defaults.Replicates;

        points.ShouldBe(50);
        Lab07Session.HoldItemsPerFrame.ShouldBeGreaterThanOrEqualTo((int)floor);
        Lab07Session.HoldItemsPerFrame.ShouldBe(20_000);
        Lab07Session.RefillItemsPerFrame.ShouldBe(Lab07Session.HoldItemsPerFrame);
        Lab07Session.PreviewItemsPerFrame.ShouldBe(10_000);
        Lab07Session.PointReadsPerFrame.ShouldBe(6_000);
    }

    // The default computation, watched: every fill request, failures on demand, and an optional
    // limit on the points one fill adds, so a small run takes several frames to fill.
    internal sealed class WatchedComputation : ILab07Computation
    {
        private readonly Lab07RunComputation _inner = new();

        public bool ThrowOnFill { get; set; }

        public int? MaxPointsPerFill { get; set; }

        public int Retargets { get; private set; }

        public List<(int Target, int MaxItems)> FillRequests { get; } = [];

        public int Ready => _inner.Ready;

        public int Max => _inner.Max;

        public void Retarget(Lab07Parameters parameters, Seed seed)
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

            var limited = MaxPointsPerFill is { } most ? Math.Min(target, _inner.Ready + most) : target;
            return _inner.Fill(limited, maxItems);
        }

        public Lab07Snapshot Snapshot(int progress) => _inner.Snapshot(progress);

        public Lab07Snapshot Provisional(int progress) => _inner.Provisional(progress);

        public int PointReads { get; private set; }

        public Lab07Point Point(int i)
        {
            PointReads++;
            return _inner.Point(i);
        }

        public Estimate RunningEstimate(int k) => _inner.RunningEstimate(k);
    }
}
