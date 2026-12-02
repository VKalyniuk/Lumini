using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB11's per-frame step (spec Q-038, task 5): one work item per progress unit (R1), the model
// drag's provisional frames over the held scales with the held surfaces tagged Updating (question
// 15, DEC-353), the morph on release and the warm model handed over on reopen. The run is the
// default grid (2 850 items), as every LAB11 test.
public class Lab11StageFrameTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const int Items = Lab11Grid.WorkItems;

    private sealed class Recorder
    {
        public List<(double[] Geometry, int[] Layout, Transition Transition)> Draws { get; } = [];

        // The views are valid only during the call (spec Q-009, rule 24): keep copies.
        public void Draw(ReadOnlySpan<double> geometry, ReadOnlySpan<int> layout, Transition transition) =>
            Draws.Add((geometry.ToArray(), layout.ToArray(), transition));
    }

    // The default computation, counting every fill request.
    private sealed class CountingComputation : ILab11Computation
    {
        private readonly Lab11RunComputation _inner = new();

        public List<(int Target, int MaxItems)> FillRequests { get; } = [];

        public int Ready => _inner.Ready;

        public int Max => _inner.Max;

        public void Retarget(Lab11Parameters parameters, Seed seed) => _inner.Retarget(parameters, seed);

        public int Fill(int target, int maxItems)
        {
            FillRequests.Add((target, maxItems));
            return _inner.Fill(target, maxItems);
        }

        public Lab11Snapshot Snapshot(int progress) => _inner.Snapshot(progress);

        public Lab11Snapshot Provisional(int progress) => _inner.Provisional(progress);
    }

    private static (Lab11StageFrame Frame, Recorder Recorder) Started(string? query, ILab11Computation? computation = null)
    {
        var frame = new Lab11StageFrame(Lab11Session.Open(En, query, computation));
        var recorder = new Recorder();
        frame.Step(0, StageEnvironment.None, recorder.Draw).View.ShouldBe(FillView.Final);
        recorder.Draws.Clear();
        return (frame, recorder);
    }

    private static (double Min, double Max) ScaleOf((double[] Geometry, int[] Layout, Transition Transition) draw) =>
        (draw.Geometry[StageLayout.LocalVolatilityScaleMinIndex], draw.Geometry[StageLayout.LocalVolatilityScaleMaxIndex]);

    private static StageTagKind TagOf((double[] Geometry, int[] Layout, Transition Transition) draw) =>
        (StageTagKind)draw.Layout[StageLayout.TagKindIndex];

    // The scales a complete result of the session's current parameters has.
    private static Lab11Scales OwnScales(Lab11Session session) =>
        Lab11ChartModel.ScalesFor(session.Theory, session.Shown!.Snapshot.MaxInteriorError, session.Parameters.SliceMaturity);

    // Frames 16 ms apart until the frame shows the final result (at most limit frames); returns it.
    private static LabStageFrameResult StepUntilFinal(
        Lab11StageFrame frame, Recorder recorder, ref double timestampMs, int limit = 20)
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

    [Fact]
    public void Step_PassesOneItemPerUnit()
    {
        // A discrete model change restarts the run: the fill aims at the run's 2 850 items and
        // each frame's cap is the hold cap, clamped to the items left - counted one item per unit.
        var computation = new CountingComputation();
        var (frame, recorder) = Started(null, computation);
        var fills = computation.FillRequests.Count;
        frame.Session.ApplyParameter(Lab11.SkewId, -0.1).Applied.ShouldBeTrue();

        var timestampMs = 0.0;
        var final = StepUntilFinal(frame, recorder, ref timestampMs);

        final.Drew.ShouldBeTrue();
        const int Hold = Lab11Session.HoldItemsPerFrame;
        var expected = new List<(int Target, int MaxItems)>();
        for (var left = Items; left > 0; left -= Hold)
        {
            expected.Add((Items, Math.Min(Hold, left)));
        }

        computation.FillRequests.Skip(fills).Where(request => request.MaxItems > 0).ShouldBe(expected);
        frame.Session.Ready.ShouldBe(Items);
    }

    [Fact]
    public void Step_ModelDrag_DrawsHeldSurfacesWithUpdatingTag()
    {
        // The default surface is Recovered. A skew drag restarts the run: its provisional frame
        // stops at the preview cap, every stage but the implied volatilities complete.
        var (frame, recorder) = Started(null);
        var start = OwnScales(frame.Session);

        frame.Session.ApplyParameter(Lab11.SkewId, 0.5, drag: true).Applied.ShouldBeTrue();
        var step = frame.Step(16, StageEnvironment.None, recorder.Draw);

        step.View.ShouldBe(FillView.Provisional);
        step.Drew.ShouldBeTrue();
        var draw = recorder.Draws.ShouldHaveSingleItem();
        draw.Transition.ShouldBe(Transition.None);
        draw.Layout[StageLayout.VersionIndex].ShouldBe(StageLayout.Version);
        draw.Layout[StageLayout.KindIndex].ShouldBe(StageLayout.KindLocalVolatility);

        // Built over the drag-start scales (DEC-353), not the new parameters' own.
        frame.Session.HeldScales.ShouldBe(start);
        ScaleOf(draw).ShouldBe(Lab11ChartModel.ScaleOf(Lab11Surface.Recovered, start));
        Lab11ChartModel.VolatilityScale(frame.Session.Theory).ShouldNotBe((start.VolatilityMin, start.VolatilityMax));

        // The implied stage is held from the last complete run, and the slice's implied line
        // shows it: the frame is tagged Updating (never Provisional, question 15).
        var model = frame.Model.ShouldNotBeNull();
        model.HeldStages.HasFlag(Lab11Stages.Implied).ShouldBeTrue();
        model.HoldsVisible.ShouldBeTrue();
        TagOf(draw).ShouldBe(StageTagKind.Updating);
        model.IsReusable.ShouldBeTrue();

        // The next drag frame keeps the scales and the tag.
        frame.Session.ApplyParameter(Lab11.SkewId, 0.4, drag: true);
        frame.Step(32, StageEnvironment.None, recorder.Draw).Drew.ShouldBeTrue();
        ScaleOf(recorder.Draws[^1]).ShouldBe(Lab11ChartModel.ScaleOf(Lab11Surface.Recovered, start));
        TagOf(recorder.Draws[^1]).ShouldBe(StageTagKind.Updating);
    }

    [Fact]
    public void Step_ModelDrag_LocalSelectedWithImpliedSliceHeld_SetsUpdatingTag()
    {
        // The true local surface needs no stage, so the heatmap is never held; the slice's implied
        // line is, while the implied stage is incomplete (question 15).
        var (frame, recorder) = Started("surface=local");

        frame.Session.ApplyParameter(Lab11.CurvatureId, 0.3, drag: true).Applied.ShouldBeTrue();
        frame.Step(16, StageEnvironment.None, recorder.Draw).View.ShouldBe(FillView.Provisional);

        var model = frame.Model.ShouldNotBeNull();
        model.Surface.ShouldBe(Lab11Surface.Local);
        model.HeldStages.HasFlag(Lab11Stages.Implied).ShouldBeTrue();
        model.HoldsVisible.ShouldBeTrue();
        TagOf(recorder.Draws.ShouldHaveSingleItem()).ShouldBe(StageTagKind.Updating);
    }

    [Fact]
    public void Step_Release_DrawsCompleteWithMorphAndClearsTag()
    {
        var (frame, recorder) = Started(null);
        var start = OwnScales(frame.Session);
        frame.Session.ApplyParameter(Lab11.SkewId, 0.5, drag: true);
        frame.Step(16, StageEnvironment.None, recorder.Draw).View.ShouldBe(FillView.Provisional);
        TagOf(recorder.Draws[^1]).ShouldBe(StageTagKind.Updating);

        frame.Session.DragEnd().ShouldBeTrue();
        var timestampMs = 16.0;
        var release = StepUntilFinal(frame, recorder, ref timestampMs);

        // The release fills the rest and draws the complete run once, morphing to its own scales.
        release.Drew.ShouldBeTrue();
        release.KeepRunning.ShouldBeFalse();
        frame.Session.Ready.ShouldBe(Items);
        frame.Session.HeldScales.ShouldBeNull();
        var last = recorder.Draws[^1];
        last.Transition.ShouldBe(Transition.Morph);
        TagOf(last).ShouldBe(StageTagKind.None);
        var own = OwnScales(frame.Session);
        ScaleOf(last).ShouldBe(Lab11ChartModel.ScaleOf(Lab11Surface.Recovered, own));
        ScaleOf(last).ShouldNotBe(Lab11ChartModel.ScaleOf(Lab11Surface.Recovered, start));
        var model = frame.Model.ShouldNotBeNull();
        model.HeldStages.ShouldBe(Lab11Stages.None);
        model.HoldsVisible.ShouldBeFalse();

        // Every frame between the drag and the final one kept the Updating tag.
        recorder.Draws.Take(recorder.Draws.Count - 1).ShouldAllBe(draw => draw.Layout[StageLayout.TagKindIndex] == (int)StageTagKind.Updating);
    }

    [Fact]
    public void Step_Reopen_HandsOverWarmModel()
    {
        // The island's warm model, updated for the shown result before the stage is live and again
        // after a re-open from a new query (as Lab08's): the frame takes it over.
        var session = Lab11Session.Open(En, null);
        var warm = Lab11ChartModel.Reusable();
        var shown = session.Shown.ShouldNotBeNull();
        warm.Update(shown.Snapshot, shown.Parameters, session.HeldScales);
        session.Reopen("surface=implied&noise=0.01").ShouldBeTrue();
        shown = session.Shown.ShouldNotBeNull();
        warm.Update(shown.Snapshot, shown.Parameters, session.HeldScales);
        var recorder = new Recorder();

        var frame = new Lab11StageFrame(session, warm);
        var result = frame.Step(0, StageEnvironment.None, recorder.Draw);

        frame.Model.ShouldBeSameAs(warm);
        result.Drew.ShouldBeTrue();
        result.View.ShouldBe(FillView.Final);
        var draw = recorder.Draws.ShouldHaveSingleItem();
        draw.Layout[StageLayout.LocalVolatilitySurfaceIndex].ShouldBe((int)Lab11Surface.Implied);
        TagOf(draw).ShouldBe(StageTagKind.None);
        warm.Surface.ShouldBe(Lab11Surface.Implied);
        draw.Geometry[StageLayout.LocalVolatilitySliceMaturityIndex].ShouldBe(shown.Parameters.SliceMaturity);

        // Only a reusable model is taken over.
        var immutable = Lab11ChartModel.From(shown.Snapshot, shown.Parameters);
        Should.Throw<ArgumentException>(() => new Lab11StageFrame(session, immutable)).ParamName.ShouldBe("model");
        Should.Throw<ArgumentNullException>(() => new Lab11StageFrame(session, null!));
    }
}
