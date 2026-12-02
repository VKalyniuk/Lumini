using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using WatchedComputation = Kmg.Lumini.Quant.Web.UnitTests.Labs.Lab04SessionTests.WatchedComputation;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB04's per-frame step (spec Q-017, task 5): LAB04's caps, n + 1 items per replicate, the exact
// confidence drag, the provisional frame, the hold that keeps the pending transition, the first
// complete frame above the level (DEC-54) and the held stack axis of a mu drag (DEC-87). A small
// run fills over several frames through the computation's per-fill limit, set once it is live.
public class Lab04StageFrameTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private sealed class Recorder
    {
        public List<(double[] Geometry, int[] Layout, Transition Transition)> Draws { get; } = [];

        // The views are valid only during the call (spec Q-009, rule 24): keep copies.
        public void Draw(ReadOnlySpan<double> geometry, ReadOnlySpan<int> layout, Transition transition) =>
            Draws.Add((geometry.ToArray(), layout.ToArray(), transition));
    }

    private static (Lab04StageFrame Frame, Recorder Recorder) Started(string query, ILab04Computation? computation = null)
    {
        var frame = new Lab04StageFrame(Lab04Session.Open(En, query, computation));
        var recorder = new Recorder();
        frame.Step(0, StageEnvironment.None, recorder.Draw).View.ShouldBe(FillView.Final);
        recorder.Draws.Clear();
        return (frame, recorder);
    }

    private static StageTagKind TagOf((double[] Geometry, int[] Layout, Transition Transition) draw) =>
        (StageTagKind)draw.Layout[StageLayout.TagKindIndex];

    private static (double Min, double Max) StackRangeOf((double[] Geometry, int[] Layout, Transition Transition) draw) =>
        (draw.Geometry[0], draw.Geometry[1]);

    // The packed cover flags of a draw, oldest first.
    private static IEnumerable<bool> CoveredOf((double[] Geometry, int[] Layout, Transition Transition) draw)
    {
        var offset = draw.Layout[StageLayout.IntervalsOffsetIndex];
        for (var i = 0; i < draw.Layout[StageLayout.IntervalsIntervalCountIndex]; i++)
        {
            yield return draw.Geometry[offset + (StageLayout.IntervalsStride * i) + 2] == 1;
        }
    }

    // Frames 16 ms apart until the frame shows the final result (at most limit frames); returns it.
    private static LabStageFrameResult StepUntilFinal(
        Lab04StageFrame frame, Recorder recorder, ref double timestampMs, int limit = 200)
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
    public void Step_UsesLab04Caps()
    {
        // The maximum R, run once: 2 000 x (10 + 1) = 22 000 items, above the hold cap; one fill
        // adds at most 50 replicates, so the preview's prefix stays under its cap.
        var computation = new WatchedComputation();
        var (frame, recorder) = Started("reps=2000&t=2000", computation);
        computation.MaxReplicatesPerFill = 50;

        // A seed change holds with the hold cap.
        frame.Session.ApplySeed(new Seed(0x1234));
        frame.Step(16, StageEnvironment.None, recorder.Draw).View.ShouldBe(FillView.Hold);
        computation.FillRequests[^1].MaxItems.ShouldBe(Lab04Session.HoldItemsPerFrame);

        // A model drag while the fill is behind progress fills with the preview cap (DEC-44).
        frame.Session.ApplyParameter(Lab04.ConfidenceId, 0.9, drag: true);
        frame.Step(32, StageEnvironment.None, recorder.Draw).View.ShouldBe(FillView.Provisional);
        computation.FillRequests[^1].MaxItems.ShouldBe(Lab04Session.PreviewItemsPerFrame);

        // Its release is Discrete: the hold cap again, never a refill.
        frame.Session.DragEnd().ShouldBeTrue();
        frame.Session.Change.ShouldBe(FillChange.Discrete);
        frame.Step(48, StageEnvironment.None, recorder.Draw);
        computation.FillRequests[^1].MaxItems.ShouldBe(Lab04Session.HoldItemsPerFrame);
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
    public void Step_ConfidenceDrag_DrawsEachInputWithoutTransition()
    {
        var computation = new WatchedComputation();
        var (frame, recorder) = Started("n=5&t=200", computation);
        var fills = computation.FillRequests.Count;
        var timestampMs = 0.0;

        foreach (var conf in new[] { 0.9, 0.8, 0.99 })
        {
            frame.Session.ApplyParameter(Lab04.ConfidenceId, conf, drag: true);
            var result = frame.Step(timestampMs += 16, StageEnvironment.None, recorder.Draw);

            result.View.ShouldBe(FillView.Final);
            result.Drew.ShouldBeTrue();
            var draw = recorder.Draws[^1];
            draw.Transition.ShouldBe(Transition.None);
            TagOf(draw).ShouldBe(StageTagKind.None);
            draw.Layout[StageLayout.PrefixIndex].ShouldBe(200);
            var fresh = new Lab04Run(frame.Session.Parameters, frame.Session.Seed).Snapshot(200);
            CoveredOf(draw).ShouldBe(fresh.RecentIntervals.Select(interval => interval.Covered));
        }

        recorder.Draws.Count.ShouldBe(3);
        computation.FillRequests.Count.ShouldBe(fills);
    }

    [Fact]
    public void Step_ProvisionalFrame_DrawsWithoutTransitionAndTag()
    {
        var computation = new WatchedComputation();
        var (frame, recorder) = Started("reps=300&t=300", computation);
        computation.MaxReplicatesPerFill = 10;

        // An n release, one hold frame, then a conf drag while the fill is behind: the transition
        // pending from the release is dropped by the provisional frame.
        frame.Session.ApplyParameter(Lab04.ObservationsId, 20).Transition.ShouldBe(Transition.Morph);
        frame.Step(16, StageEnvironment.None, recorder.Draw).View.ShouldBe(FillView.Hold);
        frame.Session.ApplyParameter(Lab04.ConfidenceId, 0.9, drag: true);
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
        var (frame, recorder) = Started("t=200", computation);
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
        // The injected level puts the default work (10 x 200) above it.
        var session = Lab04Session.Open(
            En, "t=200", new WatchedComputation { MaxReplicatesPerFill = 50 }, workWarningLevel: 1_000);
        session.ShowsWorkWarning.ShouldBeTrue();
        session.ApplyParameter(Lab04.MuId, 1).Transition.ShouldBe(Transition.Morph);
        var frame = new Lab04StageFrame(session);
        var recorder = new Recorder();

        // Before any result: the DEC-54 model without the caption, no intervals or series, drawn once.
        var first = frame.Step(0, StageEnvironment.None, recorder.Draw);
        first.View.ShouldBeOneOf(FillView.Hold, FillView.Updating);
        first.Drew.ShouldBeTrue();
        first.KeepRunning.ShouldBeTrue();
        session.HasResult.ShouldBeFalse();
        recorder.Draws.Count.ShouldBe(1);
        recorder.Draws[0].Transition.ShouldBe(Transition.None);
        recorder.Draws[0].Layout[StageLayout.IntervalsHasCaptionIndex].ShouldBe(0);
        recorder.Draws[0].Layout[StageLayout.IntervalsIntervalCountIndex].ShouldBe(0);
        recorder.Draws[0].Layout[StageLayout.IntervalsSeriesCountIndex].ShouldBe(0);
        frame.Model.ShouldNotBeNull().HasCaption.ShouldBeFalse();
        frame.Step(16, StageEnvironment.None, recorder.Draw).Drew.ShouldBeFalse();

        var timestampMs = 16.0;
        var final = StepUntilFinal(frame, recorder, ref timestampMs);

        final.Drew.ShouldBeTrue();
        final.ShownChanged.ShouldBeTrue();
        final.KeepRunning.ShouldBeFalse();
        session.HasResult.ShouldBeTrue();
        var last = recorder.Draws[^1];
        last.Transition.ShouldBe(Transition.None);
        last.Layout[StageLayout.IntervalsHasCaptionIndex].ShouldBe(0);
        last.Layout[StageLayout.PrefixIndex].ShouldBe(200);
        last.Layout[StageLayout.IntervalsIntervalCountIndex].ShouldBe(Lab04.IntervalStackSize);
        last.Layout[StageLayout.IntervalsSeriesCountIndex].ShouldBe(200);
        TagOf(last).ShouldBe(StageTagKind.None);
        recorder.Draws.Take(recorder.Draws.Count - 1)
            .ShouldAllBe(draw => draw.Layout[StageLayout.IntervalsIntervalCountIndex] == 0);
    }

    [Fact]
    public void Step_MuDragRelease_DrawsWithMorph()
    {
        var (frame, recorder) = Started("t=200");
        frame.Session.ApplyParameter(Lab04.MuId, 1, drag: true);
        frame.Step(16, StageEnvironment.None, recorder.Draw).Drew.ShouldBeTrue();
        StackRangeOf(recorder.Draws[^1]).ShouldBe((-4.0, 4.0));

        frame.Session.DragEnd().ShouldBeTrue();
        var release = frame.Step(32, StageEnvironment.None, recorder.Draw);

        release.View.ShouldBe(FillView.Final);
        release.Drew.ShouldBeTrue();
        recorder.Draws.Count.ShouldBe(2);
        recorder.Draws[^1].Transition.ShouldBe(Transition.Morph);
        StackRangeOf(recorder.Draws[^1]).ShouldBe((-3.0, 5.0));
        StackRangeOf(recorder.Draws[^1]).ShouldBe(Lab04ChartModel.StackRange(frame.Session.Parameters));

        // Under reduced motion the release jumps.
        frame.Session.ApplyParameter(Lab04.SigmaId, 2, drag: true);
        frame.Step(48, StageEnvironment.ReducedMotion, recorder.Draw);
        frame.Session.DragEnd();
        frame.Step(64, StageEnvironment.ReducedMotion, recorder.Draw).Drew.ShouldBeTrue();
        recorder.Draws[^1].Transition.ShouldBe(Transition.None);
        StackRangeOf(recorder.Draws[^1]).ShouldBe((-7.0, 9.0));
    }

    [Fact]
    public void Step_MuDrag_BuildsWithTheHeldStackRange()
    {
        var computation = new WatchedComputation();
        var (frame, recorder) = Started("t=200", computation);
        var fills = computation.FillRequests.Count;
        var timestampMs = 0.0;

        foreach (var mu in new[] { 0.5, 1.0, 1.5 })
        {
            frame.Session.ApplyParameter(Lab04.MuId, mu, drag: true);
            frame.Step(timestampMs += 16, StageEnvironment.None, recorder.Draw).Drew.ShouldBeTrue();

            var draw = recorder.Draws[^1];
            draw.Transition.ShouldBe(Transition.None);
            StackRangeOf(draw).ShouldBe((-4.0, 4.0));
            draw.Geometry[StageLayout.IntervalsMuIndex].ShouldBe(mu);
            frame.Model.ShouldNotBeNull().XMin.ShouldBe(-4);
            frame.Model.XMax.ShouldBe(4);
            frame.Model.Mu.ShouldBe(mu);
        }

        computation.FillRequests.Count.ShouldBe(fills);
    }
}
