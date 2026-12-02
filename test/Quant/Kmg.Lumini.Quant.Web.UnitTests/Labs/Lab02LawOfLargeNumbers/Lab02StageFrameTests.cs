using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB02's per-frame step (spec Q-011, task 11): LAB02's caps, the held view that never reads the
// run, x and band during a hold, the release hold and the first complete frame above the level.
public class Lab02StageFrameTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    // 100 000 draws (n = 20 000, M = 5): at or below the level, several hold frames to fill.
    private const string Large = "n=20000&t=20000";

    private static readonly int AboveLevelObservations = (Lab02.WorkWarningLevel / 50) + 1;

    private sealed class Recorder
    {
        public List<(double[] Geometry, int[] Layout, Transition Transition)> Draws { get; } = [];

        // The views are valid only during the call (spec Q-009, rule 24): keep copies.
        public void Draw(ReadOnlySpan<double> geometry, ReadOnlySpan<int> layout, Transition transition) =>
            Draws.Add((geometry.ToArray(), layout.ToArray(), transition));
    }

    // The default computation, watched: every fill request, every running-mean read, and a
    // switch that makes a read of the run fail.
    private sealed class WatchedComputation : ILab02Computation
    {
        private readonly Lab02RunComputation _inner = new();

        public bool ForbidReads { get; set; }

        public int RunningMeanReads { get; private set; }

        public List<(int Target, int MaxItems)> FillRequests { get; } = [];

        public int Ready => _inner.Ready;

        public int Max => _inner.Max;

        public int Sequences => _inner.Sequences;

        public void Retarget(Lab02Parameters parameters, Seed seed) => _inner.Retarget(parameters, seed);

        public int Fill(int target, int maxItems)
        {
            FillRequests.Add((target, maxItems));
            return _inner.Fill(target, maxItems);
        }

        public Lab02Snapshot Snapshot(int progress) => _inner.Snapshot(progress);

        public Lab02Snapshot Provisional(int progress) => _inner.Provisional(progress);

        public double RunningMean(int sequence, int k)
        {
            RunningMeanReads++;
            if (ForbidReads)
            {
                throw new InvalidOperationException("A held view read the run.");
            }

            return _inner.RunningMean(sequence, k);
        }
    }

    private static (Lab02StageFrame Frame, Recorder Recorder) Started(string query, ILab02Computation? computation = null)
    {
        var frame = new Lab02StageFrame(Lab02Session.Open(En, query, computation));
        var recorder = new Recorder();
        frame.Step(0, StageEnvironment.None, recorder.Draw).View.ShouldBe(FillView.Final);
        recorder.Draws.Clear();
        return (frame, recorder);
    }

    private static StageTagKind TagOf((double[] Geometry, int[] Layout, Transition Transition) draw) =>
        (StageTagKind)draw.Layout[StageLayout.TagKindIndex];

    // Frames 16 ms apart until the frame shows the final result (at most limit frames); returns it.
    private static LabStageFrameResult StepUntilFinal(
        Lab02StageFrame frame, Recorder recorder, ref double timestampMs, int limit = 200)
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
    public void Step_UsesLab02Caps()
    {
        var computation = new WatchedComputation();
        var (frame, recorder) = Started("dist=binom&" + Large, computation);

        // A discrete change holds with the hold cap.
        frame.Session.ApplySeed(new Seed(0x1234));
        frame.Step(16, StageEnvironment.None, recorder.Draw).View.ShouldBe(FillView.Hold);
        computation.FillRequests[^1].MaxItems.ShouldBe(Lab02Session.HoldItemsPerFrame);
        var timestampMs = 16.0;
        StepUntilFinal(frame, recorder, ref timestampMs);

        // A continuous move fills with the preview cap, its release with the refill cap.
        frame.Session.ApplyParameter(Lab02.ProbabilityId, 0.5, drag: true);
        frame.Step(timestampMs += 16, StageEnvironment.None, recorder.Draw).View.ShouldBe(FillView.Provisional);
        computation.FillRequests[^1].MaxItems.ShouldBe(Lab02Session.PreviewItemsPerFrame);
        frame.Session.DragEnd().ShouldBeTrue();
        frame.Session.Change.ShouldBe(FillChange.AfterMove);
        frame.Step(timestampMs += 16, StageEnvironment.None, recorder.Draw);
        computation.FillRequests[^1].MaxItems.ShouldBe(Lab02Session.RefillItemsPerFrame);
    }

    [Fact]
    public void Step_PassesSequenceCountAsItemsPerUnit()
    {
        // 2 000 observations x 7 sequences = 14 000 items, below the hold cap: the cap clamps to
        // the remaining items, counted with M as the items per observation.
        var computation = new WatchedComputation();
        var (frame, recorder) = Started("seqs=7&n=2000&t=2000", computation);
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
        frame.Session.ApplyParameter(Lab02.ProbabilityId, 0.4);
        frame.Session.ApplyParameter(Lab02.ProbabilityId, 0.5, drag: true);
        var result = frame.Step(timestampMs += 16, StageEnvironment.None, recorder.Draw);

        result.View.ShouldBe(FillView.Provisional);
        result.Drew.ShouldBeTrue();
        result.ShownChanged.ShouldBeTrue();
        result.KeepRunning.ShouldBeTrue();
        recorder.Draws.Count.ShouldBe(1);
        recorder.Draws[0].Transition.ShouldBe(Transition.None);
        TagOf(recorder.Draws[0]).ShouldBe(StageTagKind.Provisional);
        recorder.Draws[0].Layout[StageLayout.PrefixIndex].ShouldBe(Lab02Session.PreviewItemsPerFrame / 5);
        recorder.Draws[0].Layout[StageLayout.ProgressIndex].ShouldBe(20_000);
        frame.Session.TakePendingTransition().ShouldBe(Transition.None);
    }

    [Fact]
    public void Step_Hold_KeepsPendingTransition()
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
            result.KeepRunning.ShouldBeTrue();
            frame.IsDrawRequested.ShouldBeTrue();
        }

        recorder.Draws.ShouldBeEmpty();
        StepUntilFinal(frame, recorder, ref timestampMs).Drew.ShouldBeTrue();
        frame.IsDrawRequested.ShouldBeFalse();
        recorder.Draws.Select(draw => draw.Transition).ShouldBe([Transition.CrossFade]);
        TagOf(recorder.Draws[0]).ShouldBe(StageTagKind.None);
    }

    [Fact]
    public void Step_Hold_RepacksHeldPathsWithoutReadingTheRun()
    {
        var computation = new WatchedComputation();
        var frame = new Lab02StageFrame(Lab02Session.Open(En, Large, computation));
        var recorder = new Recorder();
        frame.Step(0, StageEnvironment.None, recorder.Draw);
        var held = recorder.Draws[0];
        recorder.Draws.Clear();
        frame.Session.ApplySeed(new Seed(0x1234));
        computation.ForbidReads = true;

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

        // The frame that takes the new result reads the run again and clears the tag.
        computation.ForbidReads = false;
        var timestampMs = 2016.0;
        StepUntilFinal(frame, recorder, ref timestampMs).Drew.ShouldBeTrue();
        recorder.Draws[^1].Transition.ShouldBe(Transition.CrossFade);
        TagOf(recorder.Draws[^1]).ShouldBe(StageTagKind.None);
        computation.RunningMeanReads.ShouldBeGreaterThan(0);
    }

    [Fact]
    public void Step_XAxisChangeDuringHold_WaitsUntilHoldEnds()
    {
        var computation = new WatchedComputation();
        var (frame, recorder) = Started(Large, computation);
        frame.Model.ShouldNotBeNull().XAxis.ShouldBe(Lab02XAxis.Log);
        frame.Session.ApplySeed(new Seed(0x1234));
        var timestampMs = 0.0;
        frame.Step(timestampMs += 16, StageEnvironment.None, recorder.Draw).View.ShouldBe(FillView.Hold);
        computation.ForbidReads = true;

        frame.Session.ApplyParameter(Lab02.XAxisId, (int)Lab02XAxis.Linear);
        var result = frame.Step(timestampMs += 16, StageEnvironment.None, recorder.Draw);

        result.View.ShouldBe(FillView.Hold);
        result.Drew.ShouldBeFalse();
        recorder.Draws.ShouldBeEmpty();
        frame.Model.ShouldNotBeNull().XAxis.ShouldBe(Lab02XAxis.Log);

        computation.ForbidReads = false;
        StepUntilFinal(frame, recorder, ref timestampMs).Drew.ShouldBeTrue();
        recorder.Draws.Count.ShouldBe(1);
        recorder.Draws[0].Layout[Lab02ChartModel.XAxisIndex].ShouldBe((int)Lab02XAxis.Linear);
        recorder.Draws[0].Transition.ShouldBe(Transition.CrossFade);
        frame.Model.ShouldNotBeNull().XAxis.ShouldBe(Lab02XAxis.Linear);
    }

    [Fact]
    public void Step_BandChangeDuringHold_AppliesAtOnce()
    {
        var computation = new WatchedComputation();
        var (frame, recorder) = Started(Large, computation);
        frame.Model.ShouldNotBeNull().HasBand.ShouldBeTrue();
        frame.Session.ApplySeed(new Seed(0x1234));
        var timestampMs = 0.0;
        frame.Step(timestampMs += 16, StageEnvironment.None, recorder.Draw).View.ShouldBe(FillView.Hold);
        computation.ForbidReads = true;

        // band = off is choice index 1.
        frame.Session.ApplyParameter(Lab02.BandId, 1);
        var result = frame.Step(timestampMs += 16, StageEnvironment.None, recorder.Draw);
        var next = frame.Step(timestampMs += 16, StageEnvironment.None, recorder.Draw);

        result.View.ShouldBe(FillView.Hold);
        result.Drew.ShouldBeTrue();
        next.Drew.ShouldBeFalse();
        recorder.Draws.Count.ShouldBe(1);
        recorder.Draws[0].Transition.ShouldBe(Transition.None);
        recorder.Draws[0].Layout[Lab02ChartModel.HasBandIndex].ShouldBe(0);
        TagOf(recorder.Draws[0]).ShouldBe(StageTagKind.None);

        // The hold still ends with the seed's cross-fade, the band still off.
        computation.ForbidReads = false;
        StepUntilFinal(frame, recorder, ref timestampMs).Drew.ShouldBeTrue();
        recorder.Draws[^1].Transition.ShouldBe(Transition.CrossFade);
        recorder.Draws[^1].Layout[Lab02ChartModel.HasBandIndex].ShouldBe(0);
    }

    [Fact]
    public void Step_ReleaseNotFilledInFrame_HoldsUntilFilledThenTransitions()
    {
        // An n drag from at the level to above it (DEC-53): the release holds with the old
        // result (DEC-46), then the hold ends with one final draw carrying the session's
        // transition - none after a drag (DEC-44, Q-009 rule 12; tech-lead, task 11).
        // The target adds 18 001 x 50 = 900 050 items, more than 1 s of hold frames at
        // HoldItemsPerFrame, so the hold passes through Updating before it ends.
        var atLevel = Lab02.WorkWarningLevel / 50;
        var releaseObservations = atLevel + 18_001;
        var (frame, recorder) = Started($"seqs=50&n={atLevel}&t={atLevel}");
        var before = frame.Session.Shown;
        frame.Session.ApplyParameter(Lab02.ObservationsId, releaseObservations, drag: true);
        frame.Session.Playback.Seek(releaseObservations);
        frame.Session.DragEnd().ShouldBeFalse();
        frame.Session.Change.ShouldBe(FillChange.Discrete);
        frame.Session.ShowsWorkWarning.ShouldBeTrue();

        var release = frame.Step(1000, StageEnvironment.None, recorder.Draw);
        release.View.ShouldBe(FillView.Hold);
        release.Drew.ShouldBeFalse();
        release.KeepRunning.ShouldBeTrue();

        var timestampMs = 1000.0;
        LabStageFrameResult result = default;
        for (var i = 0; i < 400; i++)
        {
            result = frame.Step(timestampMs += 32, StageEnvironment.None, recorder.Draw);
            if (result.View == FillView.Final)
            {
                break;
            }

            result.View.ShouldBeOneOf(FillView.Hold, FillView.Updating);
            frame.Session.Shown.ShouldBeSameAs(before);
        }

        // Past 1 s the only draw before the final one is the Updating re-pack of the old n.
        result.View.ShouldBe(FillView.Final);
        result.Drew.ShouldBeTrue();
        recorder.Draws.Count.ShouldBe(2);
        TagOf(recorder.Draws[0]).ShouldBe(StageTagKind.Updating);
        recorder.Draws[0].Layout[Lab02ChartModel.ObservationsIndex].ShouldBe(atLevel);
        recorder.Draws[1].Transition.ShouldBe(Transition.None);
        TagOf(recorder.Draws[1]).ShouldBe(StageTagKind.None);
        recorder.Draws[1].Layout[Lab02ChartModel.ObservationsIndex].ShouldBe(releaseObservations);
        recorder.Draws[1].Layout[StageLayout.PrefixIndex].ShouldBe(releaseObservations);
        frame.Session.IsProvisional.ShouldBeFalse();
        frame.Step(timestampMs += 16, StageEnvironment.None, recorder.Draw).Drew.ShouldBeFalse();
        recorder.Draws.Count.ShouldBe(2);
    }

    [Fact]
    public void Step_AboveLevel_FirstCompleteFrame_DrawsWithoutMorph()
    {
        var session = Lab02Session.Open(
            En, $"dist=normal&seqs=50&n={AboveLevelObservations}&t={AboveLevelObservations}");
        session.ApplyParameter(Lab02.MuId, 1).Transition.ShouldBe(Transition.Morph);
        var frame = new Lab02StageFrame(session);
        var recorder = new Recorder();

        // Before any result: the DEC-54 model, drawn once.
        var first = frame.Step(0, StageEnvironment.None, recorder.Draw);
        first.View.ShouldBeOneOf(FillView.Hold, FillView.Updating);
        first.Drew.ShouldBeTrue();
        first.KeepRunning.ShouldBeTrue();
        recorder.Draws.Count.ShouldBe(1);
        recorder.Draws[0].Transition.ShouldBe(Transition.None);
        recorder.Draws[0].Layout[Lab02ChartModel.PointsPerPathIndex].ShouldBe(0);
        frame.Step(16, StageEnvironment.None, recorder.Draw).Drew.ShouldBeFalse();

        var timestampMs = 16.0;
        var final = StepUntilFinal(frame, recorder, ref timestampMs);

        final.Drew.ShouldBeTrue();
        final.ShownChanged.ShouldBeTrue();
        final.KeepRunning.ShouldBeFalse();
        session.HasResult.ShouldBeTrue();
        var last = recorder.Draws[^1];
        last.Transition.ShouldBe(Transition.None);
        last.Layout[Lab02ChartModel.HasCaptionIndex].ShouldBe(0);
        last.Layout[Lab02ChartModel.PathCountIndex].ShouldBe(50);
        last.Layout[StageLayout.PrefixIndex].ShouldBe(AboveLevelObservations);
        TagOf(last).ShouldBe(StageTagKind.None);
        recorder.Draws.Take(recorder.Draws.Count - 1)
            .ShouldAllBe(draw => draw.Layout[Lab02ChartModel.PointsPerPathIndex] == 0);
    }

    [Fact]
    public void Step_BeforeFirstResult_DrawsNotComputedWithoutCaption()
    {
        // DEC-54: the prerender carries the caption; the live island removes it.
        var parameters = Lab02Parameters.From(
            LabLink.Parse(
                Lab02.Definition, $"seqs=50&n={AboveLevelObservations}&t={AboveLevelObservations}").Values);
        Lab02ChartModel.NotComputed(parameters, AboveLevelObservations).HasCaption.ShouldBeTrue();
        var frame = new Lab02StageFrame(
            Lab02Session.Open(En, $"seqs=50&n={AboveLevelObservations}&t={AboveLevelObservations}"));
        var recorder = new Recorder();

        var result = frame.Step(0, StageEnvironment.None, recorder.Draw);

        result.Drew.ShouldBeTrue();
        frame.Session.HasResult.ShouldBeFalse();
        recorder.Draws.Count.ShouldBe(1);
        recorder.Draws[0].Layout[Lab02ChartModel.HasCaptionIndex].ShouldBe(0);
        recorder.Draws[0].Layout[Lab02ChartModel.PointsPerPathIndex].ShouldBe(0);
        recorder.Draws[0].Layout[Lab02ChartModel.HasLineIndex].ShouldBe(1);
        var model = frame.Model.ShouldNotBeNull();
        model.HasCaption.ShouldBeFalse();
        model.Caption(En.Lab).ShouldBeNull();
        model.PointsPerPath.ShouldBe(0);
    }
}
