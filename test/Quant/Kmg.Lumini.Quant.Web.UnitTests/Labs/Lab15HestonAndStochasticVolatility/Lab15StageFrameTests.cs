using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB15's per-frame step (spec Q-069, task 6): the caps (the 40 maturity items over a drag's frames
// under the ceiling, the surface on release; rule 1), the warm model handed over on a reopen, the model drag over the held
// axes with the held surface marked, the morph on release, the hold until the surface is complete
// and DEC-46's Updating tag past 1 s without the panel marks, and a typed value left behind
// unmarked. The run is the 41 Smile items at the default or nearby parameters; a limit on the
// items a fill may reach stalls the surface. Spec Q-070, task 7: on Paths a path of StepCount
// path-steps per progress unit and the session's preview cap, the spot and log axes still during
// playback, every axis held during a K* drag, and a re-simulation's one morph on its last frame,
// at 100 paths of 52 steps.
public class Lab15StageFrameTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const int Items = Lab15Run.SmileMax;

    private const int MaturityItems = Lab15Run.SmileMaturityItemCount;

    private const int HeldFlags = StageLayout.SmileFlagSurfaceHeld | StageLayout.SmileFlagSmileHeld;

    // A small Paths run below the level (spec Q-070, *Acceptance*: paths <= 100, steps <= 52, T 1),
    // at its end: a link without t opens Paths at 0.
    private const string PathsQuery = "tab=paths&paths=100&steps=52&t=100";

    private const int PathsCount = 100;

    private const int PathsSteps = 52;

    private sealed class Recorder
    {
        public List<(double[] Geometry, int[] Layout, Transition Transition)> Draws { get; } = [];

        // The views are valid only during the call (spec Q-009, rule 24): keep copies.
        public void Draw(ReadOnlySpan<double> geometry, ReadOnlySpan<int> layout, Transition transition) =>
            Draws.Add((geometry.ToArray(), layout.ToArray(), transition));
    }

    // The default computation, counting every fill request and every retarget, with an optional
    // limit on the ready count a fill may reach, so the surface item waits.
    private sealed class CountingComputation : ILab15Computation
    {
        private readonly Lab15RunComputation _inner = new();

        public int? ReadyLimit { get; set; }

        public bool IsMoving
        {
            get => _inner.IsMoving;
            set => _inner.IsMoving = value;
        }

        public List<(int Target, int MaxItems)> FillRequests { get; } = [];

        public int Retargets { get; private set; }

        public int Ready => _inner.Ready;

        public int Max => _inner.Max;

        public void Retarget(Lab15Parameters parameters, Seed seed)
        {
            Retargets++;
            _inner.Retarget(parameters, seed);
        }

        public int Fill(int target, int maxItems)
        {
            FillRequests.Add((target, maxItems));
            var limited = ReadyLimit is { } limit ? Math.Min(target, Math.Max(limit, _inner.Ready)) : target;
            return _inner.Fill(limited, maxItems);
        }

        public Lab15Snapshot Snapshot(int progress) => _inner.Snapshot(progress);

        public Lab15Snapshot Provisional(int progress) => _inner.Provisional(progress);

        public double Spot(int path, int step) => _inner.Spot(path, step);

        public double Variance(int path, int step) => _inner.Variance(path, step);

        public bool ReachedZero(int path) => _inner.ReachedZero(path);
    }

    private static (Lab15StageFrame Frame, Recorder Recorder) Started(string? query, ILab15Computation? computation = null)
    {
        var frame = new Lab15StageFrame(Lab15Session.Open(En, query, computation));
        var recorder = new Recorder();
        frame.Step(0, StageEnvironment.None, recorder.Draw).View.ShouldBe(FillView.Final);
        recorder.Draws.Clear();
        return (frame, recorder);
    }

    private static Lab15Axes AxesOf((double[] Geometry, int[] Layout, Transition Transition) draw) =>
        new(draw.Geometry[StageLayout.SmileVolatilityMinIndex],
            draw.Geometry[StageLayout.SmileVolatilityMaxIndex],
            draw.Geometry[StageLayout.SmileMaturityMaxIndex]);

    private static int FlagsOf((double[] Geometry, int[] Layout, Transition Transition) draw) =>
        draw.Layout[StageLayout.SmileFlagsIndex];

    // A Paths draw's axes, as the Paths model's (no volatility axis).
    private static Lab15Axes PathsAxesOf((double[] Geometry, int[] Layout, Transition Transition) draw) =>
        new(double.NaN, double.NaN,
            draw.Geometry[StageLayout.HestonPathsMaturityIndex],
            draw.Geometry[StageLayout.HestonPathsSpotMinIndex],
            draw.Geometry[StageLayout.HestonPathsSpotMaxIndex],
            draw.Geometry[StageLayout.HestonPathsVarianceMaxIndex],
            draw.Geometry[StageLayout.HestonPathsLogMinIndex],
            draw.Geometry[StageLayout.HestonPathsLogMaxIndex],
            draw.Geometry[StageLayout.HestonPathsDensityMaxIndex]);

    // The Paths axes drawn: spot, variance, log and density.
    private static bool SameAxes(Lab15Axes a, Lab15Axes b) =>
        (a.SpotMin, a.SpotMax, a.VarianceMax, a.LogMin, a.LogMax, a.DensityMax)
        == (b.SpotMin, b.SpotMax, b.VarianceMax, b.LogMin, b.LogMax, b.DensityMax);

    // The axes of the session's shown result with its drawn surface.
    private static Lab15Axes ShownAxes(Lab15Session session)
    {
        var shown = session.Shown.ShouldNotBeNull();
        return Lab15ChartModel.AxesFor(shown.Parameters, shown.Snapshot, shown.Snapshot.Surface);
    }

    // Frames 16 ms apart until the frame shows the final result (at most limit frames); returns it.
    private static LabStageFrameResult StepUntilFinal(
        Lab15StageFrame frame, Recorder recorder, ref double timestampMs, StageEnvironment environment = StageEnvironment.None, int limit = 200)
    {
        for (var i = 0; i < limit; i++)
        {
            timestampMs += 16;
            var result = frame.Step(timestampMs, environment, recorder.Draw);
            if (result.View == FillView.Final)
            {
                return result;
            }
        }

        throw new ShouldAssertException($"No final frame within {limit} frames.");
    }

    // Provisional frames 16 ms apart until a model drag's run holds the 40 maturity items (several
    // frames at the defaults under the ceiling, DEC-565); returns the last frame's result.
    private static LabStageFrameResult StepDragUntilMaturities(Lab15StageFrame frame, Recorder recorder, ref double timestampMs)
    {
        for (var i = 0; i < MaturityItems; i++)
        {
            timestampMs += 16;
            var result = frame.Step(timestampMs, StageEnvironment.None, recorder.Draw);
            result.View.ShouldBe(FillView.Provisional);
            if (frame.Session.Ready == MaturityItems)
            {
                return result;
            }
        }

        throw new ShouldAssertException($"The drag did not reach {MaturityItems} items within {MaturityItems} frames.");
    }

    [Fact]
    public void Step_PassesTheCappedItems()
    {
        var computation = new CountingComputation();
        var (frame, recorder) = Started(null, computation);

        // A model drag's first frame asks for the 40 maturity items of the 41 (the preview cap); the
        // ceiling spreads them over frames.
        var fills = computation.FillRequests.Count;
        var timestampMs = 0.0;
        frame.Session.ApplyParameter(Lab15.VolOfVolId, 0.5, drag: true);
        StepDragUntilMaturities(frame, recorder, ref timestampMs);
        computation.FillRequests[fills].ShouldBe((Items, MaturityItems * Lab15Session.SmileItemWeight));
        recorder.Draws[^1].Layout[StageLayout.PrefixIndex].ShouldBe(MaturityItems);

        // The release fills the surface item with the hold cap, clamped to the one left, over
        // frames under the ceiling (spec Q-071 rules 6 and 7).
        frame.Session.DragEnd().ShouldBeTrue();
        StepUntilFinal(frame, recorder, ref timestampMs).View.ShouldBe(FillView.Final);
        computation.FillRequests[^1].ShouldBe((Items, Lab15Session.SmileItemWeight));
        recorder.Draws[^1].Layout[StageLayout.PrefixIndex].ShouldBe(Items);

        // A typed value fills all 41 with the hold cap, over frames under the ceiling.
        fills = computation.FillRequests.Count;
        frame.Session.ApplyTypedValue(Lab15.CorrelationId, "-0.5").Applied.ShouldBeTrue();
        StepUntilFinal(frame, recorder, ref timestampMs);
        computation.FillRequests[fills].ShouldBe((Items, Items * Lab15Session.SmileItemWeight));
        frame.Session.Ready.ShouldBe(Items);
    }

    [Fact]
    public void Reopen_WarmModelHandOver_DrawsWithoutRebuild()
    {
        // The island re-opens before the stage is live and updates its warm model for the new
        // shown result; the frame takes it over, and neither its construction nor its first frame
        // retargets, fills or builds another model.
        var computation = new CountingComputation();
        var session = Lab15Session.Open(En, null, computation);
        session.Reopen("xi=0.5&rho=0.3").ShouldBeTrue();
        var shown = session.Shown.ShouldNotBeNull();
        shown.Parameters.VolOfVol.ShouldBe(0.5);
        var warm = Lab15ChartModel.Reusable().Update(shown.Snapshot, shown.Parameters);
        var expected = warm.Pack();
        var (geometry, layout) = (expected.Geometry.ToArray(), expected.Layout.ToArray());
        var retargets = computation.Retargets;
        var fills = computation.FillRequests.Count;
        var recorder = new Recorder();

        var frame = new Lab15StageFrame(session, warm);
        var result = frame.Step(0, StageEnvironment.None, recorder.Draw);

        frame.Model.ShouldBeSameAs(warm);
        result.Drew.ShouldBeTrue();
        result.View.ShouldBe(FillView.Final);
        var draw = recorder.Draws.ShouldHaveSingleItem();
        draw.Geometry.ShouldBe(geometry);
        draw.Layout.ShouldBe(layout);
        draw.Layout[StageLayout.KindIndex].ShouldBe(StageLayout.KindSmile);
        computation.Retargets.ShouldBe(retargets);
        computation.FillRequests.Skip(fills).ShouldAllBe(request => request.MaxItems == 0);

        // A model that is not reusable cannot be handed over.
        Should.Throw<ArgumentException>(() => new Lab15StageFrame(session, Lab15ChartModel.From(shown.Snapshot, shown.Parameters)))
            .ParamName.ShouldBe("model");
        Should.Throw<ArgumentNullException>(() => new Lab15StageFrame(session, null!));
    }

    [Fact]
    public void Step_ModelDrag_BuildsWithTheHeldAxes()
    {
        var (frame, recorder) = Started(null);
        var start = ShownAxes(frame.Session);
        var timestampMs = 0.0;

        // xi, rho and T each move: every frame provisional, filling at most the 40 maturity items
        // under the ceiling, and drawn in the drag-start axes while the values would move them.
        foreach (var (id, value) in new[] { (Lab15.VolOfVolId, 1.2), (Lab15.CorrelationId, 0.5), (Lab15.MaturityId, 2.0) })
        {
            frame.Session.ApplyParameter(id, value, drag: true);
            var step = frame.Step(timestampMs += 16, StageEnvironment.None, recorder.Draw);
            step.Drew.ShouldBeTrue(id);
            step.View.ShouldBe(FillView.Provisional, id);

            var draw = recorder.Draws[^1];
            draw.Transition.ShouldBe(Transition.None, id);
            AxesOf(draw).ShouldBe(start, id);
            draw.Layout[StageLayout.PrefixIndex].ShouldBeInRange(1, MaturityItems, id);
            var model = frame.Model.ShouldNotBeNull();
            model.IsReusable.ShouldBeTrue(id);
            model.Axes.ShouldBe(start, id);
        }

        frame.Session.HeldAxes.ShouldBe(start);
        var shown = frame.Session.Shown!;
        Lab15ChartModel.AxesFor(shown.Parameters, shown.Snapshot, null).ShouldNotBe(start);
    }

    [Fact]
    public void Step_ModelDragRelease_DrawsWithMorph()
    {
        var (frame, recorder) = Started(null);
        var start = ShownAxes(frame.Session);
        frame.Session.ApplyParameter(Lab15.VolOfVolId, 1.2, drag: true);
        frame.Step(16, StageEnvironment.None, recorder.Draw).Drew.ShouldBeTrue();
        AxesOf(recorder.Draws[^1]).ShouldBe(start);

        frame.Session.DragEnd().ShouldBeTrue();
        var timestampMs = 16.0;
        var release = StepUntilFinal(frame, recorder, ref timestampMs);

        release.Drew.ShouldBeTrue();
        var last = recorder.Draws[^1];
        last.Transition.ShouldBe(Transition.Morph);
        last.Layout[StageLayout.TagKindIndex].ShouldBe((int)StageTagKind.None);
        last.Layout[StageLayout.PrefixIndex].ShouldBe(Items);
        (FlagsOf(last) & HeldFlags).ShouldBe(0);
        AxesOf(last).ShouldBe(ShownAxes(frame.Session));
        AxesOf(last).ShouldNotBe(start);
        frame.Session.HeldAxes.ShouldBeNull();

        // Under reduced motion the release jumps.
        frame.Session.ApplyParameter(Lab15.MaturityId, 2, drag: true);
        frame.Step(timestampMs += 16, StageEnvironment.ReducedMotion, recorder.Draw);
        frame.Session.DragEnd().ShouldBeTrue();
        StepUntilFinal(frame, recorder, ref timestampMs, StageEnvironment.ReducedMotion);

        recorder.Draws[^1].Transition.ShouldBe(Transition.None);
        AxesOf(recorder.Draws[^1]).ShouldBe(ShownAxes(frame.Session));
    }

    [Fact]
    public void Step_ModelDrag_PacksSurfaceHeldFlag()
    {
        var (frame, recorder) = Started(null);

        // Once the drag's frames hold the 40 maturity items, the smile and term structure are exact
        // and the surface is the last complete one: marked held (bit 3), the smile not (bit 4), and
        // no stage-level tag.
        var timestampMs = 0.0;
        frame.Session.ApplyParameter(Lab15.VolOfVolId, 0.5, drag: true);
        StepDragUntilMaturities(frame, recorder, ref timestampMs);

        var draw = recorder.Draws[^1];
        (FlagsOf(draw) & StageLayout.SmileFlagSurfaceHeld).ShouldBe(StageLayout.SmileFlagSurfaceHeld);
        (FlagsOf(draw) & StageLayout.SmileFlagSmileHeld).ShouldBe(0);
        draw.Layout[StageLayout.TagKindIndex].ShouldBe((int)StageTagKind.None);
        var model = frame.Model.ShouldNotBeNull();
        model.HoldsSurface.ShouldBeTrue();
        model.MarksHeldSurface.ShouldBeTrue();
        model.HoldsSmile.ShouldBeFalse();
    }

    [Fact]
    public void Step_ModelDragRelease_HoldsViewUntilSurfaceThenMorphs()
    {
        var computation = new CountingComputation();
        var (frame, recorder) = Started(null, computation);
        var timestampMs = 0.0;
        frame.Session.ApplyParameter(Lab15.VolOfVolId, 0.5, drag: true);
        StepDragUntilMaturities(frame, recorder, ref timestampMs).Drew.ShouldBeTrue();
        var draws = recorder.Draws.Count;

        // The surface item waits: the release's frames hold the last view and draw nothing.
        computation.ReadyLimit = MaturityItems;
        frame.Session.DragEnd().ShouldBeTrue();
        for (var i = 0; i < 3; i++)
        {
            var hold = frame.Step(timestampMs += 16, StageEnvironment.None, recorder.Draw);
            hold.View.ShouldBe(FillView.Hold);
            hold.Drew.ShouldBeFalse();
            hold.KeepRunning.ShouldBeTrue();
        }

        recorder.Draws.Count.ShouldBe(draws);

        // The surface fills over frames under the ceiling (spec Q-071 rules 6 and 7); the frame it
        // completes draws once, with the release's morph and without the marks.
        computation.ReadyLimit = null;
        var final = StepUntilFinal(frame, recorder, ref timestampMs);

        final.View.ShouldBe(FillView.Final);
        final.Drew.ShouldBeTrue();
        recorder.Draws.Count.ShouldBe(draws + 1);
        var last = recorder.Draws[^1];
        last.Transition.ShouldBe(Transition.Morph);
        last.Layout[StageLayout.PrefixIndex].ShouldBe(Items);
        last.Layout[StageLayout.TagKindIndex].ShouldBe((int)StageTagKind.None);
        (FlagsOf(last) & HeldFlags).ShouldBe(0);
    }

    [Fact]
    public void Step_ModelDragReleasePastOneSecond_PacksUpdatingWithoutMark()
    {
        var computation = new CountingComputation();
        var (frame, recorder) = Started(null, computation);
        var timestampMs = 0.0;
        frame.Session.ApplyParameter(Lab15.VolOfVolId, 0.5, drag: true);
        StepDragUntilMaturities(frame, recorder, ref timestampMs);
        (FlagsOf(recorder.Draws[^1]) & StageLayout.SmileFlagSurfaceHeld).ShouldBe(StageLayout.SmileFlagSurfaceHeld);

        computation.ReadyLimit = MaturityItems;
        frame.Session.DragEnd().ShouldBeTrue();
        var holdStartMs = timestampMs += 16;
        frame.Step(holdStartMs, StageEnvironment.None, recorder.Draw).View.ShouldBe(FillView.Hold);

        // Past 1 s the hold re-packs the kept view once with DEC-46's Updating tag: the panel marks
        // are gone, so the canvas tags the stage, not the held surface.
        timestampMs = holdStartMs + FillPolicy.UpdatingAfterMs + 16;
        var updating = frame.Step(timestampMs, StageEnvironment.None, recorder.Draw);

        updating.View.ShouldBe(FillView.Updating);
        updating.Drew.ShouldBeTrue();
        var draw = recorder.Draws[^1];
        draw.Transition.ShouldBe(Transition.None);
        draw.Layout[StageLayout.TagKindIndex].ShouldBe((int)StageTagKind.Updating);
        (FlagsOf(draw) & HeldFlags).ShouldBe(0);
        draw.Layout[StageLayout.PrefixIndex].ShouldBe(MaturityItems);
        frame.Model.ShouldNotBeNull().MarksHeldSurface.ShouldBeFalse();

        // The surface completes: the morph clears the tag.
        computation.ReadyLimit = null;
        StepUntilFinal(frame, recorder, ref timestampMs).Drew.ShouldBeTrue();
        recorder.Draws[^1].Transition.ShouldBe(Transition.Morph);
        recorder.Draws[^1].Layout[StageLayout.TagKindIndex].ShouldBe((int)StageTagKind.None);
    }

    [Fact]
    public void Step_PathsPassesItemsPerUnit()
    {
        // An injected preview cap that fits 20 paths of 52 steps (at least min(10, paths), so a
        // model drag previews, DEC-583): the frame's policy is built with the session's preview cap
        // (question 25), so the drag's first frame asks for that cap in path-steps.
        var computation = new CountingComputation();
        var session = Lab15Session.Open(En, PathsQuery, computation, previewItemsPerFrame: 20 * PathsSteps);
        var frame = new Lab15StageFrame(session);
        var recorder = new Recorder();
        frame.Step(0, StageEnvironment.None, recorder.Draw).View.ShouldBe(FillView.Final);
        session.StepCount.ShouldBe(PathsSteps);
        session.Playback.Progress.ShouldBe(PathsCount);

        var fills = computation.FillRequests.Count;
        session.ApplyParameter(Lab15.VolOfVolId, 0.5, drag: true).Applied.ShouldBeTrue();
        frame.Step(16, StageEnvironment.None, recorder.Draw).View.ShouldBe(FillView.Provisional);
        computation.FillRequests[fills].MaxItems.ShouldBe(session.PreviewItemCap);
        session.DragEnd().ShouldBeTrue();
        var timestampMs = 16.0;
        StepUntilFinal(frame, recorder, ref timestampMs);

        // A typed value re-simulates every path with the hold cap, clamped to the paths left: one
        // progress unit is one path of StepCount path-steps.
        fills = computation.FillRequests.Count;
        session.ApplyTypedValue(Lab15.CorrelationId, "-0.5").Applied.ShouldBeTrue();
        StepUntilFinal(frame, recorder, ref timestampMs);
        computation.FillRequests[fills].ShouldBe(
            (PathsCount, Math.Min(Lab15Session.HoldItemsPerFrame, PathsCount * session.StepCount)));
        recorder.Draws[^1].Layout[StageLayout.KindIndex].ShouldBe(StageLayout.KindHestonPaths);
        recorder.Draws[^1].Layout[StageLayout.PrefixIndex].ShouldBe(PathsCount);
    }

    [Fact]
    public void Step_Playback_HoldsSpotAndLogAxes()
    {
        // Rule 2: the spot and log axes come from the parameters alone, so playback from 0 to the
        // paths never moves them; the variance and density axes may follow the data.
        var (frame, recorder) = Started(PathsQuery);
        var session = frame.Session;
        var expected = Lab15PathsChartModel.AxesFor(session.Parameters, null, null);
        session.Playback.Restart();
        session.Playback.Play().ShouldBeTrue();

        var timestampMs = 0.0;
        for (var i = 0; i < 200 && session.Playback.State == PlaybackState.Playing; i++)
        {
            frame.Step(timestampMs += 16, StageEnvironment.None, recorder.Draw);
        }

        session.Playback.State.ShouldBe(PlaybackState.Completed);
        recorder.Draws.Count.ShouldBeGreaterThan(10);
        recorder.Draws.Select(draw => draw.Layout[StageLayout.PrefixIndex]).ShouldBeInOrder();
        recorder.Draws[^1].Layout[StageLayout.PrefixIndex].ShouldBe(PathsCount);
        foreach (var draw in recorder.Draws)
        {
            draw.Layout[StageLayout.KindIndex].ShouldBe(StageLayout.KindHestonPaths);
            var axes = PathsAxesOf(draw);
            (axes.SpotMin, axes.SpotMax, axes.LogMin, axes.LogMax)
                .ShouldBe((expected.SpotMin, expected.SpotMax, expected.LogMin, expected.LogMax));
        }

        session.HeldAxes.ShouldBeNull();
    }

    [Fact]
    public void KStarDrag_HoldsAxes()
    {
        // Rule 2: a K* drag holds every Paths axis (OnMoveStarting) while the check strike moves;
        // its release redraws at once with no morph (DEC-582).
        var (frame, recorder) = Started(PathsQuery);
        var session = frame.Session;
        var start = frame.Model.ShouldNotBeNull().Axes;
        var startStrike = frame.Model.Paths.ShouldNotBeNull().LogStrike;

        var timestampMs = 0.0;
        foreach (var multiple in new[] { 1.4, 0.6, 1.9 })
        {
            session.ApplyParameter(Lab15.CheckMoneynessId, multiple, drag: true).Applied.ShouldBeTrue();
            var held = session.HeldAxes.ShouldNotBeNull();
            frame.Step(timestampMs += 16, StageEnvironment.None, recorder.Draw).Drew.ShouldBeTrue();

            var draw = recorder.Draws[^1];
            draw.Transition.ShouldBe(Transition.None);
            SameAxes(PathsAxesOf(draw), held).ShouldBeTrue();
            SameAxes(held, start).ShouldBeTrue();
            draw.Geometry[StageLayout.HestonPathsLogStrikeIndex].ShouldNotBe(startStrike);
        }

        session.DragEnd().ShouldBeTrue();
        session.HeldAxes.ShouldBeNull();
        StepUntilFinal(frame, recorder, ref timestampMs);
        recorder.Draws[^1].Transition.ShouldBe(Transition.None);
    }

    [Fact]
    public void Resimulation_MovedAxis_MorphsOnLastFrame()
    {
        // A typed theta re-simulates every path (DEC-582: a morph) and raises the variance axis
        // (4 theta): while the re-simulation fills, the frames hold the last view and draw
        // nothing; its last frame draws once, with the morph, on the moved axis.
        var computation = new CountingComputation();
        var (frame, recorder) = Started(PathsQuery, computation);
        var before = frame.Model.ShouldNotBeNull().Axes;

        computation.ReadyLimit = PathsCount / 2;
        frame.Session.ApplyTypedValue(Lab15.LongRunVarianceId, "0.2").Transition.ShouldBe(Transition.Morph);
        var timestampMs = 0.0;
        for (var i = 0; i < 3; i++)
        {
            var hold = frame.Step(timestampMs += 16, StageEnvironment.None, recorder.Draw);
            hold.View.ShouldBe(FillView.Hold);
            hold.Drew.ShouldBeFalse();
        }

        recorder.Draws.ShouldBeEmpty();

        computation.ReadyLimit = null;
        StepUntilFinal(frame, recorder, ref timestampMs).Drew.ShouldBeTrue();
        var last = recorder.Draws.ShouldHaveSingleItem();
        last.Transition.ShouldBe(Transition.Morph);
        last.Layout[StageLayout.PrefixIndex].ShouldBe(PathsCount);
        var after = PathsAxesOf(last);
        after.VarianceMax.ShouldBeGreaterThan(before.VarianceMax);
        after.VarianceMax.ShouldBeGreaterThanOrEqualTo(4 * 0.2);
    }

    [Fact]
    public void Step_TypedValue_SurfaceBehind_HoldsUnmarked()
    {
        var computation = new CountingComputation();
        var (frame, recorder) = Started(null, computation);
        var complete = recorder.Draws.Count;

        // A discrete change whose surface item waits: the frames hold the last complete view, never
        // marked (DEC-46), and past 1 s re-pack it with the Updating tag.
        computation.ReadyLimit = MaturityItems;
        frame.Session.ApplyTypedValue(Lab15.VolOfVolId, "0.6").Applied.ShouldBeTrue();
        frame.Session.IsContinuousMove.ShouldBeFalse();
        var hold = frame.Step(16, StageEnvironment.None, recorder.Draw);
        hold.View.ShouldBe(FillView.Hold);
        hold.Drew.ShouldBeFalse();
        recorder.Draws.Count.ShouldBe(complete);
        frame.Session.Ready.ShouldBeInRange(1, MaturityItems);

        var updating = frame.Step(16 + FillPolicy.UpdatingAfterMs + 16, StageEnvironment.None, recorder.Draw);
        updating.View.ShouldBe(FillView.Updating);
        var draw = recorder.Draws.ShouldHaveSingleItem();
        draw.Layout[StageLayout.TagKindIndex].ShouldBe((int)StageTagKind.Updating);
        draw.Layout[StageLayout.PrefixIndex].ShouldBe(Items);
        (FlagsOf(draw) & HeldFlags).ShouldBe(0);

        // The surface completes: one morph to the new state, unmarked and untagged.
        computation.ReadyLimit = null;
        var timestampMs = 16 + FillPolicy.UpdatingAfterMs + 16;
        StepUntilFinal(frame, recorder, ref timestampMs).Drew.ShouldBeTrue();
        var last = recorder.Draws[^1];
        last.Transition.ShouldBe(Transition.Morph);
        last.Layout[StageLayout.TagKindIndex].ShouldBe((int)StageTagKind.None);
        (FlagsOf(last) & HeldFlags).ShouldBe(0);
        frame.Session.Shown!.Parameters.VolOfVol.ShouldBe(0.6);
    }
}
