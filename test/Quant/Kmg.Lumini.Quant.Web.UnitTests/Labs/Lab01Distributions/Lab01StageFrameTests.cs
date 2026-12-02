using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB01's per-frame step (spec Q-006, JS module and its bridge): when it draws, with which
// transition, and when it asks for the next frame.
public class Lab01StageFrameTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private sealed class Recorder
    {
        public List<(double[] Geometry, int[] Layout, Transition Transition)> Draws { get; } = [];

        // The views are valid only during the call (spec Q-009, rule 24): keep copies.
        public void Draw(ReadOnlySpan<double> geometry, ReadOnlySpan<int> layout, Transition transition) =>
            Draws.Add((geometry.ToArray(), layout.ToArray(), transition));
    }

    private static (Lab01StageFrame Frame, Recorder Recorder) Started(string query = "")
    {
        var frame = new Lab01StageFrame(Lab01Session.Open(En, query));
        var recorder = new Recorder();
        frame.Step(0, StageEnvironment.None, recorder.Draw);
        recorder.Draws.Clear();
        return (frame, recorder);
    }

    [Fact]
    public void Step_FirstFrame_DrawsThePackedModelWithoutTransition()
    {
        var frame = new Lab01StageFrame(Lab01Session.Open(En, "t=300"));
        var recorder = new Recorder();

        var result = frame.Step(16, StageEnvironment.None, recorder.Draw);

        result.Drew.ShouldBeTrue();
        result.KeepRunning.ShouldBeFalse();
        recorder.Draws.Count.ShouldBe(1);
        recorder.Draws[0].Transition.ShouldBe(Transition.None);
        var model = Lab01ChartModel.Unpack(recorder.Draws[0].Geometry, recorder.Draws[0].Layout);
        model.Progress.ShouldBe(300);
        frame.Model.ShouldNotBeNull().Progress.ShouldBe(300);
        frame.LastDrawMs.ShouldBe(16);
    }

    [Fact]
    public void Step_NothingChanged_DoesNotDrawAndIdles()
    {
        var (frame, recorder) = Started();

        var result = frame.Step(32, StageEnvironment.None, recorder.Draw);

        result.ShouldBe(new Lab01StageFrameResult(false, 0, false));
        recorder.Draws.ShouldBeEmpty();
    }

    [Fact]
    public void Step_ParameterChange_DrawsWithItsTransitionOnce()
    {
        var (frame, recorder) = Started();
        frame.Session.ApplyParameter(Lab01.MuId, 1);

        frame.Step(32, StageEnvironment.None, recorder.Draw).Drew.ShouldBeTrue();
        frame.Step(48, StageEnvironment.None, recorder.Draw).Drew.ShouldBeFalse();

        recorder.Draws.Select(draw => draw.Transition).ShouldBe([Transition.Morph]);
    }

    [Fact]
    public void Step_ReducedMotion_DrawsWithoutTransition()
    {
        var (frame, recorder) = Started();
        frame.Session.ApplySeed(new Seed(0x1234));

        frame.Step(32, StageEnvironment.ReducedMotion, recorder.Draw);

        recorder.Draws.Select(draw => draw.Transition).ShouldBe([Transition.None]);
    }

    [Fact]
    public void Step_Playing_AdvancesDrawsEveryFrameAndKeepsRunning()
    {
        var (frame, recorder) = Started();
        frame.Session.Playback.Play();
        frame.Step(100, StageEnvironment.None, recorder.Draw);

        var result = frame.Step(140, StageEnvironment.None, recorder.Draw);

        result.Added.ShouldBe(10);
        result.Drew.ShouldBeTrue();
        result.KeepRunning.ShouldBeTrue();
        Lab01ChartModel.Unpack(recorder.Draws[^1].Geometry, recorder.Draws[^1].Layout).Progress.ShouldBe(10);
    }

    [Fact]
    public void Step_PlayingUnderReducedMotion_DrawsAtMostEvery500Ms()
    {
        var (frame, recorder) = Started();
        frame.Session.Playback.Play();
        frame.Step(1000, StageEnvironment.ReducedMotion, recorder.Draw);
        var drawsAt = new List<double>();
        for (var t = 1016.0; t <= 2100; t += 16)
        {
            if (frame.Step(t, StageEnvironment.ReducedMotion, recorder.Draw).Drew)
            {
                drawsAt.Add(t);
            }
        }

        // 68 frames over about 1.1 s: three draws, each at least 500 ms after the one before.
        drawsAt.Count.ShouldBe(3);
        for (var i = 1; i < drawsAt.Count; i++)
        {
            (drawsAt[i] - drawsAt[i - 1]).ShouldBeGreaterThanOrEqualTo(Playback.ReducedMotionIntervalMs);
        }

        frame.Session.Playback.Progress.ShouldBeGreaterThan(250);
    }

    [Fact]
    public void Step_PauseUnderReducedMotion_DrawsAtOnce()
    {
        var (frame, recorder) = Started();
        frame.Session.Playback.Play();
        frame.Step(1000, StageEnvironment.ReducedMotion, recorder.Draw);
        frame.Step(1040, StageEnvironment.ReducedMotion, recorder.Draw);
        recorder.Draws.Clear();
        frame.Step(1080, StageEnvironment.ReducedMotion, recorder.Draw).Drew.ShouldBeFalse();

        frame.Session.Playback.Pause();
        var result = frame.Step(1096, StageEnvironment.ReducedMotion, recorder.Draw);

        result.Drew.ShouldBeTrue();
        result.KeepRunning.ShouldBeFalse();
    }

    [Fact]
    public void Step_RequestDraw_DrawsWhenNothingChanged()
    {
        var (frame, recorder) = Started();
        frame.RequestDraw();

        frame.Step(32, StageEnvironment.None, recorder.Draw).Drew.ShouldBeTrue();
        frame.Step(48, StageEnvironment.None, recorder.Draw).Drew.ShouldBeFalse();
    }

    [Fact]
    public void Step_ModelBuffers_AreOwnedPerFrameInstance()
    {
        var first = new Lab01StageFrame(Lab01Session.Open(En, "t=300"));
        var second = new Lab01StageFrame(Lab01Session.Open(En, "t=700&dist=pois"));
        var firstDraws = new Recorder();
        var secondDraws = new Recorder();

        first.Step(16, StageEnvironment.None, firstDraws.Draw);
        var firstModel = first.Model.ShouldNotBeNull();
        second.Step(16, StageEnvironment.None, secondDraws.Draw);
        var secondModel = second.Model.ShouldNotBeNull();

        // Each frame rewrites a model of its own: the other frame's draw leaves it as it was.
        firstModel.ShouldNotBeSameAs(secondModel);
        firstModel.IsReusable.ShouldBeTrue();
        firstModel.Progress.ShouldBe(300);
        firstModel.IsDiscrete.ShouldBeFalse();
        secondModel.Progress.ShouldBe(700);
        secondModel.IsDiscrete.ShouldBeTrue();

        // And packs into buffers of its own, reused by the frame's next draw.
        var (firstGeometry, firstLayout) = firstModel.Pack();
        var (secondGeometry, _) = secondModel.Pack();
        Unsafe.AreSame(
            ref MemoryMarshal.GetReference(firstGeometry),
            ref MemoryMarshal.GetReference(secondGeometry)).ShouldBeFalse();
        firstGeometry.ToArray().ShouldBe(firstDraws.Draws[0].Geometry);
        firstLayout.ToArray().ShouldBe(firstDraws.Draws[0].Layout);

        first.RequestDraw();
        first.Step(32, StageEnvironment.None, firstDraws.Draw).Drew.ShouldBeTrue();
        first.Model.ShouldBeSameAs(firstModel);
        var (redrawn, _) = first.Model.Pack();
        Unsafe.AreSame(
            ref MemoryMarshal.GetReference(redrawn),
            ref MemoryMarshal.GetReference(firstGeometry)).ShouldBeTrue();
    }

    // Spec Q-009: the step fills through its FillPolicy - provisional, hold and updating frames.
    private const string Large = "n=100000&t=100000";

    private static StageTagKind TagOf((double[] Geometry, int[] Layout, Transition Transition) draw) =>
        (StageTagKind)draw.Layout[StageLayout.TagKindIndex];

    // Frames 16 ms apart until the frame shows the final result (at most limit frames); returns it.
    private static Lab01StageFrameResult StepUntilFinal(
        Lab01StageFrame frame, Recorder recorder, ref double timestampMs, StageEnvironment environment = StageEnvironment.None, int limit = 100)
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
    public void Step_WhileNotComplete_KeepsRunning()
    {
        var (frame, recorder) = Started(Large);
        frame.Session.ApplySeed(new Seed(0x1234));

        var result = frame.Step(16, StageEnvironment.None, recorder.Draw);

        frame.Session.Playback.State.ShouldNotBe(PlaybackState.Playing);
        result.View.ShouldBe(FillView.Hold);
        result.Drew.ShouldBeFalse();
        result.KeepRunning.ShouldBeTrue();
        frame.Session.Ready.ShouldBe(Lab01Session.HoldItemsPerFrame);
    }

    [Fact]
    public void Step_AfterFailure_StopsRunning()
    {
        var fail = false;
        var session = Lab01Session.Open(En, "t=500", (parameters, seed, progress) =>
            fail ? throw new InvalidOperationException("boom") : new Lab01Run(parameters, seed).Snapshot(progress));
        var frame = new Lab01StageFrame(session);
        var recorder = new Recorder();
        frame.Step(0, StageEnvironment.None, recorder.Draw);
        session.Playback.Play();
        frame.Step(16, StageEnvironment.None, recorder.Draw).KeepRunning.ShouldBeTrue();
        recorder.Draws.Clear();
        fail = true;

        var result = frame.Step(32, StageEnvironment.None, recorder.Draw);
        var next = frame.Step(48, StageEnvironment.None, recorder.Draw);

        session.Playback.State.ShouldBe(PlaybackState.Failed);
        result.KeepRunning.ShouldBeFalse();
        result.Drew.ShouldBeFalse();
        next.KeepRunning.ShouldBeFalse();
        recorder.Draws.ShouldBeEmpty();
    }

    [Fact]
    public void Step_ProvisionalFrame_DrawsWithoutTransitionAndTag()
    {
        var (frame, recorder) = Started(Large);
        frame.Session.ApplyParameter(Lab01.MuId, 1, drag: true);

        var result = frame.Step(16, StageEnvironment.None, recorder.Draw);

        result.View.ShouldBe(FillView.Provisional);
        result.Drew.ShouldBeTrue();
        result.ShownChanged.ShouldBeTrue();
        result.KeepRunning.ShouldBeTrue();
        recorder.Draws.Count.ShouldBe(1);
        recorder.Draws[0].Transition.ShouldBe(Transition.None);
        TagOf(recorder.Draws[0]).ShouldBe(StageTagKind.Provisional);
        recorder.Draws[0].Layout[StageLayout.PrefixIndex].ShouldBe(Lab01Session.PreviewItemsPerFrame);
        recorder.Draws[0].Layout[StageLayout.ProgressIndex].ShouldBe(100_000);
    }

    [Fact]
    public void Step_Hold_KeepsPendingTransitionAndDrawRequest()
    {
        var (frame, recorder) = Started(Large);
        frame.Session.ApplySeed(new Seed(0x1234));
        frame.RequestDraw();
        var timestampMs = 0.0;

        for (var i = 0; i < 3; i++)
        {
            var result = frame.Step(timestampMs += 16, StageEnvironment.None, recorder.Draw);
            result.View.ShouldBe(FillView.Hold);
            result.Drew.ShouldBeFalse();
            frame.IsDrawRequested.ShouldBeTrue();
        }

        recorder.Draws.ShouldBeEmpty();
        StepUntilFinal(frame, recorder, ref timestampMs).Drew.ShouldBeTrue();
        frame.IsDrawRequested.ShouldBeFalse();
        recorder.Draws.Select(draw => draw.Transition).ShouldBe([Transition.CrossFade]);
    }

    [Fact]
    public void Step_DiscreteChangeAtLargeN_DrawsOnceWithTransitionWhenComplete()
    {
        var (frame, recorder) = Started(Large);
        var timestampMs = 0.0;
        frame.Session.ApplyParameter(Lab01.MuId, 1);
        frame.Step(timestampMs += 16, StageEnvironment.None, recorder.Draw).View.ShouldBe(FillView.Hold);

        // A newer change during the hold: the latest inputs win, with the newest transition.
        frame.Session.ApplySeed(new Seed(0x1234));
        var final = StepUntilFinal(frame, recorder, ref timestampMs);
        for (var i = 0; i < 3; i++)
        {
            frame.Step(timestampMs += 16, StageEnvironment.None, recorder.Draw).Drew.ShouldBeFalse();
        }

        final.Drew.ShouldBeTrue();
        final.ShownChanged.ShouldBeTrue();
        final.KeepRunning.ShouldBeFalse();
        recorder.Draws.Count.ShouldBe(1);
        recorder.Draws[0].Transition.ShouldBe(Transition.CrossFade);
        TagOf(recorder.Draws[0]).ShouldBe(StageTagKind.None);
        recorder.Draws[0].Layout[StageLayout.PrefixIndex].ShouldBe(100_000);
        frame.Session.Shown.Snapshot.Statistics.Mean.Value.ShouldBe(
            new Lab01Run(frame.Session.Parameters, new Seed(0x1234)).Snapshot(100_000).Statistics.Mean.Value);
    }

    [Fact]
    public void Step_AfterRelease_FirstCompleteFrameDrawsFinalWithoutTransition()
    {
        var (frame, recorder) = Started(Large);
        var timestampMs = 0.0;

        // A discrete change still pending when the move starts does not survive it.
        frame.Session.ApplyParameter(Lab01.MuId, 0.5);
        frame.Session.ApplyParameter(Lab01.MuId, 1, drag: true);
        frame.Step(timestampMs += 16, StageEnvironment.None, recorder.Draw).View.ShouldBe(FillView.Provisional);
        frame.Session.ApplyParameter(Lab01.MuId, 1.5, drag: true);
        frame.Step(timestampMs += 16, StageEnvironment.None, recorder.Draw).View.ShouldBe(FillView.Provisional);
        frame.Session.DragEnd();
        recorder.Draws.Clear();

        var final = StepUntilFinal(frame, recorder, ref timestampMs);

        final.Drew.ShouldBeTrue();
        recorder.Draws.Count.ShouldBe(1);
        recorder.Draws[0].Transition.ShouldBe(Transition.None);
        TagOf(recorder.Draws[0]).ShouldBe(StageTagKind.None);
        recorder.Draws[0].Layout[StageLayout.PrefixIndex].ShouldBe(100_000);
        frame.Session.IsProvisional.ShouldBeFalse();
    }

    [Fact]
    public void Step_ReleaseRefitsTop_FirstFinalDrawsWithoutTransition()
    {
        // A sigma move from 1 to 0.3 raises the pdf's peak far above the held top's band: the
        // release re-fits the top, and still swaps instantly (spec Q-045, A3b; rule 12).
        var (frame, recorder) = Started(Large);
        var heldTop = frame.Model.ShouldNotBeNull().YMax;
        var timestampMs = 0.0;
        frame.Session.ApplyParameter(Lab01.SigmaId, 0.6, drag: true);
        frame.Step(timestampMs += 16, StageEnvironment.None, recorder.Draw).View.ShouldBe(FillView.Provisional);
        frame.Session.ApplyParameter(Lab01.SigmaId, 0.3, drag: true);
        frame.Step(timestampMs += 16, StageEnvironment.None, recorder.Draw).View.ShouldBe(FillView.Provisional);
        frame.Session.DragEnd();
        recorder.Draws.Clear();

        StepUntilFinal(frame, recorder, ref timestampMs).Drew.ShouldBeTrue();

        recorder.Draws.Count.ShouldBe(1);
        recorder.Draws[0].Transition.ShouldBe(Transition.None);
        recorder.Draws[0].Geometry[3].ShouldBeGreaterThan(heldTop);
    }

    [Fact]
    public void Step_HoldPastOneSecond_RedrawsHeldModelWithUpdatingTag()
    {
        var frame = new Lab01StageFrame(Lab01Session.Open(En, Large));
        var recorder = new Recorder();
        frame.Step(0, StageEnvironment.None, recorder.Draw);
        var held = recorder.Draws[0];
        recorder.Draws.Clear();
        frame.Session.ApplySeed(new Seed(0x1234));

        frame.Step(1000, StageEnvironment.None, recorder.Draw).View.ShouldBe(FillView.Hold);
        frame.Step(1999, StageEnvironment.None, recorder.Draw).View.ShouldBe(FillView.Hold);
        recorder.Draws.ShouldBeEmpty();
        var updating = frame.Step(2000, StageEnvironment.None, recorder.Draw);
        var again = frame.Step(2016, StageEnvironment.None, recorder.Draw);

        updating.View.ShouldBe(FillView.Updating);
        updating.Drew.ShouldBeTrue();
        updating.ShownChanged.ShouldBeFalse();
        again.View.ShouldBe(FillView.Updating);
        again.Drew.ShouldBeFalse();
        recorder.Draws.Count.ShouldBe(1);
        recorder.Draws[0].Transition.ShouldBe(Transition.None);
        TagOf(recorder.Draws[0]).ShouldBe(StageTagKind.Updating);
        recorder.Draws[0].Geometry.ShouldBe(held.Geometry);
        recorder.Draws[0].Layout.Where((_, i) => i != StageLayout.TagKindIndex)
            .ShouldBe(held.Layout.Where((_, i) => i != StageLayout.TagKindIndex));

        // The transition to the current inputs' result clears the tag.
        var timestampMs = 2016.0;
        StepUntilFinal(frame, recorder, ref timestampMs).Drew.ShouldBeTrue();
        recorder.Draws[^1].Transition.ShouldBe(Transition.CrossFade);
        TagOf(recorder.Draws[^1]).ShouldBe(StageTagKind.None);
    }

    [Fact]
    public void Step_ReducedMotionPlaying_FillsEveryFrame()
    {
        var (frame, recorder) = Started("n=100000&t=1000");
        frame.Session.Playback.Play();
        frame.Step(1000, StageEnvironment.ReducedMotion, recorder.Draw);
        frame.Session.ApplySeed(new Seed(0x1234));
        var timestampMs = 1000.0;
        StepUntilFinal(frame, recorder, ref timestampMs, StageEnvironment.ReducedMotion).Drew.ShouldBeTrue();
        recorder.Draws.Clear();

        var ready = frame.Session.Ready;
        for (var i = 0; i < 5; i++)
        {
            var result = frame.Step(timestampMs += 16, StageEnvironment.ReducedMotion, recorder.Draw);
            result.KeepRunning.ShouldBeTrue();
            frame.Session.Ready.ShouldBeGreaterThan(ready);
            ready = frame.Session.Ready;
        }

        // The fill runs every frame; only the draw waits for the reduced-motion interval.
        recorder.Draws.ShouldBeEmpty();
        frame.Session.Playback.State.ShouldBe(PlaybackState.Playing);
    }

    [Fact]
    public void Step_ProvisionalFrame_RecentIsTheLastSixtyBeforeProgress()
    {
        var (frame, recorder) = Started(Large);
        frame.Session.ApplyParameter(Lab01.MuId, 1, drag: true);

        frame.Step(16, StageEnvironment.None, recorder.Draw).View.ShouldBe(FillView.Provisional);

        var model = Lab01ChartModel.Unpack(recorder.Draws[0].Geometry, recorder.Draws[0].Layout);
        var exact = new Lab01Run(frame.Session.Parameters, frame.Session.Seed).Snapshot(100_000).Recent;
        model.Prefix.ShouldBe(Lab01Session.PreviewItemsPerFrame);
        model.Recent.Count.ShouldBe(60);
        model.Recent.ShouldBe(exact);
    }

    [Fact]
    public void Step_PreviewSession_IsAlwaysFinal()
    {
        // A preview's session: opened (and so filled) once, never retargeted, played from the start.
        var frame = new Lab01StageFrame(Lab01Session.Open(En, "n=100000&t=0"));
        var recorder = new Recorder();
        frame.Session.Playback.Play();
        var timestampMs = 0.0;

        for (var i = 0; i < 30; i++)
        {
            frame.Step(timestampMs += 40, StageEnvironment.None, recorder.Draw).View.ShouldBe(FillView.Final);
        }

        frame.Session.Ready.ShouldBe(100_000);
        frame.Session.Playback.Progress.ShouldBeGreaterThan(0);
        recorder.Draws.Count.ShouldBeGreaterThan(1);
        recorder.Draws.ShouldAllBe(draw => draw.Layout[StageLayout.TagKindIndex] == (int)StageTagKind.None);
    }

    [Fact]
    public void Step_ContentLeavesBand_DrawsMorph()
    {
        // Playing from 0: the first few observations stand far above the pdf the top was fitted to,
        // so the held top is re-fitted and the draw that asked for no transition morphs to it.
        var frame = new Lab01StageFrame(Lab01Session.Open(En, string.Empty));
        var recorder = new Recorder();
        frame.Step(0, StageEnvironment.None, recorder.Draw);
        frame.Session.Playback.Play();
        var timestampMs = 0.0;
        for (var i = 0; i < 20 && !recorder.Draws.Any(draw => draw.Transition == Transition.Morph); i++)
        {
            frame.Step(timestampMs += 40, StageEnvironment.None, recorder.Draw);
        }

        var at = recorder.Draws.FindIndex(draw => draw.Transition == Transition.Morph);
        at.ShouldBeGreaterThan(0);
        var before = Lab01ChartModel.Unpack(recorder.Draws[at - 1].Geometry, recorder.Draws[at - 1].Layout);
        var after = Lab01ChartModel.Unpack(recorder.Draws[at].Geometry, recorder.Draws[at].Layout);
        after.YMax.ShouldNotBe(before.YMax);
        recorder.Draws.Take(at).ShouldAllBe(draw => draw.Transition == Transition.None);
    }
}
