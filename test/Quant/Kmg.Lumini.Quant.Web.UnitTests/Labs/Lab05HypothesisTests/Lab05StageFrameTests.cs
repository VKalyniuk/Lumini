using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using WatchedComputation = Kmg.Lumini.Quant.Web.UnitTests.Labs.Lab05SessionTests.WatchedComputation;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB05's per-frame step (spec Q-020, task 7): LAB05's caps, n + 1 items per replicate, the held
// axes of a mu or n drag and the morph on release (DEC-116, DEC-117), the exact alpha drag, the
// provisional frame, the hold that keeps the pending transition and the first complete frame above
// the level (DEC-54). Sizes stay small (n <= 20, R <= 300) except the one named run at n 200,
// R 10 000 (Step_UsesLab05Caps).
public class Lab05StageFrameTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    // A small run, mu = mu0: the axes are Z [-4, 4] and power [-2, 2].
    private const string Small = "n=10&reps=200&t=200";

    private sealed class Recorder
    {
        public List<(double[] Geometry, int[] Layout, Transition Transition)> Draws { get; } = [];

        // The views are valid only during the call (spec Q-009, rule 24): keep copies.
        public void Draw(ReadOnlySpan<double> geometry, ReadOnlySpan<int> layout, Transition transition) =>
            Draws.Add((geometry.ToArray(), layout.ToArray(), transition));
    }

    private static (Lab05StageFrame Frame, Recorder Recorder) Started(
        string query, ILab05Computation? computation = null, int workWarningLevel = Lab05.WorkWarningLevel)
    {
        var frame = new Lab05StageFrame(Lab05Session.Open(En, query, computation, workWarningLevel));
        var recorder = new Recorder();
        frame.Step(0, StageEnvironment.None, recorder.Draw).View.ShouldBe(FillView.Final);
        recorder.Draws.Clear();
        return (frame, recorder);
    }

    private static StageTagKind TagOf((double[] Geometry, int[] Layout, Transition Transition) draw) =>
        (StageTagKind)draw.Layout[StageLayout.TagKindIndex];

    private static Lab05Axes AxesOf((double[] Geometry, int[] Layout, Transition Transition) draw) =>
        new(
            draw.Geometry[StageLayout.TestsZMinIndex],
            draw.Geometry[StageLayout.TestsZMaxIndex],
            draw.Geometry[StageLayout.TestsPowerXMinIndex],
            draw.Geometry[StageLayout.TestsPowerXMaxIndex]);

    private static int FlagsOf((double[] Geometry, int[] Layout, Transition Transition) draw) =>
        draw.Layout[StageLayout.TestsFlagsIndex];

    // Frames 16 ms apart until the frame shows the final result (at most limit frames); returns it.
    private static LabStageFrameResult StepUntilFinal(
        Lab05StageFrame frame, Recorder recorder, ref double timestampMs, int limit = 200)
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
    public void Step_UsesLab05Caps()
    {
        // The named run: n 200, R 10 000 = 2 000 000 draws, 10 000 x 201 items, filled once at
        // open through an injected level; every later fill is far above the caps.
        var computation = new WatchedComputation();
        var (frame, recorder) = Started("n=200&reps=10000&t=10000", computation, workWarningLevel: Lab05.WorkLimit);
        computation.MaxReplicatesPerFill = 50;

        // A seed change holds with the hold cap.
        frame.Session.ApplySeed(new Seed(0x1234));
        frame.Step(16, StageEnvironment.None, recorder.Draw).View.ShouldBe(FillView.Hold);
        computation.FillRequests[^1].MaxItems.ShouldBe(Lab05Session.HoldItemsPerFrame);

        // A model drag while the fill is behind progress fills with the preview cap (DEC-44).
        frame.Session.ApplyParameter(Lab05.MuId, 0.5, drag: true);
        frame.Step(32, StageEnvironment.None, recorder.Draw).View.ShouldBe(FillView.Provisional);
        computation.FillRequests[^1].MaxItems.ShouldBe(Lab05Session.PreviewItemsPerFrame);

        // Its release is Discrete: the hold cap again, never a refill.
        frame.Session.DragEnd().ShouldBeTrue();
        frame.Session.Change.ShouldBe(FillChange.Discrete);
        frame.Step(48, StageEnvironment.None, recorder.Draw);
        computation.FillRequests[^1].MaxItems.ShouldBe(Lab05Session.HoldItemsPerFrame);
    }

    [Fact]
    public void Step_PassesObservationsPlusOneAsItemsPerUnit()
    {
        // 300 replicates x (6 + 1) = 2 100 items, below the hold cap: the cap clamps to the
        // remaining items, counted with n + 1 as the items per replicate (R2).
        var computation = new WatchedComputation();
        var (frame, recorder) = Started("n=6&reps=300&t=300", computation);
        frame.Session.ItemsPerReplicate.ShouldBe(7);
        frame.Session.ApplySeed(new Seed(0x1234));

        frame.Step(16, StageEnvironment.None, recorder.Draw).View.ShouldBe(FillView.Final);

        computation.FillRequests[^1].ShouldBe((300, 2_100));
        frame.Session.Ready.ShouldBe(300);
    }

    [Fact]
    public void Step_MuDrag_BuildsWithTheHeldAxes()
    {
        var computation = new WatchedComputation();
        var (frame, recorder) = Started(Small, computation);
        var start = Lab05ChartModel.AxesFor(frame.Session.Parameters);
        start.ShouldBe(new Lab05Axes(-4, 4, -2, 2));
        var fills = computation.FillRequests.Count;
        var timestampMs = 0.0;

        foreach (var mu in new[] { 0.5, 1.0, 1.5 })
        {
            frame.Session.ApplyParameter(Lab05.MuId, mu, drag: true);
            frame.Step(timestampMs += 16, StageEnvironment.None, recorder.Draw).Drew.ShouldBeTrue();

            var draw = recorder.Draws[^1];
            draw.Transition.ShouldBe(Transition.None);
            AxesOf(draw).ShouldBe(start);
            draw.Geometry[StageLayout.TestsMuIndex].ShouldBe(mu);
            Lab05ChartModel.AxesFor(frame.Session.Parameters).ShouldNotBe(start);
            var model = frame.Model.ShouldNotBeNull();
            model.Axes.ShouldBe(start);
            model.Mu.ShouldBe(mu);
            model.Delta.ShouldBe(Lab05Theory.For(frame.Session.Parameters).Delta);
        }

        computation.FillRequests.Count.ShouldBe(fills);
    }

    [Fact]
    public void Step_ObservationsDrag_BuildsWithTheHeldAxes()
    {
        // With an effect, n moves the Z axis: mu 0.8 at n 10 gives Z [-4, 4 + 0.8 sqrt(10)].
        var (frame, recorder) = Started("mu=0.8&n=10&reps=200&t=200");
        var start = Lab05ChartModel.AxesFor(frame.Session.Parameters);
        var timestampMs = 0.0;

        foreach (var n in new[] { 11, 12, 20 })
        {
            frame.Session.ApplyParameter(Lab05.ObservationsId, n, drag: true);
            StepUntilFinal(frame, recorder, ref timestampMs).Drew.ShouldBeTrue();

            var draw = recorder.Draws[^1];
            draw.Layout[StageLayout.PrefixIndex].ShouldBe(200);
            AxesOf(draw).ShouldBe(start);
            frame.Model.ShouldNotBeNull().Axes.ShouldBe(start);
            frame.Model.Delta.ShouldBe(Lab05Theory.For(frame.Session.Parameters).Delta);
            Lab05ChartModel.AxesFor(frame.Session.Parameters).ShouldNotBe(start);
        }

        // The release of a held drag (DragEnd answers false: no model move ended) morphs to the new axes.
        frame.Session.DragEnd().ShouldBeFalse();
        StepUntilFinal(frame, recorder, ref timestampMs).Drew.ShouldBeTrue();
        recorder.Draws[^1].Transition.ShouldBe(Transition.Morph);
        AxesOf(recorder.Draws[^1]).ShouldBe(Lab05ChartModel.AxesFor(frame.Session.Parameters));
    }

    [Fact]
    public void Step_MuDragRelease_DrawsWithMorph()
    {
        var (frame, recorder) = Started(Small);
        frame.Session.ApplyParameter(Lab05.MuId, 1, drag: true);
        frame.Step(16, StageEnvironment.None, recorder.Draw).Drew.ShouldBeTrue();
        AxesOf(recorder.Draws[^1]).ShouldBe(new Lab05Axes(-4, 4, -2, 2));

        frame.Session.DragEnd().ShouldBeTrue();
        var release = frame.Step(32, StageEnvironment.None, recorder.Draw);

        release.View.ShouldBe(FillView.Final);
        release.Drew.ShouldBeTrue();
        recorder.Draws.Count.ShouldBe(2);
        recorder.Draws[^1].Transition.ShouldBe(Transition.Morph);
        AxesOf(recorder.Draws[^1]).ShouldBe(Lab05ChartModel.AxesFor(frame.Session.Parameters));
        AxesOf(recorder.Draws[^1]).ZMax.ShouldBe(4 + Math.Sqrt(10), 1e-12);

        // Under reduced motion the release jumps.
        frame.Session.ApplyParameter(Lab05.SigmaId, 2, drag: true);
        frame.Step(48, StageEnvironment.ReducedMotion, recorder.Draw);
        frame.Session.DragEnd();
        frame.Step(64, StageEnvironment.ReducedMotion, recorder.Draw).Drew.ShouldBeTrue();
        recorder.Draws[^1].Transition.ShouldBe(Transition.None);
        AxesOf(recorder.Draws[^1]).ShouldBe(Lab05ChartModel.AxesFor(frame.Session.Parameters));
        AxesOf(recorder.Draws[^1]).MuMin.ShouldBe(-4);
        AxesOf(recorder.Draws[^1]).MuMax.ShouldBe(4);
    }

    [Fact]
    public void Step_AlphaDrag_DrawsEachInputWithoutTransition()
    {
        var computation = new WatchedComputation();
        var (frame, recorder) = Started("mu=0.3&n=10&reps=200&t=200", computation);
        var start = Lab05ChartModel.AxesFor(frame.Session.Parameters);
        var fills = computation.FillRequests.Count;
        var timestampMs = 0.0;

        foreach (var alpha in new[] { 0.1, 0.01, 0.2 })
        {
            frame.Session.ApplyParameter(Lab05.AlphaId, alpha, drag: true);
            var result = frame.Step(timestampMs += 16, StageEnvironment.None, recorder.Draw);

            result.View.ShouldBe(FillView.Final);
            result.Drew.ShouldBeTrue();
            var draw = recorder.Draws[^1];
            draw.Transition.ShouldBe(Transition.None);
            TagOf(draw).ShouldBe(StageTagKind.None);
            draw.Layout[StageLayout.PrefixIndex].ShouldBe(200);
            AxesOf(draw).ShouldBe(start);

            // The exact recount: the drawn rate and critical value are a fresh run's at this alpha.
            var fresh = new Lab05Run(frame.Session.Parameters, frame.Session.Seed).Snapshot(200);
            draw.Geometry[StageLayout.TestsRejectionRateIndex].ShouldBe(fresh.RejectionRate.Value);
            draw.Geometry[StageLayout.TestsCriticalValueIndex].ShouldBe(fresh.Theory.CriticalValue);
            draw.Geometry[StageLayout.TestsAlphaIndex].ShouldBe(alpha);
        }

        recorder.Draws.Count.ShouldBe(3);
        computation.FillRequests.Count.ShouldBe(fills);
    }

    [Fact]
    public void Step_ProvisionalFrame_DrawsWithoutTransitionAndTag()
    {
        var computation = new WatchedComputation();
        var (frame, recorder) = Started("n=10&reps=300&t=300", computation);
        computation.MaxReplicatesPerFill = 10;

        // An n release, one hold frame, then an alpha drag while the fill is behind: the transition
        // pending from the release is dropped by the provisional frame.
        frame.Session.ApplyParameter(Lab05.ObservationsId, 20).Transition.ShouldBe(Transition.Morph);
        frame.Step(16, StageEnvironment.None, recorder.Draw).View.ShouldBe(FillView.Hold);
        frame.Session.ApplyParameter(Lab05.AlphaId, 0.1, drag: true);
        var result = frame.Step(32, StageEnvironment.None, recorder.Draw);

        result.View.ShouldBe(FillView.Provisional);
        result.Drew.ShouldBeTrue();
        result.ShownChanged.ShouldBeTrue();
        result.KeepRunning.ShouldBeTrue();
        recorder.Draws.Count.ShouldBe(1);
        recorder.Draws[0].Transition.ShouldBe(Transition.None);
        TagOf(recorder.Draws[0]).ShouldBe(StageTagKind.Provisional);
        recorder.Draws[0].Layout[StageLayout.PrefixIndex].ShouldBe(frame.Session.Ready);
        recorder.Draws[0].Layout[StageLayout.PrefixIndex].ShouldBeLessThan(300);
        recorder.Draws[0].Layout[StageLayout.ProgressIndex].ShouldBe(300);
        frame.Model.ShouldNotBeNull().IsReusable.ShouldBeTrue();
        frame.Session.TakePendingTransition().ShouldBe(Transition.None);
    }

    [Fact]
    public void Step_Hold_KeepsPendingTransition()
    {
        var computation = new WatchedComputation();
        var (frame, recorder) = Started(Small, computation);
        computation.MaxReplicatesPerFill = 20;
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
    public void Step_AboveLevel_FirstCompleteFrame_DrawsWithoutMorph()
    {
        // The injected level puts 10 x 201 above it.
        var session = Lab05Session.Open(
            En, "n=10&reps=201&t=201", new WatchedComputation { MaxReplicatesPerFill = 50 }, workWarningLevel: 2_000);
        session.ShowsWorkWarning.ShouldBeTrue();
        session.ApplyParameter(Lab05.MuId, 1).Transition.ShouldBe(Transition.Morph);
        var frame = new Lab05StageFrame(session);
        var recorder = new Recorder();

        // Before any result: the DEC-54 model without the caption, NoData set, no tiles, drawn once.
        var first = frame.Step(0, StageEnvironment.None, recorder.Draw);
        first.View.ShouldBeOneOf(FillView.Hold, FillView.Updating);
        first.Drew.ShouldBeTrue();
        first.KeepRunning.ShouldBeTrue();
        session.HasResult.ShouldBeFalse();
        recorder.Draws.Count.ShouldBe(1);
        recorder.Draws[0].Transition.ShouldBe(Transition.None);
        recorder.Draws[0].Layout[StageLayout.TestsHasCaptionIndex].ShouldBe(0);
        recorder.Draws[0].Layout[StageLayout.TestsTileCountIndex].ShouldBe(0);
        (FlagsOf(recorder.Draws[0]) & StageLayout.TestsFlagNoData).ShouldBe(StageLayout.TestsFlagNoData);
        AxesOf(recorder.Draws[0]).ShouldBe(Lab05ChartModel.AxesFor(session.Parameters));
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
        last.Layout[StageLayout.TestsHasCaptionIndex].ShouldBe(0);
        last.Layout[StageLayout.PrefixIndex].ShouldBe(201);
        (FlagsOf(last) & StageLayout.TestsFlagNoData).ShouldBe(0);
        last.Layout[StageLayout.TestsCompleteBlocksIndex].ShouldBe(10);
        TagOf(last).ShouldBe(StageTagKind.None);
        recorder.Draws.Take(recorder.Draws.Count - 1)
            .ShouldAllBe(draw => (draw.Layout[StageLayout.TestsFlagsIndex] & StageLayout.TestsFlagNoData) != 0);
    }

    // Spec Q-045, A3b: while playing, the y top is held while the content stays in its band; a
    // build that re-fits it draws with a morph, every other draw without a transition.
    [Fact]
    public void Step_ContentLeavesBand_DrawsMorph()
    {
        // At 1 test the tallest bar is 1 / 0.2 = 5; at 200 it is far below 80 % of that top.
        var (frame, recorder) = Started("n=10&reps=200&t=1");
        var first = frame.Model.ShouldNotBeNull().YMax;
        frame.Session.Playback.Play();

        var timestampMs = 0.0;
        for (var i = 0; i < 400 && frame.Session.Playback.State == PlaybackState.Playing; i++)
        {
            timestampMs += 16;
            frame.Step(timestampMs, StageEnvironment.None, recorder.Draw);
        }

        var tops = recorder.Draws.Select(draw => draw.Geometry[StageLayout.TestsYMaxIndex]).ToArray();
        tops[^1].ShouldBeLessThan(first);
        recorder.Draws.ShouldContain(draw => draw.Transition == Transition.Morph);
        for (var i = 0; i < recorder.Draws.Count; i++)
        {
            var before = i == 0 ? first : tops[i - 1];
            recorder.Draws[i].Transition.ShouldBe(tops[i].Equals(before) ? Transition.None : Transition.Morph);
        }
    }
}
