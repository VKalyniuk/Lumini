using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB10's Monte Carlo chart model (spec Q-035, Stage module: layout v11, kinds 10 and 11, The Monte
// Carlo charts): the convergence chart's axes, trace and band, the measure, the distribution's
// bars, strike, counters and density, no paths, NoData, layout v11's Monte Carlo pricing kind and
// compact.
public class Lab10MonteCarloChartModelTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const double Tolerance = 1e-9;

    // The defaults on the Monte Carlo tab with N = 500: a call, S0 100, K 100, T 1, r 3 %, sigma 20 %, mu 8 %, under Q.
    internal static Lab10Parameters Defaults() =>
        Lab10Parameters.From(Lab10.Definition.Defaults()) with { Tab = Lab10Tab.MonteCarlo, Paths = 500 };

    internal static RunComputation Filled(Lab10Parameters parameters, int? ready = null, Seed? seed = null)
    {
        var computation = new RunComputation(ready is null
            ? new Lab10Run(parameters, seed ?? Seed.Default)
            : Lab10Run.Unfilled(parameters, seed ?? Seed.Default));
        if (ready is { } r)
        {
            computation.Run.Fill(r, int.MaxValue);
        }

        return computation;
    }

    internal static Lab10MonteCarloChartModel ModelOf(Lab10Parameters parameters, int progress, Lab10Axes? axes = null, bool compact = false)
    {
        var computation = Filled(parameters);
        return Lab10MonteCarloChartModel.From(computation.Run.Snapshot(progress), parameters, computation, axes, compact);
    }

    private static int Flags(Lab10MonteCarloChartModel model) => model.Pack().Layout[StageLayout.MonteCarloPricingFlagsIndex];

    [Fact]
    public void Convergence_LogAxisFromOneToMaxOfNAndTen()
    {
        var model = ModelOf(Defaults(), 500);

        (model.XMin, model.XMax).ShouldBe((1, 500));
        model.XTicks().ShouldBe([1, 10, 100]);
        model.ViewX(1).ShouldBe(0);
        model.ViewX(500).ShouldBe(800, Tolerance);
        model.ViewX(Math.Sqrt(500)).ShouldBe(400, Tolerance);
        (model.BandK(0), model.BandK(240)).ShouldBe((1, 500));
        model.BandK(120).ShouldBe(Math.Sqrt(500), Tolerance);
        ModelOf(Defaults() with { Paths = 3 }, 3).XMax.ShouldBe(10);
        Lab10ChartModel.AxesFor(Defaults() with { Paths = 200_000 }).PathsXMax.ShouldBe(200_000);

        // Held during a drag: the axis is the drag start's.
        var held = Lab10ChartModel.AxesFor(Defaults() with { Paths = 2_000 });
        ModelOf(Defaults(), 500, held).XMax.ShouldBe(2_000);
        var (geometry, _) = model.Pack();
        (geometry[StageLayout.MonteCarloPricingXMinIndex], geometry[StageLayout.MonteCarloPricingXMaxIndex]).ShouldBe((1, 500));
    }

    [Fact]
    public void Convergence_TraceIsRunningEstimateOnLogGridUpToPrefix()
    {
        var parameters = Defaults();
        var computation = Filled(parameters, ready: 150);
        var grid = Lab02ChartModel.GridFor(Lab02XAxis.Log, 500);

        var model = Lab10MonteCarloChartModel.From(computation.Run.Provisional(300), parameters, computation);

        (model.Progress, model.Prefix).ShouldBe((300, 150));
        model.TagKind.ShouldBe(StageTagKind.Provisional);
        var expectedKs = grid.Where(k => k <= 150).Select(k => (double)k).ToList();
        if (expectedKs[^1] != 150)
        {
            expectedKs.Add(150);
        }

        var trace = model.Trace;
        trace.Select(point => point.X).ShouldBe(expectedKs);
        var run = computation.Run.MonteCarloRun!;
        foreach (var point in trace)
        {
            point.Y.ShouldBe(run.RunningEstimateAt((int)point.X).Value);
        }

        computation.HighestK.ShouldBeLessThanOrEqualTo(150);
        var (geometry, layout) = model.Pack();
        layout[StageLayout.MonteCarloPricingTracePointCountIndex].ShouldBe(trace.Count);
        layout[StageLayout.MonteCarloPricingTraceOffsetIndex].ShouldBe(StageLayout.MonteCarloPricingGeometryHeaderLength);
        geometry[StageLayout.MonteCarloPricingGeometryHeaderLength + (2 * 3) + 1].ShouldBe(trace[3].Y);
        layout[StageLayout.PrefixIndex].ShouldBe(150);
        layout[StageLayout.MonteCarloPricingPathsIndex].ShouldBe(500);
    }

    [Fact]
    public void Convergence_BandIsExpectedPlusMinus196TheorySe()
    {
        foreach (var parameters in new[] { Defaults(), Defaults() with { Measure = Lab10Measure.P, Type = OptionType.Put } })
        {
            var theory = Lab10MonteCarloTheory.For(parameters);

            var model = ModelOf(parameters, 200);

            model.Expected.ShouldBe(theory.Expected);
            for (var j = 0; j < Lab10MonteCarloChartModel.BandPointCount; j++)
            {
                var k = model.BandK(j);
                var half = 1.96 * theory.PayoffStandardDeviation / Math.Sqrt(k);
                model.BandLower(j).ShouldBe(theory.Expected - half, Tolerance);
                model.BandUpper(j).ShouldBe(theory.Expected + half, Tolerance);
            }

            model.BandUpper(0).ShouldBe(theory.Expected + (1.96 * theory.StandardErrorAt(1)), Tolerance);
            var (geometry, layout) = model.Pack();
            layout[StageLayout.MonteCarloPricingBandPointCountIndex].ShouldBe(241);
            var band = layout[StageLayout.MonteCarloPricingBandOffsetIndex];
            (geometry[band + (3 * 9)], geometry[band + (3 * 9) + 1], geometry[band + (3 * 9) + 2])
                .ShouldBe((model.BandK(9), model.BandLower(9), model.BandUpper(9)));
        }
    }

    [Fact]
    public void Convergence_YRangeIsParameterFixed()
    {
        var parameters = Defaults();
        var theory = Lab10MonteCarloTheory.For(parameters);
        var half = 1.96 * theory.StandardErrorAt(10);
        var low = Math.Min(theory.Expected - half, theory.Price);
        var high = Math.Max(theory.Expected + half, theory.Price);

        var axes = Lab10ChartModel.AxesFor(parameters);

        axes.EstimateMin.ShouldBe(low - (0.1 * (high - low)), Tolerance);
        axes.EstimateMax.ShouldBe(high + (0.1 * (high - low)), Tolerance);

        // From the parameters only: the progress, the run and the seed never move it.
        foreach (var model in new[]
        {
            ModelOf(parameters, 0),
            ModelOf(parameters, 37),
            ModelOf(parameters, 500),
            Lab10MonteCarloChartModel.From(Filled(parameters, seed: new Seed(12_345u)).Run.Snapshot(400), parameters, Filled(parameters, seed: new Seed(12_345u))),
            Lab10MonteCarloChartModel.NotComputed(parameters, 9),
        })
        {
            (model.YMin, model.YMax).ShouldBe((axes.EstimateMin, axes.EstimateMax));
        }

        // Under P the range joins the price line to the band around Expected under P.
        var p = parameters with { Measure = Lab10Measure.P, Drift = 0.3 };
        var pTheory = Lab10MonteCarloTheory.For(p);
        var pAxes = Lab10ChartModel.AxesFor(p);
        pAxes.EstimateMin.ShouldBeLessThan(pTheory.Price);
        pAxes.EstimateMax.ShouldBeGreaterThan(pTheory.Expected + (1.96 * pTheory.StandardErrorAt(10)));

        // A zero span (no diffusion under Q) falls back to a half-range of 1 around the price.
        var flat = parameters with { Volatility = 0 };
        var flatTheory = Lab10MonteCarloTheory.For(flat);
        var flatAxes = Lab10ChartModel.AxesFor(flat);
        (flatAxes.EstimateMax > flatAxes.EstimateMin).ShouldBeTrue();
        flatAxes.EstimateMin.ShouldBeLessThan(flatTheory.Price);
        flatAxes.EstimateMax.ShouldBeGreaterThan(flatTheory.Price);
    }

    [Fact]
    public void Measure_P_FlagsAndExpectedLine()
    {
        var q = Defaults();
        var p = q with { Measure = Lab10Measure.P };
        var pTheory = Lab10MonteCarloTheory.For(p);

        var underQ = ModelOf(q, 200);
        var underP = ModelOf(p, 200);

        (underQ.IsMeasureP, underQ.Measure).ShouldBe((false, LabMeasure.Q));
        (underP.IsMeasureP, underP.Measure).ShouldBe((true, LabMeasure.P));
        Flags(underQ).ShouldBe(0);
        Flags(underP).ShouldBe(StageLayout.MonteCarloPricingFlagMeasureP);
        underQ.Pack().Layout[StageLayout.MonteCarloPricingMeasureIndex].ShouldBe(StageLayout.MonteCarloPricingMeasureQ);
        underP.Pack().Layout[StageLayout.MonteCarloPricingMeasureIndex].ShouldBe(StageLayout.MonteCarloPricingMeasureP);
        underP.Price.ShouldBe(pTheory.Price);
        underP.Expected.ShouldBe(pTheory.Expected);
        Math.Abs(underP.Expected - underP.Price).ShouldBeGreaterThan(Tolerance);
        underP.Price.ShouldBe(underQ.Price, Tolerance);
        var (geometry, _) = underP.Pack();
        (geometry[StageLayout.MonteCarloPricingPriceIndex], geometry[StageLayout.MonteCarloPricingExpectedIndex]).ShouldBe((pTheory.Price, pTheory.Expected));
        underQ.ConvergenceCaption(En.Lab, En.Lab10).ShouldBeNull();
        underP.ConvergenceCaption(En.Lab, En.Lab10).ShouldBe(En.Lab10.UnderPCaption);
        Lab10MonteCarloChartModel.NotComputed(p, 0).ConvergenceCaption(En.Lab, En.Lab10).ShouldBe(En.Lab10.UnderPCaption + " \u00B7 " + En.Lab.AboveLevelCaption);
    }

    [Fact]
    public void Distribution_BarsAreDensitiesOverTerminalRange()
    {
        var parameters = Defaults();
        var computation = Filled(parameters);
        var snapshot = computation.Run.Snapshot(400);
        var histogram = snapshot.MonteCarlo!.Terminal;
        var theory = Lab10MonteCarloTheory.For(parameters);

        var model = Lab10MonteCarloChartModel.From(snapshot, parameters, computation);

        (model.TerminalXMin, model.TerminalXMax).ShouldBe(theory.TerminalRange);
        model.HasBars.ShouldBeTrue();
        var bars = model.Bars;
        bars.Count.ShouldBe(40);
        for (var b = 0; b < 40; b++)
        {
            (bars[b].X0, bars[b].X1).ShouldBe((histogram.Edge(b), histogram.Edge(b + 1)));
            bars[b].Height.ShouldBe(histogram.Counts[b] / (400 * (bars[b].X1 - bars[b].X0)), Tolerance);
        }

        bars.Sum(bar => bar.Height * (bar.X1 - bar.X0)).ShouldBe((400.0 - histogram.Below - histogram.Above) / 400, Tolerance);
        var tallest = Math.Max(bars.Max(bar => bar.Height), model.Density.Max());
        model.DensityYMax.ShouldBe(1.1 * tallest, Tolerance);
        model.DensityX(0).ShouldBe(model.TerminalXMin);
        model.DensityX(240).ShouldBe(model.TerminalXMax);
        model.Density[100].ShouldBe(theory.TerminalDensityAt(model.DensityX(100)).Value);
        var (geometry, layout) = model.Pack();
        var barsOffset = layout[StageLayout.MonteCarloPricingBarsOffsetIndex];
        geometry[barsOffset + (3 * 5) + 2].ShouldBe(bars[5].Height);
        layout[StageLayout.MonteCarloPricingDensityOffsetIndex].ShouldBe(barsOffset + 120);
        geometry.Length.ShouldBe(barsOffset + 120 + 241);
    }

    [Fact]
    public void Distribution_StrikeLineAndTintOnlyWhenStrikeInRange()
    {
        var inRange = ModelOf(Defaults(), 200);
        var outOfRange = ModelOf(Defaults() with { Strike = 300, Volatility = 0.1, Maturity = 0.25 }, 200);

        inRange.HasStrikeLine.ShouldBeTrue();
        inRange.Strike.ShouldBe(100);
        outOfRange.HasStrikeLine.ShouldBeFalse();

        // K never widens the range (DEC-275).
        var theory = Lab10MonteCarloTheory.For(Defaults() with { Strike = 300, Volatility = 0.1, Maturity = 0.25 });
        (outOfRange.TerminalXMin, outOfRange.TerminalXMax).ShouldBe(theory.TerminalRange);
        outOfRange.TerminalXMax.ShouldBeLessThan(300);
        var (geometry, layout) = outOfRange.Pack();
        geometry[StageLayout.MonteCarloPricingStrikeIndex].ShouldBe(300);
        layout[StageLayout.MonteCarloPricingTypeIndex].ShouldBe((int)OptionType.Call);
        ModelOf(Defaults() with { Type = OptionType.Put }, 200).Pack().Layout[StageLayout.MonteCarloPricingTypeIndex].ShouldBe((int)OptionType.Put);
        ModelOf(Defaults(), 200, compact: true).HasStrikeLine.ShouldBeFalse();
    }

    [Fact]
    public void Distribution_CountersFromBelowAndAbove()
    {
        var parameters = Defaults() with { Paths = 5_000 };
        var computation = Filled(parameters);
        var snapshot = computation.Run.Snapshot(5_000);
        var histogram = snapshot.MonteCarlo!.Terminal;

        // Held axes of another volatility: the counters still follow the run's own range.
        var held = Lab10ChartModel.AxesFor(parameters with { Volatility = 0.1 });
        var model = Lab10MonteCarloChartModel.From(snapshot, parameters, computation, held);

        (histogram.Below + histogram.Above).ShouldBeGreaterThan(0L);
        (model.Below, model.Above).ShouldBe(((int)histogram.Below, (int)histogram.Above));
        model.BelowLabel(En.Lab10).ShouldBe(histogram.Below > 0 ? En.Lab10.Below(histogram.Below) : null);
        model.AboveLabel(En.Lab10).ShouldBe(histogram.Above > 0 ? En.Lab10.Above(histogram.Above) : null);
        var layout = model.Pack().Layout;
        (layout[StageLayout.MonteCarloPricingTerminalBelowIndex], layout[StageLayout.MonteCarloPricingTerminalAboveIndex])
            .ShouldBe((model.Below, model.Above));

        var notComputed = Lab10MonteCarloChartModel.NotComputed(parameters, 5_000);
        (notComputed.Below, notComputed.Above, notComputed.BelowLabel(En.Lab10), notComputed.AboveLabel(En.Lab10)).ShouldBe((0, 0, null, null));
        var compact = Lab10MonteCarloChartModel.From(snapshot, parameters, computation, compact: true);
        (compact.BelowLabel(En.Lab10), compact.AboveLabel(En.Lab10)).ShouldBe((null, null));
    }

    [Fact]
    public void Distribution_NoDiffusion_NoCurveAndCaption()
    {
        foreach (var parameters in new[] { Defaults() with { Volatility = 0 }, Defaults() with { Maturity = 0 } })
        {
            var model = ModelOf(parameters, 300);

            model.HasNoDiffusion.ShouldBeTrue();
            model.HasDensity.ShouldBeFalse();
            model.Density.ShouldBeEmpty();
            model.DistributionCaption(En.Lab10).ShouldBe(En.Lab10.TerminalNoDiffusionCaption);
            Flags(model).ShouldBe(StageLayout.MonteCarloPricingFlagNoDiffusion);
            var (geometry, layout) = model.Pack();
            geometry.Length.ShouldBe(layout[StageLayout.MonteCarloPricingDensityOffsetIndex]);

            // Every path ends at one price: one bar holds them all.
            model.Bars.Count(bar => bar.Height > 0).ShouldBe(1);
            model.DensityYMax.ShouldBe(1.1 * model.Bars.Max(bar => bar.Height), Tolerance);
        }

        var diffusing = ModelOf(Defaults(), 300);
        diffusing.HasDensity.ShouldBeTrue();
        diffusing.DistributionCaption(En.Lab10).ShouldBeNull();
    }

    [Fact]
    public void PathsZero_NoTraceNoBars()
    {
        var model = ModelOf(Defaults(), 0);

        model.IsPathsZero.ShouldBeTrue();
        model.TraceCount.ShouldBe(0);
        model.HasTrace.ShouldBeFalse();
        model.HasBars.ShouldBeFalse();
        model.Bars.ShouldAllBe(bar => bar.Height == 0);
        (model.BelowLabel(En.Lab10), model.AboveLabel(En.Lab10)).ShouldBe((null, null));
        Flags(model).ShouldBe(StageLayout.MonteCarloPricingFlagPathsZero);
        model.HasDensity.ShouldBeTrue();
        model.BandUpper(0).ShouldBeGreaterThan(model.BandLower(0));
        var (geometry, layout) = model.Pack();
        layout[StageLayout.MonteCarloPricingTracePointCountIndex].ShouldBe(0);
        layout[StageLayout.MonteCarloPricingBandOffsetIndex].ShouldBe(StageLayout.MonteCarloPricingGeometryHeaderLength);
        geometry[StageLayout.MonteCarloPricingPriceIndex].ShouldBe(Lab10MonteCarloTheory.For(Defaults()).Price);
    }

    [Fact]
    public void NotComputed_HasNoTraceOrBars()
    {
        var parameters = Defaults();

        var model = Lab10MonteCarloChartModel.NotComputed(parameters, 120);

        model.NoData.ShouldBeTrue();
        model.HasCaption.ShouldBeTrue();
        (model.Progress, model.Prefix, model.TraceCount).ShouldBe((120, 120, 0));
        model.HasBars.ShouldBeFalse();
        model.Bars.ShouldAllBe(bar => bar.Height == 0);
        (model.Bars[0].X0, model.Bars[39].X1).ShouldBe(Lab10MonteCarloTheory.For(parameters).TerminalRange);
        model.HasDensity.ShouldBeTrue();
        model.ConvergenceCaption(En.Lab, En.Lab10).ShouldBe(En.Lab.AboveLevelCaption);
        Flags(model).ShouldBe(StageLayout.MonteCarloPricingFlagNoData | StageLayout.MonteCarloPricingFlagHasCaption);
        Flags(Lab10MonteCarloChartModel.NotComputed(parameters, 0, caption: false))
            .ShouldBe(StageLayout.MonteCarloPricingFlagNoData | StageLayout.MonteCarloPricingFlagPathsZero);
        Lab10MonteCarloChartModel.Unpack(model.Pack().Geometry, model.Pack().Layout).NoData.ShouldBeTrue();
        Lab10ChartModel.NotComputed(parameters, 120).MonteCarlo!.NoData.ShouldBeTrue();
        Lab10ChartModel.NotComputed(parameters with { Tab = Lab10Tab.Price }, 0).Price!.NoData.ShouldBeTrue();
        Should.Throw<ArgumentOutOfRangeException>(() => Lab10MonteCarloChartModel.NotComputed(parameters, 501));
        Lab10ChartModel.NotComputed(parameters with { Tab = Lab10Tab.Hedging, Maturity = 0.25 }, 0).Hedge!.NoData.ShouldBeTrue();
    }

    [Fact]
    public void Pack_RoundTripsThroughLayoutV11KindMonteCarloPricing()
    {
        var parameters = Defaults();
        var computation = Filled(parameters, ready: 220);
        var p = parameters with { Measure = Lab10Measure.P, Type = OptionType.Put };
        var models = new[]
        {
            Lab10MonteCarloChartModel.From(computation.Run.Snapshot(220), parameters, computation),
            Lab10MonteCarloChartModel.Reusable().Update(computation.Run.Provisional(400), parameters, computation,
                Lab10ChartModel.AxesFor(parameters with { Paths = 2_000 })),
            Lab10MonteCarloChartModel.From(computation.Run.Snapshot(0), parameters, computation),
            Lab10MonteCarloChartModel.From(computation.Run.Snapshot(1), parameters, computation),
            ModelOf(p, 500),
            ModelOf(parameters with { Volatility = 0 }, 500),
            ModelOf(parameters, 500, compact: true),
            Lab10MonteCarloChartModel.NotComputed(p, 9),
            Lab10MonteCarloChartModel.NotComputed(parameters, 0, caption: false),
        };

        foreach (var model in models)
        {
            var (geometry, layout) = model.Pack();
            layout[StageLayout.VersionIndex].ShouldBe(18);
            layout[StageLayout.KindIndex].ShouldBe(StageLayout.KindMonteCarloPricing);
            layout[StageLayout.MonteCarloPricingTypeIndex].ShouldBe((int)model.Type);

            ShouldBeTheChartOf(Lab10MonteCarloChartModel.Unpack(geometry, layout), model);
            ShouldBeTheChartOf(model.Copy(), model);
            ShouldBeTheChartOf(Lab10ChartModel.Unpack(geometry, layout).MonteCarlo!, model);
            var (again, againLayout) = Lab10MonteCarloChartModel.Unpack(geometry, layout).Pack();
            again.SequenceEqual(geometry).ShouldBeTrue();
            againLayout.SequenceEqual(layout).ShouldBeTrue();
        }

        var chart = Lab10ChartModel.From(computation.Run.Snapshot(220), parameters, computation);
        chart.Tab.ShouldBe(Lab10Tab.MonteCarlo);
        chart.Price.ShouldBeNull();
        chart.Pack().Layout[StageLayout.KindIndex].ShouldBe(StageLayout.KindMonteCarloPricing);

        var (g, l) = models[0].Pack();
        var geometry0 = g.ToArray();
        var wrongVersion = l.ToArray();
        wrongVersion[StageLayout.VersionIndex] = 10;
        var wrongKind = l.ToArray();
        wrongKind[StageLayout.KindIndex] = StageLayout.KindOptionValue;
        var layout0 = l.ToArray();
        Should.Throw<ArgumentException>(() => Lab10MonteCarloChartModel.Unpack(geometry0, wrongVersion));
        Should.Throw<ArgumentException>(() => Lab10MonteCarloChartModel.Unpack(geometry0, wrongKind));
        Should.Throw<ArgumentException>(() => Lab10MonteCarloChartModel.Unpack(geometry0[..^1], layout0));
        Should.Throw<ArgumentException>(() => Lab10MonteCarloChartModel.From(
            new Lab10Run(parameters with { Tab = Lab10Tab.Price }, Seed.Default).Snapshot(1), parameters, computation));
    }

    [Fact]
    public void Compact_DrawsConvergenceOnly()
    {
        var parameters = Defaults() with { Measure = Lab10Measure.P };
        var full = ModelOf(parameters, 500);

        var model = ModelOf(parameters, 500, compact: true);

        model.IsCompact.ShouldBeTrue();
        model.Trace.ShouldBe(full.Trace);
        (model.YMin, model.YMax, model.Price, model.Expected).ShouldBe((full.YMin, full.YMax, full.Price, full.Expected));
        model.BandUpper(17).ShouldBe(full.BandUpper(17));
        (model.HasBars, model.HasDensity, model.HasStrikeLine).ShouldBe((false, false, false));
        (model.ConvergenceCaption(En.Lab, En.Lab10), model.DistributionCaption(En.Lab10), model.BelowLabel(En.Lab10), model.AboveLabel(En.Lab10)).ShouldBe((null, null, null, null));
        var (geometry, layout) = model.Pack();
        layout[StageLayout.MonteCarloPricingHistogramPlotHeightIndex].ShouldBe(0);
        full.Pack().Layout[StageLayout.MonteCarloPricingHistogramPlotHeightIndex].ShouldBe(Lab10MonteCarloChartModel.HistogramViewBoxHeight);
        Lab10MonteCarloChartModel.Unpack(geometry, layout).IsCompact.ShouldBeTrue();
        Lab10ChartModel.NotComputed(parameters, 0, caption: false, compact: true).MonteCarlo!.Pack()
            .Layout[StageLayout.MonteCarloPricingHistogramPlotHeightIndex].ShouldBe(0);
    }

    [Fact]
    public void DensityLabelChars_NarrowerThanMinimum_ReturnsMinimum()
    {
        Lab10MonteCarloChartModel.DensityLabelChars(4).ShouldBe(Lab10HedgeChartModel.ErrorLabelMinChars);
    }

    [Fact]
    public void DensityLabelChars_WiderThanMinimum_ReturnsWidest()
    {
        Lab10MonteCarloChartModel.DensityLabelChars(8).ShouldBe(8);
    }

    private static void ShouldBeTheChartOf(Lab10MonteCarloChartModel actual, Lab10MonteCarloChartModel expected)
    {
        (actual.Type, actual.Paths, actual.Progress, actual.Prefix, actual.TagKind, actual.Measure)
            .ShouldBe((expected.Type, expected.Paths, expected.Progress, expected.Prefix, expected.TagKind, expected.Measure));
        (actual.NoData, actual.IsPathsZero, actual.HasNoDiffusion, actual.HasCaption, actual.IsCompact)
            .ShouldBe((expected.NoData, expected.IsPathsZero, expected.HasNoDiffusion, expected.HasCaption, expected.IsCompact));
        (actual.TraceCount, actual.Below, actual.Above).ShouldBe((expected.TraceCount, expected.Below, expected.Above));
        new[] { actual.XMax, actual.YMin, actual.YMax, actual.Price, actual.Expected, actual.TerminalXMin, actual.TerminalXMax, actual.Strike, actual.DensityYMax }
            .ShouldBe([expected.XMax, expected.YMin, expected.YMax, expected.Price, expected.Expected, expected.TerminalXMin, expected.TerminalXMax, expected.Strike, expected.DensityYMax]);
        (actual.ConvergenceCaption(En.Lab, En.Lab10), actual.DistributionCaption(En.Lab10), actual.BelowLabel(En.Lab10), actual.AboveLabel(En.Lab10))
            .ShouldBe((expected.ConvergenceCaption(En.Lab, En.Lab10), expected.DistributionCaption(En.Lab10), expected.BelowLabel(En.Lab10), expected.AboveLabel(En.Lab10)));
        actual.Trace.SequenceEqual(expected.Trace).ShouldBeTrue();
        actual.Bars.SequenceEqual(expected.Bars).ShouldBeTrue();
        actual.Density.SequenceEqual(expected.Density).ShouldBeTrue();
        for (var j = 0; j < Lab10MonteCarloChartModel.BandPointCount; j++)
        {
            (actual.BandK(j), actual.BandLower(j), actual.BandUpper(j)).ShouldBe((expected.BandK(j), expected.BandLower(j), expected.BandUpper(j)));
        }
    }

    // A Lab10Run behind the chart model's seam, recording the highest k the trace reads.
    internal sealed class RunComputation(Lab10Run run) : ILab10Computation
    {
        public Lab10Run Run { get; } = run;

        public int HighestK { get; private set; } = -1;

        public int Ready => Run.Ready;

        public int Max => Run.Max;

        public void Retarget(Lab10Parameters parameters, Seed seed) => Run.Retarget(parameters, seed);

        public int Fill(int target, int maxItems) => Run.Fill(target, maxItems);

        public Lab10Snapshot Snapshot(int progress) => Run.Snapshot(progress);

        public Lab10Snapshot Provisional(int progress) => Run.Provisional(progress);

        public Estimate RunningEstimateAt(int k)
        {
            HighestK = Math.Max(HighestK, k);
            return Run.MonteCarloRun!.RunningEstimateAt(k);
        }

        public double Price(int step) => Run.HedgeRun!.Price(step);

        public double ModelValue(int step) => Run.HedgeRun!.ModelValue(step);

        public double Delta(Lab10Rebalancing rebalancing, int step) => Run.HedgeRun!.Delta(rebalancing, step);

        public double Portfolio(Lab10Rebalancing rebalancing, int step) => Run.HedgeRun!.Portfolio(rebalancing, step);
    }
}
