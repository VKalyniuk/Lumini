using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB14's chart model (spec Q-066, Stage module: layout v16 and the regression kind, The scatter,
// The SSE map and the residual plot): the axes, the points, the lines, the trial handles, the
// extra point, the SSE map and its header, the residuals, the hit order, the flags, NoData,
// compact, layout v16's regression kind and the reused buffers. Sizes stay small (n <= 200).
public class Lab14ChartModelTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const double Tolerance = 1e-12;

    // q = -Phi^-1(0.001), the theory's quantile.
    private static readonly double Q = -Normal.InverseCdf(0.001);

    // The defaults: b0 1, b1 0.8, s 1, h 0, n 50, c0 0, c1 0, extra off (x_o 5, y_o -5), no views.
    internal static Lab14Parameters Defaults() => Lab14Parameters.From(Lab14.Definition.Defaults());

    internal static RunComputation Filled(Lab14Parameters parameters, int? ready = null, Seed? seed = null)
    {
        var computation = new RunComputation(ready is null
            ? new Lab14Run(parameters, seed ?? Seed.Default)
            : Lab14Run.Unfilled(parameters, seed ?? Seed.Default));
        if (ready is { } r)
        {
            computation.Run.Fill(r, int.MaxValue);
        }

        return computation;
    }

    internal static Lab14ChartModel ModelOf(Lab14Parameters parameters, int progress, Lab14Axes? axes = null, bool compact = false)
    {
        var computation = Filled(parameters);
        return Lab14ChartModel.From(computation.Run.Snapshot(progress), parameters, computation, axes, compact);
    }

    // A snapshot the engine assembles from crafted sums (Lab14Run.Assemble, internal): a fit no
    // seeded run reaches, such as Sxx = 0 with m >= 2.
    internal static Lab14Snapshot Assemble(
        int progress, Lab14Parameters parameters, int k, double xBar, double sxx, double sxe, double see, double eBar = 0)
    {
        var sumsType = typeof(Lab14Run).Assembly.GetType("Kmg.Lumini.Quant.LabEngine.Labs.Lab14Sums", throwOnError: true)!;
        var sums = Activator.CreateInstance(sumsType, k, xBar, eBar, 0.0, sxx, sxe, 0.0, see, 0.0, 0.0)!;
        var assemble = typeof(Lab14Run).GetMethod("Assemble", BindingFlags.NonPublic | BindingFlags.Static)!;
        return (Lab14Snapshot)assemble.Invoke(null, [progress, parameters, sums])!;
    }

    private static int Flags(Lab14ChartModel model) => model.Pack().Layout[StageLayout.RegressionFlagsIndex];

    // The SSE one cell step from the centre: min(m dc0^2, (Sxx + m XMean^2) dc1^2).
    private static double OneCellStep(Lab14Fit fit)
    {
        var dc0 = 20.0 / Lab14ChartModel.MapSize;
        var dc1 = 10.0 / Lab14ChartModel.MapSize;
        return Math.Min(fit.Count * dc0 * dc0, (fit.Sxx + (fit.Count * fit.XMean.Value * fit.XMean.Value)) * dc1 * dc1);
    }

    // ------------------------------------------------------------------------------------- axes

    // The scatter's y content (spec Q-066, *The scatter*): YRange, the true line at both x ends and,
    // with the extra point, y_o.
    private static (double Lower, double Upper) YContent(Lab14Parameters parameters, double xMin, double xMax)
    {
        var theory = Lab14Theory.For(parameters);
        var lower = Math.Min(theory.YRange.Lower, Math.Min(theory.LineAt(xMin), theory.LineAt(xMax)));
        var upper = Math.Max(theory.YRange.Upper, Math.Max(theory.LineAt(xMin), theory.LineAt(xMax)));
        return parameters.HasExtra
            ? (Math.Min(lower, parameters.ExtraY), Math.Max(upper, parameters.ExtraY))
            : (lower, upper);
    }

    // True when value is a whole multiple of unit, up to rounding.
    private static bool IsMultipleOf(double value, double unit) =>
        Math.Abs((value / unit) - Math.Round(value / unit)) < 1e-6;

    // The y axis of R1-5: the content plus 5 % of its span at each end, each end a multiple of the
    // y tick step (or of a tenth of it), the content spanning at least 80 % of the axis.
    private static void ShouldBePaddedAndRounded(Lab14Axes axes, (double Lower, double Upper) content)
    {
        var pad = Lab14ChartModel.YPadShare * (content.Upper - content.Lower);
        axes.YMin.ShouldBeLessThanOrEqualTo(content.Lower - pad + Tolerance);
        axes.YMax.ShouldBeGreaterThanOrEqualTo(content.Upper + pad - Tolerance);
        (content.Upper - content.Lower).ShouldBeGreaterThanOrEqualTo(Lab14ChartModel.FittedShare * (axes.YMax - axes.YMin) - Tolerance);
        var tenth = ChartTicks.NiceStepFor(content.Lower - pad, content.Upper + pad, 5) / 10;
        IsMultipleOf(axes.YMin, tenth).ShouldBeTrue($"YMin {axes.YMin} on {tenth}");
        IsMultipleOf(axes.YMax, tenth).ShouldBeTrue($"YMax {axes.YMax} on {tenth}");
    }

    [Fact]
    public void Axes_AreYRangeAndTrueLineFromModelValues()
    {
        var parameters = Defaults();

        var axes = Lab14ChartModel.AxesFor(parameters);

        (axes.XMin, axes.XMax).ShouldBe((-3.3, 3.3));
        ShouldBePaddedAndRounded(axes, YContent(parameters, -3.3, 3.3));
        axes.ResidualMax.ShouldBe(1.1 * Q * parameters.Noise, Tolerance);

        // From the model values only: n and the progress never move them.
        Lab14ChartModel.AxesFor(parameters with { Points = 3 }).ShouldBe(axes);
        ModelOf(parameters, 10).Axes.ShouldBe(axes);
    }

    [Fact]
    public void AxesFor_XEnds_AreTicksPaddedAndUnlabelled()
    {
        foreach (var (extra, end) in new[] { (false, 3.3), (true, 6.6) })
        {
            var model = ModelOf(Defaults() with { HasExtra = extra }, 50);

            (model.XMin, model.XMax).ShouldBe((-end, end));
            // The ticks stay at the integers and the ends get no label of their own (DEC-194).
            model.XTicks().ShouldAllBe(tick => tick == Math.Round(tick));
            model.XTicks().ShouldContain(Math.Floor(end));
            model.XLabelTicks().ShouldBe(model.XTicks());
        }
    }

    [Fact]
    public void AxesFor_ExtraOn_YHoldsTrueLineOverShownX()
    {
        var parameters = Defaults() with { HasExtra = true, ExtraX = 0, ExtraY = 1, Slope = 3, Noise = 0.2 };
        var theory = Lab14Theory.For(parameters);

        var axes = Lab14ChartModel.AxesFor(parameters);

        (axes.XMin, axes.XMax).ShouldBe((-6.6, 6.6));
        axes.YMin.ShouldBeLessThan(theory.LineAt(-6.6));
        axes.YMax.ShouldBeGreaterThan(theory.LineAt(6.6));
        ShouldBePaddedAndRounded(axes, YContent(parameters, -6.6, 6.6));
    }

    // Review round 1, R1-5: at every slider value of x_o and y_o the extra point's ring, its error
    // segment (at x_o) and its residual dot lie inside their plots by at least the margin: x by the
    // 10 % pad, y by 5 % of the content span (at least 4 % of the axis, the content spanning 80 %),
    // the residual by the headroom over the distance from the true line.
    [Fact]
    public void AxesFor_ExtraOn_ExtraPointAlwaysInside()
    {
        var xMargin = Lab14ChartModel.XPadShare * Lab14ChartModel.ExtraXHalfWidth;
        for (var i = -60; i <= 60; i++)
        {
            for (var j = -150; j <= 150; j++)
            {
                var (xo, yo) = (i / 10.0, j / 10.0);
                var parameters = Defaults() with { HasExtra = true, ExtraX = xo, ExtraY = yo, Noise = 0 };

                var axes = Lab14ChartModel.AxesFor(parameters);

                (xo - axes.XMin).ShouldBeGreaterThanOrEqualTo(xMargin - Tolerance);
                (axes.XMax - xo).ShouldBeGreaterThanOrEqualTo(xMargin - Tolerance);
                var yMargin = 0.04 * (axes.YMax - axes.YMin);
                (yo - axes.YMin).ShouldBeGreaterThanOrEqualTo(yMargin - Tolerance);
                (axes.YMax - yo).ShouldBeGreaterThanOrEqualTo(yMargin - Tolerance);
                var e = Math.Abs(yo - Lab14Theory.For(parameters).LineAt(xo));
                axes.ResidualMax.ShouldBeGreaterThanOrEqualTo(e * Lab14ChartModel.ResidualHeadroom - Tolerance);
            }
        }

        // The drawn ring and residual dot, at the corners and at try-leverage (6, -10): with no
        // noise the other points lie on the true line, so the extra's least-squares residual is at
        // most its distance from it.
        foreach (var (xo, yo) in new[] { (-6.0, -15.0), (-6.0, 15.0), (6.0, -15.0), (6.0, 15.0), (6.0, -10.0), (0.0, 0.0) })
        {
            var parameters = Defaults() with { HasExtra = true, ExtraX = xo, ExtraY = yo, Noise = 0 };
            var model = ModelOf(parameters, 20);

            model.ExtraHandle!.Value.X.ShouldBe(xo);
            model.ExtraHandle!.Value.Y.ShouldBe(yo);
            var residual = Math.Abs(model.Residual(model.PointCount));
            (model.ResidualMax - residual).ShouldBeGreaterThanOrEqualTo(
                (Lab14ChartModel.ResidualHeadroom - 1) / Lab14ChartModel.ResidualHeadroom * model.ResidualMax - Tolerance);
        }
    }

    [Fact]
    public void Axes_TrialLineOutsideRange_DoesNotWidenY()
    {
        var parameters = Defaults();
        var steep = parameters with { TrialIntercept = 10, TrialSlope = 5 };

        Lab14ChartModel.AxesFor(steep).ShouldBe(Lab14ChartModel.AxesFor(parameters));

        var model = ModelOf(steep, 50);
        model.Axes.ShouldBe(Lab14ChartModel.AxesFor(parameters));
        model.TrialLineAt(model.XMax).ShouldBeGreaterThan(model.YMax);
    }

    [Fact]
    public void Axes_DuringDrag_AreHeld()
    {
        var parameters = Defaults();
        var held = Lab14ChartModel.AxesFor(parameters);
        var moved = parameters with { Slope = 3, Intercept = -4, HasExtra = true, ExtraY = 15 };
        var computation = Filled(moved);

        var model = Lab14ChartModel.Reusable().Update(computation.Run.Snapshot(50), moved, computation, held);

        model.Axes.ShouldBe(held);
        model.Axes.ShouldNotBe(Lab14ChartModel.AxesFor(moved));
        var (geometry, _) = model.Pack();
        geometry[StageLayout.RegressionYMinIndex].ShouldBe(held.YMin);
        geometry[StageLayout.RegressionYMaxIndex].ShouldBe(held.YMax);
        geometry[StageLayout.RegressionResidualMaxIndex].ShouldBe(held.ResidualMax);
    }

    [Fact]
    public void Axes_NoNoiseNoSlope_OpenAroundTheLine()
    {
        var parameters = Defaults() with { Slope = 0, Noise = 0 };

        var axes = Lab14ChartModel.AxesFor(parameters);

        // [0, 2] padded by 0.1 to [-0.1, 2.1]: a whole step of 0.5 would leave the content under
        // 80 % of the axis, so the ends round to a tenth of it (DEC-399).
        (axes.YMin, axes.YMax, axes.ResidualMax).ShouldBe((-0.1, 2.1, 1));
        Should.NotThrow(() => ModelOf(parameters, 50).Pack());
    }

    // ------------------------------------------------------------------------- points and lines

    [Fact]
    public void Points_ArePrefixPairsFromTheAccessors()
    {
        var parameters = Defaults() with { Points = 120 };
        var computation = Filled(parameters);

        var model = Lab14ChartModel.From(computation.Run.Snapshot(70), parameters, computation);

        (model.PointCount, model.SampleSize, model.Progress, model.Prefix).ShouldBe((70, 120, 70, 70));
        computation.HighestPoint.ShouldBe(69);
        for (var t = 0; t < 70; t++)
        {
            (model.PointX(t), model.PointY(t)).ShouldBe((computation.Run.X(t), computation.Run.Y(t)));
        }

        Should.Throw<ArgumentOutOfRangeException>(() => model.PointX(70));
    }

    [Fact]
    public void Points_OutsideHeldAxes_AreCountedInTheCaption()
    {
        var parameters = Defaults() with { Points = 100 };
        var narrow = Lab14ChartModel.AxesFor(parameters) with { YMin = 0, YMax = 1 };

        var model = ModelOf(parameters, 100, narrow);

        var outside = Enumerable.Range(0, 100).Count(t => !model.IsPointInside(t));
        outside.ShouldBeGreaterThan(0);
        model.PointsOutside.ShouldBe(outside);
        model.ScatterCaption(En.Lab, En.Lab14).ShouldBe(En.Lab14.ScatterOutside(outside, 100));
        ModelOf(parameters, 100).ScatterCaption(En.Lab, En.Lab14).ShouldBeNull();
        Lab14ChartModel.NotComputed(parameters, 0).ScatterCaption(En.Lab, En.Lab14).ShouldBe(En.Lab.AboveLevelCaption);
    }

    [Fact]
    public void Lines_TrueAlwaysOlsOnlyWhenDefined()
    {
        var parameters = Defaults();
        var computation = Filled(parameters);
        var snapshot = computation.Run.Snapshot(50);

        var model = Lab14ChartModel.From(snapshot, parameters, computation);

        (model.TrueIntercept, model.TrueSlope).ShouldBe((1, 0.8));
        model.HasOlsLine.ShouldBeTrue();
        (model.OlsIntercept, model.OlsSlope).ShouldBe((snapshot.Fit.Intercept.Value, snapshot.Fit.Slope.Value));
        (model.TrialIntercept, model.TrialSlope).ShouldBe((0, 0));

        var one = ModelOf(parameters, 1);
        one.HasOlsLine.ShouldBeFalse();
        double.IsNaN(one.OlsIntercept).ShouldBeTrue();
        (one.TrueIntercept, one.TrueSlope).ShouldBe((1, 0.8));
    }

    [Fact]
    public void Lines_Reverse_IsXOnYInYOnXForm()
    {
        var parameters = Defaults() with { ShowReverse = true };
        var computation = Filled(parameters);
        var fit = computation.Run.Snapshot(50).Fit;

        var model = Lab14ChartModel.From(computation.Run.Snapshot(50), parameters, computation);

        model.ReverseSlope.ShouldBe(1 / fit.ReverseSlope.Value, Tolerance);
        model.ReverseIntercept.ShouldBe(fit.YMean.Value - (fit.XMean.Value / fit.ReverseSlope.Value), Tolerance);
        double.IsNaN(ModelOf(Defaults(), 50).ReverseSlope).ShouldBeTrue();
    }

    [Fact]
    public void LineThroughHandles_IsInterceptAndSlopeOfTheTwoHandles()
    {
        Lab14ChartModel.LineThroughHandles(-1, 3).ShouldBe((1, 1));
        Lab14ChartModel.LineThroughHandles(2, 2).ShouldBe((2, 0));

        // Through both handles at x = -2 and 2, for any line.
        foreach (var (c0, c1) in new[] { (0.0, 0.0), (1.5, -0.75), (-10.0, 5.0), (3.2, 0.41) })
        {
            var (intercept, slope) = Lab14ChartModel.LineThroughHandles(c0 - (2 * c1), c0 + (2 * c1));
            intercept.ShouldBe(c0, Tolerance);
            slope.ShouldBe(c1, Tolerance);
        }
    }

    // ---------------------------------------------------------------------------------- handles

    [Fact]
    public void Handles_OutsideYRange_ArePinnedWithChevron()
    {
        var parameters = Defaults() with { TrialIntercept = 10, TrialSlope = 5 };

        var model = ModelOf(parameters, 50);

        var left = model.TrialHandle(Lab14DragTarget.LineLeft);
        var right = model.TrialHandle(Lab14DragTarget.LineRight);
        (left.X, left.Y, left.Side).ShouldBe((-2, 0, 0));
        (right.X, right.Y, right.Side).ShouldBe((2, model.YMax, 1));
        var below = ModelOf(parameters with { TrialIntercept = -10 }, 50).TrialHandle(Lab14DragTarget.LineLeft);
        below.Side.ShouldBe(-1);
        below.Y.ShouldBe(Lab14ChartModel.AxesFor(parameters).YMin);

        // The SVG draws the pinned handle with its outward chevron, the other without.
        var handles = Lab14StageSvg.Handles(model);
        handles[0].Chevron.ShouldBeNull();
        handles[1].Chevron.ShouldNotBeNull();
        handles[1].Cy.ShouldBe("0");
    }

    [Fact]
    public void Hit_OverlappingTargets_NearestWinsTieByOrder()
    {
        Lab14Handle At(Lab14DragTarget target, double x, double y) => new(target, x, y, 0);
        var all = new[]
        {
            At(Lab14DragTarget.LineLeft, 100, 100), At(Lab14DragTarget.LineRight, 110, 100),
            At(Lab14DragTarget.Extra, 105, 100), At(Lab14DragTarget.MapPoint, 400, 400),
        };

        // The nearest centre within its 24 px square wins.
        Lab14ChartModel.Hit(all, 101, 100, extraOn: true).ShouldBe(Lab14DragTarget.LineLeft);
        Lab14ChartModel.Hit(all, 109, 100, extraOn: true).ShouldBe(Lab14DragTarget.LineRight);
        Lab14ChartModel.Hit(all, 104, 101, extraOn: true).ShouldBe(Lab14DragTarget.Extra);
        Lab14ChartModel.Hit(all, 400, 411, extraOn: true).ShouldBe(Lab14DragTarget.MapPoint);

        // A tie goes to Extra, then LineRight, then LineLeft.
        Lab14ChartModel.Hit(all, 105, 100, extraOn: true).ShouldBe(Lab14DragTarget.Extra);
        Lab14ChartModel.Hit(all, 105, 100, extraOn: false).ShouldBe(Lab14DragTarget.LineRight);
        var stacked = new[] { At(Lab14DragTarget.LineLeft, 50, 50), At(Lab14DragTarget.LineRight, 50, 50), At(Lab14DragTarget.Extra, 50, 50) };
        Lab14ChartModel.Hit(stacked, 52, 50, extraOn: true).ShouldBe(Lab14DragTarget.Extra);
        Lab14ChartModel.Hit(stacked[..2], 52, 50, extraOn: true).ShouldBe(Lab14DragTarget.LineRight);

        // Outside every square target: nothing; the square, not the circle, is the target.
        Lab14ChartModel.Hit(all, 100, 113, extraOn: true).ShouldBeNull();
        Lab14ChartModel.Hit(all, 388, 388, extraOn: true).ShouldBe(Lab14DragTarget.MapPoint);
        Lab14ChartModel.Hit([], 0, 0, extraOn: true).ShouldBeNull();
    }

    // ------------------------------------------------------------------------------------- map

    [Fact]
    public void Map_CellsAreSseAtCellCentres()
    {
        var parameters = Defaults();
        var computation = Filled(parameters);
        var fit = computation.Run.Snapshot(50).Fit;

        var model = Lab14ChartModel.From(computation.Run.Snapshot(50), parameters, computation);

        var g = Lab14ChartModel.MapSize;
        g.ShouldBe(41);
        (Lab14ChartModel.MapC0(0), Lab14ChartModel.MapC1(0)).ShouldBe((-10 + (20 * 0.5 / 41), -5 + (10 * 0.5 / 41)));
        Lab14ChartModel.MapC0(20).ShouldBe(0, Tolerance);
        var (geometry, layout) = model.Pack();
        var mapOffset = layout[StageLayout.RegressionMapOffsetIndex];
        for (var j = 0; j < g; j++)
        {
            for (var i = 0; i < g; i++)
            {
                var expected = fit.SseAt(Lab14ChartModel.MapC0(i), Lab14ChartModel.MapC1(j));
                model.MapCell(i, j).ShouldBe(expected);
                geometry[mapOffset + (j * g) + i].ShouldBe(expected);
            }
        }

        var cells = geometry.Slice(mapOffset, g * g).ToArray();
        model.MapSseMin.ShouldBe(cells.Min());
        model.MapSseMax.ShouldBe(cells.Max());
    }

    [Fact]
    public void Map_TrialCell_EqualsSseAtCellCentre()
    {
        var parameters = Defaults() with { TrialIntercept = Lab14ChartModel.MapC0(25), TrialSlope = Lab14ChartModel.MapC1(30) };
        var computation = Filled(parameters);
        var snapshot = computation.Run.Snapshot(50);

        var model = Lab14ChartModel.From(snapshot, parameters, computation);

        var cell = model.MapCell(25, 30);
        Math.Abs(cell - snapshot.TrialSse.Value).ShouldBeLessThanOrEqualTo(Tolerance * cell);
        Math.Abs(cell - snapshot.Fit.SseAt(parameters.TrialIntercept, parameters.TrialSlope)).ShouldBeLessThanOrEqualTo(Tolerance * cell);
        (model.MapHandle.X, model.MapHandle.Y).ShouldBe((parameters.TrialIntercept, parameters.TrialSlope));
    }

    [Fact]
    public void Map_ZeroNoise_IsFiniteEverywhere()
    {
        var parameters = Defaults() with { Noise = 0 };

        var model = ModelOf(parameters, 50);

        var g = Lab14ChartModel.MapSize;
        for (var j = 0; j < g; j++)
        {
            for (var i = 0; i < g; i++)
            {
                double.IsFinite(model.MapCell(i, j)).ShouldBeTrue();
                model.MapHeatStop(i, j).ShouldBeInRange(0, 8);
            }
        }

        double.IsFinite(model.LevelBase).ShouldBeTrue();
        model.LevelBase.ShouldBeGreaterThan(0);
        model.ColourBase.ShouldBeGreaterThan(0);
    }

    [Fact]
    public void Map_ZeroNoise_ContoursVisible()
    {
        var model = ModelOf(Defaults() with { Noise = 0 }, 50);

        model.HasContours.ShouldBeTrue();
        model.MapCaption(En.Lab14).ShouldBe(En.Lab14.MapContours);
        model.OlsRing.ShouldNotBeNull();

        // Every level is above the zero SSE, so all six ellipses are drawn.
        var contours = Lab14StageSvg.Contours(model);
        contours.Length.ShouldBe(Lab14ChartModel.ContourLevels.Count);
        contours.ShouldAllBe(path => path.StartsWith('M') && path.EndsWith('Z'));
    }

    [Fact]
    public void Map_ZeroNoise_LevelBaseIsOneCellStepSse()
    {
        var parameters = Defaults() with { Noise = 0 };
        var computation = Filled(parameters);
        var fit = computation.Run.Snapshot(50).Fit;
        fit.Sse.Value.ShouldBe(0);

        var model = Lab14ChartModel.From(computation.Run.Snapshot(50), parameters, computation);

        model.LevelBase.ShouldBe(OneCellStep(fit), Tolerance * OneCellStep(fit));

        // The SSE one cell step from the centre along c0 or c1, whichever is smaller.
        var b0 = fit.Intercept.Value;
        var b1 = fit.Slope.Value;
        var alongC0 = fit.SseAt(b0 + (20.0 / 41), b1);
        var alongC1 = fit.SseAt(b0, b1 + (10.0 / 41));
        model.LevelBase.ShouldBe(Math.Min(alongC0, alongC1), 1e-9 * model.LevelBase);

        // With noise the level base is the SSE itself.
        var noisy = Filled(Defaults());
        var noisyFit = noisy.Run.Snapshot(50).Fit;
        Lab14ChartModel.From(noisy.Run.Snapshot(50), Defaults(), noisy).LevelBase.ShouldBe(noisyFit.Sse.Value);
    }

    [Fact]
    public void Map_ZeroNoiseCentreOnCellCentre_LevelBaseIsPositive()
    {
        var parameters = Defaults() with { Intercept = 0, Slope = 0, Noise = 0 };

        var model = ModelOf(parameters, 50);

        (model.OlsIntercept, model.OlsSlope).ShouldBe((0, 0));
        model.MapCell(20, 20).ShouldBe(0);
        model.MapSseMin.ShouldBe(0);
        model.LevelBase.ShouldBeGreaterThan(0);
        model.ColourBase.ShouldBe(Lab14ChartModel.BaseFloor * 50);
        model.MapHeatStop(20, 20).ShouldBe(0);
        var corners = new[] { (0, 0), (0, 40), (40, 0), (40, 40) };
        var highest = corners.MaxBy(cell => model.MapCell(cell.Item1, cell.Item2));
        model.MapCell(highest.Item1, highest.Item2).ShouldBe(model.MapSseMax);
        model.MapHeatStop(highest.Item1, highest.Item2).ShouldBe(8);
    }

    [Fact]
    public void Map_NoSpreadInX_CellsAreSseAtAndHeaderCentreAndLevelBaseAreNaN()
    {
        // Three points at x = 1 (Sxx = 0, m = 3) with noise: the engine's NoSpread fit.
        var parameters = Defaults() with { Points = 3, ShowReverse = true };
        var snapshot = Assemble(3, parameters, k: 3, xBar: 1, sxx: 0, sxe: 0, see: 2);
        var fit = snapshot.Fit;
        (fit.Count, fit.Sxx, fit.Slope.IsDefined).ShouldBe((3, 0, false));

        var model = Lab14ChartModel.From(snapshot, parameters, new FixedComputation([1, 1, 1], [1, 2, 3]));

        model.NoData.ShouldBeFalse();
        model.MapNoData.ShouldBeFalse();
        model.HasOlsLine.ShouldBeFalse();
        model.HasContours.ShouldBeFalse();
        model.OlsRing.ShouldBeNull();
        for (var j = 0; j < Lab14ChartModel.MapSize; j += 5)
        {
            for (var i = 0; i < Lab14ChartModel.MapSize; i += 5)
            {
                model.MapCell(i, j).ShouldBe(fit.SseAt(Lab14ChartModel.MapC0(i), Lab14ChartModel.MapC1(j)));
            }
        }

        var (geometry, layout) = model.Pack();
        foreach (var index in new[]
        {
            StageLayout.RegressionOlsInterceptIndex, StageLayout.RegressionOlsSlopeIndex,
            StageLayout.RegressionReverseInterceptIndex, StageLayout.RegressionReverseSlopeIndex,
            StageLayout.RegressionLevelBaseIndex,
        })
        {
            double.IsNaN(geometry[index]).ShouldBeTrue(index.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        geometry[StageLayout.RegressionXMeanIndex].ShouldBe(1);
        geometry[StageLayout.RegressionSxxIndex].ShouldBe(0);
        layout[StageLayout.RegressionFitCountIndex].ShouldBe(3);
        model.MapCaption(En.Lab14).ShouldBe(En.Lab14.MapNoSpread);
        model.ResidualsCaption(En.Lab14).ShouldBe(En.Lab14.XNoSpread);
        Enumerable.Range(0, 4).ShouldAllBe(t => double.IsNaN(model.Residual(t)));
        Lab14StageSvg.Contours(model).ShouldBeEmpty();
        Lab14StageSvg.MapCells(model).ShouldNotBeEmpty();
    }

    [Fact]
    public void Map_NoSpreadInX_ColourBaseIsLowestCell()
    {
        var parameters = Defaults() with { Points = 3 };
        var snapshot = Assemble(3, parameters, k: 3, xBar: 1, sxx: 0, sxe: 0, see: 2);

        var model = Lab14ChartModel.From(snapshot, parameters, new FixedComputation([1, 1, 1], [1, 2, 3]));

        model.MapSseMin.ShouldBeGreaterThan(Lab14ChartModel.BaseFloor * 3);
        model.ColourBase.ShouldBe(model.MapSseMin);
        double.IsNaN(model.FitSse).ShouldBeTrue();

        // Without noise the lowest cell can be 0: the base is the floor.
        var flat = Assemble(3, parameters with { Noise = 0 }, k: 3, xBar: 0, sxx: 0, sxe: 0, see: 0);
        var flatModel = Lab14ChartModel.From(flat, parameters with { Noise = 0 }, new FixedComputation([0, 0, 0], [1, 1, 1]));
        flatModel.ColourBase.ShouldBe(Math.Max(flatModel.MapSseMin, Lab14ChartModel.BaseFloor * 3));
    }

    [Fact]
    public void Map_HeaderHoldsCentreMXMeanSxxAndLevelBase()
    {
        var parameters = Defaults() with { HasExtra = true };
        var computation = Filled(parameters);
        var fit = computation.Run.Snapshot(40).Fit;

        var (geometry, layout) = Lab14ChartModel.From(computation.Run.Snapshot(40), parameters, computation).Pack();

        geometry[StageLayout.RegressionOlsInterceptIndex].ShouldBe(fit.Intercept.Value);
        geometry[StageLayout.RegressionOlsSlopeIndex].ShouldBe(fit.Slope.Value);
        layout[StageLayout.RegressionFitCountIndex].ShouldBe(41);
        fit.Count.ShouldBe(41);
        geometry[StageLayout.RegressionXMeanIndex].ShouldBe(fit.XMean.Value);
        geometry[StageLayout.RegressionSxxIndex].ShouldBe(fit.Sxx);
        geometry[StageLayout.RegressionLevelBaseIndex].ShouldBe(fit.Sse.Value);
        StageLayout.RegressionGeometryHeaderLength.ShouldBe(22);
    }

    [Fact]
    public void Map_UnderTwoPoints_IsMapNoDataWithCaption()
    {
        foreach (var (parameters, progress) in new[] { (Defaults(), 1), (Defaults(), 0), (Defaults() with { HasExtra = true }, 0) })
        {
            var model = ModelOf(parameters, progress);

            model.FitCount.ShouldBeLessThan(2);
            model.MapNoData.ShouldBeTrue();
            (Flags(model) & StageLayout.RegressionFlagMapNoData).ShouldNotBe(0);
            model.HasOlsLine.ShouldBeFalse();
            model.MapCaption(En.Lab14).ShouldBe(En.Lab14.NeedsTwoPoints);
            model.ResidualsCaption(En.Lab14).ShouldBe(En.Lab14.NeedsTwoPoints);
            double.IsNaN(model.MapCell(0, 0)).ShouldBeTrue();
            double.IsNaN(model.LevelBase).ShouldBeTrue();
            Lab14StageSvg.MapCells(model).ShouldBeEmpty();
            Lab14StageSvg.ResidualDots(model).Dots.ShouldBeEmpty();
        }

        // Two points are enough.
        ModelOf(Defaults(), 2).MapNoData.ShouldBeFalse();
        ModelOf(Defaults() with { HasExtra = true }, 1).MapNoData.ShouldBeFalse();
    }

    [Fact]
    public void Map_OlsOutside_RingClampedWithChevron()
    {
        // b1 3 and s 3 with Sxe / Sxx = 1: the least-squares slope is 6, beyond c1's 5.
        var parameters = Defaults() with { Points = 3, Slope = 3, Noise = 3 };
        var snapshot = Assemble(3, parameters, k: 3, xBar: 0, sxx: 1, sxe: 1, see: 2);
        snapshot.Fit.Slope.Value.ShouldBe(6, Tolerance);

        var model = Lab14ChartModel.From(snapshot, parameters, new FixedComputation([-1, 0, 1], [0, 1, 2]));

        var ring = model.OlsRing.ShouldNotBeNull();
        (ring.C0, ring.C1, ring.SideC0, ring.SideC1, ring.HasChevron).ShouldBe((snapshot.Fit.Intercept.Value, 5, 0, 1, true));
        var svg = Lab14StageSvg.Ring(model).ShouldNotBeNull();
        svg.Cy.ShouldBe("0");
        svg.Chevron.ShouldNotBeNull();

        // Inside the map: no chevron.
        var inside = ModelOf(Defaults(), 50).OlsRing.ShouldNotBeNull();
        inside.HasChevron.ShouldBeFalse();
        Lab14StageSvg.Ring(ModelOf(Defaults(), 50))!.Value.Chevron.ShouldBeNull();
    }

    [Fact]
    public void Update_MapFill_AllocatesNothing()
    {
        var parameters = Defaults() with { Points = 200 };
        var computation = Filled(parameters);
        var axes = Lab14ChartModel.AxesFor(parameters);
        var snapshots = new[] { 20, 60, 100, 150, 200 }.Select(computation.Run.Snapshot).ToArray();
        var trial = parameters with { TrialIntercept = 2, TrialSlope = -1 };
        var model = Lab14ChartModel.Reusable();
        model.Update(snapshots[^1], parameters, computation, axes);

        // Each update refills the map for a new fit; none allocates.
        var allocated = Allocations.Minimum(() =>
        {
            foreach (var snapshot in snapshots)
            {
                model.Update(snapshot, parameters, computation, axes);
                model.Update(snapshot, trial, computation, axes);
            }
        });

        allocated.ShouldBe(0L);
        model.Update(snapshots[2], parameters, computation, axes);
        var fit = snapshots[2].Fit;
        model.MapCell(7, 33).ShouldBe(fit.SseAt(Lab14ChartModel.MapC0(7), Lab14ChartModel.MapC1(33)));

        // A trial line change keeps the map: it depends on the fit only.
        model.Update(snapshots[2], trial, computation, axes);
        model.MapCell(7, 33).ShouldBe(fit.SseAt(Lab14ChartModel.MapC0(7), Lab14ChartModel.MapC1(33)));
        model.TrialIntercept.ShouldBe(2);
    }

    // ------------------------------------------------------------------------------- residuals

    [Fact]
    public void Residuals_AreOlsResidualsWithExtraLast()
    {
        var parameters = Defaults() with { HasExtra = true, ExtraX = 4, ExtraY = -3 };
        var computation = Filled(parameters);
        var fit = computation.Run.Snapshot(30).Fit;

        var model = Lab14ChartModel.From(computation.Run.Snapshot(30), parameters, computation);

        var b0 = fit.Intercept.Value;
        var b1 = fit.Slope.Value;
        for (var t = 0; t < 30; t++)
        {
            model.Residual(t).ShouldBe(computation.Run.Y(t) - (b0 + (b1 * computation.Run.X(t))));
        }

        model.Residual(30).ShouldBe(-3 - (b0 + (b1 * 4)));
        var (geometry, layout) = model.Pack();
        var at = layout[StageLayout.RegressionResidualsOffsetIndex];
        geometry.Length.ShouldBe(at + 31);
        geometry[at + 30].ShouldBe(model.Residual(30));

        // The residuals sum to the fit's SSE; the extra point's is NaN while it is off.
        model.FitSse.ShouldBe(fit.Sse.Value, 1e-9 * fit.Sse.Value);
        double.IsNaN(ModelOf(Defaults(), 30).Residual(30)).ShouldBeTrue();
        var (dots, extra) = Lab14StageSvg.ResidualDots(model);
        dots.Length.ShouldBeGreaterThan(20);
        extra.ShouldNotBeNull();
    }

    // ----------------------------------------------------------------------------------- flags

    [Fact]
    public void Flags_WithoutExtraLine_OnlyWhenExtraOnAndBothFitsDefined()
    {
        var on = Defaults() with { HasExtra = true };

        var drawn = ModelOf(on, 50);

        drawn.HasWithoutExtraLine.ShouldBeTrue();
        (Flags(drawn) & StageLayout.RegressionFlagWithoutExtraLine).ShouldNotBe(0);
        var computation = Filled(on);
        var without = computation.Run.Snapshot(50).FitWithoutExtra!;
        (drawn.WithoutExtraIntercept, drawn.WithoutExtraSlope).ShouldBe((without.Intercept.Value, without.Slope.Value));

        // Off, or with the fit without the point undefined (one drawn point): not drawn.
        ModelOf(Defaults(), 50).HasWithoutExtraLine.ShouldBeFalse();
        var one = ModelOf(on, 1);
        one.HasOlsLine.ShouldBeTrue();
        one.HasWithoutExtraLine.ShouldBeFalse();
        double.IsNaN(one.WithoutExtraSlope).ShouldBeTrue();
        ModelOf(on, 2).HasWithoutExtraLine.ShouldBeTrue();
        Lab14ChartModel.NotComputed(on, 10).HasWithoutExtraLine.ShouldBeFalse();
        Lab14StageSvg.Lines(drawn).WithoutExtra.ShouldNotBeNull();
        Lab14StageSvg.Lines(one).WithoutExtra.ShouldBeNull();
    }

    [Fact]
    public void Flags_Heteroskedastic_ExactlyWhenHIsPositive()
    {
        foreach (var h in new[] { 0.0, 0.05, 1, 2 })
        {
            var parameters = Defaults() with { Heteroskedasticity = h };

            var model = ModelOf(parameters, 20);

            model.IsHeteroskedastic.ShouldBe(h > 0);
            ((Flags(model) & StageLayout.RegressionFlagHeteroskedastic) != 0).ShouldBe(h > 0);
            Lab14ChartModel.NotComputed(parameters, 0).IsHeteroskedastic.ShouldBe(h > 0);
        }
    }

    [Fact]
    public void Pack_FlagsCarryEveryBit()
    {
        (StageLayout.RegressionFlagNoData, StageLayout.RegressionFlagOlsLine, StageLayout.RegressionFlagExtra,
            StageLayout.RegressionFlagWithoutExtraLine, StageLayout.RegressionFlagSquares, StageLayout.RegressionFlagReverse)
            .ShouldBe((1, 2, 4, 8, 16, 32));
        (StageLayout.RegressionFlagHasCaption, StageLayout.RegressionFlagHeteroskedastic, StageLayout.RegressionFlagMapNoData)
            .ShouldBe((64, 128, 256));
        var parameters = Defaults();

        Flags(ModelOf(parameters, 1)).ShouldBe(StageLayout.RegressionFlagMapNoData);
        Flags(ModelOf(parameters, 50)).ShouldBe(StageLayout.RegressionFlagOlsLine);
        Flags(ModelOf(parameters with { ShowSquares = true, ShowReverse = true }, 50)).ShouldBe(
            StageLayout.RegressionFlagOlsLine | StageLayout.RegressionFlagSquares | StageLayout.RegressionFlagReverse);
        Flags(ModelOf(parameters with { HasExtra = true, Heteroskedasticity = 1 }, 50)).ShouldBe(
            StageLayout.RegressionFlagOlsLine | StageLayout.RegressionFlagExtra | StageLayout.RegressionFlagWithoutExtraLine
            | StageLayout.RegressionFlagHeteroskedastic);
        Flags(Lab14ChartModel.NotComputed(parameters, 5, caption: false)).ShouldBe(StageLayout.RegressionFlagNoData);
        Flags(Lab14ChartModel.NotComputed(parameters with { HasExtra = true }, 5)).ShouldBe(
            StageLayout.RegressionFlagNoData | StageLayout.RegressionFlagExtra | StageLayout.RegressionFlagHasCaption);

        var all = parameters with { HasExtra = true, ShowSquares = true, ShowReverse = true, Heteroskedasticity = 1 };
        var (geometry, layout) = ModelOf(all, 50).Pack();
        var unpacked = Lab14ChartModel.Unpack(geometry, layout);
        (unpacked.NoData, unpacked.HasOlsLine, unpacked.HasExtra, unpacked.HasWithoutExtraLine, unpacked.ShowSquares,
            unpacked.ShowReverse, unpacked.HasCaption, unpacked.IsHeteroskedastic, unpacked.MapNoData)
            .ShouldBe((false, true, true, true, true, true, false, true, false));
    }

    // ------------------------------------------------------------------------------------ pack

    [Fact]
    public void Pack_OffsetsFollowTheHeaderAndPointCount()
    {
        var model = ModelOf(Defaults(), 37);

        var (geometry, layout) = model.Pack();

        layout[StageLayout.RegressionPointCountIndex].ShouldBe(37);
        layout[StageLayout.RegressionSampleSizeIndex].ShouldBe(50);
        layout[StageLayout.RegressionPointsOffsetIndex].ShouldBe(22);
        layout[StageLayout.RegressionMapOffsetIndex].ShouldBe(22 + (2 * 37));
        layout[StageLayout.RegressionResidualsOffsetIndex].ShouldBe(22 + (2 * 37) + (41 * 41));
        layout[StageLayout.RegressionFitCountIndex].ShouldBe(37);
        layout[StageLayout.RegressionSmallPlotHeightIndex].ShouldBe(400);
        (layout[StageLayout.ProgressIndex], layout[StageLayout.PrefixIndex]).ShouldBe((37, 37));
        geometry.Length.ShouldBe(22 + (2 * 37) + (41 * 41) + 38);
        (geometry[22], geometry[23]).ShouldBe((model.PointX(0), model.PointY(0)));
    }

    [Fact]
    public void Pack_EveryProgress_HasExtraPointAndTrialLine()
    {
        var parameters = Defaults() with { Points = 10, HasExtra = true, ExtraX = -4, ExtraY = 7, TrialIntercept = 1.5, TrialSlope = -0.25 };
        var computation = Filled(parameters);
        var models = Enumerable.Range(0, 11)
            .Select(k => Lab14ChartModel.From(computation.Run.Snapshot(k), parameters, computation))
            .Append(Lab14ChartModel.NotComputed(parameters, 4))
            .Append(Lab14ChartModel.NotComputed(parameters, 0, caption: false));

        foreach (var model in models)
        {
            var (geometry, layout) = model.Pack();

            (layout[StageLayout.RegressionFlagsIndex] & StageLayout.RegressionFlagExtra).ShouldNotBe(0);
            (geometry[StageLayout.RegressionTrialInterceptIndex], geometry[StageLayout.RegressionTrialSlopeIndex]).ShouldBe((1.5, -0.25));
            (geometry[StageLayout.RegressionExtraXIndex], geometry[StageLayout.RegressionExtraYIndex]).ShouldBe((-4, 7));
            Lab14StageSvg.Lines(model).Trial.ShouldNotBeNull();
            Lab14StageSvg.ExtraPoint(model).ShouldNotBeNull();
            Lab14StageSvg.Handles(model).Length.ShouldBe(2);
        }
    }

    [Fact]
    public void Pack_PointsAndResiduals_FollowThePrefix()
    {
        var parameters = Defaults() with { Points = 60 };
        var computation = Filled(parameters, ready: 25);

        foreach (var k in new[] { 0, 2, 10, 25 })
        {
            var (geometry, layout) = Lab14ChartModel.From(computation.Run.Snapshot(k), parameters, computation).Pack();

            layout[StageLayout.RegressionPointCountIndex].ShouldBe(k);
            var residuals = layout[StageLayout.RegressionResidualsOffsetIndex];
            geometry.Length.ShouldBe(residuals + k + 1);
            for (var t = 0; t < k; t++)
            {
                (geometry[22 + (2 * t)], geometry[22 + (2 * t) + 1]).ShouldBe((computation.Run.X(t), computation.Run.Y(t)));
            }
        }

        // A provisional frame packs the computed prefix only.
        var provisional = Lab14ChartModel.From(computation.Run.Provisional(40), parameters, computation);
        (provisional.PointCount, provisional.Progress, provisional.TagKind).ShouldBe((25, 40, StageTagKind.Provisional));
        provisional.Pack().Layout[StageLayout.RegressionPointCountIndex].ShouldBe(25);
    }

    [Fact]
    public void NotComputed_HasNoPointsMapOrResiduals()
    {
        var parameters = Defaults() with { ShowReverse = true };

        var model = Lab14ChartModel.NotComputed(parameters, 7);

        model.NoData.ShouldBeTrue();
        model.HasCaption.ShouldBeTrue();
        (model.Progress, model.Prefix, model.PointCount, model.PointsOutside, model.FitCount).ShouldBe((7, 7, 0, 0, 0));
        (model.HasOlsLine, model.MapNoData, model.HasContours).ShouldBe((false, false, false));
        double.IsNaN(model.MapCell(10, 10)).ShouldBeTrue();
        (model.MapCaption(En.Lab14), model.ResidualsCaption(En.Lab14)).ShouldBe((null, null));
        var (geometry, layout) = model.Pack();
        geometry.Length.ShouldBe(22 + (41 * 41) + 1);
        layout[StageLayout.RegressionFlagsIndex].ShouldBe(
            StageLayout.RegressionFlagNoData | StageLayout.RegressionFlagReverse | StageLayout.RegressionFlagHasCaption);
        Lab14ChartModel.Unpack(geometry, layout).NoData.ShouldBeTrue();
        Lab14ChartModel.NotComputed(parameters, 7, caption: false).HasCaption.ShouldBeFalse();
        Should.Throw<ArgumentOutOfRangeException>(() => Lab14ChartModel.NotComputed(parameters, 51));
    }

    [Fact]
    public void Pack_RoundTripsThroughLayoutV16KindRegression()
    {
        var parameters = Defaults() with { HasExtra = true, ShowSquares = true };
        var computation = Filled(parameters, ready: 30);
        var models = new[]
        {
            Lab14ChartModel.From(computation.Run.Snapshot(30), parameters, computation),
            Lab14ChartModel.Reusable().Update(computation.Run.Provisional(45), parameters, computation,
                Lab14ChartModel.AxesFor(parameters) with { YMin = -2, YMax = 2 }),
            Lab14ChartModel.From(computation.Run.Snapshot(0), parameters, computation),
            Lab14ChartModel.From(computation.Run.Snapshot(1), parameters, computation),
            ModelOf(Defaults() with { ShowReverse = true }, 50),
            ModelOf(Defaults(), 50, compact: true),
            Lab14ChartModel.NotComputed(parameters, 9),
            Lab14ChartModel.NotComputed(Defaults(), 0, caption: false),
        };

        foreach (var model in models)
        {
            var (geometry, layout) = model.Pack();
            layout[StageLayout.VersionIndex].ShouldBe(18);
            layout[StageLayout.KindIndex].ShouldBe(StageLayout.KindRegression);
            StageLayout.KindRegression.ShouldBe(16);

            ShouldBeTheChartOf(Lab14ChartModel.Unpack(geometry, layout), model);
            ShouldBeTheChartOf(model.Copy(), model);
            var (again, againLayout) = Lab14ChartModel.Unpack(geometry, layout).Pack();
            again.SequenceEqual(geometry).ShouldBeTrue();
            againLayout.SequenceEqual(layout).ShouldBeTrue();
        }

        var (g, l) = models[0].Pack();
        var geometry0 = g.ToArray();
        var wrongVersion = l.ToArray();
        wrongVersion[StageLayout.VersionIndex] = 15;
        var wrongKind = l.ToArray();
        wrongKind[StageLayout.KindIndex] = StageLayout.KindCapm;
        var layout0 = l.ToArray();
        Should.Throw<ArgumentException>(() => Lab14ChartModel.Unpack(geometry0, wrongVersion));
        Should.Throw<ArgumentException>(() => Lab14ChartModel.Unpack(geometry0, wrongKind));
        Should.Throw<ArgumentException>(() => Lab14ChartModel.Unpack(geometry0[..^1], layout0));
    }

    [Fact]
    public void Compact_DrawsScatterAndLinesOnlyWithZeroSmallPlotHeight()
    {
        var parameters = Defaults() with { ShowReverse = true, HasExtra = true };
        var full = ModelOf(parameters, 50);

        var model = ModelOf(parameters, 50, compact: true);

        model.IsCompact.ShouldBeTrue();
        model.PointCount.ShouldBe(full.PointCount);
        (model.TrueIntercept, model.OlsIntercept, model.OlsSlope).ShouldBe((full.TrueIntercept, full.OlsIntercept, full.OlsSlope));
        (model.ScatterCaption(En.Lab, En.Lab14), model.MapCaption(En.Lab14), model.ResidualsCaption(En.Lab14)).ShouldBe((null, null, null));
        var lines = Lab14StageSvg.Lines(model);
        lines.True.ShouldNotBeNull();
        lines.Ols.ShouldNotBeNull();
        (lines.WithoutExtra, lines.Reverse, lines.Trial).ShouldBe((null, null, null));
        var (geometry, layout) = model.Pack();
        layout[StageLayout.RegressionSmallPlotHeightIndex].ShouldBe(0);
        full.Pack().Layout[StageLayout.RegressionSmallPlotHeightIndex].ShouldBe(400);
        Lab14ChartModel.Unpack(geometry, layout).IsCompact.ShouldBeTrue();
    }

    [Fact]
    public void Pack_DoesNotAllocateAfterFirstFrame()
    {
        var parameters = Defaults() with { Points = 200 };
        var computation = Filled(parameters);
        var axes = Lab14ChartModel.AxesFor(parameters);
        var snapshots = new[] { 10, 50, 100, 150, 200 }.Select(computation.Run.Snapshot).ToArray();
        var model = Lab14ChartModel.Reusable();
        var (firstGeometry, firstLayout) = model.Update(snapshots[^1], parameters, computation, axes).Pack();
        var firstLength = firstGeometry.Length;
        var allocated = Allocations.Minimum(() =>
        {
            var bytes = 0L;
            foreach (var snapshot in snapshots)
            {
                model.Update(snapshot, parameters, computation, axes);
                var before = GC.GetAllocatedBytesForCurrentThread();
                model.Pack();
                bytes += GC.GetAllocatedBytesForCurrentThread() - before;
            }

            return bytes;
        });

        allocated.ShouldBe(0L);
        var (geometry, layout) = model.Update(snapshots[^1], parameters, computation, axes).Pack();
        Unsafe.AreSame(ref MemoryMarshal.GetReference(layout), ref MemoryMarshal.GetReference(firstLayout)).ShouldBeTrue();
        Unsafe.AreSame(ref MemoryMarshal.GetReference(geometry), ref MemoryMarshal.GetReference(firstGeometry)).ShouldBeTrue();
        geometry.Length.ShouldBe(firstLength);
        var (expectedGeometry, expectedLayout) = Lab14ChartModel.From(snapshots[^1], parameters, computation).Pack();
        geometry.SequenceEqual(expectedGeometry).ShouldBeTrue();
        layout.SequenceEqual(expectedLayout).ShouldBeTrue();
        Should.Throw<InvalidOperationException>(() => Lab14ChartModel.From(snapshots[0], parameters, computation)
            .Update(snapshots[0], parameters, computation, axes));
    }

    private static void ShouldBeTheChartOf(Lab14ChartModel actual, Lab14ChartModel expected)
    {
        (actual.PointCount, actual.SampleSize, actual.Progress, actual.Prefix, actual.FitCount, actual.TagKind)
            .ShouldBe((expected.PointCount, expected.SampleSize, expected.Progress, expected.Prefix, expected.FitCount, expected.TagKind));
        (actual.NoData, actual.HasOlsLine, actual.HasExtra, actual.HasWithoutExtraLine, actual.ShowSquares, actual.ShowReverse)
            .ShouldBe((expected.NoData, expected.HasOlsLine, expected.HasExtra, expected.HasWithoutExtraLine, expected.ShowSquares, expected.ShowReverse));
        (actual.HasCaption, actual.IsHeteroskedastic, actual.MapNoData, actual.IsCompact, actual.PointsOutside)
            .ShouldBe((expected.HasCaption, expected.IsHeteroskedastic, expected.MapNoData, expected.IsCompact, expected.PointsOutside));
        actual.Axes.ShouldBe(expected.Axes);
        new[]
        {
            actual.TrueIntercept, actual.TrueSlope, actual.OlsIntercept, actual.OlsSlope, actual.TrialIntercept, actual.TrialSlope,
            actual.WithoutExtraIntercept, actual.WithoutExtraSlope, actual.ExtraX, actual.ExtraY, actual.ReverseIntercept,
            actual.ReverseSlope, actual.MapSseMin, actual.MapSseMax, actual.XMean, actual.Sxx, actual.LevelBase,
        }.ShouldBe([
            expected.TrueIntercept, expected.TrueSlope, expected.OlsIntercept, expected.OlsSlope, expected.TrialIntercept, expected.TrialSlope,
            expected.WithoutExtraIntercept, expected.WithoutExtraSlope, expected.ExtraX, expected.ExtraY, expected.ReverseIntercept,
            expected.ReverseSlope, expected.MapSseMin, expected.MapSseMax, expected.XMean, expected.Sxx, expected.LevelBase,
        ]);
        (actual.ScatterCaption(En.Lab, En.Lab14), actual.MapCaption(En.Lab14), actual.ResidualsCaption(En.Lab14))
            .ShouldBe((expected.ScatterCaption(En.Lab, En.Lab14), expected.MapCaption(En.Lab14), expected.ResidualsCaption(En.Lab14)));
        for (var t = 0; t < expected.PointCount; t++)
        {
            (actual.PointX(t), actual.PointY(t), actual.Residual(t)).ShouldBe((expected.PointX(t), expected.PointY(t), expected.Residual(t)));
        }

        actual.Residual(expected.PointCount).ShouldBe(expected.Residual(expected.PointCount));
        for (var j = 0; j < Lab14ChartModel.MapSize; j += 4)
        {
            for (var i = 0; i < Lab14ChartModel.MapSize; i += 4)
            {
                actual.MapCell(i, j).ShouldBe(expected.MapCell(i, j));
            }
        }
    }

    // A Lab14Run behind the chart model's seam, recording the highest point read.
    internal sealed class RunComputation(Lab14Run run) : ILab14Computation
    {
        public Lab14Run Run { get; } = run;

        public int HighestPoint { get; private set; } = -1;

        public int Ready => Run.Ready;

        public int Max => Run.Max;

        public void Retarget(Lab14Parameters parameters, Seed seed) => Run.Retarget(parameters, seed);

        public int Fill(int target, int maxItems) => Run.Fill(target, maxItems);

        public Lab14Snapshot Snapshot(int progress) => Run.Snapshot(progress);

        public Lab14Snapshot Provisional(int progress) => Run.Provisional(progress);

        public double X(int point)
        {
            HighestPoint = Math.Max(HighestPoint, point);
            return Run.X(point);
        }

        public double Y(int point)
        {
            HighestPoint = Math.Max(HighestPoint, point);
            return Run.Y(point);
        }
    }

    // Fixed points for a crafted snapshot: the chart model reads X and Y only.
    internal sealed class FixedComputation(double[] xs, double[] ys) : ILab14Computation
    {
        public int Ready => xs.Length;

        public int Max => xs.Length;

        public void Retarget(Lab14Parameters parameters, Seed seed) => throw new NotSupportedException();

        public int Fill(int target, int maxItems) => throw new NotSupportedException();

        public Lab14Snapshot Snapshot(int progress) => throw new NotSupportedException();

        public Lab14Snapshot Provisional(int progress) => throw new NotSupportedException();

        public double X(int point) => xs[point];

        public double Y(int point) => ys[point];
    }
}
