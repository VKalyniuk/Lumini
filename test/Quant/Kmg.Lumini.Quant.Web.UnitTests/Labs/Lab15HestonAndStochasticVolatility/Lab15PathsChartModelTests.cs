using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Logging.Abstractions;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB15's Paths charts (spec Q-070, *The charts*, *Stage module: the Heston paths kind*, rule 2):
// the axes' Paths group, the spot and log axes from the parameters only, the variance and density
// axes also from the snapshot (DEC-73, DEC-584); the drawn paths read through the computation's
// accessors, the terminal histogram over every path, the density, the strike, the flags and the
// packed layout v18. Small runs: 100 paths at 52 steps per year over T = 1.
public class Lab15PathsChartModelTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private static readonly Lab15Parameters Small = Lab15Parameters.From(Lab15.Definition.Defaults())
        with { Tab = Lab15Tab.Paths, Paths = 100, StepsPerYear = 52 };

    // try-variance-hits-zero's model at the small sizes: some drawn paths reach 0, some do not.
    private static readonly Lab15Parameters HitsZero = Small with { VolOfVol = 1, MeanReversion = 1 };

    // A run behind the chart model's seam, filled to ready paths (every path by default).
    private static PathsComputation Run(Lab15Parameters parameters, int? ready = null)
    {
        var computation = new PathsComputation(Lab15Run.Unfilled(parameters, new Seed(3)));
        computation.Fill(ready ?? parameters.Paths, int.MaxValue);
        computation.ResetHighest();
        return computation;
    }

    private static string F(double value) => Math.Round(value, 2).ToString("0.##", CultureInfo.InvariantCulture);

    private static (Lab15RunComputation Computation, Lab15Snapshot Snapshot) Filled(Lab15Parameters parameters, int progress)
    {
        var computation = new Lab15RunComputation();
        computation.Retarget(parameters, new Seed(3));
        computation.Fill(parameters.Paths, int.MaxValue);
        return (computation, computation.Snapshot(progress));
    }

    [Fact]
    public void Axes_SpotAndLogFromParametersOnly()
    {
        var (computation, snapshot) = Filled(Small, Small.Paths);
        var withSnapshot = Lab15PathsChartModel.AxesFor(Small, snapshot, computation);
        var withoutSnapshot = Lab15PathsChartModel.AxesFor(Small, null, null);

        withSnapshot.SpotMin.ShouldBe(withoutSnapshot.SpotMin);
        withSnapshot.SpotMax.ShouldBe(withoutSnapshot.SpotMax);
        withSnapshot.LogMin.ShouldBe(withoutSnapshot.LogMin);
        withSnapshot.LogMax.ShouldBe(withoutSnapshot.LogMax);

        // The 0.5 % and 99.5 % quantiles of the lognormal at the reference volatility, no headroom.
        var theory = Lab15Theory.For(Small);
        var volatility = Lab15PathsRun.ReferenceVolatilityFor(theory).Value;
        var mean = Math.Log(Small.Spot) + ((Small.Rate - (0.5 * volatility * volatility)) * Small.Maturity);
        var deviation = volatility * Math.Sqrt(Small.Maturity);
        Normal.Cdf((Math.Log(withSnapshot.SpotMin) - mean) / deviation).ShouldBe(0.005, 1e-7);
        Normal.Cdf((Math.Log(withSnapshot.SpotMax) - mean) / deviation).ShouldBe(0.995, 1e-7);
        (withSnapshot.LogMin, withSnapshot.LogMax).ShouldBe(Lab15PathsRun.LogTerminalRangeFor(Small, theory));

        // The seed, the paths, the steps and the check strike move neither.
        var other = Lab15PathsChartModel.AxesFor(Small with { Paths = 200, StepsPerYear = 12, CheckMoneyness = 1.5 }, null, null);
        (other.SpotMin, other.SpotMax, other.LogMin, other.LogMax)
            .ShouldBe((withSnapshot.SpotMin, withSnapshot.SpotMax, withSnapshot.LogMin, withSnapshot.LogMax));
    }

    [Fact]
    public void Axes_WithoutSnapshot_FromTheoryAndStaticRanges()
    {
        var axes = Lab15PathsChartModel.AxesFor(Small, null, null);
        var theory = Lab15Theory.For(Small);

        // The Smile group is not set on Paths; T is the time axis.
        double.IsNaN(axes.VolatilityMin).ShouldBeTrue();
        double.IsNaN(axes.VolatilityMax).ShouldBeTrue();
        axes.MaturityMax.ShouldBe(Small.Maturity);

        // The variance axis from 4 theta and 2 v0, the density axis from the normal's peak alone.
        axes.VarianceMax.ShouldBe(Math.Max(4 * Small.LongRunVariance, 2 * Small.InitialVariance));
        var deviation = Lab15PathsRun.ReferenceVolatilityFor(theory).Value * Math.Sqrt(Small.Maturity);
        axes.DensityMax.ShouldBe(1.1 / (deviation * Math.Sqrt(2 * Math.PI)), 1e-12);
        axes.DensityMax.ShouldBe(Lab15PathsChartModel.DensityMax(Small, theory, null));
        (axes.LogMin, axes.LogMax).ShouldBe(Lab15PathsRun.LogTerminalRangeFor(Small, theory));
        double.IsFinite(axes.SpotMin).ShouldBeTrue();
        axes.SpotMin.ShouldBeLessThan(Small.Spot);
        axes.SpotMax.ShouldBeGreaterThan(Small.Spot);

        // A snapshot without its computation reads no stored path.
        var (_, snapshot) = Filled(Small, Small.Paths);
        Lab15PathsChartModel.AxesFor(Small, snapshot, null).VarianceMax.ShouldBe(axes.VarianceMax);
    }

    [Fact]
    public void Variance_AxisIsLargestOfFourThetaTwoV0AndStoredPathsMax()
    {
        // A large vol of vol: some stored v+ is above 4 theta and 2 v0.
        var wild = Small with { VolOfVol = 1.5, MeanReversion = 0.5 };
        var (computation, snapshot) = Filled(wild, wild.Paths);
        var steps = Lab15.StepCount(wild.Maturity, wild.StepsPerYear);
        var stored = 0.0;
        for (var path = 0; path < Lab15.DrawnPathCount; path++)
        {
            for (var step = 0; step <= steps; step++)
            {
                stored = Math.Max(stored, computation.Variance(path, step));
            }
        }

        var floor = Math.Max(4 * wild.LongRunVariance, 2 * wild.InitialVariance);
        stored.ShouldBeGreaterThan(floor);
        Lab15PathsChartModel.AxesFor(wild, snapshot, computation).VarianceMax.ShouldBe(stored);

        // Only the drawn paths of the prefix count: at 0 paths the floor.
        var empty = computation.Snapshot(0);
        Lab15PathsChartModel.AxesFor(wild, empty, computation).VarianceMax.ShouldBe(floor);

        // A small vol of vol: 4 theta, or 2 v0 when v0 is large.
        var calm = Small with { VolOfVol = 0.01 };
        var (calmComputation, calmSnapshot) = Filled(calm, calm.Paths);
        Lab15PathsChartModel.AxesFor(calm, calmSnapshot, calmComputation).VarianceMax.ShouldBe(4 * calm.LongRunVariance);
        var high = calm with { InitialVariance = 0.25, LongRunVariance = 0.01 };
        var (highComputation, highSnapshot) = Filled(high, high.Paths);
        Lab15PathsChartModel.AxesFor(high, highSnapshot, highComputation).VarianceMax.ShouldBe(2 * high.InitialVariance);
    }

    [Fact]
    public void DensityMax_IsTallestBarOrDensityPeakTimesOnePointOne()
    {
        var (computation, _) = Filled(Small, Small.Paths);
        var theory = Lab15Theory.For(Small);
        var peak = Lab15PathsChartModel.DensityMax(Small, theory, null) / 1.1;

        // One path: its bar, 1 / width, is far above the density's peak.
        var one = computation.Snapshot(1).Paths!;
        var tallest = Tallest(one.LogTerminal);
        tallest.ShouldBeGreaterThan(peak);
        Lab15PathsChartModel.DensityMax(Small, theory, one).ShouldBe(1.1 * tallest, 1e-12);

        // No path: the peak alone; every path: the larger of both.
        Lab15PathsChartModel.DensityMax(Small, theory, computation.Snapshot(0).Paths).ShouldBe(1.1 * peak, 1e-12);
        var all = computation.Snapshot(Small.Paths).Paths!;
        Lab15PathsChartModel.DensityMax(Small, theory, all).ShouldBe(1.1 * Math.Max(Tallest(all.LogTerminal), peak), 1e-12);
    }

    [Fact]
    public async Task Paths_FirstFiftyOfPrefix_ZeroFlaggedOnesHighlighted()
    {
        var computation = Run(HitsZero);
        var run = computation.Run.PathsRun!;
        var steps = Lab15.StepCount(HitsZero.Maturity, HitsZero.StepsPerYear);

        // Below 50 the drawn paths are the whole prefix, read no further than its last path and step.
        var partial = Lab15PathsChartModel.From(computation.Snapshot(30), HitsZero, computation);
        partial.DrawnPathCount.ShouldBe(30);
        computation.HighestPath.ShouldBe(29);
        computation.HighestStep.ShouldBe(steps);

        // Past 50 the first 50.
        computation.ResetHighest();
        var model = Lab15PathsChartModel.From(computation.Snapshot(100), HitsZero, computation);
        model.DrawnPathCount.ShouldBe(50);
        computation.HighestPath.ShouldBe(49);
        computation.HighestStep.ShouldBe(steps);
        var zeros = 0;
        for (var j = 0; j < 50; j++)
        {
            for (var i = 0; i < model.GridCount; i++)
            {
                model.Spot(j, i).ShouldBe(run.Spot(j, model.Grid[i]));
                model.Variance(j, i).ShouldBe(run.Variance(j, model.Grid[i]));
            }

            model.ReachedZero(j).ShouldBe(run.ReachedZero(j));
            zeros += run.ReachedZero(j) ? 1 : 0;
        }

        zeros.ShouldBeGreaterThan(0);
        zeros.ShouldBeLessThan(50);
        model.ZeroPathCount.ShouldBe(zeros);

        var (geometry, layout) = Copy(model.Pack());
        layout[StageLayout.HestonPathsDrawnPathCountIndex].ShouldBe(50);
        layout[StageLayout.HestonPathsZeroPathCountIndex].ShouldBe(zeros);
        var flagsAt = layout[StageLayout.HestonPathsZeroFlagsOffsetIndex];
        Enumerable.Range(0, 50).Count(j => geometry[flagsAt + j] == 1).ShouldBe(zeros);
        Enumerable.Range(0, 50).All(j => geometry[flagsAt + j] is 0 or 1).ShouldBeTrue();

        // The flagged paths are the SVG's highlighted ones, on the spot and the variance charts.
        var html = await RenderAsync(Lab15ChartModel.From(computation.Snapshot(100), HitsZero, computation: computation));
        Regex.Count(html, "<polyline data-path data-highlight").ShouldBe(2 * zeros);
        Regex.Count(html, "<polyline data-path ").ShouldBe(2 * 50);
    }

    [Fact]
    public async Task Paths_GridIsGridForStepCount_SvgUsesSvgPointIndices()
    {
        var computation = Run(Small);
        var model = Lab15PathsChartModel.From(computation.Snapshot(Small.Paths), Small, computation);
        model.StepCount.ShouldBe(52);
        model.Grid.ShouldBe(Lab06ChartModel.GridFor(52));
        model.GridTime(26).ShouldBe(26 * Small.Maturity / 52);
        var (geometry, layout) = Copy(model.Pack());
        layout[StageLayout.HestonPathsGridCountIndex].ShouldBe(53);
        layout[StageLayout.HestonPathsStepCountIndex].ShouldBe(52);
        geometry.AsSpan(layout[StageLayout.HestonPathsGridOffsetIndex], 53).ToArray()
            .ShouldBe(Lab06ChartModel.GridFor(52).Select(step => (double)step).ToArray());

        // At most 800 points, both ends: T 3 at 504 steps a year is 1 512 steps.
        var longest = Lab15PathsChartModel.NotComputed(Small with { Maturity = 3, StepsPerYear = 504 }, 0);
        longest.StepCount.ShouldBe(1_512);
        longest.Grid.ShouldBe(Lab06ChartModel.GridFor(1_512));
        longest.GridCount.ShouldBe(800);
        (longest.Grid[0], longest.Grid[^1]).ShouldBe((0, 1_512));

        // The SVG stand-in thins the grid: 201 points in the prerender, 51 in the browser's render.
        model.SvgPointIndices(interactive: false).ShouldBe(Lab06ChartModel.SvgPointIndices(53, 201));
        model.SvgPointIndices(interactive: true).ShouldBe(Lab06ChartModel.SvgPointIndices(53, 51));
        var defaults = Small with { StepsPerYear = Lab15.DefaultStepsPerYear };
        var thick = Run(defaults);
        var html = await RenderAsync(Lab15ChartModel.From(thick.Snapshot(defaults.Paths), defaults, computation: thick));
        var paths = Lab15ChartModel.From(thick.Snapshot(defaults.Paths), defaults, computation: thick).Paths!;
        var indices = paths.SvgPointIndices(interactive: false);
        indices.ShouldBe(Lab06ChartModel.SvgPointIndices(253, 201));
        indices.Count.ShouldBeLessThan(paths.GridCount);
        var points = Regex.Match(html, "<polyline data-path[^>]*points=\"([^\"]*)\"").Groups[1].Value.Split(' ');
        points.Length.ShouldBe(indices.Count);
        var path = Enumerable.Range(0, paths.DrawnPathCount).FirstOrDefault(j => !paths.ReachedZero(j));
        var expected = indices.Select(i => F(paths.TimeViewX(paths.GridTime(i))) + "," + F(paths.SpotViewY(paths.Spot(path, i))));
        string.Join(' ', points).ShouldBe(string.Join(' ', expected));
    }

    [Fact]
    public async Task Variance_ReferenceLineIsTheta()
    {
        var computation = Run(Small);
        var model = Lab15PathsChartModel.From(computation.Snapshot(Small.Paths), Small, computation);
        model.Theta.ShouldBe(Small.LongRunVariance);
        var (geometry, _) = Copy(model.Pack());
        geometry[StageLayout.HestonPathsThetaIndex].ShouldBe(Small.LongRunVariance);
        geometry[StageLayout.HestonPathsVarianceMaxIndex].ShouldBe(model.VarianceMax);

        // Drawn without paths too, labelled as the copy names theta.
        var notComputed = Lab15ChartModel.NotComputed(Small);
        var html = await RenderAsync(notComputed);
        var y = F(notComputed.Paths!.VarianceViewY(Small.LongRunVariance));
        html.ShouldContain($"<line data-theta x1=\"0\" y1=\"{y}\" x2=\"800\" y2=\"{y}\"");
        html.ShouldContain($">{HtmlEncoder.Default.Encode(En.Lab15.ThetaLabel)}</span>");
    }

    [Fact]
    public void Histogram_IsOverAllPaths()
    {
        // ENG-41: the bins are the shares of every path of the prefix, not of the 50 drawn.
        var computation = Run(Small);
        foreach (var prefix in new[] { 70, 100 })
        {
            var snapshot = computation.Snapshot(prefix);
            var histogram = snapshot.Paths!.LogTerminal;
            histogram.Total.ShouldBe(prefix);
            var model = Lab15PathsChartModel.From(snapshot, Small, computation);
            model.DrawnPathCount.ShouldBe(50);
            var total = 0.0;
            for (var b = 0; b < Lab15PathsChartModel.BinCount; b++)
            {
                model.BinShare(b).ShouldBe((double)histogram.Counts[b] / prefix);
                model.BinDensity(b).ShouldBe(histogram.Density(b).Value, 1e-12);
                total += model.BinShare(b);
            }

            total.ShouldBe((double)(prefix - histogram.Below - histogram.Above) / prefix, 1e-12);
            var (geometry, layout) = Copy(model.Pack());
            var binsAt = layout[StageLayout.HestonPathsBinsOffsetIndex];
            layout[StageLayout.HestonPathsBinCountIndex].ShouldBe(40);
            geometry.AsSpan(binsAt, 40).ToArray().ShouldBe(Enumerable.Range(0, 40).Select(model.BinShare).ToArray());
        }
    }

    [Fact]
    public async Task Histogram_CountsBelowAndAbove()
    {
        // A fat left tail: some ln S_T fall below m - 4 sigma_ref sqrt(T); counted, never dropped.
        var tails = Small with { VolOfVol = 1.5, Correlation = -0.95, MeanReversion = 0.1 };
        var computation = Run(tails);
        var histogram = computation.Snapshot(tails.Paths).Paths!.LogTerminal;
        histogram.Below.ShouldBeGreaterThan(0);
        var model = Lab15PathsChartModel.From(computation.Snapshot(tails.Paths), tails, computation);
        model.Below.ShouldBe((int)histogram.Below);
        model.Above.ShouldBe((int)histogram.Above);
        model.BelowLabel(En.Lab15).ShouldBe(En.Lab15.Below(histogram.Below));
        model.AboveLabel(En.Lab15).ShouldBe(histogram.Above > 0 ? En.Lab15.Above(histogram.Above) : null);
        var layout = model.Pack().Layout.ToArray();
        layout[StageLayout.HestonPathsBelowCountIndex].ShouldBe((int)histogram.Below);
        layout[StageLayout.HestonPathsAboveCountIndex].ShouldBe((int)histogram.Above);
        var html = await RenderAsync(Lab15ChartModel.From(computation.Snapshot(tails.Paths), tails, computation: computation));
        html.ShouldContain($">{HtmlEncoder.Default.Encode(En.Lab15.Below(histogram.Below))}</span>");

        // Near Black-Scholes none lies beyond the axis: no counter.
        var normal = Small with { VolOfVol = 0.01, Correlation = 0 };
        var calm = Run(normal);
        var inside = Lab15PathsChartModel.From(calm.Snapshot(normal.Paths), normal, calm);
        (inside.Below, inside.Above).ShouldBe((0, 0));
        inside.BelowLabel(En.Lab15).ShouldBeNull();
        inside.AboveLabel(En.Lab15).ShouldBeNull();
    }

    [Fact]
    public void Density_IsNormalAtReferenceVolatility()
    {
        var computation = Run(Small);
        var snapshot = computation.Snapshot(Small.Paths);
        var model = Lab15PathsChartModel.From(snapshot, Small, computation);
        model.DensityX(0).ShouldBe(model.LogMin);
        model.DensityX(160).ShouldBe(model.LogMax);
        for (var c = 0; c < Lab15PathsChartModel.DensityPointCount; c++)
        {
            var expected = snapshot.Paths!.LogTerminalDensityAt(model.DensityX(c)).Value;
            model.Density(c).ShouldBe(expected, 1e-12 * Math.Max(1, expected));
        }

        // The same curve with no paths, from the parameters alone.
        var notComputed = Lab15PathsChartModel.NotComputed(Small, 0);
        Enumerable.Range(0, 161).Select(notComputed.Density).ToArray()
            .ShouldBe(Enumerable.Range(0, 161).Select(model.Density).ToArray(), 1e-12);
        var (geometry, layout) = Copy(model.Pack());
        geometry.AsSpan(layout[StageLayout.HestonPathsDensityOffsetIndex], 161).ToArray()
            .ShouldBe(Enumerable.Range(0, 161).Select(model.Density).ToArray());
    }

    [Fact]
    public void KStar_IsPackedInGeometry()
    {
        var parameters = Small with { CheckMoneyness = 1.1 };
        var model = Lab15PathsChartModel.NotComputed(parameters, 0);
        model.LogStrike.ShouldBe(Math.Log(1.1 * parameters.Spot));
        (model.KStarBelow, model.KStarAbove).ShouldBe((false, false));
        model.StrikeLabel(En.Lab15).ShouldBe(En.Lab15.StrikeLabel);
        var (geometry, layout) = Copy(model.Pack());
        geometry[StageLayout.HestonPathsLogStrikeIndex].ShouldBe(Math.Log(parameters.CheckStrike));
        (layout[StageLayout.HestonPathsFlagsIndex]
            & (StageLayout.HestonPathsFlagKStarBelow | StageLayout.HestonPathsFlagKStarAbove)).ShouldBe(0);
    }

    [Fact]
    public async Task KStar_OutsideRange_ClampedWithChevron()
    {
        // About 5 % volatility: the log axis spans about +-0.2 around ln S0, so K/S0 0.5 and 2 lie outside.
        var calm = Small with { InitialVariance = 0.0025, LongRunVariance = 0.0025, VolOfVol = 0.01 };
        foreach (var (moneyness, below) in new[] { (0.5, true), (2.0, false) })
        {
            var model = Lab15ChartModel.NotComputed(calm with { CheckMoneyness = moneyness });
            var paths = model.Paths!;
            (paths.KStarBelow, paths.KStarAbove).ShouldBe((below, !below));
            paths.LogStrike.ShouldBe(Math.Log(moneyness * calm.Spot));
            var (geometry, layout) = Copy(model.Pack());
            geometry[StageLayout.HestonPathsLogStrikeIndex].ShouldBe(paths.LogStrike);
            layout[StageLayout.HestonPathsFlagsIndex].ShouldBe(StageLayout.HestonPathsFlagNoData | StageLayout.HestonPathsFlagHasCaption
                | (below ? StageLayout.HestonPathsFlagKStarBelow : StageLayout.HestonPathsFlagKStarAbove));
            paths.StrikeLabel(En.Lab15).ShouldBe(below ? En.Lab15.StrikeBelowLabel : En.Lab15.StrikeAboveLabel);

            // Never hidden: the line at the nearer edge, its label pointing out of the plot.
            var html = await RenderAsync(model);
            var x = below ? "0" : "800";
            html.ShouldContain($"<line data-strike x1=\"{x}\" y1=\"0\" x2=\"{x}\"");
            html.ShouldContain($">{HtmlEncoder.Default.Encode(paths.StrikeLabel(En.Lab15))}</span>");
        }
    }

    [Fact]
    public async Task NotComputed_AboveLevel_HasNoPaths()
    {
        var above = Small with { Paths = 20_000 };
        var model = Lab15ChartModel.NotComputed(above);
        model.Tab.ShouldBe(Lab15Tab.Paths);
        var paths = model.Paths!;
        paths.NoData.ShouldBeTrue();
        (paths.Progress, paths.Prefix).ShouldBe((20_000, 20_000));
        (paths.DrawnPathCount, paths.ZeroPathCount, paths.Below, paths.Above).ShouldBe((0, 0, 0, 0));
        Enumerable.Range(0, 40).All(b => paths.BinShare(b) == 0).ShouldBeTrue();
        paths.Axes.ShouldBe(Lab15PathsChartModel.AxesFor(above, null, null));
        double.IsFinite(paths.Density(80)).ShouldBeTrue();

        var (geometry, layout) = Copy(model.Pack());
        layout[StageLayout.KindIndex].ShouldBe(StageLayout.KindHestonPaths);
        layout[StageLayout.HestonPathsDrawnPathCountIndex].ShouldBe(0);
        layout[StageLayout.HestonPathsFlagsIndex].ShouldBe(StageLayout.HestonPathsFlagNoData | StageLayout.HestonPathsFlagHasCaption);
        geometry.Length.ShouldBe(StageLayout.HestonPathsGeometryHeaderLength + paths.GridCount + 40 + 161);

        // The axes, the theta line, the density and the strike; no path, bar or counter.
        var html = await RenderAsync(model);
        html.ShouldNotContain("data-path");
        html.ShouldNotContain("data-bar");
        html.ShouldNotContain("data-counter");
        html.ShouldContain("data-density");
        html.ShouldContain("data-theta");
        html.ShouldContain("data-strike");
        html.ShouldContain($"aria-label=\"{En.Lab15.PathsChartLabel}\"");
    }

    [Fact]
    public async Task Caption_OnlyNotComputed_IsAboveLevelCaption()
    {
        // The DEC-54 model: the caption, flag bit 4 with NoData, kept through a pack round trip and
        // centred over the spot plot in the SVG.
        var notComputed = Lab15ChartModel.NotComputed(Small with { Paths = 20_000 });
        var paths = notComputed.Paths!;
        paths.HasCaption.ShouldBeTrue();
        paths.Caption(En.Lab).ShouldBe(En.Lab.AboveLevelCaption);
        var (geometry, layout) = Copy(notComputed.Pack());
        (layout[StageLayout.HestonPathsFlagsIndex] & StageLayout.HestonPathsFlagHasCaption).ShouldBe(StageLayout.HestonPathsFlagHasCaption);
        Lab15PathsChartModel.Unpack(geometry, layout).Caption(En.Lab).ShouldBe(En.Lab.AboveLevelCaption);
        (await RenderAsync(notComputed)).ShouldContain($">{HtmlEncoder.Default.Encode(En.Lab.AboveLevelCaption)}</p>");

        // A live run with no path ready yet is NoData too, but not the DEC-54 model: no caption.
        var none = Run(Small, ready: 0);
        var live = Lab15ChartModel.From(none.Snapshot(0), Small, computation: none);
        live.Paths!.NoData.ShouldBeTrue();
        live.Paths.HasCaption.ShouldBeFalse();
        live.Paths.Caption(En.Lab).ShouldBeNull();
        (live.Pack().Layout[StageLayout.HestonPathsFlagsIndex] & StageLayout.HestonPathsFlagHasCaption).ShouldBe(0);
        (await RenderAsync(live)).ShouldNotContain(HtmlEncoder.Default.Encode(En.Lab.AboveLevelCaption));

        // Computed paths: no caption.
        var complete = Run(Small);
        Lab15PathsChartModel.From(complete.Snapshot(100), Small, complete).Caption(En.Lab).ShouldBeNull();

        // The flag without NoData is not a layout the model packs.
        var (good, goodLayout) = Copy(Lab15PathsChartModel.From(complete.Snapshot(100), Small, complete).Pack());
        Should.Throw<ArgumentException>(() => Lab15PathsChartModel.Unpack(
            good, goodLayout.Select((v, i) => i == StageLayout.HestonPathsFlagsIndex ? v | StageLayout.HestonPathsFlagHasCaption : v).ToArray()));
    }

    [Fact]
    public void Provisional_SetsFlag()
    {
        // A preview: the first 30 paths re-simulated, shown at the full progress.
        var computation = Run(Small, ready: 30);
        var model = Lab15PathsChartModel.From(computation.Provisional(Small.Paths), Small, computation);
        (model.Progress, model.Prefix, model.IsProvisional).ShouldBe((100, 30, true));
        model.DrawnPathCount.ShouldBe(30);
        computation.HighestPath.ShouldBe(29);
        model.TagKind.ShouldBe(StageTagKind.Provisional);
        model.PreviewTag(En.Lab15, En.Lab, wide: true).ShouldBe("Preview: first 30 of 100 paths");
        model.PreviewTag(En.Lab15, En.Lab, wide: false).ShouldBe("Preview: 30 of 100");
        var layout = model.Pack().Layout.ToArray();
        layout[StageLayout.TagKindIndex].ShouldBe((int)StageTagKind.Provisional);
        (layout[StageLayout.HestonPathsFlagsIndex] & StageLayout.HestonPathsFlagProvisional).ShouldBe(StageLayout.HestonPathsFlagProvisional);
        (layout[StageLayout.ProgressIndex], layout[StageLayout.PrefixIndex]).ShouldBe((100, 30));
        model.Pack(updating: true).Layout[StageLayout.TagKindIndex].ShouldBe((int)StageTagKind.Updating);

        // A final snapshot is not provisional.
        var complete = Run(Small);
        var final = Lab15PathsChartModel.From(complete.Snapshot(30), Small, complete);
        final.IsProvisional.ShouldBeFalse();
        final.PreviewTag(En.Lab15, En.Lab, wide: true).ShouldBeNull();
        (final.Pack().Layout[StageLayout.HestonPathsFlagsIndex] & StageLayout.HestonPathsFlagProvisional).ShouldBe(0);
    }

    [Fact]
    public void Pack_RoundTripsThroughTheNewLayoutVersion()
    {
        var computation = Run(HitsZero, ready: 60);
        foreach (var snapshot in new[] { computation.Snapshot(60), computation.Snapshot(20), computation.Provisional(100) })
        {
            var model = Lab15ChartModel.From(snapshot, HitsZero, computation: computation);
            var (geometry, layout) = Copy(model.Pack());
            layout[StageLayout.VersionIndex].ShouldBe(18);
            layout[StageLayout.KindIndex].ShouldBe(StageLayout.KindHestonPaths);

            var back = Lab15ChartModel.Unpack(geometry, layout);
            back.Tab.ShouldBe(Lab15Tab.Paths);
            var (geometryAgain, layoutAgain) = Copy(back.Pack());
            geometryAgain.ShouldBe(geometry);
            layoutAgain.ShouldBe(layout);
            back.Paths!.Axes.ShouldBe(model.Paths!.Axes);
            (back.Progress, back.Prefix, back.TagKind).ShouldBe((model.Progress, model.Prefix, model.TagKind));
        }

        var (good, goodLayout) = Copy(Lab15PathsChartModel.From(computation.Snapshot(60), HitsZero, computation).Pack());
        Should.Throw<ArgumentException>(() => Lab15PathsChartModel.Unpack(good, goodLayout.Select((v, i) => i == 0 ? 17 : v).ToArray()));
        Should.Throw<ArgumentException>(() => Lab15PathsChartModel.Unpack(good, goodLayout.Select((v, i) => i == StageLayout.HestonPathsSpotOffsetIndex ? v + 1 : v).ToArray()));
        Should.Throw<ArgumentException>(() => Lab15PathsChartModel.Unpack(good[..^1], goodLayout));
        Should.Throw<ArgumentException>(() => Lab15PathsChartModel.Unpack(good, goodLayout.Select((v, i) => i == StageLayout.HestonPathsZeroPathCountIndex ? v + 1 : v).ToArray()));

        // On Paths the chart model needs the computation, and the snapshot must be the parameters' tab's.
        Should.Throw<ArgumentNullException>(() => Lab15ChartModel.From(computation.Snapshot(60), HitsZero));
        Should.Throw<ArgumentException>(() => Lab15ChartModel.From(computation.Snapshot(60), HitsZero with { Tab = Lab15Tab.Smile }));
    }

    [Fact]
    public void Pack_ReusedBuffers_AllocateNothingPerFrame()
    {
        var computation = Run(Small);
        var axes = Lab15PathsChartModel.AxesFor(Small, computation.Snapshot(Small.Paths), computation);
        var snapshots = new[] { 60, 70, 85, 100 }.Select(computation.Snapshot).ToArray();
        var model = Lab15PathsChartModel.Reusable();
        var (firstGeometry, firstLayout) = model.Update(snapshots[^1], Small, computation, axes).Pack();
        var firstLength = firstGeometry.Length;
        var allocated = Allocations.Minimum(() =>
        {
            foreach (var snapshot in snapshots)
            {
                model.Update(snapshot, Small, computation, axes).Pack();
            }
        });

        allocated.ShouldBe(0L);
        var (geometry, layout) = model.Update(snapshots[^1], Small, computation, axes).Pack();
        Unsafe.AreSame(ref MemoryMarshal.GetReference(layout), ref MemoryMarshal.GetReference(firstLayout)).ShouldBeTrue();
        Unsafe.AreSame(ref MemoryMarshal.GetReference(geometry), ref MemoryMarshal.GetReference(firstGeometry)).ShouldBeTrue();
        geometry.Length.ShouldBe(firstLength);
        var (expectedGeometry, expectedLayout) = Lab15PathsChartModel.From(snapshots[^1], Small, computation, axes).Pack();
        geometry.ToArray().ShouldBe(expectedGeometry.ToArray());
        layout.ToArray().ShouldBe(expectedLayout.ToArray());
        Should.Throw<InvalidOperationException>(() => Lab15PathsChartModel.From(snapshots[0], Small, computation)
            .Update(snapshots[0], Small, computation, axes));

        // The chart model keeps one reusable Paths model across updates.
        var chart = Lab15ChartModel.Reusable();
        var first = chart.Update(snapshots[0], Small, computation: computation).Paths;
        chart.Update(snapshots[^1], Small, computation: computation).Paths.ShouldBeSameAs(first);
    }

    private static (double[] Geometry, int[] Layout) Copy(Lab01PackedChart packed) => (packed.Geometry.ToArray(), packed.Layout.ToArray());

    // The SVG of model inside the cascading English bundle an island gives it (spec Q-060, R4).
    private static async Task<string> RenderAsync(Lab15ChartModel model)
    {
        await using var renderer = new HtmlRenderer(new EmptyServices(), NullLoggerFactory.Instance);
        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            RenderFragment svg = builder =>
            {
                builder.OpenComponent<Lab15StageSvg>(0);
                builder.AddComponentParameter(1, nameof(Lab15StageSvg.Model), model);
                builder.AddComponentParameter(2, nameof(Lab15StageSvg.DescribedBy), "lab15-summary");
                builder.CloseComponent();
            };
            var output = await renderer.RenderComponentAsync<CascadingValue<QuantText>>(ParameterView.FromDictionary(new Dictionary<string, object?>
            {
                [nameof(CascadingValue<QuantText>.Value)] = En,
                [nameof(CascadingValue<QuantText>.IsFixed)] = true,
                [nameof(CascadingValue<QuantText>.ChildContent)] = svg,
            }));
            return output.ToHtmlString();
        });
    }

    private sealed class EmptyServices : IServiceProvider
    {
        public object? GetService(Type serviceType) => null;
    }

    // A Lab15Run behind the chart model's seam (as LAB10's HedgeComputation), recording the highest
    // path and step the drawn paths' accessors read.
    internal sealed class PathsComputation(Lab15Run run) : ILab15Computation
    {
        public Lab15Run Run { get; } = run;

        public int HighestPath { get; private set; } = -1;

        public int HighestStep { get; private set; } = -1;

        public bool IsMoving { get; set; }

        public int Ready => Run.Ready;

        public int Max => Run.Max;

        public void ResetHighest() => (HighestPath, HighestStep) = (-1, -1);

        public void Retarget(Lab15Parameters parameters, Seed seed) => Run.Retarget(parameters, seed);

        public int Fill(int target, int maxItems) => Run.Fill(target, maxItems);

        public Lab15Snapshot Snapshot(int progress) => Run.Snapshot(progress);

        public Lab15Snapshot Provisional(int progress) => Run.Provisional(progress);

        public double Spot(int path, int step) => Read(path, step, Run.PathsRun!.Spot(path, step));

        public double Variance(int path, int step) => Read(path, step, Run.PathsRun!.Variance(path, step));

        public bool ReachedZero(int path)
        {
            HighestPath = Math.Max(HighestPath, path);
            return Run.PathsRun!.ReachedZero(path);
        }

        private double Read(int path, int step, double value)
        {
            HighestPath = Math.Max(HighestPath, path);
            HighestStep = Math.Max(HighestStep, step);
            return value;
        }
    }

    private static double Tallest(ContinuousHistogram histogram)
    {
        var tallest = 0.0;
        for (var bin = 0; bin < histogram.Counts.Length; bin++)
        {
            var density = histogram.Density(bin);
            tallest = density.IsDefined ? Math.Max(tallest, density.Value) : tallest;
        }

        return tallest;
    }
}
