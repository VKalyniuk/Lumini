using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using WatchedComputation = Kmg.Lumini.Quant.Web.UnitTests.Labs.Lab06SessionTests.WatchedComputation;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB06's per-frame step (spec Q-022, task 7): LAB06's caps, M items per step (R2), the held axes
// of a p drag and the morph on release (DEC-141), the provisional preview frame with its tag, the
// hold that keeps the pending transition and the first complete frame above the level (DEC-54).
// Sizes stay small (K <= 300, M <= 50) except the one named run at K 2 000, M 500
// (Step_UsesLab06Caps).
public class Lab06StageFrameTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    // A small complete run at p 0.5: the default caps preview 10 000 / 50 = 200 of its 300 steps.
    private const string Small = "steps=300&paths=50&t=300";

    private sealed class Recorder
    {
        public List<(double[] Geometry, int[] Layout, Transition Transition)> Draws { get; } = [];

        // The views are valid only during the call (spec Q-009, rule 24): keep copies.
        public void Draw(ReadOnlySpan<double> geometry, ReadOnlySpan<int> layout, Transition transition) =>
            Draws.Add((geometry.ToArray(), layout.ToArray(), transition));
    }

    private static (Lab06StageFrame Frame, Recorder Recorder) Started(
        string query, ILab06Computation? computation = null, int workWarningLevel = Lab06.WorkWarningLevel)
    {
        var frame = new Lab06StageFrame(Lab06Session.Open(En, query, computation, workWarningLevel));
        var recorder = new Recorder();
        frame.Step(0, StageEnvironment.None, recorder.Draw).View.ShouldBe(FillView.Final);
        recorder.Draws.Clear();
        return (frame, recorder);
    }

    private static StageTagKind TagOf((double[] Geometry, int[] Layout, Transition Transition) draw) =>
        (StageTagKind)draw.Layout[StageLayout.TagKindIndex];

    private static Lab06Axes AxesOf((double[] Geometry, int[] Layout, Transition Transition) draw) =>
        new(draw.Geometry[StageLayout.WalksPathsYMinIndex], draw.Geometry[StageLayout.WalksPathsYMaxIndex]);

    private static Lab06Axes PositionAxesOf((double[] Geometry, int[] Layout, Transition Transition) draw) =>
        new(draw.Geometry[StageLayout.WalksPositionsXMinIndex], draw.Geometry[StageLayout.WalksPositionsXMaxIndex]);

    private static int FlagsOf((double[] Geometry, int[] Layout, Transition Transition) draw) =>
        draw.Layout[StageLayout.WalksFlagsIndex];

    // Frames 16 ms apart until the frame shows the final result (at most limit frames); returns it.
    private static LabStageFrameResult StepUntilFinal(
        Lab06StageFrame frame, Recorder recorder, ref double timestampMs, int limit = 200)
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
    public void Step_UsesLab06Caps()
    {
        // The named run: K 2 000, M 500 = 1 000 000 items, filled once at open through an
        // injected level; every later fill is far above the caps.
        var computation = new WatchedComputation();
        var (frame, recorder) = Started("steps=2000&paths=500&t=2000", computation, workWarningLevel: Lab06.WorkLimit);

        // A p drag from the complete result previews with the preview cap (rule 1).
        frame.Session.ApplyParameter(Lab06.UpProbabilityId, 0.6, drag: true);
        frame.Step(16, StageEnvironment.None, recorder.Draw).View.ShouldBe(FillView.Provisional);
        computation.FillRequests[^1].MaxItems.ShouldBe(Lab06Session.PreviewItemsPerFrame);
        frame.Session.Prefix.ShouldBe(Lab06Session.PreviewItemsPerFrame / 500);

        // Its release began complete and grew nothing: AfterMove, the refill cap.
        frame.Session.DragEnd().ShouldBeTrue();
        frame.Session.Change.ShouldBe(FillChange.AfterMove);
        frame.Step(32, StageEnvironment.None, recorder.Draw);
        computation.FillRequests[^1].MaxItems.ShouldBe(Lab06Session.RefillItemsPerFrame);

        // A seed change holds with the hold cap.
        frame.Session.ApplySeed(new Seed(0x1234));
        frame.Step(48, StageEnvironment.None, recorder.Draw).View.ShouldBe(FillView.Hold);
        computation.FillRequests[^1].MaxItems.ShouldBe(Lab06Session.HoldItemsPerFrame);
    }

    [Fact]
    public void Step_PassesPathsAsItemsPerUnit()
    {
        // 30 steps x 7 paths = 210 items, below the hold cap: the cap clamps to the remaining
        // items, counted with M as the items per step (R2).
        var computation = new WatchedComputation();
        var (frame, recorder) = Started("steps=30&paths=7&t=30", computation);
        frame.Session.ApplySeed(new Seed(0x1234));

        frame.Step(16, StageEnvironment.None, recorder.Draw).View.ShouldBe(FillView.Final);

        computation.FillRequests[^1].ShouldBe((30, 210));
        frame.Session.Ready.ShouldBe(30);
    }

    [Fact]
    public void Step_PDrag_BuildsWithTheHeldAxes()
    {
        var (frame, recorder) = Started(Small);
        var start = Lab06ChartModel.AxesFor(frame.Session.Parameters);
        var timestampMs = 0.0;

        foreach (var p in new[] { 0.55, 0.6, 0.45 })
        {
            frame.Session.ApplyParameter(Lab06.UpProbabilityId, p, drag: true);
            frame.Step(timestampMs += 16, StageEnvironment.None, recorder.Draw).Drew.ShouldBeTrue();

            var draw = recorder.Draws[^1];
            draw.Transition.ShouldBe(Transition.None);
            AxesOf(draw).ShouldBe(start);
            PositionAxesOf(draw).ShouldBe(start);
            draw.Geometry[StageLayout.WalksMeanSlopeIndex].ShouldBe((2 * p) - 1, 1e-12);
            Lab06ChartModel.AxesFor(frame.Session.Parameters).ShouldNotBe(start);
            var model = frame.Model.ShouldNotBeNull();
            model.Axes.ShouldBe(start);
            model.IsReusable.ShouldBeTrue();
        }
    }

    [Fact]
    public void Step_PDragRelease_DrawsWithMorph()
    {
        var (frame, recorder) = Started(Small);
        var start = Lab06ChartModel.AxesFor(frame.Session.Parameters);
        frame.Session.ApplyParameter(Lab06.UpProbabilityId, 0.7, drag: true);
        frame.Step(16, StageEnvironment.None, recorder.Draw).Drew.ShouldBeTrue();
        AxesOf(recorder.Draws[^1]).ShouldBe(start);

        frame.Session.DragEnd().ShouldBeTrue();
        var timestampMs = 16.0;
        var release = StepUntilFinal(frame, recorder, ref timestampMs);

        release.Drew.ShouldBeTrue();
        var last = recorder.Draws[^1];
        last.Transition.ShouldBe(Transition.Morph);
        TagOf(last).ShouldBe(StageTagKind.None);
        last.Layout[StageLayout.PrefixIndex].ShouldBe(300);
        AxesOf(last).ShouldBe(Lab06ChartModel.AxesFor(frame.Session.Parameters));
        AxesOf(last).ShouldNotBe(start);
        PositionAxesOf(last).ShouldBe(AxesOf(last));

        // Under reduced motion the release jumps.
        frame.Session.ApplyParameter(Lab06.UpProbabilityId, 0.3, drag: true);
        frame.Step(timestampMs += 16, StageEnvironment.ReducedMotion, recorder.Draw);
        frame.Session.DragEnd().ShouldBeTrue();
        for (var i = 0; i < 200; i++)
        {
            if (frame.Step(timestampMs += 16, StageEnvironment.ReducedMotion, recorder.Draw).View == FillView.Final)
            {
                break;
            }
        }

        recorder.Draws[^1].Transition.ShouldBe(Transition.None);
        AxesOf(recorder.Draws[^1]).ShouldBe(Lab06ChartModel.AxesFor(frame.Session.Parameters));
    }

    [Fact]
    public void Step_ProvisionalFrame_DrawsWithoutTransitionAndTag()
    {
        var (frame, recorder) = Started(Small);

        // A transition pending from before the move is dropped by the provisional frame.
        frame.Session.ApplyParameter(Lab06.UpProbabilityId, 0.4).Transition.ShouldBe(Transition.Morph);
        frame.Session.ApplyParameter(Lab06.UpProbabilityId, 0.45, drag: true);
        var result = frame.Step(16, StageEnvironment.None, recorder.Draw);

        result.View.ShouldBe(FillView.Provisional);
        result.Drew.ShouldBeTrue();
        result.ShownChanged.ShouldBeTrue();
        result.KeepRunning.ShouldBeTrue();
        recorder.Draws.Count.ShouldBe(1);
        recorder.Draws[0].Transition.ShouldBe(Transition.None);

        // The preview tag, "Preview: first {Prefix} of {Progress} steps".
        TagOf(recorder.Draws[0]).ShouldBe(StageTagKind.Provisional);
        recorder.Draws[0].Layout[StageLayout.PrefixIndex].ShouldBe(Lab06Session.PreviewItemsPerFrame / 50);
        recorder.Draws[0].Layout[StageLayout.ProgressIndex].ShouldBe(300);
        frame.Model.ShouldNotBeNull().IsProvisional.ShouldBeTrue();
        frame.Session.TakePendingTransition().ShouldBe(Transition.None);
    }

    [Fact]
    public void Step_Hold_KeepsPendingTransition()
    {
        var computation = new WatchedComputation();
        var (frame, recorder) = Started(Small, computation);
        computation.MaxStepsPerFill = 20;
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
        // The injected level puts 41 x 50 above it.
        var session = Lab06Session.Open(
            En, "steps=41&paths=50&t=41", new WatchedComputation { MaxStepsPerFill = 5 }, workWarningLevel: 2_000);
        session.ShowsWorkWarning.ShouldBeTrue();
        session.ApplyParameter(Lab06.UpProbabilityId, 0.6).Transition.ShouldBe(Transition.Morph);
        var frame = new Lab06StageFrame(session);
        var recorder = new Recorder();

        // Before any result: the DEC-54 model without the caption, NoData set, no paths, drawn once.
        var first = frame.Step(0, StageEnvironment.None, recorder.Draw);
        first.View.ShouldBeOneOf(FillView.Hold, FillView.Updating);
        first.Drew.ShouldBeTrue();
        first.KeepRunning.ShouldBeTrue();
        session.HasResult.ShouldBeFalse();
        recorder.Draws.Count.ShouldBe(1);
        recorder.Draws[0].Transition.ShouldBe(Transition.None);
        recorder.Draws[0].Layout[StageLayout.WalksHasCaptionIndex].ShouldBe(0);
        recorder.Draws[0].Layout[StageLayout.WalksDrawnPathCountIndex].ShouldBe(0);
        (FlagsOf(recorder.Draws[0]) & StageLayout.WalksFlagNoData).ShouldBe(StageLayout.WalksFlagNoData);
        AxesOf(recorder.Draws[0]).ShouldBe(Lab06ChartModel.AxesFor(session.Parameters));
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
        last.Layout[StageLayout.WalksHasCaptionIndex].ShouldBe(0);
        last.Layout[StageLayout.PrefixIndex].ShouldBe(41);
        last.Layout[StageLayout.WalksDrawnPathCountIndex].ShouldBe(50);
        (FlagsOf(last) & StageLayout.WalksFlagNoData).ShouldBe(0);
        TagOf(last).ShouldBe(StageTagKind.None);
        recorder.Draws.Take(recorder.Draws.Count - 1)
            .ShouldAllBe(draw => (draw.Layout[StageLayout.WalksFlagsIndex] & StageLayout.WalksFlagNoData) != 0);
    }

    // A short run stepped from 0 (spec Q-045, A3b): its small-plot tops move as the bars settle.
    private const string Stepped = "steps=40&paths=50&t=0";

    private static Lab06Tops TopsOf((double[] Geometry, int[] Layout, Transition Transition) draw) =>
        new(draw.Geometry[StageLayout.WalksPositionsYMaxIndex], draw.Geometry[StageLayout.WalksTimeYMaxIndex]);

    // The position chart's content: its tallest bar or pmf marker inside the axis, 1 when none.
    private static double PositionsContent(Lab06ChartModel model)
    {
        var tallest = model.PositionBars.Select(bar => bar.Height).Concat(model.PositionMasses.Select(point => point.Y))
            .DefaultIfEmpty(0).Max();
        return tallest > 0 ? tallest : 1;
    }

    private static bool InsideBand(double held, double content) =>
        content >= 0.8 * held * (1 - 1e-9) && content <= held / Lab06ChartModel.Headroom * (1 + 1e-9);

    // One playback step and the frame that draws it, with its position chart's content.
    private static ((double[] Geometry, int[] Layout, Transition Transition) Draw, double Content) StepOnce(
        Lab06StageFrame frame, Recorder recorder, ref double timestampMs)
    {
        frame.Session.Playback.Step().ShouldBeTrue();
        frame.Step(timestampMs += 16, StageEnvironment.None, recorder.Draw).Drew.ShouldBeTrue();
        return (recorder.Draws[^1], PositionsContent(frame.Model.ShouldNotBeNull()));
    }

    [Fact]
    public void Step_ContentInsideBand_KeepsTop()
    {
        var (frame, recorder) = Started(Stepped);
        var timestampMs = 0.0;
        var held = frame.Model.ShouldNotBeNull().Tops;
        var kept = 0;

        for (var k = 1; k <= 40; k++)
        {
            var (draw, content) = StepOnce(frame, recorder, ref timestampMs);
            if (InsideBand(held.PositionsYMax, content))
            {
                TopsOf(draw).PositionsYMax.ShouldBe(held.PositionsYMax);
                if (TopsOf(draw) == held)
                {
                    draw.Transition.ShouldBe(Transition.None);
                }

                kept++;
            }

            held = TopsOf(draw);
        }

        kept.ShouldBeGreaterThan(0);
    }

    [Fact]
    public void Step_ContentLeavesBand_DrawsMorph()
    {
        var (frame, recorder) = Started(Stepped);
        var timestampMs = 0.0;
        var held = frame.Model.ShouldNotBeNull().Tops;
        var refits = 0;

        for (var k = 1; k <= 40; k++)
        {
            var (draw, content) = StepOnce(frame, recorder, ref timestampMs);
            if (!InsideBand(held.PositionsYMax, content))
            {
                TopsOf(draw).PositionsYMax.ShouldBe(ChartTicks.FittedMax(content));
                draw.Transition.ShouldBe(Transition.Morph);
                refits++;
            }

            held = TopsOf(draw);
        }

        // Step 0's single bar of height 1 fits 1.1; step 1's halves leave that band at once.
        refits.ShouldBeGreaterThan(0);

        // Under reduced motion a re-fit draws without a transition.
        var reduced = Started(Stepped);
        reduced.Frame.Session.Playback.Step().ShouldBeTrue();
        reduced.Frame.Step(16, StageEnvironment.ReducedMotion, reduced.Recorder.Draw).Drew.ShouldBeTrue();
        reduced.Recorder.Draws[^1].Transition.ShouldBe(Transition.None);
    }

    [Fact]
    public void Step_RunCompletes_NoExtraRefit()
    {
        var (frame, recorder) = Started(Stepped);
        var timestampMs = 0.0;
        for (var k = 1; k < 40; k++)
        {
            StepOnce(frame, recorder, ref timestampMs);
        }

        var before = TopsOf(recorder.Draws[^1]);
        var (last, content) = StepOnce(frame, recorder, ref timestampMs);
        frame.Session.Playback.State.ShouldBe(PlaybackState.Completed);

        // The last step holds or re-fits as any other; the run's end adds no re-fit of its own.
        TopsOf(last).PositionsYMax.ShouldBe(ChartTicks.HeldMax(before.PositionsYMax, content));
        var drawn = recorder.Draws.Count;
        for (var i = 0; i < 3; i++)
        {
            frame.Step(timestampMs += 16, StageEnvironment.None, recorder.Draw);
        }

        recorder.Draws.Skip(drawn).ShouldAllBe(draw => draw.Transition == Transition.None && TopsOf(draw) == TopsOf(last));
    }

    [Fact]
    public void Step_AfterReopen_UsesFittedMax()
    {
        var (frame, recorder) = Started(Stepped);
        var timestampMs = 0.0;
        var session = frame.Session;
        Lab06ChartModel Fresh() => Lab06ChartModel.From(session.Shown!.Snapshot, session.Parameters, session.Computation);

        // A step whose held top is not the fitted one of its content.
        var progress = -1;
        for (var k = 1; k <= 40 && progress < 0; k++)
        {
            var (draw, _) = StepOnce(frame, recorder, ref timestampMs);
            if (TopsOf(draw) != Fresh().Tops)
            {
                progress = k;
            }
        }

        progress.ShouldBeGreaterThan(0);
        var opens = session.OpenCount;
        // One step back, so the query differs canonically from the current state (spec Q-053, B2a).
        session.Reopen($"p=0.5&steps=40&paths=50&t={progress - 1}").ShouldBeTrue();
        session.OpenCount.ShouldBe(opens + 1);
        StepUntilFinal(frame, recorder, ref timestampMs);

        TopsOf(recorder.Draws[^1]).ShouldBe(Fresh().Tops);
    }

    [Fact]
    public void Step_FirstBuild_TopMatchesFrom()
    {
        var session = Lab06Session.Open(En, "steps=40&paths=50&t=23");
        var frame = new Lab06StageFrame(session);
        var recorder = new Recorder();

        frame.Step(0, StageEnvironment.None, recorder.Draw).Drew.ShouldBeTrue();

        var prerender = Lab06ChartModel.From(session.Shown!.Snapshot, session.Parameters, session.Computation);
        TopsOf(recorder.Draws[^1]).ShouldBe(prerender.Tops);
        recorder.Draws[^1].Transition.ShouldBe(Transition.None);
    }
}
