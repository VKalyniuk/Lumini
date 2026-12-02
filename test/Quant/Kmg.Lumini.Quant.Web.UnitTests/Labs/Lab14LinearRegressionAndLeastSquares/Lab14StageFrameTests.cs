using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB14's per-frame step (spec Q-066, task 6), as LAB09's: a drag of a data slider, of the trial
// line or of the extra point over the held axes that fills nothing (rule 2, Q-065 R2), the morph
// on release and the first complete frame above the level (DEC-54). Sizes stay small (n <= 240).
public class Lab14StageFrameTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    // A small complete run at the default model values.
    private const string Small = "n=100&t=100";

    private sealed class Recorder
    {
        public List<(double[] Geometry, int[] Layout, Transition Transition)> Draws { get; } = [];

        // The views are valid only during the call (spec Q-009, rule 24): keep copies.
        public void Draw(ReadOnlySpan<double> geometry, ReadOnlySpan<int> layout, Transition transition) =>
            Draws.Add((geometry.ToArray(), layout.ToArray(), transition));
    }

    private static (Lab14StageFrame Frame, Recorder Recorder) Started(
        string query, ILab14Computation? computation = null, int workWarningLevel = Lab14.WorkWarningLevel)
    {
        var frame = new Lab14StageFrame(Lab14Session.Open(En, query, computation, workWarningLevel));
        var recorder = new Recorder();
        frame.Step(0, StageEnvironment.None, recorder.Draw).View.ShouldBe(FillView.Final);
        recorder.Draws.Clear();
        return (frame, recorder);
    }

    private static Lab14Axes AxesOf((double[] Geometry, int[] Layout, Transition Transition) draw) =>
        new(draw.Geometry[StageLayout.RegressionXMinIndex],
            draw.Geometry[StageLayout.RegressionXMaxIndex],
            draw.Geometry[StageLayout.RegressionYMinIndex],
            draw.Geometry[StageLayout.RegressionYMaxIndex],
            draw.Geometry[StageLayout.RegressionResidualMaxIndex]);

    private static int FlagsOf((double[] Geometry, int[] Layout, Transition Transition) draw) =>
        draw.Layout[StageLayout.RegressionFlagsIndex];

    // Frames 16 ms apart until the frame shows the final result (at most limit frames); returns it.
    private static LabStageFrameResult StepUntilFinal(
        Lab14StageFrame frame, Recorder recorder, ref double timestampMs, StageEnvironment environment = StageEnvironment.None, int limit = 200)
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
        var computation = new Lab14SessionTests.WatchedComputation();
        var (frame, recorder) = Started(Small, computation);
        var start = Lab14ChartModel.AxesFor(frame.Session.Parameters);
        var fills = computation.FillRequests.Count;
        var timestampMs = 0.0;

        // The four data sliders and the trial line move over the complete run (rule 2, Q-065 R2).
        foreach (var (id, value) in new[]
        {
            (Lab14.InterceptId, 2.0), (Lab14.SlopeId, 2.5), (Lab14.NoiseId, 2.0), (Lab14.HeteroskedasticityId, 0.5),
            (Lab14.TrialInterceptId, 1.5), (Lab14.TrialSlopeId, -0.4),
        })
        {
            frame.Session.ApplyParameter(id, value, drag: true).Applied.ShouldBeTrue();
            var step = frame.Step(timestampMs += 16, StageEnvironment.None, recorder.Draw);
            step.Drew.ShouldBeTrue();
            step.View.ShouldBe(FillView.Final);

            var draw = recorder.Draws[^1];
            draw.Transition.ShouldBe(Transition.None);
            AxesOf(draw).ShouldBe(start);
            draw.Layout[StageLayout.PrefixIndex].ShouldBe(100);
            draw.Layout[StageLayout.RegressionPointCountIndex].ShouldBe(100);
            frame.Session.HeldAxes.ShouldBe(start);
            var model = frame.Model.ShouldNotBeNull();
            model.Axes.ShouldBe(start);
            model.IsReusable.ShouldBeTrue();
        }

        // A canvas handle drag holds the same axes: the right handle moves c1 alone (rule 3).
        frame.Session.ApplyStageDrag(Lab14DragTarget.LineRight, 1.5 + (2 * 0.1), 0, final: false).ShouldBeTrue();
        frame.Step(timestampMs += 16, StageEnvironment.None, recorder.Draw).Drew.ShouldBeTrue();
        AxesOf(recorder.Draws[^1]).ShouldBe(start);

        // The last frame carries the dragged values, over the axes of the drag's start.
        Lab14ChartModel.AxesFor(frame.Session.Parameters).ShouldNotBe(start);
        var last = recorder.Draws[^1].Geometry;
        last[StageLayout.RegressionTrueInterceptIndex].ShouldBe(2.0, 1e-12);
        last[StageLayout.RegressionTrueSlopeIndex].ShouldBe(2.5, 1e-12);
        last[StageLayout.RegressionTrialInterceptIndex].ShouldBe(frame.Session.Values[Lab14.TrialInterceptId], 1e-12);
        last[StageLayout.RegressionTrialSlopeIndex].ShouldBe(frame.Session.Values[Lab14.TrialSlopeId], 1e-12);
        computation.FillRequests.Skip(fills).ShouldAllBe(request => request.MaxItems == 0);
    }

    [Fact]
    public void Step_ModelDragRelease_DrawsWithMorph()
    {
        var (frame, recorder) = Started(Small);
        var start = Lab14ChartModel.AxesFor(frame.Session.Parameters);
        frame.Session.ApplyParameter(Lab14.SlopeId, 2.5, drag: true);
        frame.Step(16, StageEnvironment.None, recorder.Draw).Drew.ShouldBeTrue();
        AxesOf(recorder.Draws[^1]).ShouldBe(start);

        frame.Session.DragEnd().ShouldBeTrue();
        var timestampMs = 16.0;
        var release = StepUntilFinal(frame, recorder, ref timestampMs);

        release.Drew.ShouldBeTrue();
        var last = recorder.Draws[^1];
        last.Transition.ShouldBe(Transition.Morph);
        last.Layout[StageLayout.TagKindIndex].ShouldBe((int)StageTagKind.None);
        last.Layout[StageLayout.PrefixIndex].ShouldBe(100);
        AxesOf(last).ShouldBe(Lab14ChartModel.AxesFor(frame.Session.Parameters));
        AxesOf(last).ShouldNotBe(start);
        frame.Session.HeldAxes.ShouldBeNull();

        // Under reduced motion the release jumps.
        frame.Session.ApplyParameter(Lab14.NoiseId, 2.5, drag: true);
        frame.Step(timestampMs += 16, StageEnvironment.ReducedMotion, recorder.Draw);
        frame.Session.DragEnd().ShouldBeTrue();
        StepUntilFinal(frame, recorder, ref timestampMs, StageEnvironment.ReducedMotion);

        recorder.Draws[^1].Transition.ShouldBe(Transition.None);
        AxesOf(recorder.Draws[^1]).ShouldBe(Lab14ChartModel.AxesFor(frame.Session.Parameters));
    }

    [Fact]
    public void Step_AboveLevel_FirstCompleteFrame_DrawsWithoutMorph()
    {
        // The injected level puts n = 200 above it; 50 points a fill take several frames.
        var session = Lab14Session.Open(
            En, "n=200&t=200", new Lab14SessionTests.WatchedComputation { MaxPointsPerFill = 50 }, workWarningLevel: 100);
        session.ShowsWorkWarning.ShouldBeTrue();
        session.ApplyParameter(Lab14.SlopeId, 1.5).Transition.ShouldBe(Transition.Morph);
        var frame = new Lab14StageFrame(session);
        var recorder = new Recorder();

        // Before any result: the DEC-54 model without the caption, NoData set, no points, drawn once.
        var first = frame.Step(0, StageEnvironment.None, recorder.Draw);
        first.View.ShouldBeOneOf(FillView.Hold, FillView.Updating);
        first.Drew.ShouldBeTrue();
        first.KeepRunning.ShouldBeTrue();
        session.HasResult.ShouldBeFalse();
        recorder.Draws.Count.ShouldBe(1);
        recorder.Draws[0].Transition.ShouldBe(Transition.None);
        (FlagsOf(recorder.Draws[0]) & StageLayout.RegressionFlagHasCaption).ShouldBe(0);
        (FlagsOf(recorder.Draws[0]) & StageLayout.RegressionFlagNoData).ShouldBe(StageLayout.RegressionFlagNoData);
        recorder.Draws[0].Layout[StageLayout.RegressionPointCountIndex].ShouldBe(0);
        AxesOf(recorder.Draws[0]).ShouldBe(Lab14ChartModel.AxesFor(session.Parameters));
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
        last.Layout[StageLayout.PrefixIndex].ShouldBe(200);
        last.Layout[StageLayout.RegressionPointCountIndex].ShouldBe(200);
        last.Layout[StageLayout.TagKindIndex].ShouldBe((int)StageTagKind.None);
        (FlagsOf(last) & (StageLayout.RegressionFlagNoData | StageLayout.RegressionFlagHasCaption)).ShouldBe(0);
        recorder.Draws.Take(recorder.Draws.Count - 1)
            .ShouldAllBe(draw => (draw.Layout[StageLayout.RegressionFlagsIndex] & StageLayout.RegressionFlagNoData) != 0);
    }
}
