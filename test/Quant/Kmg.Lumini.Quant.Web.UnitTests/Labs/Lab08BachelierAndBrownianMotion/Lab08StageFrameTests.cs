using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB08's per-frame step (spec Q-029, task 5): M items per step (R2), the model drag over the held
// axes that re-reads no sum (DEC-217, DEC-218), the morph on release and the first complete frame
// above the level (DEC-54). Sizes stay small (K <= 100, M <= 50).
public class Lab08StageFrameTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    // A small complete run at the default model values.
    private const string Small = "steps=100&paths=50&t=100";

    private sealed class Recorder
    {
        public List<(double[] Geometry, int[] Layout, Transition Transition)> Draws { get; } = [];

        // The views are valid only during the call (spec Q-009, rule 24): keep copies.
        public void Draw(ReadOnlySpan<double> geometry, ReadOnlySpan<int> layout, Transition transition) =>
            Draws.Add((geometry.ToArray(), layout.ToArray(), transition));
    }

    // The default computation, counting every fill request and every read of a sum or a moment,
    // with an optional limit on the steps one fill adds, so a small run takes several frames.
    private sealed class CountingComputation : ILab08Computation
    {
        private readonly Lab08RunComputation _inner = new();

        public int? MaxStepsPerFill { get; init; }

        public List<(int Target, int MaxItems)> FillRequests { get; } = [];

        public int SumReads { get; set; }

        public int MomentReads { get; set; }

        public int Ready => _inner.Ready;

        public int Max => _inner.Max;

        public void Retarget(Lab08Parameters parameters, Seed seed) => _inner.Retarget(parameters, seed);

        public int Fill(int target, int maxItems)
        {
            FillRequests.Add((target, maxItems));
            var limited = MaxStepsPerFill is { } most ? Math.Min(target, _inner.Ready + most) : target;
            return _inner.Fill(limited, maxItems);
        }

        public Lab08Snapshot Snapshot(int progress) => _inner.Snapshot(progress);

        public Lab08Snapshot Provisional(int progress) => _inner.Provisional(progress);

        public double Brownian(int path, int step)
        {
            SumReads++;
            return _inner.Brownian(path, step);
        }

        public Estimate BrownianMeanAt(int step)
        {
            MomentReads++;
            return _inner.BrownianMeanAt(step);
        }

        public Estimate BrownianVarianceAt(int step)
        {
            MomentReads++;
            return _inner.BrownianVarianceAt(step);
        }
    }

    private static (Lab08StageFrame Frame, Recorder Recorder) Started(
        string query, ILab08Computation? computation = null, int workWarningLevel = Lab08.WorkWarningLevel)
    {
        var frame = new Lab08StageFrame(Lab08Session.Open(En, query, computation, workWarningLevel));
        var recorder = new Recorder();
        frame.Step(0, StageEnvironment.None, recorder.Draw).View.ShouldBe(FillView.Final);
        recorder.Draws.Clear();
        return (frame, recorder);
    }

    private static Lab08Axes AxesOf((double[] Geometry, int[] Layout, Transition Transition) draw) =>
        new(draw.Geometry[StageLayout.BrownianXMaxIndex],
            draw.Geometry[StageLayout.BrownianYMinIndex],
            draw.Geometry[StageLayout.BrownianYMaxIndex],
            draw.Geometry[StageLayout.BrownianDistributionXMinIndex],
            draw.Geometry[StageLayout.BrownianDistributionXMaxIndex]);

    private static int FlagsOf((double[] Geometry, int[] Layout, Transition Transition) draw) =>
        draw.Layout[StageLayout.BrownianFlagsIndex];

    // The packed sums B of the drawn paths, D x P.
    private static double[] SumsOf((double[] Geometry, int[] Layout, Transition Transition) draw)
    {
        var offset = draw.Layout[StageLayout.BrownianSumsOffsetIndex];
        var count = draw.Layout[StageLayout.BrownianDrawnPathCountIndex] * draw.Layout[StageLayout.BrownianPointsPerPathIndex];
        return draw.Geometry[offset..(offset + count)];
    }

    // Frames 16 ms apart until the frame shows the final result (at most limit frames); returns it.
    private static LabStageFrameResult StepUntilFinal(
        Lab08StageFrame frame, Recorder recorder, ref double timestampMs, StageEnvironment environment = StageEnvironment.None, int limit = 200)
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
    public void Step_PassesPathsAsItemsPerUnit()
    {
        // 30 steps x 7 paths = 210 items, below the hold cap: the cap clamps to the remaining
        // items, counted with M as the items per step (R2).
        var computation = new CountingComputation();
        var (frame, recorder) = Started("steps=30&paths=7&t=30", computation);
        frame.Session.ApplySeed(new Seed(0x1234));

        frame.Step(16, StageEnvironment.None, recorder.Draw).View.ShouldBe(FillView.Final);

        computation.FillRequests[^1].ShouldBe((30, 210));
        frame.Session.Ready.ShouldBe(30);
    }

    [Fact]
    public void Ctor_WarmModel_FirstFrameReadsNoSums()
    {
        // The island's warm model, updated for the shown result before the stage is live (spec
        // Q-029, item 20): the frame takes it over, and neither its construction nor its first
        // frame reads a sum or a moment again.
        var computation = new CountingComputation();
        var session = Lab08Session.Open(En, Small, computation);
        var shown = session.Shown.ShouldNotBeNull();
        var warm = Lab08ChartModel.Reusable().Update(
            shown.Snapshot, shown.Parameters, session.Computation, Lab08ChartModel.AxesFor(shown.Parameters), session.Seed);
        computation.SumReads.ShouldBeGreaterThan(0);
        computation.SumReads = 0;
        computation.MomentReads = 0;
        var recorder = new Recorder();

        var frame = new Lab08StageFrame(session, warm);
        var result = frame.Step(0, StageEnvironment.None, recorder.Draw);

        frame.Model.ShouldBeSameAs(warm);
        result.Drew.ShouldBeTrue();
        result.View.ShouldBe(FillView.Final);
        SumsOf(recorder.Draws.ShouldHaveSingleItem()).Length.ShouldBe(50 * warm.PointsPerPath);
        computation.SumReads.ShouldBe(0);
        computation.MomentReads.ShouldBe(0);
    }

    [Fact]
    public void Ctor_NonReusableModel_Throws()
    {
        var session = Lab08Session.Open(En, Small);
        var shown = session.Shown.ShouldNotBeNull();
        var immutable = Lab08ChartModel.From(shown.Snapshot, shown.Parameters, session.Computation);

        Should.Throw<ArgumentException>(() => new Lab08StageFrame(session, immutable))
            .ParamName.ShouldBe("model");
        Should.Throw<ArgumentNullException>(() => new Lab08StageFrame(session, null!));
    }

    [Fact]
    public void Step_ModelDrag_BuildsWithTheHeldAxesAndRereadsNoSums()
    {
        var computation = new CountingComputation();
        var (frame, recorder) = Started(Small + "&incr=on", computation);
        var start = Lab08ChartModel.AxesFor(frame.Session.Parameters);
        computation.SumReads.ShouldBeGreaterThan(0);
        computation.MomentReads.ShouldBeGreaterThan(0);
        computation.SumReads = 0;
        computation.MomentReads = 0;
        var fills = computation.FillRequests.Count;
        double[]? sums = null;
        var timestampMs = 0.0;

        // S0, sigma, nu and T each move over the complete run (DEC-217, LAB08-4).
        foreach (var (id, value) in new[]
        {
            (Lab08.VolatilityId, 30.0), (Lab08.VolatilityId, 12.5), (Lab08.InitialPriceId, 60.0),
            (Lab08.DriftId, 10.0), (Lab08.HorizonId, 3.0),
        })
        {
            frame.Session.ApplyParameter(id, value, drag: true);
            var step = frame.Step(timestampMs += 16, StageEnvironment.None, recorder.Draw);
            step.Drew.ShouldBeTrue();
            step.View.ShouldBe(FillView.Final);

            var draw = recorder.Draws[^1];
            draw.Transition.ShouldBe(Transition.None);
            AxesOf(draw).ShouldBe(start);
            (draw.Geometry[StageLayout.BrownianDistributionXMinIndex], draw.Geometry[StageLayout.BrownianDistributionXMaxIndex])
                .ShouldBe((start.DistributionMin, start.DistributionMax));
            draw.Layout[StageLayout.PrefixIndex].ShouldBe(100);
            Lab08ChartModel.AxesFor(frame.Session.Parameters).ShouldNotBe(start);
            var model = frame.Model.ShouldNotBeNull();
            model.Axes.ShouldBe(start);
            model.IsReusable.ShouldBeTrue();

            // The same packed sums every frame: only the header's model values change.
            var drawn = SumsOf(draw);
            drawn.Length.ShouldBe(50 * draw.Layout[StageLayout.BrownianPointsPerPathIndex]);
            if (sums is not null)
            {
                drawn.ShouldBe(sums);
            }

            sums = drawn;
        }

        recorder.Draws[^1].Geometry[StageLayout.BrownianInitialPriceIndex].ShouldBe(60);
        recorder.Draws[^1].Geometry[StageLayout.BrownianVolatilityIndex].ShouldBe(12.5);
        recorder.Draws[^1].Geometry[StageLayout.BrownianDriftIndex].ShouldBe(10);
        recorder.Draws[^1].Geometry[StageLayout.BrownianHorizonIndex].ShouldBe(3);
        computation.SumReads.ShouldBe(0);
        computation.MomentReads.ShouldBe(0);
        computation.FillRequests.Skip(fills).ShouldAllBe(request => request.MaxItems == 0);
    }

    [Fact]
    public void Step_ModelDragRelease_DrawsWithMorph()
    {
        var (frame, recorder) = Started(Small);
        var start = Lab08ChartModel.AxesFor(frame.Session.Parameters);
        frame.Session.ApplyParameter(Lab08.VolatilityId, 35, drag: true);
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
        AxesOf(last).ShouldBe(Lab08ChartModel.AxesFor(frame.Session.Parameters));
        AxesOf(last).ShouldNotBe(start);
        frame.Session.HeldAxes.ShouldBeNull();

        // Under reduced motion the release jumps.
        frame.Session.ApplyParameter(Lab08.HorizonId, 2, drag: true);
        frame.Step(timestampMs += 16, StageEnvironment.ReducedMotion, recorder.Draw);
        frame.Session.DragEnd().ShouldBeTrue();
        StepUntilFinal(frame, recorder, ref timestampMs, StageEnvironment.ReducedMotion);

        recorder.Draws[^1].Transition.ShouldBe(Transition.None);
        AxesOf(recorder.Draws[^1]).ShouldBe(Lab08ChartModel.AxesFor(frame.Session.Parameters));
    }

    [Fact]
    public void Step_AboveLevel_FirstCompleteFrame_DrawsWithoutMorph()
    {
        // The injected level puts 41 x 50 above it.
        var session = Lab08Session.Open(
            En, "steps=41&paths=50&t=41", new CountingComputation { MaxStepsPerFill = 5 }, workWarningLevel: 2_000);
        session.ShowsWorkWarning.ShouldBeTrue();
        session.ApplyParameter(Lab08.VolatilityId, 30).Transition.ShouldBe(Transition.Morph);
        var frame = new Lab08StageFrame(session);
        var recorder = new Recorder();

        // Before any result: the DEC-54 model without the caption, NoData set, no paths, drawn once.
        var first = frame.Step(0, StageEnvironment.None, recorder.Draw);
        first.View.ShouldBeOneOf(FillView.Hold, FillView.Updating);
        first.Drew.ShouldBeTrue();
        first.KeepRunning.ShouldBeTrue();
        session.HasResult.ShouldBeFalse();
        recorder.Draws.Count.ShouldBe(1);
        recorder.Draws[0].Transition.ShouldBe(Transition.None);
        (FlagsOf(recorder.Draws[0]) & StageLayout.BrownianFlagHasCaption).ShouldBe(0);
        (FlagsOf(recorder.Draws[0]) & StageLayout.BrownianFlagNoData).ShouldBe(StageLayout.BrownianFlagNoData);
        recorder.Draws[0].Layout[StageLayout.BrownianDrawnPathCountIndex].ShouldBe(0);
        AxesOf(recorder.Draws[0]).ShouldBe(Lab08ChartModel.AxesFor(session.Parameters));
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
        last.Layout[StageLayout.PrefixIndex].ShouldBe(41);
        last.Layout[StageLayout.BrownianDrawnPathCountIndex].ShouldBe(50);
        last.Layout[StageLayout.TagKindIndex].ShouldBe((int)StageTagKind.None);
        (FlagsOf(last) & (StageLayout.BrownianFlagNoData | StageLayout.BrownianFlagHasCaption)).ShouldBe(0);
        recorder.Draws.Take(recorder.Draws.Count - 1)
            .ShouldAllBe(draw => (draw.Layout[StageLayout.BrownianFlagsIndex] & StageLayout.BrownianFlagNoData) != 0);
    }
}
