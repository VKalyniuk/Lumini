using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB07's chart model (spec Q-024, Stage module, The square, The convergence chart, The spread
// chart; DEC-165, DEC-166, DEC-171, DEC-172, DEC-173): the dots and the raster, the trace and the
// band, the spread's bars, curve, counters and marker, NoData, compact and layout v8's Monte Carlo
// kind. Sizes follow the spec's test-size rule: n <= 2 000 and reps <= 20, except the dot-limit and
// raster tests at reps 1 and n <= 50 000.
public class Lab07ChartModelTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const int DotLimit = Lab07ChartModel.DotLimit;

    // A small run by default: N 400, hit or miss, R 5.
    internal static Lab07Parameters Small(int points = 400, Lab07Estimator estimator = Lab07Estimator.HitOrMiss, int replicates = 5) =>
        new(points, estimator, replicates);

    internal static RunComputation Filled(Lab07Parameters parameters, int? ready = null, Seed? seed = null)
    {
        var computation = new RunComputation(ready is null
            ? new Lab07Run(parameters, seed ?? Seed.Default)
            : Lab07Run.Unfilled(parameters, seed ?? Seed.Default));
        if (ready is { } r)
        {
            computation.Run.Fill(r, int.MaxValue);
        }

        return computation;
    }

    internal static Lab07ChartModel ModelOf(Lab07Parameters parameters, int progress, Lab07Axes? axes = null, bool compact = false)
    {
        var computation = Filled(parameters);
        return Lab07ChartModel.From(computation.Run.Snapshot(progress), parameters, computation, axes, compact);
    }

    [Fact]
    public void ConvergenceAxis_IsOneToMaxOfNAndTen()
    {
        // The log axis's right end is N, at least 10; it depends on N alone.
        Lab07ChartModel.AxesFor(new Lab07Parameters(20_000, Lab07Estimator.HitOrMiss, 5))
            .ShouldBe(new Lab07Axes(20_000));
        Lab07ChartModel.AxesFor(new Lab07Parameters(20_000, Lab07Estimator.MeanValue, 1_000))
            .ShouldBe(new Lab07Axes(20_000));
        Lab07ChartModel.AxesFor(new Lab07Parameters(10, Lab07Estimator.HitOrMiss, 5)).ShouldBe(new Lab07Axes(10));
        Lab07ChartModel.AxesFor(new Lab07Parameters(5, Lab07Estimator.HitOrMiss, 5)).ShouldBe(new Lab07Axes(10));
        Lab07ChartModel.AxesFor(new Lab07Parameters(1, Lab07Estimator.MeanValue, 1)).ShouldBe(new Lab07Axes(10));
        Lab07ChartModel.AxesFor(new Lab07Parameters(1_000_000, Lab07Estimator.HitOrMiss, 5))
            .ShouldBe(new Lab07Axes(1_000_000));
        Lab07ChartModel.DotLimit.ShouldBe(20_000);
        Should.Throw<ArgumentNullException>(() => Lab07ChartModel.AxesFor(null!));
    }

    [Fact]
    public void Dots_AreFirstMinKAndDotLimitMainRunPoints()
    {
        // R6: the first min(k, 20 000) main-run points, read through the computation.
        var parameters = Small(300, replicates: 2);
        var computation = Filled(parameters);
        var model = Lab07ChartModel.From(computation.Run.Snapshot(120), parameters, computation);

        model.DotCount.ShouldBe(120);
        for (var d = 0; d < model.DotCount; d++)
        {
            var point = computation.Run.Point(d);
            model.Dot(d).X.ShouldBe(point.U1);
        }

        Lab07ChartModel.From(computation.Run.Snapshot(0), parameters, computation).DotCount.ShouldBe(0);

        var past = Small(DotLimit + 500, replicates: 1);
        var longRun = Filled(past);
        var capped = Lab07ChartModel.From(longRun.Run.Snapshot(DotLimit + 500), past, longRun);
        capped.DotCount.ShouldBe(DotLimit);
        capped.Dot(DotLimit - 1).X.ShouldBe(longRun.Run.Point(DotLimit - 1).U1);
        longRun.MaxPointRead.ShouldBe(DotLimit + 499);
    }

    [Fact]
    public void Dots_HitOrMiss_AtU1U2ColouredByHitFlag()
    {
        // R3: the engine's hit flag, never recomputed.
        var parameters = Small(200);
        var computation = Filled(parameters);
        var model = Lab07ChartModel.From(computation.Run.Snapshot(200), parameters, computation);

        model.IsMeanValue.ShouldBeFalse();
        model.Dots.Count.ShouldBe(200);
        for (var d = 0; d < 200; d++)
        {
            var point = computation.Run.Point(d);
            model.Dot(d).ShouldBe(new Lab07Dot(point.U1, point.U2, point.Hit));
        }

        model.Dots.ShouldContain(dot => dot.Hit);
        model.Dots.ShouldContain(dot => !dot.Hit);
    }

    [Fact]
    public void Dots_MeanValue_AtU1AndHeight()
    {
        // Under mean value each dot moves onto the curve: y = sqrt(1 - U1^2), Height / 4.
        var parameters = Small(200, Lab07Estimator.MeanValue);
        var computation = Filled(parameters);
        var model = Lab07ChartModel.From(computation.Run.Snapshot(200), parameters, computation);

        model.IsMeanValue.ShouldBeTrue();
        for (var d = 0; d < 200; d++)
        {
            var point = computation.Run.Point(d);
            model.Dot(d).ShouldBe(new Lab07Dot(point.U1, point.Height / 4, point.Hit));
            model.Dot(d).Y.ShouldBe(Math.Sqrt(1 - (point.U1 * point.U1)), 1e-15);
        }
    }

    [Fact]
    public void Raster_PackedPastDotLimitUnderBothEstimators_AlphaOneOnlyUnderHitOrMiss()
    {
        foreach (var estimator in new[] { Lab07Estimator.HitOrMiss, Lab07Estimator.MeanValue })
        {
            var parameters = Small(DotLimit + 2_000, estimator, 1);
            var computation = Filled(parameters);
            var at = Lab07ChartModel.From(computation.Run.Snapshot(DotLimit), parameters, computation);
            var past = Lab07ChartModel.From(computation.Run.Snapshot(DotLimit + 2_000), parameters, computation);

            at.RasterSize.ShouldBe(0);
            past.RasterSize.ShouldBe(Lab07Raster.GridSize);
            past.RasterAlpha.ShouldBe(estimator == Lab07Estimator.HitOrMiss ? 1 : 0);
            var fresh = new Lab07Raster();
            var budget = int.MaxValue;
            fresh.Advance(computation, Seed.Default, DotLimit + 2_000, ref budget);
            past.CellHits.ToArray().ShouldBe(fresh.Hits.ToArray());
            past.CellMisses.ToArray().ShouldBe(fresh.Misses.ToArray());

            var (geometry, layout) = past.Pack();
            layout[StageLayout.MonteCarloRasterSizeIndex].ShouldBe(100);
            geometry[StageLayout.MonteCarloRasterAlphaIndex].ShouldBe(past.RasterAlpha);
            var rasterOffset = layout[StageLayout.MonteCarloRasterOffsetIndex];
            layout[StageLayout.MonteCarloTraceOffsetIndex].ShouldBe(rasterOffset + (2 * Lab07Raster.CellCount));
            geometry[rasterOffset].ShouldBe(fresh.Hits[0]);
            geometry[rasterOffset + 1].ShouldBe(fresh.Misses[0]);
        }
    }

    [Fact]
    public void Raster_MaxCountIsLargestCellTotal()
    {
        var parameters = Small(DotLimit + 3_000, replicates: 1);
        var computation = Filled(parameters);
        var model = Lab07ChartModel.From(computation.Run.Snapshot(DotLimit + 3_000), parameters, computation);

        var largest = 0;
        for (var c = 0; c < Lab07Raster.CellCount; c++)
        {
            largest = Math.Max(largest, model.CellHits[c] + model.CellMisses[c]);
        }

        largest.ShouldBeGreaterThan(0);
        model.RasterMaxCount.ShouldBe(largest);
        model.Pack().Geometry[StageLayout.MonteCarloRasterMaxCountIndex].ShouldBe(largest);
        ModelOf(Small(), 400).RasterMaxCount.ShouldBe(0);
    }

    [Fact]
    public void SquareCaption_PastDotLimit_NamesShownAndK()
    {
        // DS-14: the caption names the shown k past 20 000; at or below it the row stays empty.
        foreach (var estimator in new[] { Lab07Estimator.HitOrMiss, Lab07Estimator.MeanValue })
        {
            var parameters = Small(DotLimit + 1, estimator, 1);
            var computation = Filled(parameters);

            Lab07ChartModel.From(computation.Run.Snapshot(DotLimit), parameters, computation).SquareCaption(En.Lab07).ShouldBeNull();
            Lab07ChartModel.From(computation.Run.Snapshot(DotLimit + 1), parameters, computation).SquareCaption(En.Lab07)
                .ShouldBe(En.Lab07.SquareCaption(DotLimit + 1, estimator));
        }

        ModelOf(Small(), 400).SquareCaption(En.Lab07).ShouldBeNull();
    }

    [Fact]
    public void Trace_IsRunningEstimateOnTheLogGrid()
    {
        // LAB02's log grid for N up to the prefix, the prefix appended when it is no grid point.
        var parameters = Small(2_000);
        var computation = Filled(parameters);
        var grid = Lab02ChartModel.GridFor(Lab02XAxis.Log, 2_000);
        var model = Lab07ChartModel.From(computation.Run.Snapshot(1_500), parameters, computation);

        var expectedKs = grid.Where(k => k <= 1_500).ToList();
        if (expectedKs[^1] != 1_500)
        {
            expectedKs.Add(1_500);
        }

        model.TraceCount.ShouldBe(expectedKs.Count);
        model.TraceCount.ShouldBeLessThanOrEqualTo(Lab07ChartModel.TraceMaxPoints + 1);
        model.Trace.Select(point => (int)point.X).ShouldBe(expectedKs);
        foreach (var point in model.Trace)
        {
            point.Y.ShouldBe(computation.Run.RunningEstimate((int)point.X).Value);
        }

        model.Trace[^1].Y.ShouldBe(computation.Run.Snapshot(1_500).Estimate.Value);
    }

    [Fact]
    public void Trace_AtPrefixZero_IsEmpty()
    {
        var model = ModelOf(Small(), 0);

        model.TraceCount.ShouldBe(0);
        model.Trace.ShouldBeEmpty();
        model.Pack().Layout[StageLayout.MonteCarloTraceCountIndex].ShouldBe(0);
    }

    [Fact]
    public void ConvergenceY_Default_IsZeroToFour()
    {
        // The estimate's bound [0, 4], a decided domain under either estimator (spec Q-045, L7a).
        foreach (var model in new[] { ModelOf(Small(), 50), ModelOf(Small(estimator: Lab07Estimator.MeanValue), 400), Lab07ChartModel.NotComputed(Small(), 7) })
        {
            model.ConvergenceYMin.ShouldBe(0);
            model.ConvergenceYMax.ShouldBe(4);
            model.ConvergenceXMin.ShouldBe(1);
            var geometry = model.Pack().Geometry;
            geometry[StageLayout.MonteCarloConvergenceYMinIndex].ShouldBe(0);
            geometry[StageLayout.MonteCarloConvergenceYMaxIndex].ShouldBe(4);
            geometry[StageLayout.MonteCarloPiIndex].ShouldBe(Math.PI);
        }

        Lab07ChartModel.ConvergenceYTicks.ShouldBe([1, 2, 3, 4]);
        ModelOf(Small(2_000), 10).ConvergenceXTicks().ShouldBe([1, 10, 100, 1_000]);
    }

    [Fact]
    public void ConvergenceYTicks_Default_ZeroToFour()
    {
        var model = ModelOf(Small(), 400);

        Lab07ChartModel.ConvergenceYTicks.ShouldBe(ChartTicks.For(0, 4, 5).Where(tick => tick > 0));
        Lab07ChartModel.ConvergenceYTicks.ShouldBe([1, 2, 3, 4]);
        model.ConvergenceYLabelTicks().ShouldBe([0, 1, 2, 3, 4]);
        ModelOf(Small(), 400, compact: true).ConvergenceYLabelTicks().ShouldBeEmpty();
    }

    [Fact]
    public void ConvergenceXLabelTicks_Default_HasBothEnds()
    {
        // The log axis [1, N] labels 1 and N (spec Q-045, L7c): N = 400 is no decade, so it is added.
        var model = ModelOf(Small(), 400);

        model.ConvergenceXLabelTicks().ShouldBe([1, 10, 100, 400]);
        ModelOf(Small(1_000), 400).ConvergenceXLabelTicks().ShouldBe([1, 10, 100, 1_000]);
        ModelOf(Small(), 400, compact: true).ConvergenceXLabelTicks().ShouldBeEmpty();
    }

    [Fact]
    public void MonteCarloModule_ConvergenceTicks_MirrorModel()
    {
        // The module's fixed convergence ticks are the model's: For(0, 4, 5) above zero (spec Q-045, A2).
        Module("lab-stage/kinds/monte-carlo.js").ShouldContain("const MonteCarloConvergenceTicks = ticks(0, 4, 5).filter((tick) => tick > 0);");
        Lab07ChartModel.ConvergenceYTicks.ShouldBe(ChartTicks.For(0, Lab07ChartModel.EstimateMax, 5).Where(tick => tick > 0));
    }

    [Fact]
    public void Band_IsPiPlusMinusOnePointNineSixRootVOverK_PackedOnTheLogGrid()
    {
        var hit = ModelOf(Small(2_000), 100);
        var mean = ModelOf(Small(2_000, Lab07Estimator.MeanValue), 100);

        foreach (var (model, v) in new[] { (hit, Lab07Theory.HitVariance), (mean, Lab07Theory.MeanValueVariance) })
        {
            model.VariancePerPoint.ShouldBe(v);
            model.Band.Count.ShouldBe(Lab07ChartModel.CurvePointCount);
            model.Band[0].ShouldBe(new ChartPoint(1, 1.96 * Math.Sqrt(v)));
            model.Band[^1].ShouldBe(new ChartPoint(2_000, 1.96 * Math.Sqrt(v / 2_000)));
            for (var j = 0; j < model.Band.Count; j++)
            {
                var k = model.Band[j].X;
                Math.Log10(k).ShouldBe(Math.Log10(2_000) * j / 400, 1e-12);
                model.Band[j].Y.ShouldBe(1.96 * Math.Sqrt(v / k), 1e-15);
            }

            var (geometry, layout) = model.Pack();
            var bandOffset = layout[StageLayout.MonteCarloBandOffsetIndex];
            layout[StageLayout.MonteCarloCurvePointCountIndex].ShouldBe(401);
            geometry[bandOffset].ShouldBe(1);
            geometry[bandOffset + 1].ShouldBe(1.96 * Math.Sqrt(v));
            geometry[bandOffset + 800].ShouldBe(2_000);
            geometry[StageLayout.MonteCarloBandZIndex].ShouldBe(1.96);
            geometry[StageLayout.MonteCarloVariancePerPointIndex].ShouldBe(v);
        }

        // The estimator switch visibly narrows it.
        mean.Band[200].Y.ShouldBeLessThan(hit.Band[200].Y);
    }

    [Fact]
    public void SpreadBars_AreTEdgesMappedByPiAndSpreadScale()
    {
        // R4: bar i is [pi + Edge(i) s, pi + Edge(i + 1) s], height Density(i) / s.
        var parameters = Small(400, replicates: 20);
        var computation = Filled(parameters);
        var snapshot = computation.Run.Snapshot(300);
        var model = Lab07ChartModel.From(snapshot, parameters, computation);
        var scale = snapshot.SpreadScale;

        model.HasSpread.ShouldBeTrue();
        model.SpreadScale.ShouldBe(scale);
        model.Bars.Count.ShouldBe(40);
        for (var i = 0; i < 40; i++)
        {
            model.Bars[i].X0.ShouldBe(Math.PI + (snapshot.Spread.Edge(i) * scale));
            model.Bars[i].X1.ShouldBe(Math.PI + (snapshot.Spread.Edge(i + 1) * scale));
            model.Bars[i].Height.ShouldBe(snapshot.Spread.Density(i).Value / scale, 1e-12);
        }

        model.Bars.Sum(bar => bar.Height * (bar.X1 - bar.X0)).ShouldBe(
            (double)(20 - snapshot.Spread.Below - snapshot.Spread.Above) / 20, 1e-12);

        var (geometry, layout) = model.Pack();
        var barsOffset = layout[StageLayout.MonteCarloBarsOffsetIndex];
        geometry[barsOffset].ShouldBe(model.Bars[0].X0);
        geometry[barsOffset + 1].ShouldBe(model.Bars[0].X1);
        geometry[barsOffset + 2].ShouldBe(model.Bars[0].Height);
        layout[StageLayout.MonteCarloCurveOffsetIndex].ShouldBe(barsOffset + 120);
    }

    [Fact]
    public void SpreadAxis_FollowsPrefix_HitScaleForBothEstimators()
    {
        Lab07ChartModel.SpreadAxisAt(100).ShouldBe(
            (Math.PI - (4 * Math.Sqrt(Lab07Theory.HitVariance / 100)), Math.PI + (4 * Math.Sqrt(Lab07Theory.HitVariance / 100))));

        foreach (var estimator in new[] { Lab07Estimator.HitOrMiss, Lab07Estimator.MeanValue })
        {
            var at100 = ModelOf(Small(400, estimator), 100);
            var at400 = ModelOf(Small(400, estimator), 400);

            (at100.SpreadXMin, at100.SpreadXMax).ShouldBe(Lab07ChartModel.SpreadAxisAt(100));
            (at400.SpreadXMin, at400.SpreadXMax).ShouldBe(Lab07ChartModel.SpreadAxisAt(400));
            at100.SpreadXMin.ShouldBe(at100.Bars[0].X0);
            at100.SpreadXMax.ShouldBe(at100.Bars[^1].X1, 1e-12);
            at100.SpreadXTicks().ShouldBe(ChartTicks.For(at100.SpreadXMin, at100.SpreadXMax, 5));
            at400.SpreadXTicks().ShouldBe(ChartTicks.For(at400.SpreadXMin, at400.SpreadXMax, 5));
        }

        // The axis is never held: held convergence axes leave it at the prefix's.
        var held = ModelOf(Small(), 100, new Lab07Axes(5_000));
        (held.SpreadXMin, held.SpreadXMax).ShouldBe(Lab07ChartModel.SpreadAxisAt(100));
        Should.Throw<ArgumentOutOfRangeException>(() => Lab07ChartModel.SpreadAxisAt(-1));
    }

    [Fact]
    public void SpreadAxis_Provisional_MatchesBarsCurveAndCaptionAtPrefix()
    {
        // A provisional snapshot: progress 120, values at prefix 60 - the axis, the bars, the curve
        // and the caption all take k = 60.
        var parameters = Small(400, replicates: 20);
        var computation = Filled(parameters, ready: 60);
        var snapshot = computation.Run.Provisional(120);
        var model = Lab07ChartModel.Reusable().Update(
            snapshot, parameters, computation, Lab07ChartModel.AxesFor(parameters), new Lab07Raster(), Seed.Default, int.MaxValue);

        (model.Progress, model.Prefix, model.TagKind).ShouldBe((120, 60, StageTagKind.Provisional));
        (model.SpreadXMin, model.SpreadXMax).ShouldBe(Lab07ChartModel.SpreadAxisAt(60));
        model.SpreadScale.ShouldBe(Math.Sqrt(Lab07Theory.HitVariance / 60));
        model.Bars[0].X0.ShouldBe(model.SpreadXMin);
        var deviation = Math.Sqrt(Lab07Theory.HitVariance / 60);
        model.SpreadCurve[200].Y.ShouldBe(1 / (Math.Sqrt(2 * Math.PI) * deviation), 1e-12);
        model.SpreadCaption(En.Lab07).ShouldBe(En.Lab07.SpreadCaption(20, 60));
        model.MainEstimate.ShouldBe(computation.Run.RunningEstimate(60).Value);
        model.Trace[^1].X.ShouldBe(60);
    }

    [Fact]
    public void SpreadAxis_NotComputed_FollowsProgress()
    {
        var model = Lab07ChartModel.NotComputed(Small(400), 50);

        (model.SpreadXMin, model.SpreadXMax).ShouldBe(Lab07ChartModel.SpreadAxisAt(50));
        model.SpreadScale.ShouldBe(Math.Sqrt(Lab07Theory.HitVariance / 50));
        model.HasCurve.ShouldBeTrue();
        var geometry = model.Pack().Geometry;
        geometry[StageLayout.MonteCarloSpreadXMinIndex].ShouldBe(model.SpreadXMin);
        geometry[StageLayout.MonteCarloSpreadXMaxIndex].ShouldBe(model.SpreadXMax);
    }

    [Fact]
    public void SpreadAxis_AtZero_IsTheBound()
    {
        // pi +- 4 clamped to the estimate's bound (spec Q-045, L7b).
        Lab07ChartModel.SpreadAxisAt(0).ShouldBe((0, 4));

        foreach (var model in new[] { ModelOf(Small(), 0), Lab07ChartModel.NotComputed(Small(), 0) })
        {
            (model.SpreadXMin, model.SpreadXMax).ShouldBe((0, 4));
            model.Bars.ShouldBeEmpty();
            model.HasCurve.ShouldBeFalse();
            model.SpreadCurve.ShouldBeEmpty();
            model.HasMainMarker.ShouldBeFalse();
            model.SpreadScale.ShouldBe(0);
            model.Pack().Layout[StageLayout.MonteCarloFlagsIndex]
                .ShouldBe(model.NoData ? StageLayout.MonteCarloFlagNoData : 0);
        }

        ModelOf(Small(), 0).SpreadCaption(En.Lab07).ShouldBe(En.Lab07.NoPointsYet);
    }

    [Fact]
    public void SpreadCurve_IsNormalWithSelectedVariance()
    {
        foreach (var (estimator, v) in new[] { (Lab07Estimator.HitOrMiss, Lab07Theory.HitVariance), (Lab07Estimator.MeanValue, Lab07Theory.MeanValueVariance) })
        {
            var model = ModelOf(Small(400, estimator, 20), 200);
            var deviation = Math.Sqrt(v / 200);

            model.SpreadCurve.Count.ShouldBe(401);
            model.SpreadCurve[0].X.ShouldBe(model.SpreadXMin);
            model.SpreadCurve[^1].X.ShouldBe(model.SpreadXMax);
            foreach (var point in model.SpreadCurve)
            {
                var z = (point.X - Math.PI) / deviation;
                point.Y.ShouldBe(Math.Exp(-0.5 * z * z) / (Math.Sqrt(2 * Math.PI) * deviation), 1e-9);
            }

            var peak = 1 / (Math.Sqrt(2 * Math.PI) * deviation);
            model.SpreadYMax.ShouldBe(ChartTicks.FittedMax(Math.Max(peak, model.Bars.Max(bar => bar.Height))), 1e-12);
        }
    }

    [Fact]
    public void SpreadCounters_AreBelowAndAbove()
    {
        // At N = 6 an all-miss replicate has T = -pi / sqrt(v / 6) < -4, below the axis: the first
        // seed with one gives the counters something to count.
        var parameters = Small(6, replicates: 20);
        Lab07Snapshot? snapshot = null;
        RunComputation? computation = null;
        for (var value = 1u; value < 50_000 && snapshot is null; value++)
        {
            var candidate = Filled(parameters, seed: new Seed(value));
            var candidateSnapshot = candidate.Run.Snapshot(6);
            if (candidateSnapshot.Spread.Below > 0)
            {
                (computation, snapshot) = (candidate, candidateSnapshot);
            }
        }

        snapshot.ShouldNotBeNull();
        var model = Lab07ChartModel.From(snapshot, parameters, computation!);

        model.Below.ShouldBe((int)snapshot.Spread.Below);
        model.Above.ShouldBe((int)snapshot.Spread.Above);
        model.BelowLabel(En.Lab07).ShouldBe(En.Lab07.Below(model.Below));
        model.AboveLabel(En.Lab07).ShouldBeNull();
        var layout = model.Pack().Layout;
        layout[StageLayout.MonteCarloBelowIndex].ShouldBe(model.Below);
        layout[StageLayout.MonteCarloAboveIndex].ShouldBe(model.Above);
        Lab07ChartModel.NotComputed(parameters, 6).Below.ShouldBe(0);
    }

    [Fact]
    public void MainMarker_IsMainRunEstimate_ClampedWithChevronOutside()
    {
        var parameters = Small(400, replicates: 5);
        var computation = Filled(parameters);
        var snapshot = computation.Run.Snapshot(250);
        var inside = Lab07ChartModel.From(snapshot, parameters, computation);

        inside.HasMainMarker.ShouldBeTrue();
        inside.MainEstimate.ShouldBe(snapshot.Estimate.Value);
        inside.MarkerX.ShouldBe(snapshot.Estimate.Value);
        inside.MarkerBeyond.ShouldBe(0);
        inside.Pack().Geometry[StageLayout.MonteCarloMainEstimateIndex].ShouldBe(snapshot.Estimate.Value);
        (inside.Pack().Layout[StageLayout.MonteCarloFlagsIndex] & StageLayout.MonteCarloFlagMainMarker).ShouldNotBe(0);

        // A main run with no hit at N = 6 has pi-hat 0, left of the axis.
        var small = Small(6, replicates: 2);
        Lab07ChartModel? outside = null;
        for (var value = 1u; value < 200_000 && outside is null; value++)
        {
            var candidate = Filled(small, seed: new Seed(value));
            var candidateSnapshot = candidate.Run.Snapshot(6);
            if (candidateSnapshot.Hits == 0)
            {
                outside = Lab07ChartModel.From(candidateSnapshot, small, candidate);
            }
        }

        outside.ShouldNotBeNull();
        outside.MainEstimate.ShouldBe(0);
        outside.MarkerX.ShouldBe(outside.SpreadXMin);
        outside.MarkerBeyond.ShouldBe(-1);
        outside.HasMainMarker.ShouldBeTrue();
    }

    [Fact]
    public void SpreadCaption_OneReplicate_NeedsTwo()
    {
        ModelOf(Small(400, replicates: 1), 120).SpreadCaption(En.Lab07).ShouldBe(En.Lab07.OneReplicate);
        ModelOf(Small(400, replicates: 1), 0).SpreadCaption(En.Lab07).ShouldBe(En.Lab07.NoPointsYet);
        ModelOf(Small(400, replicates: 5), 120).SpreadCaption(En.Lab07).ShouldBe(En.Lab07.SpreadCaption(5, 120));
        Lab07ChartModel.NotComputed(Small(400, replicates: 5), 120).SpreadCaption(En.Lab07).ShouldBeNull();
        ModelOf(Small(400, replicates: 5), 120, compact: true).SpreadCaption(En.Lab07).ShouldBeNull();
    }

    [Fact]
    public void Spread_OneReplicate_NoBarsCurveAndMarkerOnly()
    {
        // DEC-171: no bars and no Below/Above; the curve and the marker stay; y is 1.1 x the curve's peak.
        var parameters = Small(400, Lab07Estimator.MeanValue, 1);
        var computation = Filled(parameters);
        var snapshot = computation.Run.Snapshot(200);
        var model = Lab07ChartModel.From(snapshot, parameters, computation);

        model.HasSpread.ShouldBeFalse();
        model.Bars.ShouldBeEmpty();
        (model.Below, model.Above).ShouldBe((0, 0));
        model.SpreadCurve.Count.ShouldBe(401);
        model.HasMainMarker.ShouldBeTrue();
        model.MainEstimate.ShouldBe(snapshot.Estimate.Value);
        model.SpreadYMax.ShouldBe(ChartTicks.FittedMax(1 / (Math.Sqrt(2 * Math.PI) * Math.Sqrt(Lab07Theory.MeanValueVariance / 200))), 1e-12);

        var (geometry, layout) = model.Pack();
        var flags = layout[StageLayout.MonteCarloFlagsIndex];
        (flags & StageLayout.MonteCarloFlagSpread).ShouldBe(0);
        (flags & StageLayout.MonteCarloFlagMainMarker).ShouldNotBe(0);
        var barsOffset = layout[StageLayout.MonteCarloBarsOffsetIndex];
        for (var b = 0; b < 40; b++)
        {
            geometry[barsOffset + (3 * b) + 2].ShouldBe(0);
        }
    }

    [Fact]
    public void Update_WithHeldAxes_PacksThem()
    {
        var parameters = Small(400);
        var computation = Filled(parameters);
        var model = Lab07ChartModel.Reusable().Update(
            computation.Run.Snapshot(300), parameters, computation, new Lab07Axes(5_000), new Lab07Raster(), Seed.Default, int.MaxValue);

        model.Axes.ShouldBe(new Lab07Axes(5_000));
        model.ConvergenceXMax.ShouldBe(5_000);
        model.Band[^1].X.ShouldBe(5_000);
        model.Pack().Geometry[StageLayout.MonteCarloConvergenceXMaxIndex].ShouldBe(5_000);
        model.Pack().Geometry[StageLayout.MonteCarloPointsIndex].ShouldBe(400);
        Should.Throw<ArgumentException>(() => Lab07ChartModel.Reusable().Update(
            computation.Run.Snapshot(300), parameters, computation, new Lab07Axes(double.NaN), new Lab07Raster(), Seed.Default, int.MaxValue));
        Should.Throw<InvalidOperationException>(() => ModelOf(parameters, 300).Update(
            computation.Run.Snapshot(300), parameters, computation, new Lab07Axes(400), new Lab07Raster(), Seed.Default, int.MaxValue));
    }

    [Fact]
    public void AboveLevel_Prerender_HasAxesTheoryCaptionAndNoData()
    {
        // DEC-54: the square's frame and curve, the convergence axes with the band, the spread axis
        // at the progress with its curve, the caption; no dots, raster, trace, bars or marker.
        var parameters = Small(DotLimit + 5_000, Lab07Estimator.MeanValue, 20);
        var model = Lab07ChartModel.NotComputed(parameters, DotLimit + 1_000);

        model.NoData.ShouldBeTrue();
        model.HasCaption.ShouldBeTrue();
        model.Caption(En.Lab).ShouldBe(En.Lab.AboveLevelCaption);
        (model.DotCount, model.RasterSize, model.TraceCount).ShouldBe((0, 0, 0));
        model.HasMainMarker.ShouldBeFalse();
        model.HasSpread.ShouldBeFalse();
        model.HasCurve.ShouldBeTrue();
        model.VariancePerPoint.ShouldBe(Lab07Theory.MeanValueVariance);
        model.ConvergenceXMax.ShouldBe(DotLimit + 5_000);
        (model.SpreadXMin, model.SpreadXMax).ShouldBe(Lab07ChartModel.SpreadAxisAt(DotLimit + 1_000));
        model.SquareCaption(En.Lab07).ShouldBeNull();

        var layout = model.Pack().Layout;
        layout[StageLayout.MonteCarloHasCaptionIndex].ShouldBe(1);
        layout[StageLayout.MonteCarloFlagsIndex].ShouldBe(StageLayout.MonteCarloFlagNoData | StageLayout.MonteCarloFlagMeanValue);
        Lab07ChartModel.NotComputed(parameters, 7, caption: false).HasCaption.ShouldBeFalse();
        Should.Throw<ArgumentOutOfRangeException>(() => Lab07ChartModel.NotComputed(Small(), 401));
    }

    [Fact]
    public void NotComputed_AtProgressAboveZero_HasNoDotsTraceBarsOrMarker()
    {
        var model = Lab07ChartModel.NotComputed(Small(400, replicates: 20), 300, caption: false);

        model.NoData.ShouldBeTrue();
        model.Dots.ShouldBeEmpty();
        model.Trace.ShouldBeEmpty();
        model.Bars.ShouldBeEmpty();
        model.HasMainMarker.ShouldBeFalse();
        (model.Below, model.Above).ShouldBe((0, 0));
        model.MainEstimate.ShouldBe(0);
        model.Pack().Layout[StageLayout.MonteCarloFlagsIndex].ShouldBe(StageLayout.MonteCarloFlagNoData);
    }

    [Fact]
    public void Update_CopiesValues_HeldViewNeverReadsTheRun()
    {
        var parameters = Small(DotLimit + 1_000, replicates: 1);
        var computation = Filled(parameters);
        var raster = new Lab07Raster();
        var snapshot = computation.Run.Snapshot(DotLimit + 1_000);
        var model = Lab07ChartModel.Reusable().Update(
            snapshot, parameters, computation, Lab07ChartModel.AxesFor(parameters), raster, Seed.Default, int.MaxValue);
        var expected = Lab07ChartModel.From(snapshot, parameters, computation);
        var copy = model.Copy();

        // A second frame at the same inputs reads nothing it holds: no point, no trace point.
        var (pointReads, estimateReads) = (computation.PointReads, computation.EstimateReads);
        model.Update(snapshot, parameters, computation, Lab07ChartModel.AxesFor(parameters), raster, Seed.Default, int.MaxValue);
        (computation.PointReads, computation.EstimateReads).ShouldBe((pointReads, estimateReads));

        computation.Fail = true;
        copy.Pack().Geometry.ToArray().ShouldBe(expected.Pack().Geometry.ToArray());
        copy.Pack().Layout.ToArray().ShouldBe(expected.Pack().Layout.ToArray());
        copy.Dots.Count.ShouldBe(DotLimit);
        copy.Trace.Count.ShouldBe(expected.TraceCount);
        copy.CellHits.ToArray().ShouldBe(expected.CellHits.ToArray());
        copy.IsReusable.ShouldBeFalse();
    }

    [Fact]
    public void Update_AfterUncappedUpdateSameSeed_ReadsNoPointsAndIsNotBehind()
    {
        // The island's warm model (spec Q-024, task 12): filled without a cap, then handed to the
        // frame, whose first update within the frame budget reads no point and is not behind.
        var parameters = Small(DotLimit + 1_000, replicates: 1);
        var computation = Filled(parameters);
        var raster = new Lab07Raster();
        var snapshot = computation.Run.Snapshot(DotLimit + 1_000);
        var axes = Lab07ChartModel.AxesFor(parameters);
        var model = Lab07ChartModel.Reusable().Update(snapshot, parameters, computation, axes, raster, Seed.Default, int.MaxValue);
        model.IsBehind.ShouldBeFalse();

        var pointReads = computation.PointReads;
        model.Update(snapshot, parameters, computation, axes, raster, Seed.Default, Lab07Session.PointReadsPerFrame);

        computation.PointReads.ShouldBe(pointReads);
        model.IsBehind.ShouldBeFalse();
        model.DotCount.ShouldBe(DotLimit);
    }

    [Theory]
    [InlineData(400, 5)]
    [InlineData(DotLimit + 1_000, 1)]
    public void Copy_OfUncappedUpdate_PacksAsFrom(int points, int replicates)
    {
        // The island's component gets the warm model's copy instead of From: the same packed charts,
        // at a small default-sized run and past the dot limit (with the raster).
        var parameters = Small(points, replicates: replicates);
        var computation = Filled(parameters);
        var snapshot = computation.Run.Snapshot(points);
        var copy = Lab07ChartModel.Reusable()
            .Update(snapshot, parameters, computation, Lab07ChartModel.AxesFor(parameters), new Lab07Raster(), Seed.Default, int.MaxValue)
            .Copy();
        var expected = Lab07ChartModel.From(snapshot, parameters, computation);

        var (geometry, layout) = copy.Pack();
        var (expectedGeometry, expectedLayout) = expected.Pack();
        geometry.ToArray().ShouldBe(expectedGeometry.ToArray());
        layout.ToArray().ShouldBe(expectedLayout.ToArray());
        copy.IsBehind.ShouldBeFalse();
    }

    [Fact]
    public void Pack_RoundTripsThroughLayoutV8KindMonteCarlo()
    {
        var parameters = Small(2_000, replicates: 20);
        var computation = Filled(parameters, ready: 900);
        var past = Small(DotLimit + 500, Lab07Estimator.MeanValue, 1);
        var pastComputation = Filled(past);
        var models = new[]
        {
            Lab07ChartModel.From(computation.Run.Snapshot(800), parameters, computation),
            Lab07ChartModel.Reusable().Update(computation.Run.Provisional(1_500), parameters, computation, new Lab07Axes(5_000), new Lab07Raster(), Seed.Default, int.MaxValue),
            Lab07ChartModel.From(computation.Run.Snapshot(0), parameters, computation),
            Lab07ChartModel.From(computation.Run.Snapshot(800), parameters, computation, compact: true),
            Lab07ChartModel.From(pastComputation.Run.Snapshot(DotLimit + 500), past, pastComputation),
            Lab07ChartModel.NotComputed(Small(400, Lab07Estimator.MeanValue), 9),
            Lab07ChartModel.NotComputed(Small(400), 0, caption: false, compact: true),
        };

        foreach (var model in models)
        {
            var (geometry, layout) = model.Pack();
            layout[StageLayout.VersionIndex].ShouldBe(18);
            layout[StageLayout.KindIndex].ShouldBe(StageLayout.KindMonteCarlo);

            var (unpackedGeometry, unpackedLayout) = Lab07ChartModel.Unpack(geometry, layout).Pack();
            unpackedGeometry.ToArray().ShouldBe(geometry.ToArray());
            unpackedLayout.ToArray().ShouldBe(layout.ToArray());
            var (copyGeometry, copyLayout) = model.Copy().Pack();
            copyGeometry.ToArray().ShouldBe(geometry.ToArray());
            copyLayout.ToArray().ShouldBe(layout.ToArray());

            var unpacked = Lab07ChartModel.Unpack(geometry, layout);
            (unpacked.Points, unpacked.Replicates, unpacked.Estimator, unpacked.Progress, unpacked.Prefix)
                .ShouldBe((model.Points, model.Replicates, model.Estimator, model.Progress, model.Prefix));
            (unpacked.NoData, unpacked.IsCompact, unpacked.HasCaption, unpacked.HasSpread, unpacked.HasMainMarker)
                .ShouldBe((model.NoData, model.IsCompact, model.HasCaption, model.HasSpread, model.HasMainMarker));
            unpacked.Dots.ShouldBe(model.Dots);
        }

        var (g, l) = models[0].Pack();
        var wrongVersion = l.ToArray();
        wrongVersion[StageLayout.VersionIndex] = 7;
        var wrongKind = l.ToArray();
        wrongKind[StageLayout.KindIndex] = StageLayout.KindWalks;
        var geometry0 = g.ToArray();
        var layout0 = l.ToArray();
        Should.Throw<ArgumentException>(() => Lab07ChartModel.Unpack(geometry0, wrongVersion));
        Should.Throw<ArgumentException>(() => Lab07ChartModel.Unpack(geometry0, wrongKind));
        Should.Throw<ArgumentException>(() => Lab07ChartModel.Unpack(geometry0[..^1], layout0));
    }

    [Fact]
    public void Pack_GeometryHeaderIsFourteenLong()
    {
        var parameters = Small(400, replicates: 5);
        var computation = Filled(parameters);
        var snapshot = computation.Run.Snapshot(300);
        var model = Lab07ChartModel.From(snapshot, parameters, computation);
        var (geometry, layout) = model.Pack();

        StageLayout.MonteCarloGeometryHeaderLength.ShouldBe(14);
        layout[StageLayout.MonteCarloDotsOffsetIndex].ShouldBe(14);
        layout[StageLayout.MonteCarloRasterOffsetIndex].ShouldBe(14 + (3 * 300));
        geometry[14].ShouldBe(computation.Run.Point(0).U1);
        geometry[14 + 1].ShouldBe(computation.Run.Point(0).U2);
        geometry[14 + 2].ShouldBe(computation.Run.Point(0).Hit ? 1 : 0);
        geometry[..14].ToArray().ShouldBe(
        [
            Math.PI, snapshot.Estimate.Value, 0, 4, 400,
            model.SpreadXMin, model.SpreadXMax, model.SpreadYMax,
            Lab07Theory.HitVariance, snapshot.SpreadScale, 0, 1.96, 1, 400,
        ]);
        layout[StageLayout.MonteCarloReplicatesIndex].ShouldBe(5);
        layout[StageLayout.MonteCarloConvergencePlotHeightIndex].ShouldBe(400);
        layout[StageLayout.MonteCarloSpreadPlotHeightIndex].ShouldBe(400);
        layout[StageLayout.MonteCarloTickCountIndex].ShouldBe(model.SpreadXTicks().Count);
        var tickOffset = layout[StageLayout.MonteCarloTickOffsetIndex];
        geometry[tickOffset..].ToArray().ShouldBe(model.SpreadXTicks());
    }

    [Fact]
    public void Pack_EstimatorSwitch_KeepsDotRasterTraceAndBarCounts()
    {
        // sameShape: the same D, G and P under both estimators (the raster is packed under both),
        // so a switch morphs; only the dots' y, the trace, the band, the curve and the bars move.
        var hit = Small(DotLimit + 1_000, Lab07Estimator.HitOrMiss, 1);
        var mean = hit with { Estimator = Lab07Estimator.MeanValue };
        var hitComputation = Filled(hit);
        var meanComputation = Filled(mean);
        var (hitGeometry, hitLayout) = Lab07ChartModel.From(hitComputation.Run.Snapshot(DotLimit + 1_000), hit, hitComputation).Pack();
        var hitLayoutArray = hitLayout.ToArray();
        var hitGeometryArray = hitGeometry.ToArray();
        var (meanGeometry, meanLayout) = Lab07ChartModel.From(meanComputation.Run.Snapshot(DotLimit + 1_000), mean, meanComputation).Pack();

        foreach (var index in new[]
        {
            StageLayout.MonteCarloDotCountIndex, StageLayout.MonteCarloRasterSizeIndex, StageLayout.MonteCarloTraceCountIndex,
            StageLayout.MonteCarloCurvePointCountIndex, StageLayout.MonteCarloBarsOffsetIndex, StageLayout.MonteCarloBandOffsetIndex,
        })
        {
            meanLayout[index].ShouldBe(hitLayoutArray[index]);
        }

        meanLayout[StageLayout.MonteCarloRasterSizeIndex].ShouldBe(100);
        meanGeometry.Length.ShouldBe(hitGeometryArray.Length);
        meanGeometry[14].ShouldBe(hitGeometryArray[14]);
        meanGeometry[StageLayout.MonteCarloRasterAlphaIndex].ShouldBe(0);
        hitGeometryArray[StageLayout.MonteCarloRasterAlphaIndex].ShouldBe(1);
        var rasterOffset = hitLayoutArray[StageLayout.MonteCarloRasterOffsetIndex];
        meanGeometry.Slice(rasterOffset, 2 * Lab07Raster.CellCount).ToArray()
            .ShouldBe(hitGeometryArray.AsSpan(rasterOffset, 2 * Lab07Raster.CellCount).ToArray());
    }

    [Fact]
    public void Compact_DrawsSquareCircleAndDotsOnly()
    {
        // DEC-169: the square's frame, the quarter circle and the first 2 000 dots; no raster,
        // trace, spread marks, ticks, captions, counters or marker.
        var parameters = Small(DotLimit + 1_000, replicates: 1);
        var computation = Filled(parameters);
        var model = Lab07ChartModel.From(computation.Run.Snapshot(DotLimit + 1_000), parameters, computation, compact: true);

        model.IsCompact.ShouldBeTrue();
        model.DotCount.ShouldBe(Lab07ChartModel.SvgMaxDots);
        model.Dot(1_999).X.ShouldBe(computation.Run.Point(1_999).U1);
        (model.RasterSize, model.TraceCount).ShouldBe((0, 0));
        (model.HasSpread, model.HasMainMarker, model.HasCurve).ShouldBe((false, false, false));
        model.SquareCaption(En.Lab07).ShouldBeNull();
        model.SpreadCaption(En.Lab07).ShouldBeNull();
        model.Caption(En.Lab).ShouldBeNull();
        model.BelowLabel(En.Lab07).ShouldBeNull();
        model.AboveLabel(En.Lab07).ShouldBeNull();
        model.SpreadXTicks().ShouldBeEmpty();
        model.ConvergenceXTicks().ShouldBeEmpty();
        var layout = model.Pack().Layout;
        layout[StageLayout.MonteCarloConvergencePlotHeightIndex].ShouldBe(0);
        layout[StageLayout.MonteCarloSpreadPlotHeightIndex].ShouldBe(0);
        layout[StageLayout.MonteCarloTickCountIndex].ShouldBe(0);
        layout[StageLayout.MonteCarloFlagsIndex].ShouldBe(0);
        ModelOf(Small(400), 300, compact: true).DotCount.ShouldBe(300);

        // The square's side h is the card box's height, width / 2, centred: x = (width - h) / 2.
        Lab07ChartModel.CompactSquare(600).ShouldBe((150.0, 0.0, 300.0));
        Lab07ChartModel.CompactSquare(320).ShouldBe((80.0, 0.0, 160.0));
    }

    [Fact]
    public void Pack_ReusedBuffers_AllocateNothingPerFrame()
    {
        var parameters = Small(2_000, replicates: 20);
        var computation = Filled(parameters);
        var axes = Lab07ChartModel.AxesFor(parameters);
        var raster = new Lab07Raster();
        var snapshots = new[] { 10, 50, 300, 1_200, 2_000 }.Select(computation.Run.Snapshot).ToArray();
        var model = Lab07ChartModel.Reusable();
        var (firstGeometry, firstLayout) = model.Update(snapshots[^1], parameters, computation, axes, raster, Seed.Default, int.MaxValue).Pack();
        var firstLength = firstGeometry.Length;
        var allocated = Allocations.Minimum(() =>
        {
            foreach (var snapshot in snapshots)
            {
                model.Update(snapshot, parameters, computation, axes, raster, Seed.Default, int.MaxValue).Pack();
            }
        });

        allocated.ShouldBe(0L);
        var (geometry, layout) = model.Update(snapshots[^1], parameters, computation, axes, raster, Seed.Default, int.MaxValue).Pack();
        Unsafe.AreSame(ref MemoryMarshal.GetReference(layout), ref MemoryMarshal.GetReference(firstLayout)).ShouldBeTrue();
        Unsafe.AreSame(ref MemoryMarshal.GetReference(geometry), ref MemoryMarshal.GetReference(firstGeometry)).ShouldBeTrue();
        geometry.Length.ShouldBe(firstLength);
        var (expectedGeometry, expectedLayout) = Lab07ChartModel.From(snapshots[^1], parameters, computation).Pack();
        geometry.SequenceEqual(expectedGeometry).ShouldBeTrue();
        layout.SequenceEqual(expectedLayout).ShouldBeTrue();
    }

    [Theory]
    [InlineData(0, 201)]
    [InlineData(1, 201)]
    [InlineData(150, 201)]
    [InlineData(201, 201)]
    public void SvgPointIndices_AtOrBelowMax_ReturnsEveryIndex(int count, int maxPoints) =>
        Lab07ChartModel.SvgPointIndices(count, maxPoints).ShouldBe(Enumerable.Range(0, count));

    [Theory]
    [InlineData(202, 201)]
    [InlineData(501, 201)]
    [InlineData(1_601, 201)]
    [InlineData(1_600, 201)]
    public void SvgPointIndices_AboveMax_ReturnsAtMostMaxKeepingFirstAndLast(int count, int maxPoints)
    {
        var indices = Lab07ChartModel.SvgPointIndices(count, maxPoints);

        indices.Count.ShouldBeLessThanOrEqualTo(maxPoints);
        indices[0].ShouldBe(0);
        indices[^1].ShouldBe(count - 1);
        indices.ShouldBe(indices.Order().Distinct());
        Lab07ChartModel.SvgMaxPoints.ShouldBe(201);
    }

    [Theory]
    [InlineData(202, 201, 2)]
    [InlineData(501, 201, 3)]
    [InlineData(1_601, 201, 8)]
    [InlineData(1_600, 201, 8)]
    public void SvgPointIndices_AboveMax_StepIsCeilOfGridOverMax(int count, int maxPoints, int step)
    {
        // s = ceil((G - 1) / (max - 1)): 0, s, 2s, ... below the last, then the last (DEC-173).
        var indices = Lab07ChartModel.SvgPointIndices(count, maxPoints);

        var expected = Enumerable.Range(0, count - 1).Where(i => i % step == 0).Append(count - 1);
        indices.ShouldBe(expected);
    }

    [Fact]
    public void SvgDotUnits_AreWholeThousandthsOfTheSide()
    {
        // DEC-172: x = round(1000 u1), y = round(1000 (1 - h)) from the top of the square.
        Lab07ChartModel.SvgDotScale.ShouldBe(1000);
        Lab07ChartModel.SvgMaxDots.ShouldBe(2_000);
        (Lab07ChartModel.SvgDotX(0), Lab07ChartModel.SvgDotX(1), Lab07ChartModel.SvgDotX(0.25), Lab07ChartModel.SvgDotX(0.1234))
            .ShouldBe((0, 1000, 250, 123));
        (Lab07ChartModel.SvgDotY(0), Lab07ChartModel.SvgDotY(1), Lab07ChartModel.SvgDotY(0.25), Lab07ChartModel.SvgDotY(0.9996))
            .ShouldBe((1000, 0, 750, 0));

        var model = ModelOf(Small(400), 400);
        foreach (var dot in model.Dots)
        {
            var x = Lab07ChartModel.SvgDotX(dot.X);
            var y = Lab07ChartModel.SvgDotY(dot.Y);
            x.ShouldBeInRange(0, 1000);
            y.ShouldBeInRange(0, 1000);
            Math.Abs(x - (1000 * dot.X)).ShouldBeLessThanOrEqualTo(0.5);
            Math.Abs(y - (1000 * (1 - dot.Y))).ShouldBeLessThanOrEqualTo(0.5 + 1e-9);
        }
    }

    [Fact]
    public void SpreadAxisAt_SmallK_ClampedToZeroAndFour()
    {
        // At k = 1 pi +- 4 sqrt(v_hit) runs past both bounds; at k = 20 only past 4 (spec Q-045, L7b).
        Lab07ChartModel.SpreadAxisAt(1).ShouldBe((0, 4));
        var (min, max) = Lab07ChartModel.SpreadAxisAt(20);
        min.ShouldBe(Math.PI - (4 * Math.Sqrt(Lab07Theory.HitVariance / 20)));
        max.ShouldBe(4);
        Lab07ChartModel.SpreadAxisAt(100).Max.ShouldBeLessThan(4);
    }

    [Fact]
    public void SpreadRange_EitherEstimator_SameAtK()
    {
        // The estimator is a view toggle: the spread axis keeps the hit-or-miss scale (DS-18, L7b).
        foreach (var k in new[] { 0, 5, 60, 400 })
        {
            var hit = ModelOf(Small(400), k);
            var meanValue = ModelOf(Small(400, Lab07Estimator.MeanValue), k);

            (meanValue.SpreadXMin, meanValue.SpreadXMax).ShouldBe((hit.SpreadXMin, hit.SpreadXMax));
            (hit.SpreadXMin, hit.SpreadXMax).ShouldBe(Lab07ChartModel.SpreadAxisAt(k));
        }
    }

    [Fact]
    public void SpreadCurve_SmallK_EndsAtBound()
    {
        // At k = 10 the axis is clamped to [0, 4]: the curve ends there at its height, not dropped.
        var model = ModelOf(Small(400, replicates: 20), 10);
        var deviation = Math.Sqrt(Lab07Theory.HitVariance / 10);

        model.SpreadXMax.ShouldBe(4);
        model.SpreadCurve[0].X.ShouldBe(model.SpreadXMin);
        model.SpreadCurve[^1].X.ShouldBe(4);
        var z = (4 - Math.PI) / deviation;
        model.SpreadCurve[^1].Y.ShouldBe(Math.Exp(-0.5 * z * z) / (Math.Sqrt(2 * Math.PI) * deviation), 1e-12);
        model.SpreadCurve[^1].Y.ShouldBeGreaterThan(0);
    }

    [Fact]
    public void SpreadYLabelTicks_Default_LabelsZero()
    {
        // The 0 is labelled as an end, never a grid tick; the fitted top ends the axis (A2, A3).
        var model = ModelOf(Small(400, replicates: 20), 200);
        var labels = model.SpreadYLabelTicks();

        model.SpreadYTicks().ShouldNotContain(0);
        labels[0].ShouldBe(0);
        labels[^1].ShouldBe(model.SpreadYMax, 0.05 * model.SpreadYMax);
        labels.ShouldBe(ChartTicks.WithEnds(model.SpreadYTicks(), 0, model.SpreadYMax));
        ModelOf(Small(), 200, compact: true).SpreadYLabelTicks().ShouldBeEmpty();
    }

    // A stage module's source, embedded in the test assembly (Quant.Web.js/...).
    private static string Module(string path)
    {
        var assembly = typeof(Lab07ChartModelTests).Assembly;
        var name = assembly.GetManifestResourceNames()
            .Single(resource => resource.Replace('\\', '/').EndsWith("js/" + path, StringComparison.Ordinal));
        using var stream = assembly.GetManifestResourceStream(name)!;
        using var reader = new StreamReader(stream, System.Text.Encoding.UTF8);
        return reader.ReadToEnd();
    }

    // The default computation over one run, counting what the model reads from it, and failing
    // any read once Fail is set (a held view must not read the run).
    internal sealed class RunComputation(Lab07Run run) : ILab07Computation
    {
        public Lab07Run Run { get; } = run;

        public int PointReads { get; private set; }

        public int EstimateReads { get; private set; }

        public int MaxPointRead { get; private set; } = -1;

        public bool Fail { get; set; }

        public int Ready => Run.Ready;

        public int Max => Run.Max;

        public void Retarget(Lab07Parameters parameters, Seed seed) => Run.Retarget(parameters, seed);

        public int Fill(int target, int maxItems) => Run.Fill(target, maxItems);

        public Lab07Snapshot Snapshot(int progress) => Run.Snapshot(progress);

        public Lab07Snapshot Provisional(int progress) => Run.Provisional(progress);

        public Lab07Point Point(int i)
        {
            ThrowIfFailing();
            PointReads++;
            MaxPointRead = Math.Max(MaxPointRead, i);
            return Run.Point(i);
        }

        public Estimate RunningEstimate(int k)
        {
            ThrowIfFailing();
            EstimateReads++;
            return Run.RunningEstimate(k);
        }

        private void ThrowIfFailing()
        {
            if (Fail)
            {
                throw new InvalidOperationException("The held view read the run.");
            }
        }
    }
}
