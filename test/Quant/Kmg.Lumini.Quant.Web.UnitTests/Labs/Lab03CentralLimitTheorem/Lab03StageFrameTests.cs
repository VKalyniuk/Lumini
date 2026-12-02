using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB03's per-frame step (spec Q-014, task 7): LAB03's caps, n + 1 items per replicate, the
// provisional frame, the hold that keeps the pending transition, and the first complete frame
// above the level (DEC-54).
public class Lab03StageFrameTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    // n x R = 80 000 draws, 100 000 items (n + 1 = 5 per replicate): at or below the level, several
    // hold frames to fill, and one preview cap is exactly PreviewItemsPerFrame / 5 replicates.
    private const string Large = "n=4&reps=20000&t=20000";

    // One replicate above the level at n = 500.
    private const int LevelObservations = 500;
    private static readonly int AboveLevelReplicates = (Lab03.WorkWarningLevel / LevelObservations) + 1;

    private sealed class Recorder
    {
        public List<(double[] Geometry, int[] Layout, Transition Transition)> Draws { get; } = [];

        // The views are valid only during the call (spec Q-009, rule 24): keep copies.
        public void Draw(ReadOnlySpan<double> geometry, ReadOnlySpan<int> layout, Transition transition) =>
            Draws.Add((geometry.ToArray(), layout.ToArray(), transition));
    }

    // The default computation, watched: every fill request.
    private sealed class WatchedComputation : ILab03Computation
    {
        private readonly Lab03RunComputation _inner = new();

        public List<(int Target, int MaxItems)> FillRequests { get; } = [];

        public int Ready => _inner.Ready;

        public int Max => _inner.Max;

        public void Retarget(Lab03Parameters parameters, Seed seed) => _inner.Retarget(parameters, seed);

        public int Fill(int target, int maxItems)
        {
            FillRequests.Add((target, maxItems));
            return _inner.Fill(target, maxItems);
        }

        public Lab03Snapshot Snapshot(int progress) => _inner.Snapshot(progress);

        public Lab03Snapshot Provisional(int progress) => _inner.Provisional(progress);
    }

    private static (Lab03StageFrame Frame, Recorder Recorder) Started(string query, ILab03Computation? computation = null)
    {
        var frame = new Lab03StageFrame(Lab03Session.Open(En, query, computation));
        var recorder = new Recorder();
        frame.Step(0, StageEnvironment.None, recorder.Draw).View.ShouldBe(FillView.Final);
        recorder.Draws.Clear();
        return (frame, recorder);
    }

    private static StageTagKind TagOf((double[] Geometry, int[] Layout, Transition Transition) draw) =>
        (StageTagKind)draw.Layout[StageLayout.TagKindIndex];

    // The bar heights of a packed draw: (x0, x1, height) per bar from the bars offset.
    private static IEnumerable<double> BarHeights((double[] Geometry, int[] Layout, Transition Transition) draw)
    {
        var offset = draw.Layout[Lab01ChartModel.BarsOffsetIndex];
        for (var i = 0; i < draw.Layout[Lab01ChartModel.BarCountIndex]; i++)
        {
            yield return draw.Geometry[offset + (3 * i) + 2];
        }
    }

    // Frames 16 ms apart until the frame shows the final result (at most limit frames); returns it.
    private static LabStageFrameResult StepUntilFinal(
        Lab03StageFrame frame, Recorder recorder, ref double timestampMs, int limit = 200)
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
    public void Step_UsesLab03Caps()
    {
        var computation = new WatchedComputation();
        var (frame, recorder) = Started("dist=binom&" + Large, computation);

        // A seed change holds with the hold cap.
        frame.Session.ApplySeed(new Seed(0x1234));
        frame.Step(16, StageEnvironment.None, recorder.Draw).View.ShouldBe(FillView.Hold);
        computation.FillRequests[^1].MaxItems.ShouldBe(Lab03Session.HoldItemsPerFrame);
        var timestampMs = 16.0;
        StepUntilFinal(frame, recorder, ref timestampMs);

        // A Binomial model move fills with the preview cap, its release with the refill cap.
        frame.Session.ApplyParameter(Lab03.ProbabilityId, 0.5, drag: true);
        frame.Step(timestampMs += 16, StageEnvironment.None, recorder.Draw).View.ShouldBe(FillView.Provisional);
        computation.FillRequests[^1].MaxItems.ShouldBe(Lab03Session.PreviewItemsPerFrame);
        frame.Session.DragEnd().ShouldBeTrue();
        frame.Session.Change.ShouldBe(FillChange.AfterMove);
        frame.Step(timestampMs += 16, StageEnvironment.None, recorder.Draw);
        computation.FillRequests[^1].MaxItems.ShouldBe(Lab03Session.RefillItemsPerFrame);
    }

    [Fact]
    public void Step_PassesObservationsPlusOneAsItemsPerUnit()
    {
        // 2 000 replicates x (6 + 1) = 14 000 items, below the hold cap: the cap clamps to the
        // remaining items, counted with n + 1 as the items per replicate (R2).
        var computation = new WatchedComputation();
        var (frame, recorder) = Started("n=6&reps=2000&t=2000", computation);
        frame.Session.ItemsPerReplicate.ShouldBe(7);
        frame.Session.ApplySeed(new Seed(0x1234));

        frame.Step(16, StageEnvironment.None, recorder.Draw).View.ShouldBe(FillView.Final);

        computation.FillRequests[^1].ShouldBe((2000, 14_000));
        frame.Session.Ready.ShouldBe(2000);
    }

    [Fact]
    public void Step_ProvisionalFrame_DrawsWithoutTransitionAndTag()
    {
        var (frame, recorder) = Started("dist=binom&" + Large);
        frame.Session.ApplySeed(new Seed(0x1234));
        var timestampMs = 0.0;
        StepUntilFinal(frame, recorder, ref timestampMs);
        recorder.Draws.Clear();

        // A transition pending from before the move is dropped by the provisional frame.
        frame.Session.ApplyParameter(Lab03.ProbabilityId, 0.4).Transition.ShouldNotBe(Transition.None);
        frame.Session.ApplyParameter(Lab03.ProbabilityId, 0.5, drag: true);
        var result = frame.Step(timestampMs += 16, StageEnvironment.None, recorder.Draw);

        result.View.ShouldBe(FillView.Provisional);
        result.Drew.ShouldBeTrue();
        result.ShownChanged.ShouldBeTrue();
        result.KeepRunning.ShouldBeTrue();
        recorder.Draws.Count.ShouldBe(1);
        recorder.Draws[0].Transition.ShouldBe(Transition.None);
        TagOf(recorder.Draws[0]).ShouldBe(StageTagKind.Provisional);
        recorder.Draws[0].Layout[StageLayout.PrefixIndex].ShouldBe(Lab03Session.PreviewItemsPerFrame / 5);
        recorder.Draws[0].Layout[StageLayout.ProgressIndex].ShouldBe(20_000);
        frame.Model.ShouldNotBeNull().IsReusable.ShouldBeTrue();
        frame.Session.TakePendingTransition().ShouldBe(Transition.None);
    }

    [Fact]
    public void Step_Hold_KeepsPendingTransition()
    {
        var (frame, recorder) = Started(Large);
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
    public void Step_ContentLeavesBand_DrawsMorph()
    {
        // One replicate: a single bar of density 1 / 0.2 = 5, the top fitted to it. Moving on to
        // 2 000 replicates the tallest bar falls near the normal peak, below 0.8 x the held top:
        // the top is re-fitted and the draw, which asked for no transition, morphs (spec Q-045, A3b).
        var (frame, recorder) = Started("n=4&reps=2000&t=1");
        var heldTop = frame.Model.ShouldNotBeNull().YMax;
        heldTop.ShouldBe(ChartTicks.FittedMax(frame.Model.Bars.Max(bar => bar.Height)));

        frame.Session.Playback.Seek(2_000);
        var timestampMs = 0.0;
        StepUntilFinal(frame, recorder, ref timestampMs);

        var last = recorder.Draws[^1];
        last.Layout[StageLayout.PrefixIndex].ShouldBe(2_000);
        last.Geometry[3].ShouldBeLessThan(0.8 * heldTop);
        last.Transition.ShouldBe(Transition.Morph);
    }

    [Fact]
    public void Step_AboveLevel_FirstCompleteFrame_DrawsWithoutMorph()
    {
        var session = Lab03Session.Open(
            En, $"dist=normal&n={LevelObservations}&reps={AboveLevelReplicates}&t={AboveLevelReplicates}");
        session.ShowsWorkWarning.ShouldBeTrue();
        session.ApplyParameter(Lab03.MuId, 1).Transition.ShouldBe(Transition.Morph);
        var frame = new Lab03StageFrame(session);
        var recorder = new Recorder();

        // Before any result: the DEC-54 model without the caption, every bar at 0, drawn once.
        var first = frame.Step(0, StageEnvironment.None, recorder.Draw);
        first.View.ShouldBeOneOf(FillView.Hold, FillView.Updating);
        first.Drew.ShouldBeTrue();
        first.KeepRunning.ShouldBeTrue();
        session.HasResult.ShouldBeFalse();
        recorder.Draws.Count.ShouldBe(1);
        recorder.Draws[0].Transition.ShouldBe(Transition.None);
        recorder.Draws[0].Layout[StageLayout.MeansHasCaptionIndex].ShouldBe(0);
        BarHeights(recorder.Draws[0]).ShouldAllBe(height => height == 0);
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
        last.Layout[StageLayout.MeansHasCaptionIndex].ShouldBe(0);
        last.Layout[StageLayout.PrefixIndex].ShouldBe(AboveLevelReplicates);
        TagOf(last).ShouldBe(StageTagKind.None);
        BarHeights(last).ShouldContain(height => height > 0);
        recorder.Draws.Take(recorder.Draws.Count - 1)
            .ShouldAllBe(draw => BarHeights(draw).All(height => height == 0));
    }
}
