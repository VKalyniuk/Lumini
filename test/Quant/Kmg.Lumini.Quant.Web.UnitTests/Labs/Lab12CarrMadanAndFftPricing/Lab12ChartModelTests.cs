using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB12's chart model (spec Q-040, *The price chart*, *The error chart*, *The integrand chart*,
// *Stage module: layout v14 and the Fourier kind*, rule 3): the axes from the parameters only; the
// drawn nodes and their stride subset, the curve, the Monte Carlo marks, the error range and the
// floor, the integrand and its quadrature nodes, the captions, the flags and the packing into
// layout v14's kind 14. Snapshots come from real runs; a grid price that is not finite - a state
// no slider reaches - is assembled through the engine's internal constructors.
public class Lab12ChartModelTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private static readonly Seed OtherSeed = new(0x5eed_0001);

    private static Lab12Parameters Defaults() => Lab12Parameters.From(Lab12.Definition.Defaults());

    // The defaults at 1 000 paths: the test size of 08.
    private static Lab12Parameters Small => Defaults() with { Paths = 1_000 };

    private static Lab12Snapshot SnapshotOf(Lab12Parameters parameters, Seed? seed = null) =>
        new Lab12Run(parameters, seed ?? Seed.Default).Snapshot(parameters.Paths);

    private static Lab12ChartModel ModelOf(Lab12Parameters parameters, Seed? seed = null) =>
        Lab12ChartModel.From(SnapshotOf(parameters, seed), parameters);

    private static int Flags(Lab12ChartModel model) => model.Pack().Layout[StageLayout.FourierFlagsIndex];

    private static Lab12Snapshot Provisional(Lab12Parameters parameters, int ready)
    {
        var run = Lab12Run.Unfilled(parameters, Seed.Default);
        run.Fill(ready, int.MaxValue);
        return run.Provisional(parameters.Paths);
    }

    [Fact]
    public void Axes_StrikeWindowAndPriceMaxFromParameters()
    {
        // The strike window [0.5 S0, 2 S0] and 1.1 x the call price at its low end, the window's
        // largest analytic price (DEC-73).
        var defaults = Defaults();
        var axes = Lab12ChartModel.AxesFor(defaults);
        axes.StrikeMin.ShouldBe(50);
        axes.StrikeMax.ShouldBe(200);
        var price = BlackScholes.Price(OptionType.Call, 100, 50, 1, 0.03, 0.2);
        axes.PriceMax.ShouldBe(1.1 * price, 1e-12);
        axes.PriceMax.ShouldBe(1.1 * Lab12Theory.For(defaults).CallPrice(50));

        // The model values move them; the grid, the method choices, the paths and K* do not.
        var moved = Lab12ChartModel.AxesFor(defaults with { Spot = 200, Volatility = 0.6, Maturity = 3 });
        moved.StrikeMin.ShouldBe(100);
        moved.StrikeMax.ShouldBe(400);
        moved.PriceMax.ShouldBe(1.1 * BlackScholes.Price(OptionType.Call, 200, 100, 3, 0.03, 0.6), 1e-12);
        Lab12ChartModel.AxesFor(defaults with
        {
            Damping = 0.1,
            Quadrature = Lab12Quadrature.Trapezoid,
            Interpolation = Lab12Interpolation.Linear,
            Paths = 1_000,
            IntegrandMoneyness = 2,
        }).ShouldBe(axes);

        Should.Throw<ArgumentNullException>(() => Lab12ChartModel.AxesFor(null!));
        Should.Throw<ArgumentException>(() => Lab12ChartModel.AxesFor(defaults with { Spot = 5 }));
    }

    [Fact]
    public void Integrand_AxisIsElevenTenthsOfMinOfTruncationAndDecay()
    {
        // At the defaults the decay point (about 30) lies inside the truncation N eta = 1 024.
        var defaults = Defaults();
        var decay = Lab12Theory.For(defaults).DecayPoint;
        decay.ShouldBeLessThan(4_096 * 0.25);
        Lab12ChartModel.AxesFor(defaults).IntegrandXMax.ShouldBe(1.1 * decay, 1e-12);

        // A coarse grid truncates first: N eta = 64 x 0.01 = 0.64.
        var coarse = defaults with { GridExponent = 6, FrequencyStep = 0.01 };
        Lab12ChartModel.AxesFor(coarse).IntegrandXMax.ShouldBe(1.1 * 64 * 0.01, 1e-12);

        // At sigma = 0 the decay point is infinite and the axis stays finite at 1.1 N eta.
        var flat = defaults with { Volatility = 0 };
        double.IsPositiveInfinity(Lab12Theory.For(flat).DecayPoint).ShouldBeTrue();
        Lab12ChartModel.AxesFor(flat).IntegrandXMax.ShouldBe(1.1 * 4_096 * 0.25, 1e-9);
    }

    [Fact]
    public void Update_HeldAxesWiderThanWindow_SamplesTheCurrentWindowWithoutThrowing()
    {
        // A model drag from S0 = 200 down to 100 holds the axes [100, 400]: the strikes are the
        // current window [50, 200], drawn in the held axes; the nodes left of the axis are clipped,
        // never counted.
        var held = Lab12ChartModel.AxesFor(Small with { Spot = 200 });
        var model = Lab12ChartModel.Reusable().Update(SnapshotOf(Small), Small, held);

        (model.StrikeMin, model.StrikeMax, model.PriceMax).ShouldBe((100.0, 400.0, held.PriceMax));
        model.CurveStrike(0).ShouldBe(50);
        model.CurveStrike(Lab12ChartModel.CurvePointCount - 1).ShouldBe(200);
        model.IntegrandStrike.ShouldBe(100);
        for (var d = 0; d < model.DrawnNodeCount; d++)
        {
            model.NodeStrike(d).ShouldBeInRange(50, 200);
            if (model.NodeStrike(d) < 100)
            {
                model.NodeMark(model.NodeStrike(d), model.NodePrice(d)).ShouldBe(Lab12NodeMark.None);
            }
        }

        model.NodesOffChart.ShouldBe(0);
        model.Pack().Geometry.ToArray().ShouldAllBe(v => !double.IsInfinity(v));

        // Held axes narrower than the window (a drag from S0 = 50 up to 100) sample the window too.
        var narrow = Lab12ChartModel.AxesFor(Small with { Spot = 50 });
        var drawn = Lab12ChartModel.From(SnapshotOf(Small), Small, narrow);
        (drawn.StrikeMin, drawn.StrikeMax).ShouldBe((25.0, 100.0));
        drawn.CurveStrike(Lab12ChartModel.CurvePointCount - 1).ShouldBe(200);
        drawn.IntegrandXMax.ShouldBe(narrow.IntegrandXMax);
    }

    [Fact]
    public void Nodes_AllWhenAtMost241_ElseStrideSubsetThroughTheMoney()
    {
        // The defaults: about 226 nodes in the window, every one drawn.
        var snapshot = SnapshotOf(Small);
        var strip = snapshot.Strip;
        var model = Lab12ChartModel.From(snapshot, Small);
        var window = strip.LastWindowNode - strip.FirstWindowNode + 1;
        window.ShouldBeLessThanOrEqualTo(241);
        (model.DrawnNodeCount, model.WindowNodeCount, model.NodesThinned).ShouldBe((window, window, false));
        for (var d = 0; d < window; d++)
        {
            var u = strip.FirstWindowNode + d;
            strip.TryNodePrice(u, out var price).ShouldBeTrue();
            model.NodeStrike(d).ShouldBe(strip.Strike(u));
            model.NodePrice(d).ShouldBe(price);
            model.NodeError(d).ShouldBe(Math.Abs(price - snapshot.Theory.CallPrice(strip.Strike(u))));
        }

        // n 13: about 451 nodes, every second one drawn through node N/2 (DEC-150's stride).
        var fine = Small with { GridExponent = 13 };
        var fineStrip = Lab12Strip.For(fine);
        var thinned = ModelOf(fine);
        var fineWindow = fineStrip.LastWindowNode - fineStrip.FirstWindowNode + 1;
        fineWindow.ShouldBeGreaterThan(241);
        thinned.WindowNodeCount.ShouldBe(fineWindow);
        thinned.NodesThinned.ShouldBeTrue();
        (Flags(thinned) & StageLayout.FourierFlagNodesThinned).ShouldBe(StageLayout.FourierFlagNodesThinned);
        var stride = (fineWindow + 240) / 241;
        stride.ShouldBe(2);
        var middle = fineStrip.Count / 2;
        var nodes = Enumerable.Range(fineStrip.FirstWindowNode, fineWindow).Where(u => (u - middle) % stride == 0).ToArray();
        nodes.ShouldContain(middle);
        thinned.DrawnNodeCount.ShouldBe(nodes.Length);
        for (var d = 0; d < nodes.Length; d++)
        {
            thinned.NodeStrike(d).ShouldBe(fineStrip.Strike(nodes[d]));
        }
    }

    [Fact]
    public void Nodes_StrideSubsetNeverExceeds241()
    {
        foreach (var exponent in new[] { 12, 14, 16 })
        {
            foreach (var eta in new[] { 0.01, 0.1, 0.25, 0.5, 1 })
            {
                var parameters = Small with { GridExponent = exponent, FrequencyStep = eta };
                var strip = Lab12Strip.For(parameters);
                var model = Lab12ChartModel.NotComputed(parameters);
                var window = strip.LastWindowNode - strip.FirstWindowNode + 1;
                var stride = window <= 241 ? 1 : (window + 240) / 241;
                var expected = Enumerable.Range(strip.FirstWindowNode, window).Count(u => (u - (strip.Count / 2)) % stride == 0);

                model.DrawnNodeCount.ShouldBeLessThanOrEqualTo(241, $"n {exponent}, eta {eta}");
                model.DrawnNodeCount.ShouldBe(expected, $"n {exponent}, eta {eta}");
                model.Pack().Layout[StageLayout.FourierDrawnNodeCountIndex].ShouldBe(expected);
            }
        }
    }

    [Fact]
    public void Nodes_OffChart_AreCountedAndFlagged()
    {
        // A coarse frequency step (try-coarse-frequency) and weak damping price nodes far off.
        foreach (var parameters in new[] { Small with { FrequencyStep = 1 }, Small with { Damping = 0.1 } })
        {
            var model = ModelOf(parameters);
            var off = Enumerable.Range(0, model.DrawnNodeCount)
                .Where(d => model.NodeMark(model.NodeStrike(d), model.NodePrice(d)) is Lab12NodeMark.Above or Lab12NodeMark.Below)
                .ToArray();
            var expected = Enumerable.Range(0, model.DrawnNodeCount)
                .Count(d => model.NodePrice(d) > model.PriceMax || model.NodePrice(d) < -1e-3 * model.PriceMax);

            off.Length.ShouldBeGreaterThan(0);
            model.NodesOffChart.ShouldBe(expected);
            off.Length.ShouldBe(expected);
            model.Pack().Layout[StageLayout.FourierNodesOffChartIndex].ShouldBe(expected);
            model.Caption(En.Lab, En.Lab12)!.ShouldContain(En.Lab12.OffChartCaption(expected));
        }

        // The defaults have none, and no off-chart caption.
        var defaults = ModelOf(Small);
        defaults.NodesOffChart.ShouldBe(0);
        defaults.Caption(En.Lab, En.Lab12).ShouldBeNull();
    }

    [Fact]
    public void Nodes_RoundingNegativeNearZero_AreDrawnAtZeroNotCounted()
    {
        // At sigma = 0 the far out-of-the-money nodes price a little below 0.
        var model = ModelOf(Small with { Volatility = 0 });
        var nearZero = Enumerable.Range(0, model.DrawnNodeCount)
            .Where(d => model.NodePrice(d) < 0 && model.NodePrice(d) >= -1e-3 * model.PriceMax)
            .ToArray();

        nearZero.Length.ShouldBeGreaterThan(0);
        foreach (var d in nearZero)
        {
            model.NodeMark(model.NodeStrike(d), model.NodePrice(d)).ShouldBe(Lab12NodeMark.Dot);
            Lab12ChartModel.NodeDotPrice(model.NodePrice(d)).ShouldBe(0);
            model.PriceViewY(Lab12ChartModel.NodeDotPrice(model.NodePrice(d))).ShouldBe(Lab12ChartModel.ViewBoxHeight);
        }

        model.NodesOffChart.ShouldBe(0);
        model.Caption(En.Lab, En.Lab12).ShouldBeNull();
    }

    [Fact]
    public void Curve_IsAnalyticAndInterpolatedErrorAt241Strikes()
    {
        foreach (var interpolation in new[] { Lab12Interpolation.Cubic, Lab12Interpolation.Linear })
        {
            var parameters = Small with { Interpolation = interpolation };
            var snapshot = SnapshotOf(parameters);
            var model = Lab12ChartModel.From(snapshot, parameters);

            model.Pack().Layout[StageLayout.FourierCurvePointCountIndex].ShouldBe(241);
            for (var a = 0; a < 241; a++)
            {
                var strike = model.CurveStrike(a);
                strike.ShouldBe(50 + (150.0 * a / 240), 1e-12);
                var analytic = snapshot.Theory.CallPrice(strike);
                model.CurvePrice(a).ShouldBe(analytic);

                // The interpolated error is the strip's PriceAt against the formula, bit for bit.
                model.CurveError(a).ShouldBe(Math.Abs(snapshot.Strip.PriceAt(strike).Value - analytic));
            }

            model.CurveStrike(0).ShouldBe(50);
            model.CurveStrike(240).ShouldBe(200);
        }
    }

    [Fact]
    public void Curve_UndefinedInterpolation_IsAGap()
    {
        // Node N/2 without a price: the strikes whose stencil uses it have no interpolated error
        // (NaN, a gap in the line); the node has neither price nor error; the analytic curve stays.
        var complete = SnapshotOf(Small);
        var snapshot = WithoutPrice(Small, complete, complete.Strip.Count / 2);
        var model = Lab12ChartModel.From(snapshot, Small);
        var gaps = 0;
        for (var a = 0; a < 241; a++)
        {
            var interpolated = snapshot.Strip.PriceAt(model.CurveStrike(a));
            double.IsNaN(model.CurveError(a)).ShouldBe(!interpolated.IsDefined);
            double.IsFinite(model.CurvePrice(a)).ShouldBeTrue();
            gaps += interpolated.IsDefined ? 0 : 1;
        }

        gaps.ShouldBeGreaterThan(0);
        gaps.ShouldBeLessThan(241);
        var middle = (snapshot.Strip.Count / 2) - snapshot.Strip.FirstWindowNode;
        double.IsNaN(model.NodePrice(middle)).ShouldBeTrue();
        double.IsNaN(model.NodeError(middle)).ShouldBeTrue();
        model.NodeMark(model.NodeStrike(middle), model.NodePrice(middle)).ShouldBe(Lab12NodeMark.None);
    }

    [Fact]
    public void MonteCarlo_SevenMarksWithHalfWidthsAndStandardErrors_NoneUnderNoData()
    {
        var snapshot = SnapshotOf(Small);
        var model = Lab12ChartModel.From(snapshot, Small);
        var strikes = snapshot.Theory.McStrikes;

        model.McCount.ShouldBe(7);
        model.Pack().Layout[StageLayout.FourierMcCountIndex].ShouldBe(7);
        for (var m = 0; m < 7; m++)
        {
            model.McStrike(m).ShouldBe(strikes[m]);
            model.McPrice(m).ShouldBe(snapshot.McPrices[m].Value);
            model.McStandardError(m).ShouldBe(snapshot.McStandardErrors[m].Value);
            model.McHalfWidth(m).ShouldBe(1.96 * snapshot.McStandardErrors[m].Value);
        }

        // One path has a price and no standard error; none has neither.
        var run = new Lab12Run(Small, Seed.Default);
        var one = Lab12ChartModel.From(run.Snapshot(1), Small);
        double.IsFinite(one.McPrice(0)).ShouldBeTrue();
        double.IsNaN(one.McStandardError(0)).ShouldBeTrue();
        double.IsNaN(one.McHalfWidth(0)).ShouldBeTrue();
        var none = Lab12ChartModel.From(run.Snapshot(0), Small);
        Enumerable.Range(0, 7).ShouldAllBe(m => double.IsNaN(none.McPrice(m)));

        // NoData: no marks.
        var notComputed = Lab12ChartModel.NotComputed(Small);
        notComputed.McCount.ShouldBe(0);
        notComputed.Pack().Layout[StageLayout.FourierMcCountIndex].ShouldBe(0);
        Should.Throw<ArgumentOutOfRangeException>(() => notComputed.McPrice(0));
    }

    [Fact]
    public void MonteCarlo_Provisional_SetsFlag()
    {
        var provisional = Lab12ChartModel.From(Provisional(Small, 300), Small);

        (provisional.Progress, provisional.Prefix, provisional.IsProvisional).ShouldBe((1_000, 300, true));
        provisional.TagKind.ShouldBe(StageTagKind.Provisional);
        (Flags(provisional) & StageLayout.FourierFlagProvisional).ShouldBe(StageLayout.FourierFlagProvisional);
        provisional.Pack().Layout[StageLayout.PrefixIndex].ShouldBe(300);

        // A complete snapshot and the NoData model are final.
        (Flags(ModelOf(Small)) & StageLayout.FourierFlagProvisional).ShouldBe(0);
        (Flags(Lab12ChartModel.NotComputed(Small)) & StageLayout.FourierFlagProvisional).ShouldBe(0);
        Lab12ChartModel.NotComputed(Small).TagKind.ShouldBe(StageTagKind.None);
    }

    [Fact]
    public void Errors_LogRangeFromFloorToDecadeAboveLargest()
    {
        foreach (var parameters in new[] { Small, Small with { Quadrature = Lab12Quadrature.Trapezoid }, Small with { GridExponent = 6 } })
        {
            // Without Monte Carlo: the largest node or interpolated error.
            var model = Lab12ChartModel.NotComputed(parameters);
            var largest = Enumerable.Range(0, model.DrawnNodeCount).Select(model.NodeError)
                .Concat(Enumerable.Range(0, 241).Select(model.CurveError))
                .Where(double.IsFinite)
                .Max();

            model.ErrorYMin.ShouldBe(1e-12);
            model.ErrorYMax.ShouldBe(Math.Pow(10, Math.Ceiling(Math.Log10(largest))));
            model.ErrorYMax.ShouldBeGreaterThanOrEqualTo(largest);
            (model.ErrorYMax / 10).ShouldBeLessThan(largest);
            model.ErrorTicks().Count.ShouldBe((int)Math.Round(Math.Log10(model.ErrorYMax)) + 13);
            model.ErrorTicks()[0].ShouldBe(1e-12, 1e-24);
            model.ErrorTicks()[^1].ShouldBe(model.ErrorYMax);
        }

        // With Monte Carlo the standard errors count too: about 0.65 at 1 000 paths reaches 1.
        var withMonteCarlo = ModelOf(Small);
        var se = Enumerable.Range(0, 7).Select(withMonteCarlo.McStandardError).Max();
        se.ShouldBeInRange(0.1, 1);
        withMonteCarlo.ErrorYMax.ShouldBe(1);
        Lab12ChartModel.NotComputed(Small).ErrorYMax.ShouldBeLessThan(1e-3);
    }

    [Fact]
    public void Errors_MonteCarloIsStandardErrorNotHalfWidth()
    {
        var model = ModelOf(Small);
        var packed = model.Pack();
        var at = packed.Layout[StageLayout.FourierMcOffsetIndex];
        for (var m = 0; m < 7; m++)
        {
            var se = model.McStandardError(m);
            se.ShouldBeGreaterThan(0);
            packed.Geometry[at + (4 * m) + 3].ShouldBe(se);
            packed.Geometry[at + (4 * m) + 2].ShouldBe(1.96 * se);
            model.McHalfWidth(m).ShouldNotBe(se);
        }
    }

    [Fact]
    public void Errors_AtOrBelowFloor_CountedForCaptionWithSingular()
    {
        // The trapezoid rule prices the grid within 1e-12 of the formula: every drawn error is on
        // the floor and counted.
        var model = Lab12ChartModel.NotComputed(Small with { Quadrature = Lab12Quadrature.Trapezoid });
        var onFloor = Enumerable.Range(0, model.DrawnNodeCount).Count(d => model.NodeError(d) <= 1e-12);

        onFloor.ShouldBeGreaterThan(1);
        model.ErrorsBelowFloor.ShouldBe(onFloor);
        model.Pack().Layout[StageLayout.FourierErrorsBelowFloorIndex].ShouldBe(onFloor);
        model.FloorCaption(En.Lab12).ShouldBe($"{onFloor} grid errors below 10⁻¹² drawn at 10⁻¹²");
        for (var d = 0; d < model.DrawnNodeCount; d++)
        {
            if (model.NodeError(d) <= 1e-12)
            {
                model.ErrorViewY(model.NodeError(d)).ShouldBe(Lab12ChartModel.SmallPlotViewBoxHeight);
            }
        }

        // The defaults have none, so no caption; one reads singular.
        var defaults = ModelOf(Small);
        defaults.ErrorsBelowFloor.ShouldBe(0);
        defaults.FloorCaption(En.Lab12).ShouldBeNull();
        var packed = model.Pack();
        var layout = packed.Layout.ToArray();
        layout[StageLayout.FourierErrorsBelowFloorIndex] = 1;
        Lab12ChartModel.Unpack(packed.Geometry.ToArray(), layout).FloorCaption(En.Lab12).ShouldBe("1 grid error below 10⁻¹² drawn at 10⁻¹²");
    }

    [Fact]
    public void Integrand_YRangeIncludesZeroWithHeadroom()
    {
        foreach (var parameters in new[] { Small, Small with { IntegrandMoneyness = 2 }, Small with { GridExponent = 6 } })
        {
            var snapshot = SnapshotOf(parameters);
            var model = Lab12ChartModel.From(snapshot, parameters);
            var values = Enumerable.Range(0, 481).Select(model.Integrand)
                .Concat(Enumerable.Range(0, model.QuadratureNodeCount).Select(model.Quadrature))
                .ToArray();
            for (var i = 0; i < 481; i++)
            {
                model.IntegrandV(i).ShouldBe(i * model.IntegrandXMax / 480);
                model.Integrand(i).ShouldBe(snapshot.Strip.IntegrandAt(model.IntegrandV(i), model.IntegrandStrike));
            }

            model.IntegrandYMin.ShouldBe(1.1 * Math.Min(0, values.Min()));
            model.IntegrandYMax.ShouldBe(1.1 * Math.Max(0, values.Max()));
            model.IntegrandYMin.ShouldBeLessThanOrEqualTo(0);
            model.IntegrandYMax.ShouldBeGreaterThan(0);
        }
    }

    [Fact]
    public void Integrand_QuadratureNodesOnlyWhenAtMost400()
    {
        // The defaults: v_j = j 0.25 inside [0, 1.1 x 30.3]: 134 nodes.
        var snapshot = SnapshotOf(Small);
        var model = Lab12ChartModel.From(snapshot, Small);
        var inside = (int)Math.Floor(model.IntegrandXMax / 0.25) + 1;
        model.QuadratureNodeCount.ShouldBe(inside);
        inside.ShouldBeLessThanOrEqualTo(400);
        for (var j = 0; j < inside; j++)
        {
            model.Quadrature(j).ShouldBe(snapshot.Strip.IntegrandAt(j * 0.25, model.IntegrandStrike));
        }

        // A fine step puts more than 400 inside the axis: none drawn.
        var fine = Lab12ChartModel.NotComputed(Small with { FrequencyStep = 0.01 });
        fine.QuadratureNodeCount.ShouldBe(0);
        var packed = fine.Pack();
        packed.Layout[StageLayout.FourierQuadratureNodeCountIndex].ShouldBe(0);
        packed.Geometry.Length.ShouldBe(packed.Layout[StageLayout.FourierQuadratureOffsetIndex]);

        // A coarse grid's axis reaches past its last node: only the grid's N nodes.
        var coarse = Lab12ChartModel.NotComputed(Small with { GridExponent = 6 });
        (coarse.IntegrandXMax / 0.25).ShouldBeGreaterThan(64);
        coarse.QuadratureNodeCount.ShouldBe(64);
    }

    [Fact]
    public void Integrand_TruncationBeyondAxis_SetsFlag()
    {
        // The defaults truncate at N eta = 1 024, far past the axis (about 33): the end label.
        var defaults = ModelOf(Small);
        defaults.TruncationPoint.ShouldBe(1_024);
        defaults.TruncationBeyondAxis.ShouldBeTrue();
        (Flags(defaults) & StageLayout.FourierFlagTruncationBeyondAxis).ShouldBe(StageLayout.FourierFlagTruncationBeyondAxis);

        // A coarse grid truncates at 16, inside its axis (1.1 x 16): the line.
        var coarse = ModelOf(Small with { GridExponent = 6 });
        coarse.TruncationPoint.ShouldBe(16);
        coarse.TruncationBeyondAxis.ShouldBeFalse();
        (Flags(coarse) & StageLayout.FourierFlagTruncationBeyondAxis).ShouldBe(0);
    }

    [Fact]
    public void KStar_IsPackedInGeometry()
    {
        var parameters = Small with { IntegrandMoneyness = 1.37 };
        var model = ModelOf(parameters);
        var geometry = model.Pack().Geometry;

        model.IntegrandStrike.ShouldBe(137);
        geometry[StageLayout.FourierIntegrandStrikeIndex].ShouldBe(137);
        model.IntegrandStrike.ShouldBe(En.Lab12.IntegrandStrike(parameters));
        geometry[StageLayout.FourierSpotIndex].ShouldBe(100);
        model.Integrand(0).ShouldBe(SnapshotOf(parameters).Strip.IntegrandAt(0, 137));
    }

    [Fact]
    public void Pack_GridExponentAndFrequencyStepInLayout()
    {
        foreach (var (exponent, eta) in new[] { (12, 0.25), (9, 0.6), (6, 1.0) })
        {
            var packed = Lab12ChartModel.NotComputed(Small with { GridExponent = exponent, FrequencyStep = eta }).Pack();

            packed.Layout[StageLayout.FourierGridExponentIndex].ShouldBe(exponent);
            packed.Geometry[StageLayout.FourierFrequencyStepIndex].ShouldBe(eta);
            packed.Geometry[StageLayout.FourierTruncationPointIndex].ShouldBe((1 << exponent) * eta);
            packed.Geometry[StageLayout.FourierErrorFloorIndex].ShouldBe(1e-12);
        }
    }

    [Fact]
    public void SeedChange_ChangesOnlyMonteCarloEntries()
    {
        var first = ModelOf(Small).Pack();
        var geometry = first.Geometry.ToArray();
        var layout = first.Layout.ToArray();
        var packed = ModelOf(Small, OtherSeed).Pack();
        var other = packed.Geometry.ToArray();
        var at = layout[StageLayout.FourierMcOffsetIndex];

        packed.Layout.ToArray().ShouldBe(layout);
        other.Length.ShouldBe(geometry.Length);
        var changed = Enumerable.Range(0, geometry.Length).Where(i => geometry[i] != other[i]).ToArray();
        changed.ShouldNotBeEmpty();
        changed.ShouldAllBe(i => i >= at && i < at + 28 && (i - at) % 4 != 0);
    }

    [Fact]
    public void Caption_JoinsWithMiddleDot()
    {
        // A coarse frequency step at n 12: more than 241 nodes in the window and nodes off the chart.
        var parameters = Small with { FrequencyStep = 1 };
        var model = ModelOf(parameters);
        model.NodesThinned.ShouldBeTrue();
        model.NodesOffChart.ShouldBeGreaterThan(0);
        var thinned = En.Lab12.NodeSubsetCaption(model.DrawnNodeCount, model.WindowNodeCount);
        var off = En.Lab12.OffChartCaption(model.NodesOffChart);

        // DEC-377: the caption names the nodes actually drawn - the stride 4 does not divide the 903
        // window nodes evenly - as the canvas fills it from layout [2], not 241.
        thinned.ShouldBe("Showing 225 of 903 grid nodes");
        Lab12ChartModel.DrawnNodeCountOf(Lab12Strip.For(parameters)).ShouldBe(model.DrawnNodeCount);

        model.Caption(En.Lab, En.Lab12).ShouldBe(thinned + " · " + off);
        Lab12ChartModel.NotComputed(parameters).Caption(En.Lab, En.Lab12).ShouldBe(thinned + " · " + off + " · " + En.Lab.AboveLevelCaption);
        Lab12ChartModel.NotComputed(Small).Caption(En.Lab, En.Lab12).ShouldBe(En.Lab.AboveLevelCaption);
        ModelOf(Small).Caption(En.Lab, En.Lab12).ShouldBeNull();
    }

    [Fact]
    public void NotComputed_HasNoMonteCarlo()
    {
        var model = Lab12ChartModel.NotComputed(Small);
        var full = ModelOf(Small);
        var layout = model.Pack().Layout.ToArray();

        model.NoData.ShouldBeTrue();
        model.HasCaption.ShouldBeTrue();
        model.McCount.ShouldBe(0);
        (model.Progress, model.Prefix, model.TagKind).ShouldBe((1_000, 1_000, StageTagKind.None));
        layout[StageLayout.FourierMcCountIndex].ShouldBe(0);
        layout[StageLayout.FourierFlagsIndex].ShouldBe(
            StageLayout.FourierFlagNoData | StageLayout.FourierFlagHasCaption | StageLayout.FourierFlagTruncationBeyondAxis);
        layout[StageLayout.FourierIntegrandOffsetIndex].ShouldBe(layout[StageLayout.FourierMcOffsetIndex]);

        // The strip, the curve, the errors and the integrand are deterministic: as with Monte Carlo.
        model.DrawnNodeCount.ShouldBe(full.DrawnNodeCount);
        Enumerable.Range(0, model.DrawnNodeCount).ShouldAllBe(d => model.NodePrice(d) == full.NodePrice(d) && model.NodeError(d) == full.NodeError(d));
        Enumerable.Range(0, 241).ShouldAllBe(a => model.CurvePrice(a) == full.CurvePrice(a) && model.CurveError(a).Equals(full.CurveError(a)));
        Enumerable.Range(0, 481).ShouldAllBe(i => model.Integrand(i) == full.Integrand(i));
    }

    [Fact]
    public void Compact_DrawsCurveAndNodesOnly()
    {
        var full = ModelOf(Small);
        var compact = Lab12ChartModel.From(SnapshotOf(Small), Small, compact: true);
        var packed = compact.Pack();

        compact.IsCompact.ShouldBeTrue();
        full.IsCompact.ShouldBeFalse();
        compact.SmallPlotHeight.ShouldBe(0);
        packed.Layout[StageLayout.FourierSmallPlotHeightIndex].ShouldBe(0);
        full.Pack().Layout[StageLayout.FourierSmallPlotHeightIndex].ShouldBe(400);
        compact.DrawnNodeCount.ShouldBe(full.DrawnNodeCount);
        Enumerable.Range(0, compact.DrawnNodeCount).ShouldAllBe(d => compact.NodePrice(d) == full.NodePrice(d));
        Enumerable.Range(0, 241).ShouldAllBe(a => compact.CurvePrice(a) == full.CurvePrice(a));
        Lab12ChartModel.Unpack(packed.Geometry.ToArray(), packed.Layout.ToArray()).IsCompact.ShouldBeTrue();
        Lab12ChartModel.NotComputed(Small, compact: true).SmallPlotHeight.ShouldBe(0);
    }

    [Fact]
    public void Integrand_HeldAxes_CurveAndQuadratureShareTheVScale()
    {
        // A model drag's frame: the integrand sampled over the held axis, wider than the current
        // one, at the same frequencies the quadrature dots sit on (review D2).
        var held = Lab12ChartModel.AxesFor(Small);
        var current = Small with { Volatility = 0.7 };
        var model = Lab12ChartModel.From(SnapshotOf(current), current, held);
        var strip = SnapshotOf(current).Strip;
        model.IntegrandXMax.ShouldBe(held.IntegrandXMax);
        Lab12ChartModel.AxesFor(current).IntegrandXMax.ShouldBeLessThan(held.IntegrandXMax / 2);
        for (var i = 0; i < Lab12ChartModel.IntegrandPointCount; i++)
        {
            model.Integrand(i).ShouldBe(strip.IntegrandAt(model.IntegrandV(i), model.IntegrandStrike));
        }

        model.QuadratureNodeCount.ShouldBe((int)Math.Floor(held.IntegrandXMax / strip.Eta) + 1);

        // The module's morph moves the integrand by frequency, not by index: the two frames sample
        // their own [0, IntegrandXMax], so an index lerp stretches the curve against the dots.
        var fourier = Module("lab-stage/kinds/fourier.js");
        fourier.ShouldNotContain("block(L.IntegrandOffsetIndex, FourierIntegrandPointCount);");
        fourier.ShouldContain("const a = integrandAt(from, v);");
        fourier.ShouldContain("const b = integrandAt(to, v);");
    }

    [Fact]
    public void Svg_ProjectsAsTheModule()
    {
        // The projection the SVG stand-in shares is the module's (core.js clampedMap, clampView;
        // fourier.js drawError's log map with the floor), in viewBox units 800 wide.
        var model = ModelOf(Small);
        var (xMin, xMax, yMax) = (model.StrikeMin, model.StrikeMax, model.PriceMax);
        foreach (var strike in new[] { 50.0, 73.5, 100, 200 })
        {
            model.PriceViewX(strike).ShouldBe((strike - xMin) / (xMax - xMin) * 800);
        }

        foreach (var price in new[] { 0.0, 3.3, yMax })
        {
            model.PriceViewY(price).ShouldBe(400 - ((price - 0) / (yMax - 0) * 400));
        }

        model.PriceViewX(1e12).ShouldBe(800 + 1e5);
        model.PriceViewY(-1e12).ShouldBe(400 + 1e5);
        model.PriceViewY(1e12).ShouldBe(-1e5);

        var logMin = Math.Log10(model.ErrorYMin);
        var logSpan = Math.Log10(model.ErrorYMax) - logMin;
        foreach (var error in new[] { 3e-7, 0.02, model.ErrorYMax })
        {
            model.ErrorViewY(error).ShouldBe(400 - ((Math.Log10(error) - logMin) / logSpan * 400));
        }

        model.ErrorViewY(0).ShouldBe(400);
        model.ErrorViewY(1e-15).ShouldBe(400);
        model.ErrorViewY(model.ErrorYMax).ShouldBe(0, 1e-9);
        model.IntegrandViewX(model.IntegrandXMax / 2).ShouldBe(400);
        model.IntegrandViewY(0).ShouldBe(400 - ((0 - model.IntegrandYMin) / (model.IntegrandYMax - model.IntegrandYMin) * 400));

        // The node marks, as drawPrice sorts them.
        model.NodeMark(100, yMax * 1.01).ShouldBe(Lab12NodeMark.Above);
        model.NodeMark(100, -2e-3 * yMax).ShouldBe(Lab12NodeMark.Below);
        model.NodeMark(100, -0.5e-3 * yMax).ShouldBe(Lab12NodeMark.Dot);
        model.NodeMark(100, yMax).ShouldBe(Lab12NodeMark.Dot);
        model.NodeMark(250, 1).ShouldBe(Lab12NodeMark.None);
        model.NodeMark(100, double.NaN).ShouldBe(Lab12NodeMark.None);

        // The decade labels as decadeLabel writes them: powers of ten, 1 and 10 plainly.
        Lab12ChartModel.DecadeLabel(1e-12).ShouldBe("10⁻¹²");
        Lab12ChartModel.DecadeLabel(0.1).ShouldBe("10⁻¹");
        Lab12ChartModel.DecadeLabel(1).ShouldBe("1");
        Lab12ChartModel.DecadeLabel(10).ShouldBe("10");
        Lab12ChartModel.DecadeLabel(1_000).ShouldBe("10³");
        Lab12ChartModel.Decades(1e-12, 1e-6).Count.ShouldBe(7);
        Lab12ChartModel.Decades(0, 1).ShouldBeEmpty();

        // The module's constants are the model's.
        var fourier = Module("lab-stage/kinds/fourier.js");
        fourier.ShouldContain("const OffChartShare = 1e-3;");
        fourier.ShouldContain($"const SmallPlotMinRem = {Lab12ChartModel.SmallPlotMinRem};");
        fourier.ShouldContain("const SuperscriptMinus = \"\\u207B\";");
        Module("lab-stage/core.js").ShouldContain("const MaxOverflow = 1e5;");
    }

    [Fact]
    public void Pack_RoundTripsThroughLayoutV14KindFourier()
    {
        var models = new List<Lab12ChartModel>
        {
            ModelOf(Small),
            ModelOf(Small with { GridExponent = 13 }),
            ModelOf(Small with { FrequencyStep = 1 }),
            Lab12ChartModel.From(Provisional(Small, 300), Small),
            Lab12ChartModel.NotComputed(Small with { GridExponent = 6 }),
            Lab12ChartModel.From(SnapshotOf(Small), Small, compact: true),
            Lab12ChartModel.Reusable().Update(SnapshotOf(Small), Small, Lab12ChartModel.AxesFor(Small))
                .Update(Provisional(Small, 200), Small, Lab12ChartModel.AxesFor(Small with { Spot = 120 })).Copy(),
        };

        foreach (var model in models)
        {
            var packed = model.Pack();
            var layout = packed.Layout.ToArray();
            var geometry = packed.Geometry.ToArray();
            var nodes = StageLayout.FourierGeometryHeaderLength;
            layout[StageLayout.VersionIndex].ShouldBe(18);
            layout[StageLayout.KindIndex].ShouldBe(StageLayout.KindFourier);
            layout[StageLayout.FourierNodesOffsetIndex].ShouldBe(nodes);
            layout[StageLayout.FourierCurveOffsetIndex].ShouldBe(nodes + (3 * model.DrawnNodeCount));
            layout[StageLayout.FourierMcOffsetIndex].ShouldBe(layout[StageLayout.FourierCurveOffsetIndex] + (3 * 241));
            layout[StageLayout.FourierIntegrandOffsetIndex].ShouldBe(layout[StageLayout.FourierMcOffsetIndex] + (4 * model.McCount));
            layout[StageLayout.FourierQuadratureOffsetIndex].ShouldBe(layout[StageLayout.FourierIntegrandOffsetIndex] + 481);
            geometry.Length.ShouldBe(layout[StageLayout.FourierQuadratureOffsetIndex] + model.QuadratureNodeCount);
            new[] { 19, 20, 21, 22 }.ShouldAllBe(index => layout[index] == 0);
            geometry[StageLayout.FourierStrikeMinIndex].ShouldBe(model.StrikeMin);
            geometry[StageLayout.FourierPriceMaxIndex].ShouldBe(model.PriceMax);
            geometry[StageLayout.FourierErrorYMaxIndex].ShouldBe(model.ErrorYMax);

            var back = Lab12ChartModel.Unpack(geometry, layout);
            back.IsReusable.ShouldBeFalse();
            (back.NoData, back.IsCompact, back.IsProvisional, back.TagKind, back.Progress, back.Prefix)
                .ShouldBe((model.NoData, model.IsCompact, model.IsProvisional, model.TagKind, model.Progress, model.Prefix));
            (back.DrawnNodeCount, back.WindowNodeCount, back.QuadratureNodeCount, back.NodesOffChart, back.ErrorsBelowFloor, back.GridExponent)
                .ShouldBe((model.DrawnNodeCount, model.WindowNodeCount, model.QuadratureNodeCount, model.NodesOffChart, model.ErrorsBelowFloor, model.GridExponent));
            (back.IntegrandXMax, back.IntegrandYMin, back.IntegrandYMax, back.TruncationPoint, back.IntegrandStrike, back.Spot, back.FrequencyStep)
                .ShouldBe((model.IntegrandXMax, model.IntegrandYMin, model.IntegrandYMax, model.TruncationPoint, model.IntegrandStrike, model.Spot, model.FrequencyStep));
            back.Caption(En.Lab, En.Lab12).ShouldBe(model.Caption(En.Lab, En.Lab12));
            back.Pack().Geometry.ToArray().ShouldBe(geometry);
            back.Pack().Layout.ToArray().ShouldBe(layout);
        }

        // Anything else throws: another version or kind, a geometry of another length.
        var good = models[0].Pack();
        var goodGeometry = good.Geometry.ToArray();
        var wrongVersion = good.Layout.ToArray();
        wrongVersion[StageLayout.VersionIndex] = 13;
        Should.Throw<ArgumentException>(() => Lab12ChartModel.Unpack(goodGeometry, wrongVersion));
        var wrongKind = good.Layout.ToArray();
        wrongKind[StageLayout.KindIndex] = StageLayout.KindLocalVolatility;
        Should.Throw<ArgumentException>(() => Lab12ChartModel.Unpack(goodGeometry, wrongKind));
        var goodLayout = good.Layout.ToArray();
        Should.Throw<ArgumentException>(() => Lab12ChartModel.Unpack(goodGeometry[..^1], goodLayout));
        var wrongFlags = good.Layout.ToArray();
        wrongFlags[StageLayout.FourierFlagsIndex] ^= StageLayout.FourierFlagNodesThinned;
        Should.Throw<ArgumentException>(() => Lab12ChartModel.Unpack(goodGeometry, wrongFlags));
    }

    [Fact]
    public void Pack_FlagsCarryEveryBit()
    {
        new[]
        {
            StageLayout.FourierFlagNoData, StageLayout.FourierFlagProvisional, StageLayout.FourierFlagTruncationBeyondAxis,
            StageLayout.FourierFlagNodesThinned, StageLayout.FourierFlagHasCaption,
        }.ShouldBe([1, 2, 4, 8, 16]);

        // n 6 truncates inside its axis and draws every node: no bit of its own.
        var coarse = Small with { GridExponent = 6 };
        var cases = new (Lab12ChartModel Model, int Flags)[]
        {
            (ModelOf(coarse), 0),
            (Lab12ChartModel.NotComputed(coarse), StageLayout.FourierFlagNoData | StageLayout.FourierFlagHasCaption),
            (Lab12ChartModel.From(Provisional(coarse, 300), coarse), StageLayout.FourierFlagProvisional),
            (ModelOf(Small), StageLayout.FourierFlagTruncationBeyondAxis),
            (ModelOf(coarse with { GridExponent = 13 }), StageLayout.FourierFlagTruncationBeyondAxis | StageLayout.FourierFlagNodesThinned),
            (Lab12ChartModel.From(Provisional(Small with { GridExponent = 13 }, 300), Small with { GridExponent = 13 }),
                StageLayout.FourierFlagProvisional | StageLayout.FourierFlagTruncationBeyondAxis | StageLayout.FourierFlagNodesThinned),
            (Lab12ChartModel.NotComputed(Small with { GridExponent = 13 }),
                StageLayout.FourierFlagNoData | StageLayout.FourierFlagTruncationBeyondAxis | StageLayout.FourierFlagNodesThinned | StageLayout.FourierFlagHasCaption),
        };

        foreach (var (model, flags) in cases)
        {
            var packed = model.Pack();
            packed.Layout[StageLayout.FourierFlagsIndex].ShouldBe(flags);
            var back = Lab12ChartModel.Unpack(packed.Geometry, packed.Layout);
            (back.NoData, back.IsProvisional, back.TruncationBeyondAxis, back.NodesThinned, back.HasCaption)
                .ShouldBe((model.NoData, model.IsProvisional, model.TruncationBeyondAxis, model.NodesThinned, model.HasCaption));
        }
    }

    [Fact]
    public void Pack_ReusedBuffers_AllocateNothingPerFrame()
    {
        var fine = Small with { GridExponent = 13 };
        var coarseStep = Small with { FrequencyStep = 1 };
        var frames = new (Lab12Snapshot Snapshot, Lab12Parameters Parameters)[]
        {
            (SnapshotOf(Small), Small),
            (Provisional(Small, 300), Small),
            (SnapshotOf(fine), fine),
            (SnapshotOf(coarseStep), coarseStep),
            (SnapshotOf(Small, OtherSeed), Small with { IntegrandMoneyness = 1.5 }),
        };
        var axes = frames.Select(frame => Lab12ChartModel.AxesFor(frame.Parameters)).ToArray();
        var held = Lab12ChartModel.AxesFor(Small with { Spot = 120 });
        var model = Lab12ChartModel.Reusable();
        var (firstGeometry, firstLayout) = model.Update(frames[0].Snapshot, Small, axes[0]).Pack();
        var firstLength = firstGeometry.Length;

        void Frames()
        {
            for (var i = 0; i < frames.Length; i++)
            {
                var (snapshot, parameters) = frames[i];
                model.Update(snapshot, parameters, axes[i]).Pack();
                model.Update(snapshot, parameters, held).Pack(updating: true);
                model.Update(snapshot, parameters, axes[i], compact: true).Pack();
            }
        }

        var allocated = Allocations.Minimum(Frames);

        allocated.ShouldBe(0L);
        var (geometry, layout) = model.Update(frames[0].Snapshot, Small, axes[0]).Pack();
        Unsafe.AreSame(ref MemoryMarshal.GetReference(layout), ref MemoryMarshal.GetReference(firstLayout)).ShouldBeTrue();
        Unsafe.AreSame(ref MemoryMarshal.GetReference(geometry), ref MemoryMarshal.GetReference(firstGeometry)).ShouldBeTrue();
        geometry.Length.ShouldBe(firstLength);

        // Only a reusable model is updated.
        Should.Throw<InvalidOperationException>(() => ModelOf(Small).Update(frames[0].Snapshot, Small, axes[0]));
    }

    // A stage module's source, embedded in the test assembly (Quant.Web.js/...).
    private static string Module(string path)
    {
        var assembly = typeof(Lab12ChartModelTests).Assembly;
        var name = assembly.GetManifestResourceNames()
            .Single(resource => resource.Replace('\\', '/').EndsWith("js/" + path, StringComparison.Ordinal));
        using var stream = assembly.GetManifestResourceStream(name)!;
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }

    // The snapshot of a strip whose node u has no price (the engine's own WithoutPrice), with the
    // Monte Carlo values of complete; assembled through the internal constructors.
    private static Lab12Snapshot WithoutPrice(Lab12Parameters parameters, Lab12Snapshot complete, int u)
    {
        const BindingFlags Internal = BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
        var gridType = typeof(Lab12Strip).Assembly.GetType("Kmg.Lumini.Quant.LabEngine.Labs.Lab12Grid", throwOnError: true)!;
        var grid = gridType.GetMethod("Build", Internal)!.Invoke(null, [parameters]);
        var without = gridType.GetMethod("WithoutPrice", Internal)!.Invoke(grid, [u]);
        var strip = (Lab12Strip)typeof(Lab12Strip).GetConstructors(BindingFlags.NonPublic | BindingFlags.Instance).Single()
            .Invoke([without, parameters.Interpolation]);
        var constructor = typeof(Lab12Snapshot).GetConstructors(BindingFlags.NonPublic | BindingFlags.Instance).Single();
        return (Lab12Snapshot)constructor.Invoke(
            [complete.Progress, complete.Prefix, strip, complete.Theory, complete.McPrices.ToArray(), complete.McStandardErrors.ToArray()]);
    }
}
