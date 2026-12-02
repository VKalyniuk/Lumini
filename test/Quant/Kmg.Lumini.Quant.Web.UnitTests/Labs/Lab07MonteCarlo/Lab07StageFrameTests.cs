using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using WatchedComputation = Kmg.Lumini.Quant.Web.UnitTests.Labs.Lab07SessionTests.WatchedComputation;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB07's per-frame step (spec Q-024, task 8): LAB07's caps, R items per point (R2), the held
// convergence axis of an n drag and the morph on release (DEC-166), the estimator morph, the hold
// that keeps the pending transition, the point-read catch-up with its Updating tag (the
// LabStageFrame.IsBehind hook) and the first complete frame above the level (DEC-54). Sizes stay
// small (n <= 2 000, reps <= 20), except the catch-up runs at reps 1 and n <= 30 000.
public class Lab07StageFrameTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    // A small complete run.
    private const string Small = "n=1000&reps=5&t=1000";

    // Exactly the dot limit at reps 1: 20 000 point reads, beyond one frame's budget.
    private const string AtDotLimit = "n=20000&reps=1&t=20000";

    // Past the dot limit at reps 1: 20 000 dots and 10 000 raster points, 30 000 reads.
    private const string PastDotLimit = "n=30000&reps=1&t=30000";

    private sealed class Recorder
    {
        public List<(double[] Geometry, int[] Layout, Transition Transition)> Draws { get; } = [];

        // The views are valid only during the call (spec Q-009, rule 24): keep copies.
        public void Draw(ReadOnlySpan<double> geometry, ReadOnlySpan<int> layout, Transition transition) =>
            Draws.Add((geometry.ToArray(), layout.ToArray(), transition));
    }

    private static (Lab07StageFrame Frame, Recorder Recorder) Started(
        string query, ILab07Computation? computation = null, int workWarningLevel = Lab07.WorkWarningLevel)
    {
        var frame = new Lab07StageFrame(Lab07Session.Open(En, query, computation, workWarningLevel));
        var recorder = new Recorder();
        frame.Step(0, StageEnvironment.None, recorder.Draw).View.ShouldBe(FillView.Final);
        recorder.Draws.Clear();
        return (frame, recorder);
    }

    private static StageTagKind TagOf((double[] Geometry, int[] Layout, Transition Transition) draw) =>
        (StageTagKind)draw.Layout[StageLayout.TagKindIndex];

    private static double ConvergenceMaxOf((double[] Geometry, int[] Layout, Transition Transition) draw) =>
        draw.Geometry[StageLayout.MonteCarloConvergenceXMaxIndex];

    private static int DotsOf((double[] Geometry, int[] Layout, Transition Transition) draw) =>
        draw.Layout[StageLayout.MonteCarloDotCountIndex];

    private static int FlagsOf((double[] Geometry, int[] Layout, Transition Transition) draw) =>
        draw.Layout[StageLayout.MonteCarloFlagsIndex];

    // Frames 16 ms apart until the frame shows the final result (at most limit frames); returns it.
    private static LabStageFrameResult StepUntilFinal(
        Lab07StageFrame frame, Recorder recorder, ref double timestampMs, int limit = 200)
    {
        for (var i = 0; i < limit; i++)
        {
            timestampMs += 16;
            var result = frame.Step(timestampMs, StageEnvironment.None, recorder.Draw);
            if (result.View == FillView.Final)
            {
                return result;
            }
        }

        throw new ShouldAssertException($"No final frame within {limit} frames.");
    }

    // Frames 16 ms apart until a frame stops running (at most limit frames); returns the results.
    private static List<LabStageFrameResult> StepUntilStopped(
        Lab07StageFrame frame, Recorder recorder, ref double timestampMs, int limit = 200)
    {
        var results = new List<LabStageFrameResult>();
        for (var i = 0; i < limit; i++)
        {
            timestampMs += 16;
            var result = frame.Step(timestampMs, StageEnvironment.None, recorder.Draw);
            results.Add(result);
            if (!result.KeepRunning)
            {
                return results;
            }
        }

        throw new ShouldAssertException($"Still running after {limit} frames.");
    }

    [Fact]
    public void Step_UsesLab07Caps()
    {
        // 2 000 points x 20 replicates = 40 000 items, above the hold cap.
        var computation = new WatchedComputation();
        var (frame, recorder) = Started("n=2000&reps=20&t=2000", computation);

        // A seed change holds with the hold cap.
        frame.Session.ApplySeed(new Seed(0x1234));
        frame.Step(16, StageEnvironment.None, recorder.Draw).View.ShouldBe(FillView.Hold);
        computation.FillRequests[^1].MaxItems.ShouldBe(Lab07Session.HoldItemsPerFrame);
        frame.Session.Ready.ShouldBe(Lab07Session.HoldItemsPerFrame / 20);

        // An n drag holds too: no continuous move, so never the preview cap (rule 1).
        frame.Session.ApplyParameter(Lab07.PointsId, 1_000, drag: true);
        frame.Step(32, StageEnvironment.None, recorder.Draw).View.ShouldNotBe(FillView.Provisional);
        computation.FillRequests.ShouldAllBe(request => request.MaxItems != Lab07Session.PreviewItemsPerFrame);
    }

    [Fact]
    public void Step_PassesReplicatesAsItemsPerUnit()
    {
        // 30 points x 7 replicates = 210 items, below the hold cap: the cap clamps to the remaining
        // items, counted with R as the items per point (R2).
        var computation = new WatchedComputation();
        var (frame, recorder) = Started("n=30&reps=7&t=30", computation);
        frame.Session.ApplySeed(new Seed(0x1234));

        frame.Step(16, StageEnvironment.None, recorder.Draw).View.ShouldBe(FillView.Final);

        computation.FillRequests[^1].ShouldBe((30, 210));
        frame.Session.Ready.ShouldBe(30);
    }

    [Fact]
    public void Step_PointsDrag_BuildsWithTheHeldAxes()
    {
        var (frame, recorder) = Started(Small);
        var start = Lab07ChartModel.AxesFor(frame.Session.Parameters);
        var timestampMs = 0.0;
        var top = frame.Model.ShouldNotBeNull().SpreadYMax;

        foreach (var n in new[] { 1_500, 2_000, 500 })
        {
            frame.Session.ApplyParameter(Lab07.PointsId, n, drag: true);
            frame.Session.Playback.Seek(n);
            var first = recorder.Draws.Count;
            StepUntilFinal(frame, recorder, ref timestampMs);

            // The drag draws without a transition; a re-fitted spread top morphs (spec Q-045, A3b).
            foreach (var drawn in recorder.Draws.Skip(first))
            {
                var drawnTop = drawn.Geometry[StageLayout.MonteCarloSpreadYMaxIndex];
                drawn.Transition.ShouldBe(drawnTop == top ? Transition.None : Transition.Morph);
                top = drawnTop;
            }

            var draw = recorder.Draws[^1];
            draw.Geometry[StageLayout.MonteCarloPointsIndex].ShouldBe(n);
            ConvergenceMaxOf(draw).ShouldBe(start.ConvergenceMax);
            Lab07ChartModel.AxesFor(frame.Session.Parameters).ShouldNotBe(start);
            var model = frame.Model.ShouldNotBeNull();
            model.Axes.ShouldBe(start);
            model.IsReusable.ShouldBeTrue();
        }

        // The release redraws on the current axis with a morph.
        frame.Session.DragEnd().ShouldBeFalse();
        StepUntilFinal(frame, recorder, ref timestampMs).Drew.ShouldBeTrue();
        var last = recorder.Draws[^1];
        last.Transition.ShouldBe(Transition.Morph);
        ConvergenceMaxOf(last).ShouldBe(Lab07ChartModel.AxesFor(frame.Session.Parameters).ConvergenceMax);
        ConvergenceMaxOf(last).ShouldNotBe(start.ConvergenceMax);
    }

    [Fact]
    public void Step_ContentLeavesBand_DrawsMorph()
    {
        // Seeking back from k = 1 000 to 100 lowers the spread's content (its peak ~ sqrt(k)) below
        // 0.8 of the held top: the draw asks for no transition, the re-fit morphs (spec Q-045, A3b).
        var (frame, recorder) = Started(Small);
        var held = frame.Model.ShouldNotBeNull().SpreadYMax;
        var timestampMs = 0.0;

        frame.Session.Playback.Seek(100);
        StepUntilFinal(frame, recorder, ref timestampMs).Drew.ShouldBeTrue();

        var draw = recorder.Draws[^1];
        draw.Layout[StageLayout.PrefixIndex].ShouldBe(100);
        draw.Geometry[StageLayout.MonteCarloSpreadYMaxIndex].ShouldBeLessThan(held);
        draw.Transition.ShouldBe(Transition.Morph);
    }

    [Fact]
    public void Step_EstimatorSwitch_DrawsWithMorph()
    {
        var (frame, recorder) = Started(Small);
        var before = frame.Session.Shown.ShouldNotBeNull();

        frame.Session.ApplyParameter(Lab07.EstimatorId, (int)Lab07Estimator.MeanValue).Transition.ShouldBe(Transition.Morph);
        var result = frame.Step(16, StageEnvironment.None, recorder.Draw);

        result.View.ShouldBe(FillView.Final);
        result.Drew.ShouldBeTrue();
        recorder.Draws.Count.ShouldBe(1);
        var draw = recorder.Draws[0];
        draw.Transition.ShouldBe(Transition.Morph);
        TagOf(draw).ShouldBe(StageTagKind.None);
        (FlagsOf(draw) & StageLayout.MonteCarloFlagMeanValue).ShouldBe(StageLayout.MonteCarloFlagMeanValue);
        DotsOf(draw).ShouldBe(1_000);
        draw.Layout[StageLayout.PrefixIndex].ShouldBe(before.Snapshot.Prefix);
        frame.Session.Ready.ShouldBe(1_000);

        // Under reduced motion the switch back jumps.
        frame.Session.ApplyParameter(Lab07.EstimatorId, (int)Lab07Estimator.HitOrMiss);
        frame.Step(32, StageEnvironment.ReducedMotion, recorder.Draw).Drew.ShouldBeTrue();
        recorder.Draws[^1].Transition.ShouldBe(Transition.None);
        (FlagsOf(recorder.Draws[^1]) & StageLayout.MonteCarloFlagMeanValue).ShouldBe(0);
    }

    [Fact]
    public void Step_Hold_KeepsPendingTransition()
    {
        var computation = new WatchedComputation();
        var (frame, recorder) = Started(Small, computation);
        computation.MaxPointsPerFill = 100;
        var model = frame.Model.ShouldNotBeNull();
        frame.Session.ApplySeed(new Seed(0x1234));
        frame.RequestDraw();
        var timestampMs = 0.0;

        for (var i = 0; i < 3; i++)
        {
            var result = frame.Step(timestampMs += 16, StageEnvironment.None, recorder.Draw);
            result.View.ShouldBe(FillView.Hold);
            result.Drew.ShouldBeFalse();
            result.KeepRunning.ShouldBeTrue();
            frame.IsDrawRequested.ShouldBeTrue();
        }

        recorder.Draws.ShouldBeEmpty();
        StepUntilFinal(frame, recorder, ref timestampMs).Drew.ShouldBeTrue();
        frame.IsDrawRequested.ShouldBeFalse();
        recorder.Draws.Select(draw => draw.Transition).ShouldBe([Transition.CrossFade]);
        TagOf(recorder.Draws[0]).ShouldBe(StageTagKind.None);

        // The reusable model is updated in place, never replaced.
        frame.Model.ShouldBeSameAs(model);
    }

    [Fact]
    public void Step_PointReadsBehind_ShowsUpdatingTag()
    {
        // The constructor's held build reads the first budget; the first frame the next.
        var frame = new Lab07StageFrame(Lab07Session.Open(En, AtDotLimit));
        frame.Model.ShouldNotBeNull().IsBehind.ShouldBeTrue();
        frame.Model.DotCount.ShouldBe(Lab07Session.PointReadsPerFrame);
        var recorder = new Recorder();
        var timestampMs = 0.0;

        frame.Step(timestampMs, StageEnvironment.None, recorder.Draw).Drew.ShouldBeTrue();
        StepUntilStopped(frame, recorder, ref timestampMs);

        // Each behind frame draws what it has, a further budget of dots, with the Updating tag.
        var behind = recorder.Draws.Take(recorder.Draws.Count - 1).ToList();
        behind.ShouldNotBeEmpty();
        behind.ShouldAllBe(draw => TagOf(draw) == StageTagKind.Updating);
        behind.Select(DotsOf).ShouldBe(
            Enumerable.Range(2, behind.Count).Select(budgets => budgets * Lab07Session.PointReadsPerFrame));
        behind.ShouldAllBe(draw => draw.Layout[StageLayout.PrefixIndex] == 20_000);

        // The caught-up frame draws every dot without the tag.
        var last = recorder.Draws[^1];
        TagOf(last).ShouldBe(StageTagKind.None);
        DotsOf(last).ShouldBe(Lab07ChartModel.DotLimit);
        frame.Model.IsBehind.ShouldBeFalse();
    }

    [Fact]
    public void Step_PointReadsBehind_KeepsRunningUntilCaughtUp()
    {
        // Complete and not playing: only the catch-up keeps the stage running.
        var frame = new Lab07StageFrame(Lab07Session.Open(En, PastDotLimit));
        frame.Session.Playback.State.ShouldNotBe(PlaybackState.Playing);
        var recorder = new Recorder();
        var timestampMs = 0.0;

        var results = StepUntilStopped(frame, recorder, ref timestampMs);

        // 30 000 reads at 6 000 a frame, the first budget read by the constructor.
        results.Count.ShouldBe(4);
        results.ShouldAllBe(result => result.Drew && result.View == FillView.Final);
        results.Take(results.Count - 1).ShouldAllBe(result => result.KeepRunning);
        recorder.Draws.Take(recorder.Draws.Count - 1).ShouldAllBe(draw => TagOf(draw) == StageTagKind.Updating);
        var caughtUp = recorder.Draws[^1];
        TagOf(caughtUp).ShouldBe(StageTagKind.None);
        DotsOf(caughtUp).ShouldBe(Lab07ChartModel.DotLimit);
        caughtUp.Layout[StageLayout.MonteCarloRasterSizeIndex].ShouldBe(Lab07ChartModel.RasterSide);
        caughtUp.Geometry[StageLayout.MonteCarloRasterMaxCountIndex].ShouldBeGreaterThan(0);

        // The next frame has nothing to draw and stops.
        var next = frame.Step(timestampMs += 16, StageEnvironment.None, recorder.Draw);
        next.Drew.ShouldBeFalse();
        next.KeepRunning.ShouldBeFalse();
        recorder.Draws.Count.ShouldBe(results.Count);
    }

    // The island's warm model (spec Q-024, task 12): session's shown result updated without a cap
    // under seed, with its raster.
    private static (Lab07ChartModel Model, Lab07Raster Raster) Warm(Lab07Session session, Seed seed)
    {
        var shown = session.Shown.ShouldNotBeNull();
        var raster = new Lab07Raster();
        var model = Lab07ChartModel.Reusable().Update(shown.Snapshot, shown.Parameters, session.Computation,
            Lab07ChartModel.AxesFor(shown.Parameters), raster, seed, int.MaxValue);
        return (model, raster);
    }

    [Fact]
    public void Constructor_WarmModel_FirstStepDrawsFinalWithoutUpdatingTag()
    {
        // The warm model holds every dot and the raster: the frame reads nothing more, its first
        // step draws the final view without the tag and, not playing, stops.
        var session = Lab07Session.Open(En, PastDotLimit);
        var (model, raster) = Warm(session, session.Seed);
        var frame = new Lab07StageFrame(session, model, raster);
        frame.Model.ShouldBeSameAs(model);
        frame.Model.IsBehind.ShouldBeFalse();
        session.Playback.State.ShouldNotBe(PlaybackState.Playing);
        var recorder = new Recorder();

        var result = frame.Step(0, StageEnvironment.None, recorder.Draw);

        result.Drew.ShouldBeTrue();
        result.View.ShouldBe(FillView.Final);
        result.KeepRunning.ShouldBeFalse();
        var draw = recorder.Draws.ShouldHaveSingleItem();
        TagOf(draw).ShouldBe(StageTagKind.None);
        DotsOf(draw).ShouldBe(Lab07ChartModel.DotLimit);
        draw.Layout[StageLayout.MonteCarloRasterSizeIndex].ShouldBe(Lab07ChartModel.RasterSide);
    }

    [Fact]
    public void Constructor_WarmModelOtherSeed_CatchesUpWithinBudget()
    {
        // A warm model of another seed is not the shown run's: the frame restarts its dots and
        // catches up a budget a frame, as a cold frame does.
        var session = Lab07Session.Open(En, AtDotLimit);
        var (model, raster) = Warm(session, new Seed(0x1234));
        var frame = new Lab07StageFrame(session, model, raster);
        frame.Model.ShouldNotBeNull().IsBehind.ShouldBeTrue();
        frame.Model.DotCount.ShouldBe(Lab07Session.PointReadsPerFrame);
        var recorder = new Recorder();
        var timestampMs = 0.0;

        frame.Step(timestampMs, StageEnvironment.None, recorder.Draw).Drew.ShouldBeTrue();
        StepUntilStopped(frame, recorder, ref timestampMs);

        var behind = recorder.Draws.Take(recorder.Draws.Count - 1).ToList();
        behind.ShouldNotBeEmpty();
        behind.ShouldAllBe(draw => TagOf(draw) == StageTagKind.Updating);
        behind.Select(DotsOf).ShouldBe(
            Enumerable.Range(2, behind.Count).Select(budgets => budgets * Lab07Session.PointReadsPerFrame));
        TagOf(recorder.Draws[^1]).ShouldBe(StageTagKind.None);
        DotsOf(recorder.Draws[^1]).ShouldBe(Lab07ChartModel.DotLimit);
        var point = session.Computation.Point(0);
        var dot = frame.Model.Dot(0);
        (dot.X, dot.Y, dot.Hit).ShouldBe((point.U1, point.U2, point.Hit));
    }

    [Fact]
    public void Constructor_NonReusableModel_Throws()
    {
        var session = Lab07Session.Open(En, Small);
        var shown = session.Shown.ShouldNotBeNull();
        var immutable = Lab07ChartModel.From(shown.Snapshot, shown.Parameters, session.Computation);

        Should.Throw<ArgumentException>(() => new Lab07StageFrame(session, immutable, new Lab07Raster()))
            .ParamName.ShouldBe("model");
        Should.Throw<ArgumentNullException>(() => new Lab07StageFrame(session, null!, new Lab07Raster()));
        Should.Throw<ArgumentNullException>(() => new Lab07StageFrame(session, Lab07ChartModel.Reusable(), null!));
    }

    // A started AtDotLimit frame caught up on its first seed's dots, then a new seed asked; returns
    // the first dot of the old seed's run.
    private static (Lab07StageFrame Frame, Recorder Recorder, Lab07Dot OldFirstDot) CaughtUpThenSeedChange(
        ref double timestampMs, ILab07Computation? computation = null)
    {
        var (frame, recorder) = Started(AtDotLimit, computation);
        StepUntilStopped(frame, recorder, ref timestampMs);
        TagOf(recorder.Draws[^1]).ShouldBe(StageTagKind.None);
        var oldFirstDot = frame.Model.ShouldNotBeNull().Dot(0);
        recorder.Draws.Clear();
        frame.Session.ApplySeed(new Seed(0x1234));
        return (frame, recorder, oldFirstDot);
    }

    [Fact]
    public void Step_SeedChangeAfterFill_HoldsThenCrossFadesOnce()
    {
        var timestampMs = 0.0;
        var (frame, recorder, oldFirstDot) = CaughtUpThenSeedChange(ref timestampMs);

        // The new seed's run fills in one hold-cap frame; its dots restart from empty and take
        // 20 000 / 6 000 frames to catch up, within the 1 s hold: every frame before holds.
        var results = StepUntilStopped(frame, recorder, ref timestampMs);
        var drawn = results.FindIndex(result => result.Drew);
        drawn.ShouldBeGreaterThan(0);
        results.Take(drawn).ShouldAllBe(result => result.View == FillView.Final && result.KeepRunning);

        // The first caught-up frame draws once, with the cross-fade, every dot and no tag.
        var draw = recorder.Draws.ShouldHaveSingleItem();
        draw.Transition.ShouldBe(Transition.CrossFade);
        TagOf(draw).ShouldBe(StageTagKind.None);
        DotsOf(draw).ShouldBe(Lab07ChartModel.DotLimit);

        // The dots are the new seed's points.
        var point = frame.Session.Computation.Point(0);
        var dot = frame.Model.ShouldNotBeNull().Dot(0);
        (dot.X, dot.Y, dot.Hit).ShouldBe((point.U1, point.U2, point.Hit));
        dot.ShouldNotBe(oldFirstDot);
    }

    [Fact]
    public void Step_SeedChange_CatchUpPastHoldLimit_DrawsWhatItHasWithUpdating()
    {
        var timestampMs = 0.0;
        var (frame, _, _) = CaughtUpThenSeedChange(ref timestampMs);
        var recorder = new Recorder();
        var start = timestampMs;

        // Frames 600 ms apart: the first two (6 000 and 12 000 dots) hold within 1 s of the first
        // stale frame; the third (18 000) is past it and draws what it has, the fourth catches up.
        var results = new List<LabStageFrameResult>();
        for (var i = 1; i <= 4; i++)
        {
            results.Add(frame.Step(start + i * 600, StageEnvironment.None, recorder.Draw));
        }

        results.Select(result => result.Drew).ShouldBe([false, false, true, true]);
        results.ShouldAllBe(result => result.View == FillView.Final);
        results.Take(3).ShouldAllBe(result => result.KeepRunning);
        results[3].KeepRunning.ShouldBeFalse();

        // The kept cross-fade is dropped: both draws without a transition.
        recorder.Draws.Select(draw => draw.Transition).ShouldBe([Transition.None, Transition.None]);
        TagOf(recorder.Draws[0]).ShouldBe(StageTagKind.Updating);
        DotsOf(recorder.Draws[0]).ShouldBe(3 * Lab07Session.PointReadsPerFrame);
        TagOf(recorder.Draws[1]).ShouldBe(StageTagKind.None);
        DotsOf(recorder.Draws[1]).ShouldBe(Lab07ChartModel.DotLimit);
    }

    [Fact]
    public void Step_SeedChange_ReducedMotion_HoldsThenDrawsWithoutTransition()
    {
        var timestampMs = 0.0;
        var (frame, recorder, _) = CaughtUpThenSeedChange(ref timestampMs);

        var results = new List<LabStageFrameResult>();
        for (var i = 0; i < 20 && (results.Count == 0 || results[^1].KeepRunning); i++)
        {
            results.Add(frame.Step(timestampMs += 16, StageEnvironment.ReducedMotion, recorder.Draw));
        }

        // The hold is the same under reduced motion; only the transition maps to none.
        results[^1].KeepRunning.ShouldBeFalse();
        results.Count.ShouldBeGreaterThan(1);
        results.Take(results.Count - 1).ShouldAllBe(result => !result.Drew && result.View == FillView.Final);
        results[^1].Drew.ShouldBeTrue();
        var draw = recorder.Draws.ShouldHaveSingleItem();
        draw.Transition.ShouldBe(Transition.None);
        TagOf(draw).ShouldBe(StageTagKind.None);
        DotsOf(draw).ShouldBe(Lab07ChartModel.DotLimit);
    }

    [Fact]
    public void Step_SeedChange_HoldClockContinuesFromFillHold()
    {
        // The new seed's run fills 10 000 points a frame: the fill holds one frame before the
        // final view, and the catch-up's 1 s counts from that first stale frame.
        var computation = new WatchedComputation();
        var timestampMs = 0.0;
        var (frame, _, _) = CaughtUpThenSeedChange(ref timestampMs, computation);
        computation.MaxPointsPerFill = 10_000;
        var recorder = new Recorder();
        var start = timestampMs;

        // Frames 400 ms apart: the fill holds at 400; the catch-up holds at 800 and 1 200 (800 ms
        // from the fill's hold); at 1 600 it is 1 200 ms from the fill's hold, past the limit,
        // though only 800 ms from the first final frame.
        var results = new List<LabStageFrameResult>();
        for (var i = 1; i <= 5; i++)
        {
            results.Add(frame.Step(start + i * 400, StageEnvironment.None, recorder.Draw));
        }

        results.Select(result => result.View).ShouldBe(
            [FillView.Hold, FillView.Final, FillView.Final, FillView.Final, FillView.Final]);
        results.Select(result => result.Drew).ShouldBe([false, false, false, true, true]);
        recorder.Draws.Select(draw => draw.Transition).ShouldBe([Transition.None, Transition.None]);
        TagOf(recorder.Draws[0]).ShouldBe(StageTagKind.Updating);
        DotsOf(recorder.Draws[0]).ShouldBe(3 * Lab07Session.PointReadsPerFrame);
        TagOf(recorder.Draws[1]).ShouldBe(StageTagKind.None);
        DotsOf(recorder.Draws[1]).ShouldBe(Lab07ChartModel.DotLimit);
    }

    [Fact]
    public void Step_Compact_ReadsAtMostTheCardDots()
    {
        // A card preview's frame past the dot limit: a compact model reads the card's 2 000 dots
        // and no raster, so it is never behind.
        var computation = new WatchedComputation();
        var session = Lab07Session.Open(En, PastDotLimit, computation);
        var frame = new Lab07StageFrame(session, compact: true);
        frame.Model.ShouldNotBeNull().IsBehind.ShouldBeFalse();
        frame.Model.IsCompact.ShouldBeTrue();
        var recorder = new Recorder();

        var result = frame.Step(0, StageEnvironment.None, recorder.Draw);

        result.Drew.ShouldBeTrue();
        result.KeepRunning.ShouldBeFalse();
        var draw = recorder.Draws.ShouldHaveSingleItem();
        TagOf(draw).ShouldBe(StageTagKind.None);
        DotsOf(draw).ShouldBe(Lab07ChartModel.SvgMaxDots);
        draw.Layout[StageLayout.MonteCarloRasterSizeIndex].ShouldBe(0);
        computation.PointReads.ShouldBeLessThanOrEqualTo(Lab07ChartModel.SvgMaxDots);
    }

    [Fact]
    public void Step_AboveLevel_FirstCompleteFrame_DrawsWithoutMorph()
    {
        // The injected level puts 41 x 50 above it.
        var session = Lab07Session.Open(
            En, "n=41&reps=50&t=41", new WatchedComputation { MaxPointsPerFill = 5 }, workWarningLevel: 2_000);
        session.ShowsWorkWarning.ShouldBeTrue();
        session.ApplyParameter(Lab07.EstimatorId, (int)Lab07Estimator.MeanValue).Transition.ShouldBe(Transition.Morph);
        var frame = new Lab07StageFrame(session);
        var recorder = new Recorder();

        // Before any result: the DEC-54 model without the caption, NoData set, no dots, drawn once.
        var first = frame.Step(0, StageEnvironment.None, recorder.Draw);
        first.View.ShouldBeOneOf(FillView.Hold, FillView.Updating);
        first.Drew.ShouldBeTrue();
        first.KeepRunning.ShouldBeTrue();
        session.HasResult.ShouldBeFalse();
        recorder.Draws.Count.ShouldBe(1);
        recorder.Draws[0].Transition.ShouldBe(Transition.None);
        recorder.Draws[0].Layout[StageLayout.MonteCarloHasCaptionIndex].ShouldBe(0);
        DotsOf(recorder.Draws[0]).ShouldBe(0);
        (FlagsOf(recorder.Draws[0]) & StageLayout.MonteCarloFlagNoData).ShouldBe(StageLayout.MonteCarloFlagNoData);
        ConvergenceMaxOf(recorder.Draws[0]).ShouldBe(Lab07ChartModel.AxesFor(session.Parameters).ConvergenceMax);
        var notComputed = frame.Model.ShouldNotBeNull();
        notComputed.HasCaption.ShouldBeFalse();
        notComputed.NoData.ShouldBeTrue();
        frame.Step(16, StageEnvironment.None, recorder.Draw).Drew.ShouldBeFalse();

        var timestampMs = 16.0;
        var final = StepUntilFinal(frame, recorder, ref timestampMs);

        final.Drew.ShouldBeTrue();
        final.ShownChanged.ShouldBeTrue();
        final.KeepRunning.ShouldBeFalse();
        session.HasResult.ShouldBeTrue();
        var last = recorder.Draws[^1];
        last.Transition.ShouldBe(Transition.None);
        last.Layout[StageLayout.MonteCarloHasCaptionIndex].ShouldBe(0);
        last.Layout[StageLayout.PrefixIndex].ShouldBe(41);
        DotsOf(last).ShouldBe(41);
        (FlagsOf(last) & StageLayout.MonteCarloFlagNoData).ShouldBe(0);
        TagOf(last).ShouldBe(StageTagKind.None);
        recorder.Draws.Take(recorder.Draws.Count - 1)
            .ShouldAllBe(draw => (draw.Layout[StageLayout.MonteCarloFlagsIndex] & StageLayout.MonteCarloFlagNoData) != 0);
    }
}
