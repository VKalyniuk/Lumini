using System.Globalization;
using System.Text.RegularExpressions;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB09's SVG stand-in (spec Q-031, The scatter, question 15): the dots in whole viewBox units and
// the lines with two decimals, formatted invariant whatever the current culture.
public class Lab09StageSvgTests
{
    [Fact]
    public void Circles_SwedishCulture_WritesWholeUnitsOnly()
    {
        var model = Lab09ChartModelTests.ModelOf(Lab09ChartModelTests.Defaults(), 120);
        var previous = CultureInfo.CurrentCulture;
        (Lab09StageSvg.SvgDot[] Dots, Lab09StageSvg.SvgDot? Newest) circles;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("sv-SE");
            circles = Lab09StageSvg.Dots(model);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }

        // Every point within the axes but the newest, in period order, each a whole unit.
        var inside = Enumerable.Range(0, model.PointCount - 1).Where(model.IsPointInside).ToArray();
        inside.Length.ShouldBeGreaterThan(100);
        circles.Dots.Select(dot => (dot.Cx, dot.Cy)).ShouldBe(inside.Select(t => Whole(model, t)));
        circles.Dots.ShouldAllBe(dot => Regex.IsMatch(dot.Cx, "^[0-9]+$") && Regex.IsMatch(dot.Cy, "^[0-9]+$"));
        model.IsPointInside(model.PointCount - 1).ShouldBeTrue();
        circles.Newest.ShouldNotBeNull();
        (circles.Newest.Value.Cx, circles.Newest.Value.Cy).ShouldBe(Whole(model, model.PointCount - 1));

        // No dots under NoData.
        var none = Lab09StageSvg.Dots(Lab09ChartModel.NotComputed(Lab09ChartModelTests.Defaults(), 120));
        (none.Dots.Length, none.Newest).ShouldBe((0, null));
    }

    [Fact]
    public void Lines_Default_WritesTwoDecimals()
    {
        var model = Lab09ChartModelTests.ModelOf(Lab09ChartModelTests.Defaults(), 120);
        var previous = CultureInfo.CurrentCulture;
        (Lab09StageSvg.SvgLine? True, Lab09StageSvg.SvgLine? Ols) lines;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("sv-SE");
            lines = Lab09StageSvg.Lines(model);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }

        lines.True.ShouldBe(Expected(model, model.TrueIntercept, model.TrueSlope));
        lines.Ols.ShouldBe(Expected(model, model.OlsIntercept, model.OlsSlope));
        var texts = new[] { lines.True!.Value, lines.Ols!.Value }.SelectMany(line => new[] { line.X1, line.Y1, line.X2, line.Y2 }).ToArray();
        texts.ShouldAllBe(text => Regex.IsMatch(text, @"^-?[0-9]+(\.[0-9]{1,2})?$"));
        texts.ShouldContain(text => text.Contains('.'));

        // The OLS line only when it is defined.
        Lab09StageSvg.Lines(Lab09ChartModelTests.ModelOf(Lab09ChartModelTests.Defaults(), 1)).Ols.ShouldBeNull();
    }

    private static (string, string) Whole(Lab09ChartModel model, int t) =>
        (W(model.ViewX(model.PointX(t))), W(model.ViewY(model.PointY(t))));

    private static string W(double value) =>
        ((long)Math.Round(value, MidpointRounding.AwayFromZero)).ToString(CultureInfo.InvariantCulture);

    // The line over [LineFrom, LineTo], each coordinate with two decimals, invariant.
    private static Lab09StageSvg.SvgLine Expected(Lab09ChartModel model, double intercept, double slope)
    {
        static string F(double value) => Math.Round(value, 2).ToString("0.##", CultureInfo.InvariantCulture);
        var (from, to) = (model.LineFrom, model.LineTo);
        return new Lab09StageSvg.SvgLine(
            F(model.ViewX(from)), F(model.ViewY(intercept + (slope * from))),
            F(model.ViewX(to)), F(model.ViewY(intercept + (slope * to))));
    }
}
