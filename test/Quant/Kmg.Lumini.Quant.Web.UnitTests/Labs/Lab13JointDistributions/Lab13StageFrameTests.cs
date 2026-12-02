using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB13's per-frame step (spec Q-064, task 5): the model drag over the held axes that fills
// nothing (R2, Q-063 R4), the morph on release and the first complete frame above the level
// (DEC-54). Sizes stay small (n <= 240).
public class Lab13StageFrameTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    // A small complete run at the default model values.
    private const string Small = "n=120&t=120";

    private sealed class Recorder
    {
        public List<(double[] Geometry, int[] Layout, Transition Transition)> Draws { get; } = [];

        // The views are valid only during the call (spec Q-009, rule 24): keep copies.
        public void Draw(ReadOnlySpan<double> geometry, ReadOnlySpan<int> layout, Transition transition) =>
            Draws.Add((geometry.ToArray(), layout.ToArray(), transition));
    }

    private static (Lab13StageFrame Frame, Recorder Recorder) Started(
        string query, ILab13Computation? computation = null, int workWarningLevel = Lab13.WorkWarningLevel)
    {
        var frame = new Lab13StageFrame(Lab13Session.Open(En, query, computation, workWarningLevel));
        var recorder = new Recorder();
        frame.Step(0, StageEnvironment.None, recorder.Draw).View.ShouldBe(FillView.Final);
        recorder.Draws.Clear();
        return (frame, recorder);
    }

    private static Lab13Axes AxesOf((double[] Geometry, int[] Layout, Transition Transition) draw) =>
        new(draw.Geometry[StageLayout.JointXMinIndex],
            draw.Geometry[StageLayout.JointXMaxIndex],
            draw.Geometry[StageLayout.JointYMinIndex],
            draw.Geometry[StageLayout.JointYMaxIndex]);

    private static int FlagsOf((double[] Geometry, int[] Layout, Transition Transition) draw) =>
        draw.Layout[StageLayout.JointFlagsIndex];

    // Frames 16 ms apart until the frame shows the final result (at most limit frames); returns it.
    private static LabStageFrameResult StepUntilFinal(
        Lab13StageFrame frame, Recorder recorder, ref double timestampMs, StageEnvironment environment = StageEnvironment.None, int limit = 200)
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

    [Fact]
    public void Step_ModelDrag_BuildsWithTheHeldAxes()
    {
        var computation = new Lab13SessionTests.WatchedComputation();
        var (frame, recorder) = Started(Small, computation);
        var start = Lab13ChartModel.AxesFor(frame.Session.Parameters);
        var fills = computation.FillRequests.Count;
        var timestampMs = 0.0;

        // Each of the three model values moves over the complete run (R2, Q-063 R4).
        foreach (var (id, value) in new[] { (Lab13.CorrelationId, 0.8), (Lab13.ScaleXId, 1.5), (Lab13.ScaleYId, 0.7) })
        {
            frame.Session.ApplyParameter(id, value, drag: true).Applied.ShouldBeTrue();
            var step = frame.Step(timestampMs += 16, StageEnvironment.None, recorder.Draw);
            step.Drew.ShouldBeTrue();
            step.View.ShouldBe(FillView.Final);

            var draw = recorder.Draws[^1];
            draw.Transition.ShouldBe(Transition.None);
            AxesOf(draw).ShouldBe(start);
            draw.Layout[StageLayout.PrefixIndex].ShouldBe(120);
            draw.Layout[StageLayout.JointPointCountIndex].ShouldBe(120);
            frame.Session.HeldAxes.ShouldBe(start);
            var model = frame.Model.ShouldNotBeNull();
            model.Axes.ShouldBe(start);
            model.IsReusable.ShouldBeTrue();
        }

        // The last frame carries the dragged model values (the theory factor L), over the axes of
        // the drag's start.
        Lab13ChartModel.AxesFor(frame.Session.Parameters).ShouldNotBe(start);
        recorder.Draws[^1].Geometry[StageLayout.JointL11Index].ShouldBe(1.5, 1e-12);
        recorder.Draws[^1].Geometry[StageLayout.JointL21Index].ShouldBe(0.8 * 0.7, 1e-12);
        computation.FillRequests.Skip(fills).ShouldAllBe(request => request.MaxItems == 0);
    }

    [Fact]
    public void Step_ModelDragRelease_DrawsWithMorph()
    {
        var (frame, recorder) = Started(Small);
        var start = Lab13ChartModel.AxesFor(frame.Session.Parameters);
        frame.Session.ApplyParameter(Lab13.ScaleXId, 1.8, drag: true);
        frame.Step(16, StageEnvironment.None, recorder.Draw).Drew.ShouldBeTrue();
        AxesOf(recorder.Draws[^1]).ShouldBe(start);

        frame.Session.DragEnd().ShouldBeTrue();
        var timestampMs = 16.0;
        var release = StepUntilFinal(frame, recorder, ref timestampMs);

        release.Drew.ShouldBeTrue();
        var last = recorder.Draws[^1];
        last.Transition.ShouldBe(Transition.Morph);
        last.Layout[StageLayout.TagKindIndex].ShouldBe((int)StageTagKind.None);
        last.Layout[StageLayout.PrefixIndex].ShouldBe(120);
        AxesOf(last).ShouldBe(Lab13ChartModel.AxesFor(frame.Session.Parameters));
        AxesOf(last).ShouldNotBe(start);
        frame.Session.HeldAxes.ShouldBeNull();

        // Under reduced motion the release jumps.
        frame.Session.ApplyParameter(Lab13.ScaleYId, 1.4, drag: true);
        frame.Step(timestampMs += 16, StageEnvironment.ReducedMotion, recorder.Draw);
        frame.Session.DragEnd().ShouldBeTrue();
        StepUntilFinal(frame, recorder, ref timestampMs, StageEnvironment.ReducedMotion);

        recorder.Draws[^1].Transition.ShouldBe(Transition.None);
        AxesOf(recorder.Draws[^1]).ShouldBe(Lab13ChartModel.AxesFor(frame.Session.Parameters));
    }

    [Fact]
    public void Step_AboveLevel_FirstCompleteFrame_DrawsWithoutMorph()
    {
        // The injected level puts n = 240 above it; 50 points a fill take several frames.
        var session = Lab13Session.Open(
            En, "n=240&t=240", new Lab13SessionTests.WatchedComputation { MaxPointsPerFill = 50 }, workWarningLevel: 120);
        session.ShowsWorkWarning.ShouldBeTrue();
        session.ApplyParameter(Lab13.CorrelationId, 0.3).Transition.ShouldBe(Transition.Morph);
        var frame = new Lab13StageFrame(session);
        var recorder = new Recorder();

        // Before any result: the DEC-54 model without the caption, NoData set, no points, drawn once.
        var first = frame.Step(0, StageEnvironment.None, recorder.Draw);
        first.View.ShouldBeOneOf(FillView.Hold, FillView.Updating);
        first.Drew.ShouldBeTrue();
        first.KeepRunning.ShouldBeTrue();
        session.HasResult.ShouldBeFalse();
        recorder.Draws.Count.ShouldBe(1);
        recorder.Draws[0].Transition.ShouldBe(Transition.None);
        (FlagsOf(recorder.Draws[0]) & StageLayout.JointFlagHasCaption).ShouldBe(0);
        (FlagsOf(recorder.Draws[0]) & StageLayout.JointFlagNoData).ShouldBe(StageLayout.JointFlagNoData);
        recorder.Draws[0].Layout[StageLayout.JointPointCountIndex].ShouldBe(0);
        AxesOf(recorder.Draws[0]).ShouldBe(Lab13ChartModel.AxesFor(session.Parameters));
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
        last.Layout[StageLayout.PrefixIndex].ShouldBe(240);
        last.Layout[StageLayout.JointPointCountIndex].ShouldBe(240);
        last.Layout[StageLayout.TagKindIndex].ShouldBe((int)StageTagKind.None);
        (FlagsOf(last) & (StageLayout.JointFlagNoData | StageLayout.JointFlagHasCaption)).ShouldBe(0);
        recorder.Draws.Take(recorder.Draws.Count - 1)
            .ShouldAllBe(draw => (draw.Layout[StageLayout.JointFlagsIndex] & StageLayout.JointFlagNoData) != 0);
    }
}
