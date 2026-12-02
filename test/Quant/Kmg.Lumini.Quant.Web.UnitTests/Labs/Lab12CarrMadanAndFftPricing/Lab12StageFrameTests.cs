using System.Reflection;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB12's per-frame step (spec Q-040, task 5): one item per path (R2), the warm model handed over
// on a reopen, the model drag over the held axes re-folding the Monte Carlo within the preview cap
// (rule 1, DEC-218), the morph on release and the first complete frame above the level (DEC-54).
// Sizes stay small (n <= 10, paths <= 20 000).
public class Lab12StageFrameTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    // A small complete run at the default model values.
    private const string Small = "n=8&paths=2000";

    private sealed class Recorder
    {
        public List<(double[] Geometry, int[] Layout, Transition Transition)> Draws { get; } = [];

        // The views are valid only during the call (spec Q-009, rule 24): keep copies.
        public void Draw(ReadOnlySpan<double> geometry, ReadOnlySpan<int> layout, Transition transition) =>
            Draws.Add((geometry.ToArray(), layout.ToArray(), transition));
    }

    // The default computation, counting every fill request and every retarget, with an optional
    // limit on the paths one fill adds, so a small run takes several frames.
    private sealed class CountingComputation : ILab12Computation
    {
        private readonly Lab12RunComputation _inner = new();

        public int? MaxPathsPerFill { get; init; }

        public List<(int Target, int MaxItems)> FillRequests { get; } = [];

        public int Retargets { get; private set; }

        public int Ready => _inner.Ready;

        public int Max => _inner.Max;

        public void Retarget(Lab12Parameters parameters, Seed seed)
        {
            Retargets++;
            _inner.Retarget(parameters, seed);
        }

        public int Fill(int target, int maxItems)
        {
            FillRequests.Add((target, maxItems));
            var limited = MaxPathsPerFill is { } most ? Math.Min(target, _inner.Ready + most) : target;
            return _inner.Fill(limited, maxItems);
        }

        public Lab12Snapshot Snapshot(int progress) => _inner.Snapshot(progress);

        public Lab12Snapshot Provisional(int progress) => _inner.Provisional(progress);
    }

    private static (Lab12StageFrame Frame, Recorder Recorder) Started(string query, ILab12Computation? computation = null)
    {
        var frame = new Lab12StageFrame(Lab12Session.Open(En, query, computation));
        var recorder = new Recorder();
        frame.Step(0, StageEnvironment.None, recorder.Draw).View.ShouldBe(FillView.Final);
        recorder.Draws.Clear();
        return (frame, recorder);
    }

    private static Lab12Axes AxesOf((double[] Geometry, int[] Layout, Transition Transition) draw) =>
        new(draw.Geometry[StageLayout.FourierStrikeMinIndex],
            draw.Geometry[StageLayout.FourierStrikeMaxIndex],
            draw.Geometry[StageLayout.FourierPriceMaxIndex],
            draw.Geometry[StageLayout.FourierIntegrandXMaxIndex]);

    private static int FlagsOf((double[] Geometry, int[] Layout, Transition Transition) draw) =>
        draw.Layout[StageLayout.FourierFlagsIndex];

    // Frames 16 ms apart until the frame shows the final result (at most limit frames); returns it.
    private static LabStageFrameResult StepUntilFinal(
        Lab12StageFrame frame, Recorder recorder, ref double timestampMs, StageEnvironment environment = StageEnvironment.None, int limit = 200)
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
    public void Step_PassesOneItemPerPath()
    {
        // 2 000 paths, below the hold cap: a new seed fills them all in one frame, the cap clamped
        // to the remaining paths, one item each (R2).
        var computation = new CountingComputation();
        var (frame, recorder) = Started(Small, computation);
        frame.Session.ApplySeed(new Seed(0x1234));

        frame.Step(16, StageEnvironment.None, recorder.Draw).View.ShouldBe(FillView.Final);

        computation.FillRequests[^1].ShouldBe((2_000, 2_000));
        frame.Session.Ready.ShouldBe(2_000);
        recorder.Draws[^1].Layout[StageLayout.PrefixIndex].ShouldBe(2_000);
    }

    [Fact]
    public void Reopen_WarmModelHandOver_DrawsWithoutRebuild()
    {
        // The island re-opens before the stage is live and updates its warm model for the new
        // shown result; the frame takes it over, and neither its construction nor its first frame
        // retargets, fills or builds another model.
        var computation = new CountingComputation();
        var session = Lab12Session.Open(En, Small, computation);
        session.Reopen("n=10&paths=5000&kstar=1.2").ShouldBeTrue();
        var shown = session.Shown.ShouldNotBeNull();
        shown.Parameters.GridExponent.ShouldBe(10);
        var warm = Lab12ChartModel.Reusable().Update(shown.Snapshot, shown.Parameters, Lab12ChartModel.AxesFor(shown.Parameters));
        var expected = warm.Pack();
        var (geometry, layout) = (expected.Geometry.ToArray(), expected.Layout.ToArray());
        var retargets = computation.Retargets;
        var fills = computation.FillRequests.Count;
        var recorder = new Recorder();

        var frame = new Lab12StageFrame(session, warm);
        var result = frame.Step(0, StageEnvironment.None, recorder.Draw);

        frame.Model.ShouldBeSameAs(warm);
        result.Drew.ShouldBeTrue();
        result.View.ShouldBe(FillView.Final);
        var draw = recorder.Draws.ShouldHaveSingleItem();
        draw.Geometry.ShouldBe(geometry);
        draw.Layout.ShouldBe(layout);
        draw.Layout[StageLayout.FourierGridExponentIndex].ShouldBe(10);
        computation.Retargets.ShouldBe(retargets);
        computation.FillRequests.Skip(fills).ShouldAllBe(request => request.MaxItems == 0);

        // A model that is not reusable cannot be handed over.
        Should.Throw<ArgumentException>(() => new Lab12StageFrame(session, Lab12ChartModel.From(shown.Snapshot, shown.Parameters)))
            .ParamName.ShouldBe("model");
        Should.Throw<ArgumentNullException>(() => new Lab12StageFrame(session, null!));
    }

    [Fact]
    public void Step_ModelDrag_BuildsWithTheHeldAxes()
    {
        var computation = new CountingComputation();
        var (frame, recorder) = Started(Small, computation);
        var start = Lab12ChartModel.AxesFor(frame.Session.Parameters);
        var fills = computation.FillRequests.Count;
        var timestampMs = 0.0;

        // S0, r, sigma and T each move: the Monte Carlo re-folds within the preview cap, every frame
        // final, drawn in the drag-start axes while the strikes follow the current window.
        foreach (var (id, value) in new[]
                 {
                     (Lab12.VolatilityId, 0.3), (Lab12.SpotId, 120.0), (Lab12.RateId, 0.05), (Lab12.MaturityId, 2.0),
                 })
        {
            frame.Session.ApplyParameter(id, value, drag: true);
            var step = frame.Step(timestampMs += 16, StageEnvironment.None, recorder.Draw);
            step.Drew.ShouldBeTrue(id);
            step.View.ShouldBe(FillView.Final, id);

            var draw = recorder.Draws[^1];
            draw.Transition.ShouldBe(Transition.None);
            AxesOf(draw).ShouldBe(start, id);
            draw.Layout[StageLayout.PrefixIndex].ShouldBe(2_000);
            (FlagsOf(draw) & StageLayout.FourierFlagProvisional).ShouldBe(0);
            var model = frame.Model.ShouldNotBeNull();
            model.IsReusable.ShouldBeTrue();
            model.StrikeMin.ShouldBe(start.StrikeMin);
        }

        // The strikes come from the current window: S0 120 puts the K* default at 120.
        recorder.Draws[^1].Geometry[StageLayout.FourierSpotIndex].ShouldBe(120);
        recorder.Draws[^1].Geometry[StageLayout.FourierIntegrandStrikeIndex].ShouldBe(120);
        Lab12ChartModel.AxesFor(frame.Session.Parameters).ShouldNotBe(start);
        frame.Session.HeldAxes.ShouldBe(start);
        computation.FillRequests.Skip(fills).ShouldAllBe(request => request.MaxItems <= Lab12Session.PreviewItemsPerFrame);
    }

    [Fact]
    public void Step_ModelDrag_AbovePreviewCap_DrawsProvisionalMonteCarlo()
    {
        // 20 000 paths, above the preview cap: a model drag's frame re-folds 10 000 of them, so its
        // Monte Carlo marks are provisional (flag bit 1, the stage tag) while the strip is exact.
        var (frame, recorder) = Started("n=8&paths=20000");
        var start = Lab12ChartModel.AxesFor(frame.Session.Parameters);

        frame.Session.ApplyParameter(Lab12.VolatilityId, 0.3, drag: true);
        var step = frame.Step(16, StageEnvironment.None, recorder.Draw);

        step.Drew.ShouldBeTrue();
        step.View.ShouldBe(FillView.Provisional);
        var draw = recorder.Draws[^1];
        (FlagsOf(draw) & StageLayout.FourierFlagProvisional).ShouldBe(StageLayout.FourierFlagProvisional);
        (FlagsOf(draw) & StageLayout.FourierFlagNoData).ShouldBe(0);
        draw.Layout[StageLayout.PrefixIndex].ShouldBe(Lab12Session.PreviewItemsPerFrame);
        draw.Layout[StageLayout.ProgressIndex].ShouldBe(20_000);
        draw.Layout[StageLayout.TagKindIndex].ShouldBe((int)StageTagKind.Provisional);
        draw.Layout[StageLayout.FourierMcCountIndex].ShouldBe(Lab12ChartModel.McMarkCount);
        AxesOf(draw).ShouldBe(start);
        frame.Model.ShouldNotBeNull().IsProvisional.ShouldBeTrue();
    }

    [Fact]
    public void Step_ModelDragRelease_DrawsWithMorph()
    {
        var (frame, recorder) = Started(Small);
        var start = Lab12ChartModel.AxesFor(frame.Session.Parameters);
        frame.Session.ApplyParameter(Lab12.VolatilityId, 0.35, drag: true);
        frame.Step(16, StageEnvironment.None, recorder.Draw).Drew.ShouldBeTrue();
        AxesOf(recorder.Draws[^1]).ShouldBe(start);

        frame.Session.DragEnd().ShouldBeTrue();
        var timestampMs = 16.0;
        var release = StepUntilFinal(frame, recorder, ref timestampMs);

        release.Drew.ShouldBeTrue();
        var last = recorder.Draws[^1];
        last.Transition.ShouldBe(Transition.Morph);
        last.Layout[StageLayout.TagKindIndex].ShouldBe((int)StageTagKind.None);
        last.Layout[StageLayout.PrefixIndex].ShouldBe(2_000);
        AxesOf(last).ShouldBe(Lab12ChartModel.AxesFor(frame.Session.Parameters));
        AxesOf(last).ShouldNotBe(start);
        frame.Session.HeldAxes.ShouldBeNull();

        // Under reduced motion the release jumps.
        frame.Session.ApplyParameter(Lab12.MaturityId, 2, drag: true);
        frame.Step(timestampMs += 16, StageEnvironment.ReducedMotion, recorder.Draw);
        frame.Session.DragEnd().ShouldBeTrue();
        StepUntilFinal(frame, recorder, ref timestampMs, StageEnvironment.ReducedMotion);

        recorder.Draws[^1].Transition.ShouldBe(Transition.None);
        AxesOf(recorder.Draws[^1]).ShouldBe(Lab12ChartModel.AxesFor(frame.Session.Parameters));
    }

    [Fact]
    public void Step_AboveLevel_FirstCompleteFrame_DrawsWithoutMorph()
    {
        // The injected level puts 2 000 paths above it; a fill adds at most 500 paths.
        var session = Lab12Session.Open(
            En, Small, new CountingComputation { MaxPathsPerFill = 500 }, workWarningLevel: 1_000);
        session.ShowsWorkWarning.ShouldBeTrue();
        session.HasResult.ShouldBeFalse();
        session.ApplyParameter(Lab12.VolatilityId, 0.3).Transition.ShouldBe(Transition.Morph);
        var frame = new Lab12StageFrame(session);
        var recorder = new Recorder();

        // Before any result: the DEC-54 model - the strip, the curve, the errors and the integrand,
        // no Monte Carlo marks, NoData set - on the parameters' own axes, drawn once.
        var first = frame.Step(0, StageEnvironment.None, recorder.Draw);
        first.View.ShouldBeOneOf(FillView.Hold, FillView.Updating);
        first.Drew.ShouldBeTrue();
        first.KeepRunning.ShouldBeTrue();
        session.HasResult.ShouldBeFalse();
        var notComputed = recorder.Draws.ShouldHaveSingleItem();
        notComputed.Transition.ShouldBe(Transition.None);
        (FlagsOf(notComputed) & StageLayout.FourierFlagNoData).ShouldBe(StageLayout.FourierFlagNoData);
        notComputed.Layout[StageLayout.FourierMcCountIndex].ShouldBe(0);
        notComputed.Layout[StageLayout.FourierDrawnNodeCountIndex].ShouldBeGreaterThan(0);
        AxesOf(notComputed).ShouldBe(Lab12ChartModel.AxesFor(session.Parameters));
        frame.Model.ShouldNotBeNull().NoData.ShouldBeTrue();
        frame.Step(16, StageEnvironment.None, recorder.Draw).Drew.ShouldBeFalse();

        var timestampMs = 16.0;
        var final = StepUntilFinal(frame, recorder, ref timestampMs);

        final.Drew.ShouldBeTrue();
        final.ShownChanged.ShouldBeTrue();
        final.KeepRunning.ShouldBeFalse();
        session.HasResult.ShouldBeTrue();
        var last = recorder.Draws[^1];
        last.Transition.ShouldBe(Transition.None);
        last.Layout[StageLayout.PrefixIndex].ShouldBe(2_000);
        last.Layout[StageLayout.FourierMcCountIndex].ShouldBe(Lab12ChartModel.McMarkCount);
        last.Layout[StageLayout.TagKindIndex].ShouldBe((int)StageTagKind.None);
        (FlagsOf(last) & (StageLayout.FourierFlagNoData | StageLayout.FourierFlagHasCaption)).ShouldBe(0);
        recorder.Draws.Take(recorder.Draws.Count - 1)
            .ShouldAllBe(draw => (draw.Layout[StageLayout.FourierFlagsIndex] & StageLayout.FourierFlagNoData) != 0);
    }

    [Fact]
    public void Summary_StrideNotDividingTheWindow_NamesTheDrawnCount()
    {
        // DEC-377: at eta 1 the 903 window nodes are drawn at stride 4, 225 of them - the summary
        // names those the chart draws (layout [2]), not 241; at most 241 in the window, none.
        var parameters = Lab12Parameters.From(Lab12.Definition.Defaults()) with { FrequencyStep = 1 };
        var model = Lab12ChartModel.NotComputed(parameters);

        Lab12StageFrame.Summary(null, parameters, En.Lab12).ShouldContain(" 903 FFT grid strikes from a grid of N = 4 096, 225 of them drawn, and ");
        model.DrawnNodeCount.ShouldBe(225);
        Lab12StageFrame.Summary(null, Lab12Parameters.From(Lab12.Definition.Defaults()), En.Lab12).ShouldNotContain("of them drawn");
    }

    // The step never measures (spec Q-043, the measurement frames): no clock and no timings in the
    // frame or its base, and the frame that draws a result is never a settled one - the island
    // measures on the next, which draws nothing.
    [Fact]
    public void Step_NeverMeasuresTimings()
    {
        for (var type = typeof(Lab12StageFrame); type is not null; type = type.BaseType)
        {
            type.GetFields(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                .ShouldNotContain(field => typeof(TimeProvider).IsAssignableFrom(field.FieldType) || field.FieldType == typeof(Lab12Timings));
        }

        var (frame, recorder) = Started(Small);
        frame.Session.ApplySeed(new Seed(0x1234));
        var timestampMs = 0.0;

        var drawn = StepUntilFinal(frame, recorder, ref timestampMs);
        drawn.Drew.ShouldBeTrue();
        Lab12Timings.IsSettled(drawn, continuousMove: false, readoutsPending: false).ShouldBeFalse();

        var draws = recorder.Draws.Count;
        var next = frame.Step(timestampMs += 16, StageEnvironment.None, recorder.Draw);
        Lab12Timings.IsSettled(next, continuousMove: false, readoutsPending: false).ShouldBeTrue();
        recorder.Draws.Count.ShouldBe(draws);

        // A continuous move or a readout refresh still owed is not settled either.
        Lab12Timings.IsSettled(next, continuousMove: true, readoutsPending: false).ShouldBeFalse();
        Lab12Timings.IsSettled(next, continuousMove: false, readoutsPending: true).ShouldBeFalse();
    }
}
