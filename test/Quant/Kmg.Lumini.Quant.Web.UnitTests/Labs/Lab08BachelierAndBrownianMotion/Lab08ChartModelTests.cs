using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB08's chart model (spec Q-029, Stage module: layout v9 and the Brownian kind, The paths chart,
// The distribution chart, The increments row): the axes, the time grid, the drawn paths' sums B and
// their cache, the header's model values, the band, the price bars, counters and curve, the
// increments and the moments of W, the flags, NoData, compact, and layout v9's Brownian kind.
public class Lab08ChartModelTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    // A small run by default: S0 100, sigma 20, nu 0, T 1, K 20, M 50, both views off.
    internal static Lab08Parameters Small(
        double s0 = 100,
        double sigma = 20,
        double nu = 0,
        double horizon = 1,
        int steps = 20,
        int paths = 50,
        bool gbm = false,
        bool incr = false) =>
        new(s0, sigma, nu, horizon, steps, paths, gbm, incr);

    internal static RunComputation Filled(Lab08Parameters parameters, int? ready = null, Seed? seed = null)
    {
        var computation = new RunComputation(ready is null
            ? new Lab08Run(parameters, seed ?? Seed.Default)
            : Lab08Run.Unfilled(parameters, seed ?? Seed.Default));
        if (ready is { } r)
        {
            computation.Run.Fill(r, int.MaxValue);
        }

        return computation;
    }

    internal static Lab08ChartModel ModelOf(Lab08Parameters parameters, int progress, Lab08Axes? axes = null, bool compact = false)
    {
        var computation = Filled(parameters);
        return Lab08ChartModel.From(computation.Run.Snapshot(progress), parameters, computation, axes, compact);
    }

    // Moves a computation's run to new parameters, filled, as the session's retarget and fill do.
    private static Lab08Snapshot Move(RunComputation computation, Lab08Parameters parameters, int progress, Seed? seed = null)
    {
        computation.Run.Retarget(parameters, seed ?? Seed.Default);
        computation.Run.Fill(parameters.Steps, int.MaxValue);
        computation.Reads = 0;
        return computation.Run.Snapshot(progress);
    }

    private static int Flags(Lab08ChartModel model) => model.Pack().Layout[StageLayout.BrownianFlagsIndex];

    // The envelope over t in [0, T] of S0 + nu t -+ a sqrt(t), sampled at 10 001 points.
    private static (double Lower, double Upper) SampledEnvelope(Lab08Parameters parameters, double a)
    {
        var lower = double.PositiveInfinity;
        var upper = double.NegativeInfinity;
        for (var i = 0; i <= 10_000; i++)
        {
            var t = parameters.Horizon * i / 10_000;
            var mean = parameters.InitialPrice + (parameters.Drift * t);
            lower = Math.Min(lower, mean - (a * Math.Sqrt(t)));
            upper = Math.Max(upper, mean + (a * Math.Sqrt(t)));
        }

        return (lower, upper);
    }

    [Fact]
    public void PathsAxes_XIsHorizonYIsTwoAndAHalfSigmaEnvelope()
    {
        // At the defaults (S0 100, sigma 20, nu 0, T 1) the y axis is [50, 150] (DEC-229).
        var defaults = Lab08ChartModel.AxesFor(Lab08Parameters.From(Lab08.Definition.Defaults()));
        defaults.Horizon.ShouldBe(1);
        defaults.PriceMin.ShouldBe(50, 1e-9);
        defaults.PriceMax.ShouldBe(150, 1e-9);

        // nu -+20 over T 4: the closed form holds the sampled envelope, the drift's turn included.
        foreach (var nu in new[] { -20.0, 20.0 })
        {
            var parameters = Small(nu: nu, horizon: 4);
            var axes = Lab08ChartModel.AxesFor(parameters);
            var (lower, upper) = SampledEnvelope(parameters, 2.5 * 20);
            axes.Horizon.ShouldBe(4);
            axes.PriceMin.ShouldBeLessThanOrEqualTo(lower);
            axes.PriceMax.ShouldBeGreaterThanOrEqualTo(upper);
            axes.PriceMin.ShouldBe(lower, 1e-6);
            axes.PriceMax.ShouldBe(upper, 1e-6);
        }

        var held = Small(horizon: 2);
        var expected = Lab08ChartModel.AxesFor(held);
        Lab08ChartModel.AxesFor(held with { Steps = 100, Paths = 3, ShowGbm = true, ShowIncrements = true }).ShouldBe(expected);
        var computation = Filled(held);
        foreach (var progress in new[] { 0, 7, 20 })
        {
            var model = Lab08ChartModel.From(computation.Run.Snapshot(progress), held, computation);
            model.Axes.ShouldBe(expected);
            (model.XMin, model.XMax, model.YMin, model.YMax).ShouldBe((0, 2, expected.PriceMin, expected.PriceMax));
            var (geometry, _) = model.Pack();
            geometry[..4].ToArray().ShouldBe([0, 2, expected.PriceMin, expected.PriceMax]);
            (geometry[12], geometry[13]).ShouldBe((expected.DistributionMin, expected.DistributionMax));
        }
    }

    [Theory]
    [InlineData(-50)]
    [InlineData(0)]
    [InlineData(50)]
    public void PathsAxes_BandEnvelopeCoversAtLeast80PercentOfYRange(double drift)
    {
        var parameters = Small(nu: drift);

        var axes = Lab08ChartModel.AxesFor(parameters);

        // The band S0 + nu t -+ BandZ sigma sqrt(t) over sampled t fills most of the y axis.
        var (lower, upper) = SampledEnvelope(parameters, Lab08.BandZ * parameters.Volatility);
        ((upper - lower) / (axes.PriceMax - axes.PriceMin)).ShouldBeGreaterThanOrEqualTo(0.8 - 1e-9);
    }

    [Fact]
    public void ZeroLine_OnlyWhenZeroInRange()
    {
        var model = ModelOf(Small(), 20);
        model.IsZeroInRange.ShouldBeFalse();
        (Flags(model) & StageLayout.BrownianFlagZeroInRange).ShouldBe(0);

        var near = ModelOf(Small(s0: 20, horizon: 5), 20);
        near.YMin.ShouldBeLessThan(0);
        near.IsZeroInRange.ShouldBeTrue();
        (Flags(near) & StageLayout.BrownianFlagZeroInRange).ShouldBe(StageLayout.BrownianFlagZeroInRange);

        // The zero line follows the axes drawn, held ones included; it never widens them.
        ModelOf(Small(), 20, new Lab08Axes(1, -10, 150, 30, 170)).IsZeroInRange.ShouldBeTrue();
        ModelOf(Small(s0: 20, horizon: 5), 20, new Lab08Axes(5, 1, 150, -50, 90)).IsZeroInRange.ShouldBeFalse();
    }

    [Fact]
    public void Grid_IsLab06GridRuleOverTime()
    {
        var parameters = Small(horizon: 2, steps: 20);
        var model = ModelOf(parameters, 13);

        model.Grid.ShouldBe(Lab06ChartModel.GridFor(20));
        for (var i = 0; i < model.Grid.Count; i++)
        {
            model.GridTime(i).ShouldBe(model.Grid[i] * (2.0 / 20));
        }

        for (var i = 0; i < model.PointsPerPath; i++)
        {
            model.PathTime(i).ShouldBe(model.PathK(i) * (2.0 / 20));
        }

        // K 1 000: 800 grid points, every step up to K 799 is no longer on it.
        var large = Lab08ChartModel.NotComputed(Small(steps: 1_000), 0);
        large.Grid.ShouldBe(Lab06ChartModel.GridFor(1_000));
        large.Grid.Count.ShouldBe(800);
        large.Grid[^1].ShouldBe(1_000);
    }

    [Fact]
    public void Paths_DrawFirst200OfMAsSums()
    {
        var parameters = Small(steps: 10, paths: 250);
        var computation = Filled(parameters);
        var scale = Math.Sqrt(1.0 / 10);

        var model = Lab08ChartModel.From(computation.Run.Snapshot(10), parameters, computation);

        model.PathCount.ShouldBe(250);
        model.DrawnPathCount.ShouldBe(200);
        model.HighlightIndex.ShouldBe(0);
        model.PointsPerPath.ShouldBe(11);
        for (var i = 0; i < model.PointsPerPath; i++)
        {
            var k = model.PathK(i);
            model.PathSum(199, i).ShouldBe(computation.Run.Brownian(199, k) / scale);
            (model.PathSum(0, i) * scale).ShouldBe(computation.Run.Brownian(0, k), 1e-12);
        }

        model.PathSum(0, 0).ShouldBe(0);
        Should.Throw<ArgumentOutOfRangeException>(() => model.PathSum(200, 0));
        computation.Reads.ShouldBe(200 * 11);
        var (geometry, layout) = model.Pack();
        layout[StageLayout.BrownianDrawnPathCountIndex].ShouldBe(200);
        layout[StageLayout.BrownianPathCountIndex].ShouldBe(250);
        layout[StageLayout.BrownianHighlightIndexIndex].ShouldBe(0);
        layout[StageLayout.BrownianPointsPerPathIndex].ShouldBe(11);
        var sums = layout[StageLayout.BrownianSumsOffsetIndex];
        geometry[sums + (199 * 11) + 10].ShouldBe(model.PathSum(199, 10));
        ModelOf(Small(steps: 10, paths: 7), 10).DrawnPathCount.ShouldBe(7);
    }

    [Fact]
    public void Paths_ModelChange_KeepsSumsAndChangesHeaderOnly()
    {
        var parameters = Small();
        var computation = Filled(parameters);
        var axes = Lab08ChartModel.AxesFor(parameters);
        var model = Lab08ChartModel.Reusable();
        model.Update(computation.Run.Snapshot(20), parameters, computation, axes, Seed.Default);
        var (firstGeometry, firstLayout) = model.Pack();
        var before = firstGeometry.ToArray();
        var sums = firstLayout[StageLayout.BrownianSumsOffsetIndex];
        var count = firstLayout[StageLayout.BrownianBandOffsetIndex] - sums;

        var moved = parameters with { InitialPrice = 60, Volatility = 35, Drift = -12 };
        var snapshot = Move(computation, moved, 20);
        model.Update(snapshot, moved, computation, axes, Seed.Default);

        computation.Reads.ShouldBe(0);
        var (geometry, layout) = model.Pack();
        geometry.Slice(sums, count).ToArray().ShouldBe(before.AsSpan(sums, count).ToArray());
        layout[StageLayout.BrownianSumsOffsetIndex].ShouldBe(sums);
        (geometry[StageLayout.BrownianInitialPriceIndex], geometry[StageLayout.BrownianDriftIndex], geometry[StageLayout.BrownianVolatilityIndex])
            .ShouldBe((60, -12, 35));
        geometry[StageLayout.BrownianXMaxIndex].ShouldBe(1);
        (geometry[StageLayout.BrownianYMinIndex], geometry[StageLayout.BrownianYMaxIndex]).ShouldBe((axes.PriceMin, axes.PriceMax));
        model.PathPrice(3, 20).ShouldBe(computation.Run.Price(3, 20), 1e-9);
    }

    [Fact]
    public void Paths_HorizonChange_KeepsSums()
    {
        var parameters = Small();
        var computation = Filled(parameters);
        var model = Lab08ChartModel.Reusable();
        model.Update(computation.Run.Snapshot(20), parameters, computation, Lab08ChartModel.AxesFor(parameters), Seed.Default);
        var sums = Enumerable.Range(0, 21).Select(i => model.PathSum(4, i)).ToArray();

        var longer = parameters with { Horizon = 4 };
        var snapshot = Move(computation, longer, 20);
        model.Update(snapshot, longer, computation, Lab08ChartModel.AxesFor(parameters), Seed.Default);

        computation.Reads.ShouldBe(0);
        Enumerable.Range(0, 21).Select(i => model.PathSum(4, i)).ShouldBe(sums);
        model.Horizon.ShouldBe(4);
        model.XMax.ShouldBe(1);
        model.Pack().Geometry[StageLayout.BrownianHorizonIndex].ShouldBe(4);

        // The same sums rescale: at T 4 the Brownian values are twice those at T 1 (LAB08-4).
        for (var i = 1; i <= 20; i++)
        {
            model.PathPrice(4, i).ShouldBe(computation.Run.Price(4, i), 1e-9);
            (model.Scale * model.PathSum(4, i)).ShouldBe(computation.Run.Brownian(4, i), 1e-12);
        }
    }

    [Fact]
    public void Paths_SeedOrStepsOrPathsChange_RereadsSums()
    {
        var parameters = Small(paths: 5);
        var computation = Filled(parameters);
        var axes = Lab08ChartModel.AxesFor(parameters);
        var model = Lab08ChartModel.Reusable();
        model.Update(computation.Run.Snapshot(20), parameters, computation, axes, Seed.Default);
        computation.Reads.ShouldBe(5 * 21);

        var reseeded = new Seed(7);
        model.Update(Move(computation, parameters, 20, reseeded), parameters, computation, axes, reseeded);
        computation.Reads.ShouldBe(5 * 21);
        model.PathSum(4, 20).ShouldBe(computation.Run.Brownian(4, 20) / Math.Sqrt(1.0 / 20));

        var steps = parameters with { Steps = 40 };
        model.Update(Move(computation, steps, 20, reseeded), steps, computation, axes, reseeded);
        computation.Reads.ShouldBe(5 * 21);
        model.Grid.Count.ShouldBe(41);

        var paths = steps with { Paths = 8 };
        model.Update(Move(computation, paths, 20, reseeded), paths, computation, axes, reseeded);
        computation.Reads.ShouldBe(8 * 21);
        model.PathSum(7, 20).ShouldBe(computation.Run.Brownian(7, 20) / Math.Sqrt(1.0 / 40));

        // More steps shown read only the new grid points.
        model.Update(computation.Run.Snapshot(25), paths, computation, axes, reseeded);
        computation.Reads.ShouldBe(8 * 21 + (8 * 5));
    }

    [Fact]
    public void Paths_GridIsIntegerSteps()
    {
        var parameters = Small(horizon: 0.3, steps: 20, paths: 3);
        var model = ModelOf(parameters, 12);

        var (geometry, layout) = model.Pack();

        layout[StageLayout.BrownianGridOffsetIndex].ShouldBe(StageLayout.BrownianGeometryHeaderLength);
        layout[StageLayout.BrownianGridCountIndex].ShouldBe(21);
        layout[StageLayout.BrownianStepsIndex].ShouldBe(20);
        geometry.Slice(StageLayout.BrownianGeometryHeaderLength, 21).ToArray().ShouldBe(Enumerable.Range(0, 21).Select(k => (double)k));
        layout[StageLayout.BrownianSumsOffsetIndex].ShouldBe(StageLayout.BrownianGeometryHeaderLength + 21);
        layout[StageLayout.BrownianBandOffsetIndex].ShouldBe(StageLayout.BrownianGeometryHeaderLength + 21 + (3 * 13));
        geometry[StageLayout.BrownianHorizonIndex].ShouldBe(0.3);
    }

    [Fact]
    public void Moments_PackedScaledBackToBAndNaNForUndefined()
    {
        var parameters = Small(horizon: 2, incr: true);
        var computation = Filled(parameters);
        var scale = Math.Sqrt(2.0 / 20);

        var model = Lab08ChartModel.From(computation.Run.Snapshot(20), parameters, computation);

        var (geometry, layout) = model.Pack();
        var at = layout[StageLayout.BrownianMomentsOffsetIndex];
        at.ShouldBeGreaterThan(0);
        double.IsNaN(geometry[at]).ShouldBeTrue();
        double.IsNaN(geometry[at + 1]).ShouldBeTrue();
        for (var i = 1; i <= 20; i++)
        {
            geometry[at + (2 * i)].ShouldBe(computation.Run.BrownianMeanAt(i).Value / scale);
            geometry[at + (2 * i) + 1].ShouldBe(computation.Run.BrownianVarianceAt(i).Value / (scale * scale));
        }

        geometry.Length.ShouldBe(at + (2 * 21));

        // M = 1: every variance is undefined, packed as NaN.
        var one = ModelOf(Small(paths: 1, incr: true), 20);
        Enumerable.Range(0, 21).ShouldAllBe(i => double.IsNaN(one.MomentVarianceSum(i)));
        Enumerable.Range(1, 20).ShouldAllBe(i => double.IsFinite(one.MomentMeanSum(i)));
    }

    [Fact]
    public void Gbm_FlagOnlyWhenOnAndDefined()
    {
        var on = ModelOf(Small(gbm: true), 20);
        on.HasGbmTwins.ShouldBeTrue();
        (Flags(on) & (StageLayout.BrownianFlagGbm | StageLayout.BrownianFlagGbmUndefined)).ShouldBe(StageLayout.BrownianFlagGbm);

        var off = ModelOf(Small(), 20);
        off.HasGbmTwins.ShouldBeFalse();
        (Flags(off) & (StageLayout.BrownianFlagGbm | StageLayout.BrownianFlagGbmUndefined)).ShouldBe(0);

        var undefined = ModelOf(Small(s0: 0, gbm: true), 20);
        undefined.HasGbmTwins.ShouldBeFalse();
        (Flags(undefined) & (StageLayout.BrownianFlagGbm | StageLayout.BrownianFlagGbmUndefined)).ShouldBe(StageLayout.BrownianFlagGbmUndefined);

        // Not drawn in a card (DEC-227).
        ModelOf(Small(gbm: true), 20, compact: true).HasGbmTwins.ShouldBeFalse();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1e-200)]
    [InlineData(1e-310)]
    public void Gbm_UndefinedGbmVolatility_SetsCaptionFlag(double s0)
    {
        var parameters = Small(s0: s0, gbm: true);
        Lab08Theory.For(parameters).GbmVolatility.IsDefined.ShouldBeFalse();

        var model = ModelOf(parameters, 20);

        model.IsGbmUndefined.ShouldBeTrue();
        model.HasGbmTwins.ShouldBeFalse();
        model.PathsCaption(En.Lab, En.Lab08).ShouldBe("The GBM overlay needs S₀ > 0.");
        (Flags(model) & StageLayout.BrownianFlagGbmUndefined).ShouldBe(StageLayout.BrownianFlagGbmUndefined);
        Lab08ChartModel.NotComputed(parameters, 5, caption: false).IsGbmUndefined.ShouldBeTrue();

        // With the overlay off there is nothing to explain.
        ModelOf(parameters with { ShowGbm = false }, 20).PathsCaption(En.Lab, En.Lab08).ShouldBeNull();
    }

    [Fact]
    public void Svg_TransformsSumsAsTheModule()
    {
        var parameters = Small(s0: 80, sigma: 15, nu: 7, horizon: 1.5, gbm: true, paths: 4);
        var computation = Filled(parameters);
        var model = Lab08ChartModel.From(computation.Run.Snapshot(20), parameters, computation);
        var dt = 1.5 / 20;
        var sigmaG = 15.0 / 80;
        var mu = 7.0 / 80;

        for (var j = 0; j < 4; j++)
        {
            for (var i = 0; i < model.PointsPerPath; i++)
            {
                var t = model.PathK(i) * dt;
                var w = Math.Sqrt(dt) * model.PathSum(j, i);
                model.PathTime(i).ShouldBe(t);
                model.PathPrice(j, i).ShouldBe(80 + (7 * t) + (15 * w));
                model.PathPrice(j, i, twin: true).ShouldBe(80 * Math.Exp(((mu - (0.5 * sigmaG * sigmaG)) * t) + (sigmaG * w)));
                model.PathPrice(j, i).ShouldBe(computation.Run.Price(j, model.PathK(i)), 1e-9);
                computation.Run.TryGbmPrice(j, model.PathK(i), out var twin).ShouldBeTrue();
                model.PathPrice(j, i, twin: true).ShouldBe(twin, 1e-9 * twin);
            }
        }

        // The stand-in's points are those prices projected and rounded to whole viewBox units.
        var indices = new[] { 0, 5, 13, 20 };
        var paths = new string[4];
        var twins = new string[4];
        Lab08StageSvg.WholePaths(model, indices, paths, twin: false);
        Lab08StageSvg.WholePaths(model, indices, twins, twin: true);
        for (var j = 0; j < 4; j++)
        {
            paths[j].ShouldBe(Points(model, indices, j, twin: false));
            twins[j].ShouldBe(Points(model, indices, j, twin: true));
        }

        static string Points(Lab08ChartModel model, int[] indices, int j, bool twin) =>
            string.Join(' ', indices.Select(i => string.Create(CultureInfo.InvariantCulture,
                $"{(long)Math.Round(model.ViewX(model.PathTime(i)))},{(long)Math.Round(model.ViewY(model.PathPrice(j, i, twin)))}")));
    }

    [Fact]
    public void Band_IsTwoSigmaRootTimeAtGridPoints()
    {
        var parameters = Small(sigma: 12, nu: 5, horizon: 3);
        var theory = Lab08Theory.For(parameters);

        var model = ModelOf(parameters, 9);

        for (var i = 0; i < model.Grid.Count; i++)
        {
            var t = model.Grid[i] * 3.0 / 20;
            model.BandHalfWidth(i).ShouldBe(2 * 12 * Math.Sqrt(t), 1e-12);
            model.BandHalfWidth(i).ShouldBe(theory.BandHalfWidthAt(model.Grid[i]));
        }

        model.MeanAt(2).ShouldBe(100 + (5 * 2));
        var (geometry, layout) = model.Pack();
        geometry.Slice(layout[StageLayout.BrownianBandOffsetIndex], model.Grid.Count).ToArray()
            .ShouldBe(model.Grid.Select(theory.BandHalfWidthAt));
    }

    [Fact]
    public void Caption_MoreThan200Paths_SaysShowing200OfM()
    {
        ModelOf(Small(steps: 10, paths: 250), 10).PathsCaption(En.Lab, En.Lab08).ShouldBe("Showing 200 of 250 paths");
        ModelOf(Small(steps: 10, paths: 200), 10).PathsCaption(En.Lab, En.Lab08).ShouldBeNull();
        ModelOf(Small(steps: 10, paths: 250), 10, compact: true).PathsCaption(En.Lab, En.Lab08).ShouldBeNull();
        Lab08ChartModel.NotComputed(Small(steps: 10, paths: 250), 10, caption: false).PathsCaption(En.Lab, En.Lab08).ShouldBeNull();
        Lab08ChartModel.NotComputed(Small(steps: 10, paths: 250), 10).PathsCaption(En.Lab, En.Lab08).ShouldBe(En.Lab.AboveLevelCaption);
    }

    [Fact]
    public void Distribution_BarsAreDensitiesFromPricesWithOwnEdges()
    {
        var parameters = Small();
        var computation = Filled(parameters);
        var snapshot = computation.Run.Snapshot(15);
        var prices = snapshot.Prices;
        var (lower, upper) = snapshot.Theory.PriceRange;
        var binWidth = (upper - lower) / 40;

        var model = Lab08ChartModel.From(snapshot, parameters, computation);

        model.PriceBars.Count.ShouldBe(40);
        var tallest = 0.0;
        for (var b = 0; b < 40; b++)
        {
            var bar = model.PriceBars[b];
            bar.ShouldBe(new ChartBar(prices.Edge(b), prices.Edge(b + 1), prices.Counts[b] / (50 * binWidth)));
            tallest = Math.Max(tallest, bar.Height);
        }

        model.PriceBars.Sum(bar => bar.Height * binWidth).ShouldBe((50.0 - prices.Below - prices.Above) / 50, 1e-12);
        var (geometry, layout) = model.Pack();
        var at = layout[StageLayout.BrownianPriceBarsOffsetIndex];
        geometry.Slice(at, 120).ToArray().ShouldBe(model.PriceBars.SelectMany(bar => new[] { bar.X0, bar.X1, bar.Height }));
        model.PriceYMax.ShouldBe(1.1 * Math.Max(tallest, model.PriceDensities.Max()));
        geometry[StageLayout.BrownianPriceYMaxIndex].ShouldBe(model.PriceYMax);
    }

    [Fact]
    public void Distribution_BarWhollyOutsideHeldAxis_JoinsCounters()
    {
        var parameters = Small();
        var computation = Filled(parameters);
        var snapshot = computation.Run.Snapshot(20);
        var prices = snapshot.Prices;
        var held = new Lab08Axes(1, 50, 150, 90, 110);

        var model = Lab08ChartModel.From(snapshot, parameters, computation, held);

        long below = prices.Below;
        long above = prices.Above;
        var tallest = 0.0;
        for (var b = 0; b < 40; b++)
        {
            var bar = model.PriceBars[b];
            (bar.X0, bar.X1).ShouldBe((prices.Edge(b), prices.Edge(b + 1)));
            if (bar.X1 <= 90)
            {
                below += prices.Counts[b];
                bar.Height.ShouldBe(0);
            }
            else if (bar.X0 >= 110)
            {
                above += prices.Counts[b];
                bar.Height.ShouldBe(0);
            }
            else
            {
                tallest = Math.Max(tallest, bar.Height);
            }
        }

        below.ShouldBeGreaterThan(prices.Below);
        above.ShouldBeGreaterThan(prices.Above);
        (model.PriceBelow, model.PriceAbove).ShouldBe(((int)below, (int)above));
        model.PriceBelowLabel(En.Lab08).ShouldBe(En.Lab08.Below(below));
        model.PriceAboveLabel(En.Lab08).ShouldBe(En.Lab08.Above(above));
        model.PriceYMax.ShouldBe(1.1 * Math.Max(tallest, model.PriceDensities.Max()));
        var (_, layout) = model.Pack();
        (layout[StageLayout.BrownianPriceBelowIndex], layout[StageLayout.BrownianPriceAboveIndex]).ShouldBe(((int)below, (int)above));
    }

    [Fact]
    public void Distribution_Caption_NamesTimeAndStep()
    {
        ModelOf(Small(), 10).DistributionCaption(En.Lab08).ShouldBe("At t = 0.500 years, step 10 of 20");
        ModelOf(Small(horizon: 3, steps: 40), 0).DistributionCaption(En.Lab08).ShouldBe("At t = 0.000 years, step 0 of 40");
        Lab08ChartModel.NotComputed(Small(horizon: 2), 5).DistributionCaption(En.Lab08).ShouldBe("At t = 0.500 years, step 5 of 20");

        // A provisional frame names the step its bars are from, the prefix.
        var parameters = Small();
        var computation = Filled(parameters, ready: 8);
        Lab08ChartModel.From(computation.Run.Provisional(15), parameters, computation).DistributionCaption(En.Lab08)
            .ShouldBe("At t = 0.400 years, step 8 of 20");
        ModelOf(Small(), 10, compact: true).DistributionCaption(En.Lab08).ShouldBeNull();
    }

    [Fact]
    public void Distribution_CurveFromPriceDensityAndNoneAtStepZero()
    {
        var parameters = Small(nu: 10);
        var theory = Lab08Theory.For(parameters);

        var model = ModelOf(parameters, 12);

        model.PriceDensities.Count.ShouldBe(241);
        model.HasPriceCurve.ShouldBeTrue();
        model.CurveX(0).ShouldBe(model.DistributionXMin);
        model.CurveX(240).ShouldBe(model.DistributionXMax);
        for (var c = 0; c < 241; c++)
        {
            model.PriceDensities[c].ShouldBe(theory.PriceDensityAt(12, model.CurveX(c)));
        }

        var (geometry, layout) = model.Pack();
        geometry.Slice(layout[StageLayout.BrownianPriceCurveOffsetIndex], 241).ToArray().ShouldBe(model.PriceDensities);

        var zero = ModelOf(parameters, 0);
        zero.HasPriceCurve.ShouldBeFalse();
        zero.PriceCurve.ShouldBeEmpty();
        zero.PriceDensities.ShouldAllBe(density => density == 0);
        (Flags(zero) & StageLayout.BrownianFlagStepZero).ShouldBe(StageLayout.BrownianFlagStepZero);
        (Flags(model) & StageLayout.BrownianFlagStepZero).ShouldBe(0);
    }

    [Fact]
    public void Distribution_AxisIsEnginePriceRangeAndHeldIndependently()
    {
        var parameters = Small();
        var range = Lab08Theory.For(parameters).PriceRange;
        var held = new Lab08Axes(2, 50, 140, 30, 170);

        var unheld = ModelOf(parameters, 20);
        (unheld.DistributionXMin, unheld.DistributionXMax).ShouldBe(range);
        (unheld.DistributionXMin, unheld.DistributionXMax).ShouldNotBe((unheld.YMin, unheld.YMax));
        foreach (var model in new[] { ModelOf(parameters, 20, held), Lab08ChartModel.NotComputed(parameters, 3, axes: held) })
        {
            (model.DistributionXMin, model.DistributionXMax).ShouldBe((30, 170));
            (model.YMin, model.YMax).ShouldBe((50, 140));
            model.Axes.ShouldBe(held);
            model.DistributionViewX(30).ShouldBe(0);
            model.DistributionViewX(170).ShouldBe(800);
            model.DistributionViewY(0).ShouldBe(200);
            model.DistributionViewY(model.PriceYMax).ShouldBe(0);
            var (geometry, _) = model.Pack();
            (geometry[StageLayout.BrownianDistributionXMinIndex], geometry[StageLayout.BrownianDistributionXMaxIndex]).ShouldBe((30, 170));
        }

        Should.Throw<ArgumentException>(() => ModelOf(parameters, 20, new Lab08Axes(2, 50, 140, 170, 30)));
        Should.Throw<ArgumentException>(() => ModelOf(parameters, 20, new Lab08Axes(2, 50, 140, double.NaN, 170)));
    }

    [Fact]
    public void PriceCurve_SpansDistributionRange()
    {
        var parameters = Small(nu: 10);
        var held = new Lab08Axes(1, 60, 140, 20, 180);

        foreach (var model in new[] { ModelOf(parameters, 12), ModelOf(parameters, 12, held) })
        {
            model.CurveX(0).ShouldBe(model.DistributionXMin);
            model.CurveX(240).ShouldBe(model.DistributionXMax);
            model.PriceCurve[0].X.ShouldBe(model.DistributionXMin);
            model.PriceCurve[^1].X.ShouldBe(model.DistributionXMax);
        }
    }

    [Fact]
    public void Distribution_CountersFromBelowAndAbove()
    {
        var parameters = Small(sigma: 50, paths: 50);
        var computation = Filled(parameters);

        foreach (var progress in new[] { 1, 10, 20 })
        {
            var snapshot = computation.Run.Snapshot(progress);
            var model = Lab08ChartModel.From(snapshot, parameters, computation);

            (model.PriceBelow, model.PriceAbove).ShouldBe(((int)snapshot.Prices.Below, (int)snapshot.Prices.Above));
            model.PriceBelowLabel(En.Lab08).ShouldBe(model.PriceBelow > 0 ? En.Lab08.Below(model.PriceBelow) : null);
            model.PriceAboveLabel(En.Lab08).ShouldBe(model.PriceAbove > 0 ? En.Lab08.Above(model.PriceAbove) : null);
            var (_, layout) = model.Pack();
            (layout[StageLayout.BrownianPriceBelowIndex], layout[StageLayout.BrownianPriceAboveIndex]).ShouldBe((model.PriceBelow, model.PriceAbove));
        }

        var narrow = Lab08ChartModel.From(computation.Run.Snapshot(20), parameters, computation, new Lab08Axes(1, 50, 150, 95, 105));
        narrow.PriceBelowLabel(En.Lab08).ShouldBe("◂ " + narrow.PriceBelow.ToString(CultureInfo.InvariantCulture) + " below");
        narrow.PriceAboveLabel(En.Lab08).ShouldBe("above " + narrow.PriceAbove.ToString(CultureInfo.InvariantCulture) + " ▸");
    }

    [Fact]
    public void Increments_OffWritesNoIncrementData()
    {
        var model = ModelOf(Small(), 20);

        model.HasIncrements.ShouldBeFalse();
        model.IncrementBars.ShouldBeEmpty();
        model.IncrementDensities.ShouldAllBe(density => density == 0);
        (model.IncrementBelow, model.IncrementAbove, model.IncrementsCaption(En.Lab08)).ShouldBe((0, 0, null));
        model.IncrementsXTicks().ShouldBeEmpty();
        model.MomentsYTicks().ShouldBeEmpty();
        var (geometry, layout) = model.Pack();
        layout[StageLayout.BrownianIncrementBarsOffsetIndex].ShouldBe(0);
        layout[StageLayout.BrownianMomentsOffsetIndex].ShouldBe(0);
        layout[StageLayout.BrownianSmallPlotHeightIndex].ShouldBe(0);
        (layout[StageLayout.BrownianIncrementBelowIndex], layout[StageLayout.BrownianIncrementAboveIndex]).ShouldBe((0, 0));
        (layout[StageLayout.BrownianFlagsIndex] & StageLayout.BrownianFlagIncrements).ShouldBe(0);
        geometry.Length.ShouldBe(layout[StageLayout.BrownianPriceCurveOffsetIndex] + 241);
    }

    [Fact]
    public void Increments_BarsAreDensitiesOverKTimesM()
    {
        var parameters = Small(incr: true);
        var computation = Filled(parameters);
        var snapshot = computation.Run.Snapshot(12);

        var model = Lab08ChartModel.From(snapshot, parameters, computation);

        model.HasIncrements.ShouldBeTrue();
        model.IncrementBars.Count.ShouldBe(40);
        for (var b = 0; b < 40; b++)
        {
            var bar = model.IncrementBars[b];
            bar.X0.ShouldBe(-4 + (0.2 * b), 1e-12);
            bar.X1.ShouldBe(-4 + (0.2 * (b + 1)), 1e-12);
            bar.Height.ShouldBe(snapshot.IncrementCounts[b] / (12.0 * 50 * 0.2), 1e-15);
        }

        (model.IncrementBelow, model.IncrementAbove).ShouldBe(((int)snapshot.IncrementsBelow, (int)snapshot.IncrementsAbove));
        model.IncrementYMax.ShouldBe(1.1 * Math.Max(model.IncrementDensities.Max(), Lab08Theory.IncrementDensity(0)));
        var (geometry, layout) = model.Pack();
        layout[StageLayout.BrownianSmallPlotHeightIndex].ShouldBe(400);
        layout[StageLayout.BrownianIncrementBarsOffsetIndex].ShouldBe(layout[StageLayout.BrownianPriceCurveOffsetIndex] + 241);
        geometry.Slice(layout[StageLayout.BrownianIncrementBarsOffsetIndex], 40).ToArray().ShouldBe(model.IncrementDensities);
        geometry[StageLayout.BrownianIncrementYMaxIndex].ShouldBe(model.IncrementYMax);
        (layout[StageLayout.BrownianIncrementBelowIndex], layout[StageLayout.BrownianIncrementAboveIndex])
            .ShouldBe((model.IncrementBelow, model.IncrementAbove));
    }

    [Fact]
    public void Moments_AreBrownianMeanAndVarianceAtGridUpToPrefix()
    {
        var parameters = Small(horizon: 0.5, incr: true);
        var computation = Filled(parameters);

        var model = Lab08ChartModel.From(computation.Run.Snapshot(13), parameters, computation);

        model.PointsPerPath.ShouldBe(14);
        for (var i = 1; i < 14; i++)
        {
            model.PathK(i).ShouldBe(i);
            model.MeanOfW(i).ShouldBe(computation.Run.BrownianMeanAt(i).Value, 1e-12);
            model.VarianceOfW(i).ShouldBe(computation.Run.BrownianVarianceAt(i).Value, 1e-12);
        }

        var (_, layout) = model.Pack();
        layout[StageLayout.BrownianMomentsOffsetIndex].ShouldBe(layout[StageLayout.BrownianIncrementBarsOffsetIndex] + 40);
    }

    [Fact]
    public void Moments_UndefinedPointsAreGaps()
    {
        var model = ModelOf(Small(incr: true), 20);
        double.IsNaN(model.MeanOfW(0)).ShouldBeTrue();
        double.IsNaN(model.VarianceOfW(0)).ShouldBeTrue();
        Enumerable.Range(1, 20).ShouldAllBe(i => double.IsFinite(model.MeanOfW(i)) && double.IsFinite(model.VarianceOfW(i)));

        var one = ModelOf(Small(paths: 1, incr: true), 20);
        Enumerable.Range(0, 21).ShouldAllBe(i => double.IsNaN(one.VarianceOfW(i)));

        // Unpacked, the gaps stay gaps.
        var (geometry, layout) = one.Pack();
        var unpacked = Lab08ChartModel.Unpack(geometry, layout);
        double.IsNaN(unpacked.MeanOfW(0)).ShouldBeTrue();
        double.IsNaN(unpacked.VarianceOfW(20)).ShouldBeTrue();
        unpacked.MeanOfW(20).ShouldBe(one.MeanOfW(20));
    }

    [Fact]
    public void Moments_YRangeIsMinusTenthToElevenTenthsOfHeldHorizon()
    {
        var model = ModelOf(Small(incr: true), 20, new Lab08Axes(2, 30, 170, 20, 180));

        model.MomentsYMin.ShouldBe(-0.2, 1e-15);
        model.MomentsYMax.ShouldBe(2.2, 1e-15);
        model.MomentsViewY(model.MomentsYMax).ShouldBe(0, 1e-12);
        model.MomentsViewY(model.MomentsYMin).ShouldBe(400, 1e-12);
        model.MomentsViewX(2).ShouldBe(800);

        var settled = ModelOf(Small(horizon: 4, incr: true), 20);
        settled.MomentsYMin.ShouldBe(-0.4, 1e-15);
        settled.MomentsYMax.ShouldBe(4.4, 1e-15);
    }

    [Fact]
    public void Moments_IncrementsToggledOn_PacksCachedMomentsWithoutRereading()
    {
        var parameters = Small();
        var computation = Filled(parameters);
        var axes = Lab08ChartModel.AxesFor(parameters);
        var model = Lab08ChartModel.Reusable();
        model.Update(computation.Run.Snapshot(20), parameters, computation, axes, Seed.Default);
        computation.MomentReads.ShouldBe(21);
        model.Pack().Layout[StageLayout.BrownianMomentsOffsetIndex].ShouldBe(0);

        var on = parameters with { ShowIncrements = true };
        var snapshot = Move(computation, on, 20);
        computation.MomentReads = 0;
        model.Update(snapshot, on, computation, axes, Seed.Default);

        computation.Reads.ShouldBe(0);
        computation.MomentReads.ShouldBe(0);
        var (geometry, layout) = model.Pack();
        var at = layout[StageLayout.BrownianMomentsOffsetIndex];
        at.ShouldBeGreaterThan(0);
        var expected = Lab08ChartModel.From(snapshot, on, computation);
        for (var i = 0; i < 21; i++)
        {
            geometry[at + (2 * i)].ShouldBe(expected.MomentMeanSum(i));
            geometry[at + (2 * i) + 1].ShouldBe(expected.MomentVarianceSum(i));
        }
    }

    [Fact]
    public void Paths_ModelChange_OffGridPrefix_KeepsEndPoint()
    {
        var parameters = Small(steps: 1_000, paths: 1);
        var computation = Filled(parameters);
        var grid = Lab06ChartModel.GridFor(1_000);
        var prefix = Enumerable.Range(500, 10).First(k => !grid.Contains(k));
        var axes = Lab08ChartModel.AxesFor(parameters);
        var model = Lab08ChartModel.Reusable();
        model.Update(computation.Run.Snapshot(prefix), parameters, computation, axes, Seed.Default);
        var last = model.PointsPerPath - 1;
        model.PathK(last).ShouldBe(prefix);
        var end = model.PathSum(0, last);
        var endMean = model.MomentMeanSum(last);

        var moved = parameters with { Volatility = 30, InitialPrice = 70 };
        var snapshot = Move(computation, moved, prefix);
        computation.MomentReads = 0;
        model.Update(snapshot, moved, computation, axes, Seed.Default);

        computation.Reads.ShouldBe(0);
        computation.MomentReads.ShouldBe(0);
        model.PathK(last).ShouldBe(prefix);
        model.PathSum(0, last).ShouldBe(end);
        model.MomentMeanSum(last).ShouldBe(endMean);

        // Another prefix re-reads the end point only.
        model.Update(computation.Run.Snapshot(prefix + 1), moved, computation, axes, Seed.Default);
        var covered = grid.Count(k => k <= prefix + 1);
        computation.Reads.ShouldBe((covered - grid.Count(k => k <= prefix)) + (grid.Contains(prefix + 1) ? 0 : 1));
    }

    [Fact]
    public void Pack_GbmUndefined_HeaderSigmaGAndMuAreZeroAndGbmFlagOff()
    {
        var model = ModelOf(Small(s0: 0, nu: 5, gbm: true), 20);

        var (geometry, layout) = model.Pack();

        (geometry[StageLayout.BrownianGbmVolatilityIndex], geometry[StageLayout.BrownianGbmDriftIndex]).ShouldBe((0, 0));
        geometry[..StageLayout.BrownianGeometryHeaderLength].ToArray().ShouldAllBe(value => double.IsFinite(value));
        (layout[StageLayout.BrownianFlagsIndex] & StageLayout.BrownianFlagGbm).ShouldBe(0);
        (layout[StageLayout.BrownianFlagsIndex] & StageLayout.BrownianFlagGbmUndefined).ShouldBe(StageLayout.BrownianFlagGbmUndefined);
    }

    [Fact]
    public void Pack_GbmOffButDefined_HeaderCarriesSigmaGAndMu()
    {
        var model = ModelOf(Small(sigma: 20, nu: 10), 20);

        var (geometry, layout) = model.Pack();

        geometry[StageLayout.BrownianGbmVolatilityIndex].ShouldBe(0.2);
        geometry[StageLayout.BrownianGbmDriftIndex].ShouldBe(0.1);
        (model.GbmVolatility, model.GbmDrift).ShouldBe((0.2, 0.1));
        (layout[StageLayout.BrownianFlagsIndex] & (StageLayout.BrownianFlagGbm | StageLayout.BrownianFlagGbmUndefined)).ShouldBe(0);
    }

    [Fact]
    public void Caption_GbmUndefinedAndMoreThan200_JoinWithMiddleDot()
    {
        ModelOf(Small(s0: 0, steps: 10, paths: 250, gbm: true), 10).PathsCaption(En.Lab, En.Lab08)
            .ShouldBe("Showing 200 of 250 paths · The GBM overlay needs S₀ > 0.");
        Lab08ChartModel.NotComputed(Small(s0: 0, steps: 10, paths: 250, gbm: true), 10).PathsCaption(En.Lab, En.Lab08)
            .ShouldBe("The GBM overlay needs S₀ > 0. · " + En.Lab.AboveLevelCaption);
    }

    [Fact]
    public void Increments_AtStepZero_NoBarsAndNoStepsCaption()
    {
        var model = ModelOf(Small(incr: true), 0);

        model.HasIncrementBars.ShouldBeFalse();
        model.IncrementBars.ShouldBeEmpty();
        model.IncrementDensities.ShouldAllBe(density => density == 0);
        model.IncrementsCaption(En.Lab08).ShouldBe("No steps yet.");
        model.IncrementYMax.ShouldBe(1.1 * Lab08Theory.IncrementDensity(0));
        (Flags(model) & StageLayout.BrownianFlagStepZero).ShouldBe(StageLayout.BrownianFlagStepZero);
        ModelOf(Small(incr: true), 1).IncrementsCaption(En.Lab08).ShouldBeNull();
        ModelOf(Small(), 0).IncrementsCaption(En.Lab08).ShouldBeNull();
    }

    [Fact]
    public void StandInMaxPoints_Are51CompactOrInteractive101Gbm201Otherwise()
    {
        Lab08ChartModel.StandInMaxPoints(interactive: false, compact: false, gbm: false).ShouldBe(201);
        Lab08ChartModel.StandInMaxPoints(interactive: false, compact: false, gbm: true).ShouldBe(101);
        Lab08ChartModel.StandInMaxPoints(interactive: true, compact: false, gbm: false).ShouldBe(51);
        Lab08ChartModel.StandInMaxPoints(interactive: true, compact: false, gbm: true).ShouldBe(51);
        Lab08ChartModel.StandInMaxPoints(interactive: false, compact: true, gbm: false).ShouldBe(51);
        Lab08ChartModel.StandInMaxPoints(interactive: false, compact: true, gbm: true).ShouldBe(51);
        (Lab08ChartModel.SvgMaxPoints, Lab08ChartModel.GbmSvgMaxPoints, Lab08ChartModel.CompactSvgMaxPoints).ShouldBe((201, 101, 51));
    }

    [Fact]
    public void NotComputed_HasNoPathsBarsOrCounters()
    {
        var parameters = Small(paths: 250, incr: true);
        var (lower, upper) = Lab08Theory.For(parameters).PriceRange;

        var model = Lab08ChartModel.NotComputed(parameters, 7);

        model.NoData.ShouldBeTrue();
        model.HasCaption.ShouldBeTrue();
        (model.Progress, model.Prefix).ShouldBe((7, 7));
        (model.DrawnPathCount, model.PointsPerPath).ShouldBe((0, 0));
        model.HasCounters.ShouldBeFalse();
        model.PriceBars.ShouldAllBe(bar => bar.Height == 0);
        (model.PriceBars[0].X0, model.PriceBars[^1].X1).ShouldBe((lower, upper));
        (model.PriceBelow, model.PriceAbove, model.PriceBelowLabel(En.Lab08), model.PriceAboveLabel(En.Lab08)).ShouldBe((0, 0, null, null));
        model.HasPriceCurve.ShouldBeTrue();
        model.PriceDensities.Max().ShouldBeGreaterThan(0);
        model.HasIncrementBars.ShouldBeFalse();
        (model.IncrementBelow, model.IncrementAbove).ShouldBe((0, 0));
        var (geometry, layout) = model.Pack();
        (layout[StageLayout.BrownianDrawnPathCountIndex], layout[StageLayout.BrownianPointsPerPathIndex]).ShouldBe((0, 0));
        layout[StageLayout.BrownianPathCountIndex].ShouldBe(250);
        layout[StageLayout.BrownianFlagsIndex].ShouldBe(
            StageLayout.BrownianFlagNoData | StageLayout.BrownianFlagIncrements | StageLayout.BrownianFlagHasCaption);
        var unpacked = Lab08ChartModel.Unpack(geometry, layout);
        unpacked.NoData.ShouldBeTrue();
        unpacked.PriceDensities.ShouldBe(model.PriceDensities);
        Lab08ChartModel.NotComputed(parameters, 7, caption: false).HasCaption.ShouldBeFalse();
    }

    [Fact]
    public void Pack_RoundTripsThroughLayoutV9KindBrownian()
    {
        var parameters = Small(nu: 5, steps: 40, paths: 250, gbm: true, incr: true);
        var computation = Filled(parameters, ready: 25);
        var models = new[]
        {
            Lab08ChartModel.From(computation.Run.Snapshot(20), parameters, computation),
            Lab08ChartModel.Reusable().Update(computation.Run.Provisional(35), parameters, computation, new Lab08Axes(2, 40, 150, 30, 170), Seed.Default),
            Lab08ChartModel.From(computation.Run.Snapshot(0), parameters, computation),
            ModelOf(Small(s0: 0, paths: 1, gbm: true), 13),
            ModelOf(Small(), 20),
            Lab08ChartModel.NotComputed(Small(incr: true), 9),
            Lab08ChartModel.NotComputed(Small(), 0, caption: false),
        };

        foreach (var model in models)
        {
            var (geometry, layout) = model.Pack();
            layout[StageLayout.VersionIndex].ShouldBe(18);
            layout[StageLayout.KindIndex].ShouldBe(StageLayout.KindBrownian);

            ShouldBeTheChartOf(Lab08ChartModel.Unpack(geometry, layout), model);
            ShouldBeTheChartOf(model.Copy(), model);
            (geometry[12], geometry[13]).ShouldBe((model.DistributionXMin, model.DistributionXMax));
            var (again, againLayout) = Lab08ChartModel.Unpack(geometry, layout).Pack();
            again.SequenceEqual(geometry).ShouldBeTrue();
            againLayout.SequenceEqual(layout).ShouldBeTrue();
        }

        var (g, l) = models[0].Pack();
        var geometry0 = g.ToArray();
        var wrongVersion = l.ToArray();
        wrongVersion[StageLayout.VersionIndex] = 8;
        var wrongKind = l.ToArray();
        wrongKind[StageLayout.KindIndex] = StageLayout.KindWalks;
        var layout0 = l.ToArray();
        Should.Throw<ArgumentException>(() => Lab08ChartModel.Unpack(geometry0, wrongVersion));
        Should.Throw<ArgumentException>(() => Lab08ChartModel.Unpack(geometry0, wrongKind));
        Should.Throw<ArgumentException>(() => Lab08ChartModel.Unpack(geometry0[..^1], layout0));
    }

    [Fact]
    public void Pack_FlagsCarryEveryBit()
    {
        (StageLayout.BrownianFlagNoData, StageLayout.BrownianFlagStepZero, StageLayout.BrownianFlagGbm, StageLayout.BrownianFlagGbmUndefined)
            .ShouldBe((1, 2, 4, 8));
        (StageLayout.BrownianFlagIncrements, StageLayout.BrownianFlagZeroInRange, StageLayout.BrownianFlagHasCaption).ShouldBe((16, 32, 64));

        Flags(ModelOf(Small(), 20)).ShouldBe(0);
        Flags(Lab08ChartModel.NotComputed(Small(), 5, caption: false)).ShouldBe(StageLayout.BrownianFlagNoData);
        Flags(ModelOf(Small(), 0)).ShouldBe(StageLayout.BrownianFlagStepZero);
        Flags(ModelOf(Small(gbm: true), 20)).ShouldBe(StageLayout.BrownianFlagGbm);
        Flags(ModelOf(Small(incr: true), 20)).ShouldBe(StageLayout.BrownianFlagIncrements);
        Flags(ModelOf(Small(s0: 20, horizon: 5), 20)).ShouldBe(StageLayout.BrownianFlagZeroInRange);
        Flags(ModelOf(Small(s0: 0, gbm: true), 20)).ShouldBe(StageLayout.BrownianFlagGbmUndefined | StageLayout.BrownianFlagZeroInRange);
        Flags(Lab08ChartModel.NotComputed(Small(), 5)).ShouldBe(StageLayout.BrownianFlagNoData | StageLayout.BrownianFlagHasCaption);
        Flags(Lab08ChartModel.NotComputed(Small(s0: 0, gbm: true, incr: true), 0)).ShouldBe(
            StageLayout.BrownianFlagNoData | StageLayout.BrownianFlagStepZero | StageLayout.BrownianFlagGbmUndefined
            | StageLayout.BrownianFlagIncrements | StageLayout.BrownianFlagZeroInRange | StageLayout.BrownianFlagHasCaption);

        var (geometry, layout) = ModelOf(Small(s0: 0, gbm: true, incr: true), 20).Pack();
        var unpacked = Lab08ChartModel.Unpack(geometry, layout);
        (unpacked.IsGbmUndefined, unpacked.HasIncrements, unpacked.IsZeroInRange, unpacked.HasGbmTwins).ShouldBe((true, true, true, false));
    }

    [Fact]
    public void Pack_LastIndexIsTwentyThree()
    {
        var model = ModelOf(Small(gbm: true, incr: true), 20);

        var (_, layout) = model.Pack();

        StageLayout.LayoutLength.ShouldBe(24);
        layout.Length.ShouldBe(24);
        StageLayout.BrownianFlagsIndex.ShouldBe(23);
        layout[23].ShouldBe(StageLayout.BrownianFlagGbm | StageLayout.BrownianFlagIncrements);
        (StageLayout.BrownianPriceBelowIndex, StageLayout.BrownianPriceAboveIndex, StageLayout.BrownianIncrementBelowIndex, StageLayout.BrownianIncrementAboveIndex)
            .ShouldBe((19, 20, 21, 22));

        // The geometry header: the distribution's x range at [12] and [13], the grid from 14 (DEC-229).
        (StageLayout.BrownianDistributionXMinIndex, StageLayout.BrownianDistributionXMaxIndex, StageLayout.BrownianGeometryHeaderLength)
            .ShouldBe((12, 13, 14));
        var (geometry, _) = model.Pack();
        (geometry[12], geometry[13]).ShouldBe(Lab08Theory.For(Small(gbm: true, incr: true)).PriceRange);
    }

    [Fact]
    public void Compact_DrawsPathsBandAndMeanOnly()
    {
        var parameters = Small(steps: 20, paths: 250, gbm: true, incr: true);
        var full = ModelOf(parameters, 20);

        var model = ModelOf(parameters, 20, compact: true);

        model.IsCompact.ShouldBeTrue();
        model.DrawnPathCount.ShouldBe(full.DrawnPathCount);
        model.PathSum(5, 20).ShouldBe(full.PathSum(5, 20));
        model.BandHalfWidth(20).ShouldBe(full.BandHalfWidth(20));
        model.MeanAt(1).ShouldBe(full.MeanAt(1));
        (model.HasGbmTwins, model.HasIncrements, model.HasCounters, model.HasPriceCurve).ShouldBe((false, false, false, false));
        model.PriceBars.ShouldAllBe(bar => bar.Height == 0);
        (model.PriceBelow, model.PriceAbove).ShouldBe((0, 0));
        (model.PathsCaption(En.Lab, En.Lab08), model.DistributionCaption(En.Lab08), model.IncrementsCaption(En.Lab08), model.Caption(En.Lab)).ShouldBe((null, null, null, null));
        var (_, layout) = model.Pack();
        layout[StageLayout.BrownianSmallPlotHeightIndex].ShouldBe(0);
        layout[StageLayout.BrownianFlagsIndex].ShouldBe(0);
        (layout[StageLayout.BrownianPriceBelowIndex], layout[StageLayout.BrownianPriceAboveIndex]).ShouldBe((0, 0));
        Lab08ChartModel.NotComputed(parameters, 0, caption: false, compact: true).HasIncrements.ShouldBeFalse();
    }

    [Fact]
    public void Pack_ReusedBuffers_AllocateNothingPerFrame()
    {
        var parameters = Small(steps: 100, paths: 20, gbm: true, incr: true);
        var computation = Filled(parameters);
        var axes = Lab08ChartModel.AxesFor(parameters);
        var snapshots = new[] { 10, 35, 60, 85, 100 }.Select(computation.Run.Snapshot).ToArray();
        var model = Lab08ChartModel.Reusable();
        var (firstGeometry, firstLayout) = model.Update(snapshots[^1], parameters, computation, axes, Seed.Default).Pack();
        var firstLength = firstGeometry.Length;
        var allocated = Allocations.Minimum(() =>
        {
            var bytes = 0L;
            foreach (var snapshot in snapshots)
            {
                model.Update(snapshot, parameters, computation, axes, Seed.Default);
                var before = GC.GetAllocatedBytesForCurrentThread();
                model.Pack();
                bytes += GC.GetAllocatedBytesForCurrentThread() - before;
            }

            return bytes;
        });

        allocated.ShouldBe(0L);
        var (geometry, layout) = model.Update(snapshots[^1], parameters, computation, axes, Seed.Default).Pack();
        Unsafe.AreSame(ref MemoryMarshal.GetReference(layout), ref MemoryMarshal.GetReference(firstLayout)).ShouldBeTrue();
        Unsafe.AreSame(ref MemoryMarshal.GetReference(geometry), ref MemoryMarshal.GetReference(firstGeometry)).ShouldBeTrue();
        geometry.Length.ShouldBe(firstLength);
        var (expectedGeometry, expectedLayout) = Lab08ChartModel.From(snapshots[^1], parameters, computation).Pack();
        geometry.SequenceEqual(expectedGeometry).ShouldBeTrue();
        layout.SequenceEqual(expectedLayout).ShouldBeTrue();
    }

    // --------------------------------------------------------------------------------- end labels

    [Fact]
    public void TimeAxes_NonRoundHorizon_LabelTheEnd()
    {
        // Horizon 1.3: the last nice tick on each time axis is more than 5 % short of T (DS-20).
        var model = ModelOf(Small(horizon: 1.3, incr: true), 20);

        model.XLabelTicks()[0].ShouldBe(0, 1e-12);
        model.XLabelTicks()[^1].ShouldBe(1.3, 1e-12);
        model.MomentsXLabelTicks()[0].ShouldBe(0, 1e-12);
        model.MomentsXLabelTicks()[^1].ShouldBe(1.3, 1e-12);
        ModelOf(Small(horizon: 1.3), 20).MomentsXLabelTicks().ShouldBeEmpty();
    }

    [Fact]
    public void YLabelTicks_PathsAxis_HasBothEnds()
    {
        // [50, 150]: the grid ticks 60 .. 140 lie 10 from each end, more than 5 % away (DS-20).
        var model = ModelOf(Small(), 20);

        model.YTicks().ShouldBe([60, 80, 100, 120, 140]);
        model.YLabelTicks().Count.ShouldBe(7);
        model.YLabelTicks()[0].ShouldBe(model.YMin, 1e-9);
        model.YLabelTicks()[^1].ShouldBe(model.YMax, 1e-9);
        ChartTicks.EndLabel(model.YLabelTicks()[0], count: false).ShouldBe("50");
        ChartTicks.EndLabel(model.YLabelTicks()[^1], count: false).ShouldBe("150");
    }

    [Fact]
    public void DistributionXLabelTicks_EveryEndWithinFivePercentOfALabel()
    {
        foreach (var model in new[] { ModelOf(Small(), 20), ModelOf(Small(nu: 30, horizon: 3), 20), ModelOf(Small(), 20, new Lab08Axes(1, 50, 150, 33, 171)) })
        {
            var labels = model.DistributionXLabelTicks();
            var near = 0.05 * (model.DistributionXMax - model.DistributionXMin);
            (labels[0] - model.DistributionXMin).ShouldBeLessThanOrEqualTo(near);
            (model.DistributionXMax - labels[^1]).ShouldBeLessThanOrEqualTo(near);
        }

        // Held [33, 171]: ticks 40 .. 160, both ends added.
        ModelOf(Small(), 20, new Lab08Axes(1, 50, 150, 33, 171)).DistributionXLabelTicks().ShouldBe([33, 40, 60, 80, 100, 120, 140, 160, 171]);
    }

    [Fact]
    public void DensityLabelTicks_LabelZeroAndTheMaximum()
    {
        var model = ModelOf(Small(incr: true), 12);

        // The grid stays above 0 (the axis is the zero line); the labels add 0 and the top (DS-20).
        model.DistributionYTicks().ShouldAllBe(tick => tick > 0);
        model.DistributionYLabelTicks()[0].ShouldBe(0);
        (model.PriceYMax - model.DistributionYLabelTicks()[^1]).ShouldBeLessThanOrEqualTo(0.05 * model.PriceYMax);
        model.IncrementsYTicks().ShouldAllBe(tick => tick > 0);
        model.IncrementsYLabelTicks()[0].ShouldBe(0);
        (model.IncrementYMax - model.IncrementsYLabelTicks()[^1]).ShouldBeLessThanOrEqualTo(0.05 * model.IncrementYMax);
        ChartTicks.EndLabel(0, count: false).ShouldBe("0");
    }

    [Fact]
    public void MomentsYLabelTicks_HasBothEnds()
    {
        // [-0.1, 1.1]: grid ticks 0, 0.5, 1, each 0.1 from an end, more than 5 % of 1.2 away.
        var model = ModelOf(Small(incr: true), 20);

        model.MomentsYTicks().ShouldBe([0, 0.5, 1]);
        var labels = model.MomentsYLabelTicks();
        labels.Count.ShouldBe(5);
        labels[0].ShouldBe(-0.1, 1e-15);
        labels[^1].ShouldBe(1.1, 1e-15);
        ChartTicks.EndLabel(labels[0], count: false).ShouldBe("−0.1");
        ChartTicks.EndLabel(labels[^1], count: false).ShouldBe("1.1");
        ModelOf(Small(), 20).MomentsYLabelTicks().ShouldBeEmpty();
        ModelOf(Small(), 20).IncrementsYLabelTicks().ShouldBeEmpty();
    }

    [Fact]
    public void GridTicks_NeverIncludeAddedEnds()
    {
        var models = new[]
        {
            ModelOf(Small(incr: true), 20),
            ModelOf(Small(nu: -30, horizon: 3, incr: true), 7),
            Lab08ChartModel.NotComputed(Small(s0: 20, horizon: 5, incr: true), 9),
        };

        foreach (var model in models)
        {
            AssertGridIsLabelsWithoutAddedEnds(model.YTicks(), model.YLabelTicks());
            AssertGridIsLabelsWithoutAddedEnds(model.DistributionXTicks(), model.DistributionXLabelTicks());
            AssertGridIsLabelsWithoutAddedEnds(model.DistributionYTicks(), model.DistributionYLabelTicks());
            AssertGridIsLabelsWithoutAddedEnds(model.IncrementsYTicks(), model.IncrementsYLabelTicks());
            AssertGridIsLabelsWithoutAddedEnds(model.MomentsYTicks(), model.MomentsYLabelTicks());
        }

        var standard = models[0];
        standard.YTicks().ShouldNotContain(standard.YMin);
        standard.YTicks().ShouldNotContain(standard.YMax);
        standard.DistributionYTicks().ShouldNotContain(0);
    }

    [Fact]
    public void YLabelChars_IsWidestPathsOrDistributionLabelWithAddedEnds()
    {
        var model = ModelOf(Small(), 12);
        string Text(IReadOnlyList<double> grid, IReadOnlyList<double> labels, int i) =>
            grid.Contains(labels[i]) ? NumberFormat.Plain(labels[i]) : ChartTicks.EndLabel(labels[i], count: false);
        var expected = new[] { (model.YTicks(), model.YLabelTicks()), (model.DistributionYTicks(), model.DistributionYLabelTicks()) }
            .SelectMany(axis => Enumerable.Range(0, axis.Item2.Count).Select(i => Text(axis.Item1, axis.Item2, i).Length))
            .Max();

        Lab08StageSvg.YLabelChars(model).ShouldBe(expected);
        Lab08StageSvg.YLabelChars(model).ShouldBeGreaterThanOrEqualTo(ChartTicks.EndLabel(model.PriceYMax, count: false).Length);
    }

    // The label list is the grid list with at most an added first and an added last value.
    private static void AssertGridIsLabelsWithoutAddedEnds(IReadOnlyList<double> grid, IReadOnlyList<double> labels)
    {
        var start = grid.Contains(labels[0]) ? 0 : 1;
        var end = grid.Contains(labels[^1]) ? labels.Count : labels.Count - 1;
        labels.Skip(start).Take(end - start).ShouldBe(grid);
    }

    private static void ShouldBeTheChartOf(Lab08ChartModel actual, Lab08ChartModel expected)
    {
        (actual.PathCount, actual.Steps, actual.DrawnPathCount, actual.PointsPerPath)
            .ShouldBe((expected.PathCount, expected.Steps, expected.DrawnPathCount, expected.PointsPerPath));
        (actual.Progress, actual.Prefix, actual.TagKind).ShouldBe((expected.Progress, expected.Prefix, expected.TagKind));
        (actual.HasCaption, actual.NoData, actual.HasGbmTwins, actual.IsGbmUndefined, actual.HasIncrements, actual.IsZeroInRange, actual.IsStepZero)
            .ShouldBe((expected.HasCaption, expected.NoData, expected.HasGbmTwins, expected.IsGbmUndefined, expected.HasIncrements, expected.IsZeroInRange, expected.IsStepZero));
        actual.Axes.ShouldBe(expected.Axes);
        (actual.XMax, actual.YMin, actual.YMax, actual.DistributionXMin, actual.DistributionXMax)
            .ShouldBe((expected.XMax, expected.YMin, expected.YMax, expected.DistributionXMin, expected.DistributionXMax));
        (actual.InitialPrice, actual.Drift, actual.Volatility, actual.GbmVolatility, actual.GbmDrift, actual.Horizon)
            .ShouldBe((expected.InitialPrice, expected.Drift, expected.Volatility, expected.GbmVolatility, expected.GbmDrift, expected.Horizon));
        (actual.PriceYMax, actual.IncrementYMax).ShouldBe((expected.PriceYMax, expected.IncrementYMax));
        (actual.PriceBelow, actual.PriceAbove, actual.IncrementBelow, actual.IncrementAbove)
            .ShouldBe((expected.PriceBelow, expected.PriceAbove, expected.IncrementBelow, expected.IncrementAbove));
        (actual.PathsCaption(En.Lab, En.Lab08), actual.DistributionCaption(En.Lab08), actual.IncrementsCaption(En.Lab08))
            .ShouldBe((expected.PathsCaption(En.Lab, En.Lab08), expected.DistributionCaption(En.Lab08), expected.IncrementsCaption(En.Lab08)));
        actual.Grid.ShouldBe(expected.Grid);
        for (var j = 0; j < expected.DrawnPathCount; j++)
        {
            for (var i = 0; i < expected.PointsPerPath; i++)
            {
                actual.PathSum(j, i).ShouldBe(expected.PathSum(j, i));
            }
        }

        for (var i = 0; i < expected.PointsPerPath; i++)
        {
            actual.PathK(i).ShouldBe(expected.PathK(i));
            if (expected.HasIncrements)
            {
                actual.MomentMeanSum(i).ShouldBe(expected.MomentMeanSum(i));
                actual.MomentVarianceSum(i).ShouldBe(expected.MomentVarianceSum(i));
            }
        }

        for (var i = 0; i < expected.Grid.Count; i++)
        {
            actual.BandHalfWidth(i).ShouldBe(expected.BandHalfWidth(i));
        }

        actual.PriceBars.ShouldBe(expected.PriceBars);
        actual.PriceDensities.ShouldBe(expected.PriceDensities);
        actual.IncrementDensities.ShouldBe(expected.IncrementDensities);
    }

    // A Lab08Run behind the chart model's seam, counting the sums and moments read.
    internal sealed class RunComputation(Lab08Run run) : ILab08Computation
    {
        public Lab08Run Run { get; } = run;

        public int Reads { get; set; }

        public int MomentReads { get; set; }

        public bool Fail { get; set; }

        public int Ready => Run.Ready;

        public int Max => Run.Max;

        public void Retarget(Lab08Parameters parameters, Seed seed) => Run.Retarget(parameters, seed);

        public int Fill(int target, int maxItems) => Run.Fill(target, maxItems);

        public Lab08Snapshot Snapshot(int progress) => Run.Snapshot(progress);

        public Lab08Snapshot Provisional(int progress) => Run.Provisional(progress);

        public double Brownian(int path, int step)
        {
            if (Fail)
            {
                throw new InvalidOperationException("The held view read the run.");
            }

            Reads++;
            return Run.Brownian(path, step);
        }

        public Estimate BrownianMeanAt(int step)
        {
            if (Fail)
            {
                throw new InvalidOperationException("The held view read the run.");
            }

            MomentReads++;
            return Run.BrownianMeanAt(step);
        }

        public Estimate BrownianVarianceAt(int step) => Run.BrownianVarianceAt(step);
    }
}
