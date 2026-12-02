using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB09's per-frame step (spec Q-031, task 5): the model drag over the held axes that fills
// nothing (R2, rule 4), the morph on release and the first complete frame above the level
// (DEC-54). Sizes stay small (n <= 240).
public class Lab09StageFrameTests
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

    private static (Lab09StageFrame Frame, Recorder Recorder) Started(
        string query, ILab09Computation? computation = null, int workWarningLevel = Lab09.WorkWarningLevel)
    {
        var frame = new Lab09StageFrame(Lab09Session.Open(En, query, computation, workWarningLevel));
        var recorder = new Recorder();
        frame.Step(0, StageEnvironment.None, recorder.Draw).View.ShouldBe(FillView.Final);
        recorder.Draws.Clear();
        return (frame, recorder);
    }

    private static Lab09Axes AxesOf((double[] Geometry, int[] Layout, Transition Transition) draw) =>
        new(draw.Geometry[StageLayout.CapmXMinIndex],
            draw.Geometry[StageLayout.CapmXMaxIndex],
            draw.Geometry[StageLayout.CapmYMinIndex],
            draw.Geometry[StageLayout.CapmYMaxIndex],
            draw.Geometry[StageLayout.CapmSmlXMinIndex],
            draw.Geometry[StageLayout.CapmSmlXMaxIndex],
            draw.Geometry[StageLayout.CapmSmlYMinIndex],
            draw.Geometry[StageLayout.CapmSmlYMaxIndex]);

    private static int FlagsOf((double[] Geometry, int[] Layout, Transition Transition) draw) =>
        draw.Layout[StageLayout.CapmFlagsIndex];

    // Frames 16 ms apart until the frame shows the final result (at most limit frames); returns it.
    private static LabStageFrameResult StepUntilFinal(
        Lab09StageFrame frame, Recorder recorder, ref double timestampMs, StageEnvironment environment = StageEnvironment.None, int limit = 200)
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
        var computation = new Lab09SessionTests.WatchedComputation();
        var (frame, recorder) = Started(Small, computation);
        var start = Lab09ChartModel.AxesFor(frame.Session.Parameters);
        var fills = computation.FillRequests.Count;
        var timestampMs = 0.0;

        // Each of the six model values moves over the complete run (R2, rule 4).
        foreach (var (id, value) in new[]
        {
            (Lab09.BetaId, 2.0), (Lab09.IdiosyncraticVolatilityId, 0.08), (Lab09.MarketMeanId, 0.012),
            (Lab09.MarketVolatilityId, 0.06), (Lab09.AlphaId, 0.005), (Lab09.RiskFreeId, 0.005),
        })
        {
            frame.Session.ApplyParameter(id, value, drag: true).Applied.ShouldBeTrue();
            var step = frame.Step(timestampMs += 16, StageEnvironment.None, recorder.Draw);
            step.Drew.ShouldBeTrue();
            step.View.ShouldBe(FillView.Final);

            var draw = recorder.Draws[^1];
            draw.Transition.ShouldBe(Transition.None);
            AxesOf(draw).ShouldBe(start);
            draw.Layout[StageLayout.PrefixIndex].ShouldBe(120);
            draw.Layout[StageLayout.CapmPointCountIndex].ShouldBe(120);
            frame.Session.HeldAxes.ShouldBe(start);
            var model = frame.Model.ShouldNotBeNull();
            model.Axes.ShouldBe(start);
            model.IsReusable.ShouldBeTrue();
        }

        // The last frame carries the dragged model values, over the axes of the drag's start.
        Lab09ChartModel.AxesFor(frame.Session.Parameters).ShouldNotBe(start);
        recorder.Draws[^1].Geometry[StageLayout.CapmTrueSlopeIndex].ShouldBe(2.0);
        recorder.Draws[^1].Geometry[StageLayout.CapmTrueInterceptIndex].ShouldBe(0.005);
        computation.FillRequests.Skip(fills).ShouldAllBe(request => request.MaxItems == 0);
    }

    [Fact]
    public void Step_ModelDragRelease_DrawsWithMorph()
    {
        var (frame, recorder) = Started(Small);
        var start = Lab09ChartModel.AxesFor(frame.Session.Parameters);
        frame.Session.ApplyParameter(Lab09.BetaId, 2.5, drag: true);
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
        AxesOf(last).ShouldBe(Lab09ChartModel.AxesFor(frame.Session.Parameters));
        AxesOf(last).ShouldNotBe(start);
        frame.Session.HeldAxes.ShouldBeNull();

        // Under reduced motion the release jumps.
        frame.Session.ApplyParameter(Lab09.MarketVolatilityId, 0.08, drag: true);
        frame.Step(timestampMs += 16, StageEnvironment.ReducedMotion, recorder.Draw);
        frame.Session.DragEnd().ShouldBeTrue();
        StepUntilFinal(frame, recorder, ref timestampMs, StageEnvironment.ReducedMotion);

        recorder.Draws[^1].Transition.ShouldBe(Transition.None);
        AxesOf(recorder.Draws[^1]).ShouldBe(Lab09ChartModel.AxesFor(frame.Session.Parameters));
    }

    [Fact]
    public void Step_AboveLevel_FirstCompleteFrame_DrawsWithoutMorph()
    {
        // The injected level puts n = 240 above it; 50 periods a fill take several frames.
        var session = Lab09Session.Open(
            En, "n=240&t=240", new Lab09SessionTests.WatchedComputation { MaxPeriodsPerFill = 50 }, workWarningLevel: 120);
        session.ShowsWorkWarning.ShouldBeTrue();
        session.ApplyParameter(Lab09.BetaId, 1.5).Transition.ShouldBe(Transition.Morph);
        var frame = new Lab09StageFrame(session);
        var recorder = new Recorder();

        // Before any result: the DEC-54 model without the caption, NoData set, no points, drawn once.
        var first = frame.Step(0, StageEnvironment.None, recorder.Draw);
        first.View.ShouldBeOneOf(FillView.Hold, FillView.Updating);
        first.Drew.ShouldBeTrue();
        first.KeepRunning.ShouldBeTrue();
        session.HasResult.ShouldBeFalse();
        recorder.Draws.Count.ShouldBe(1);
        recorder.Draws[0].Transition.ShouldBe(Transition.None);
        (FlagsOf(recorder.Draws[0]) & StageLayout.CapmFlagHasCaption).ShouldBe(0);
        (FlagsOf(recorder.Draws[0]) & StageLayout.CapmFlagNoData).ShouldBe(StageLayout.CapmFlagNoData);
        recorder.Draws[0].Layout[StageLayout.CapmPointCountIndex].ShouldBe(0);
        AxesOf(recorder.Draws[0]).ShouldBe(Lab09ChartModel.AxesFor(session.Parameters));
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
        last.Layout[StageLayout.CapmPointCountIndex].ShouldBe(240);
        last.Layout[StageLayout.TagKindIndex].ShouldBe((int)StageTagKind.None);
        (FlagsOf(last) & (StageLayout.CapmFlagNoData | StageLayout.CapmFlagHasCaption)).ShouldBe(0);
        recorder.Draws.Take(recorder.Draws.Count - 1)
            .ShouldAllBe(draw => (draw.Layout[StageLayout.CapmFlagsIndex] & StageLayout.CapmFlagNoData) != 0);
    }
}
