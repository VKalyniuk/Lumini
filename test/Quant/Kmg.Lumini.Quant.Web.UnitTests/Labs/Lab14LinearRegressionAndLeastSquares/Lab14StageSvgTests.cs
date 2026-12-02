using System.Globalization;
using System.Text.RegularExpressions;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB14's SVG stand-in (spec Q-066, The scatter, The SSE map and the residual plot): the dots in
// whole viewBox units and the lines with two decimals, formatted invariant whatever the current
// culture; the trial line with its handles, the extra point and the map.
public class Lab14StageSvgTests
{
    [Fact]
    public void Circles_SwedishCulture_WritesWholeUnitsOnly()
    {
        var model = Lab14ChartModelTests.ModelOf(Lab14ChartModelTests.Defaults(), 50);
        (Lab14StageSvg.SvgDot[] Dots, Lab14StageSvg.SvgDot? Newest) circles;
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("sv-SE");
            circles = Lab14StageSvg.Dots(model);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }

        // Every point within the axes but the newest, in point order, each a whole unit.
        var inside = Enumerable.Range(0, model.PointCount - 1).Where(model.IsPointInside).ToArray();
        inside.Length.ShouldBeGreaterThan(40);
        circles.Dots.Select(dot => (dot.Cx, dot.Cy)).ShouldBe(inside.Select(t => Whole(model, t)));
        circles.Dots.ShouldAllBe(dot => Regex.IsMatch(dot.Cx, "^[0-9]+$") && Regex.IsMatch(dot.Cy, "^[0-9]+$"));
        model.IsPointInside(model.PointCount - 1).ShouldBeTrue();
        circles.Newest.ShouldNotBeNull();
        (circles.Newest.Value.Cx, circles.Newest.Value.Cy).ShouldBe(Whole(model, model.PointCount - 1));

        // No dots under NoData.
        var none = Lab14StageSvg.Dots(Lab14ChartModel.NotComputed(Lab14ChartModelTests.Defaults(), 50));
        (none.Dots.Length, none.Newest).ShouldBe((0, null));
    }

    [Fact]
    public void Lines_Default_WritesTwoDecimals()
    {
        var model = Lab14ChartModelTests.ModelOf(Lab14ChartModelTests.Defaults() with { TrialIntercept = 0.35, TrialSlope = 0.47 }, 50);
        Lab14StageSvg.SvgLines lines;
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("sv-SE");
            lines = Lab14StageSvg.Lines(model);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }

        lines.True.ShouldBe(Expected(model, model.TrueIntercept, model.TrueSlope));
        lines.Ols.ShouldBe(Expected(model, model.OlsIntercept, model.OlsSlope));
        lines.Trial.ShouldBe(Expected(model, model.TrialIntercept, model.TrialSlope));
        var texts = new[] { lines.True!.Value, lines.Ols!.Value, lines.Trial!.Value }
            .SelectMany(line => new[] { line.X1, line.Y1, line.X2, line.Y2 }).ToArray();
        texts.ShouldAllBe(text => Regex.IsMatch(text, @"^-?[0-9]+(\.[0-9]{1,2})?$"));
        texts.ShouldContain(text => text.Contains('.'));

        // The least-squares line only when it is defined; the views' lines only when shown.
        Lab14StageSvg.Lines(Lab14ChartModelTests.ModelOf(Lab14ChartModelTests.Defaults(), 1)).Ols.ShouldBeNull();
        (lines.WithoutExtra, lines.Reverse).ShouldBe((null, null));
    }

    [Fact]
    public void StageSvg_DrawsTrialLineHandlesExtraPointAndMap()
    {
        var parameters = Lab14ChartModelTests.Defaults() with
        {
            HasExtra = true, ExtraX = 4, ExtraY = -2, TrialIntercept = 0.5, TrialSlope = 0.25, ShowSquares = true,
        };
        var model = Lab14ChartModelTests.ModelOf(parameters, 30);

        // The trial line over the x axis, and its handles at x = -2 and 2 on it.
        Lab14StageSvg.Lines(model).Trial.ShouldBe(Expected(model, 0.5, 0.25));
        var handles = Lab14StageSvg.Handles(model);
        handles.Select(handle => (handle.Cx, handle.Cy)).ShouldBe([
            (F(model.ViewX(-2)), F(model.ViewY(0))),
            (F(model.ViewX(2)), F(model.ViewY(1))),
        ]);
        handles.ShouldAllBe(handle => handle.Chevron == null);

        // The extra point, and an error segment (and a square) per drawn point plus the extra point.
        Lab14StageSvg.ExtraPoint(model).ShouldBe(new Lab14StageSvg.SvgDot(F(model.ViewX(4)), F(model.ViewY(-2))));
        var (segments, squares) = Lab14StageSvg.Errors(model);
        var inside = Enumerable.Range(0, 30).Count(model.IsPointInside);
        segments.Length.ShouldBe(inside + 1);
        squares.Length.ShouldBe(inside + 1);
        segments[^1].ShouldBe(new Lab14StageSvg.SvgLine(F(model.ViewX(4)), F(model.ViewY(-2)), F(model.ViewX(4)), F(model.ViewY(1.5))));
        Lab14StageSvg.ExtraPoint(Lab14ChartModelTests.ModelOf(Lab14ChartModelTests.Defaults(), 30)).ShouldBeNull();

        // The map: runs covering every cell once, each a heat class; the contours, the ring and the trial point.
        var runs = Lab14StageSvg.MapCells(model);
        runs.ShouldNotBeEmpty();
        runs.ShouldAllBe(run => run.Class != null && run.Class.StartsWith("fill-heat-"));
        var cellWidth = 800.0 / Lab14ChartModel.MapSize;
        runs.Sum(run => Math.Round(double.Parse(run.Width, CultureInfo.InvariantCulture) / cellWidth))
            .ShouldBe(Lab14ChartModel.MapSize * Lab14ChartModel.MapSize);
        Lab14StageSvg.Contours(model).Length.ShouldBeGreaterThan(0);
        Lab14StageSvg.Ring(model).ShouldNotBeNull();
        Lab14StageSvg.MapPoint(model).ShouldBe(new Lab14StageSvg.SvgDot(
            F(Lab14ChartModel.MapViewX(0.5)), F(Lab14ChartModel.MapViewY(0.25))));
    }

    private static (string, string) Whole(Lab14ChartModel model, int t) =>
        (W(model.ViewX(model.PointX(t))), W(model.ViewY(model.PointY(t))));

    private static string W(double value) =>
        ((long)Math.Round(value, MidpointRounding.AwayFromZero)).ToString(CultureInfo.InvariantCulture);

    private static string F(double value) => Math.Round(value, 2).ToString("0.##", CultureInfo.InvariantCulture);

    // The line over [XMin, XMax], each coordinate with two decimals, invariant.
    private static Lab14StageSvg.SvgLine Expected(Lab14ChartModel model, double intercept, double slope) =>
        new(
            F(model.ViewX(model.XMin)), F(model.ViewY(intercept + (slope * model.XMin))),
            F(model.ViewX(model.XMax)), F(model.ViewY(intercept + (slope * model.XMax))));
}
