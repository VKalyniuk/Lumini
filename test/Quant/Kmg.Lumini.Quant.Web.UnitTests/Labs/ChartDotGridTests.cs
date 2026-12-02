using System.Globalization;
using System.Text.RegularExpressions;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// The SVG stand-in's dot grid (spec Q-056, rules 2 and 7): the overlay's inset and the fade's
// path over the bars.
public class ChartDotGridTests
{
    [Fact]
    public void FadePath_NoRects_Empty()
    {
        ChartDotGrid.FadePath([]).ShouldBeEmpty();
    }

    [Fact]
    public void FadePath_TwoRects_OneClosedSubpathEach()
    {
        var path = ChartDotGrid.FadePath([(10, 20, 30, 40), (50, 60, 70, 80)]);

        path.ShouldBe("M10 20h30v40h-30ZM50 60h70v80h-70Z");
        Regex.Matches(path, "M").Count.ShouldBe(2);
        Regex.Matches(path, "Z").Count.ShouldBe(2);
    }

    [Fact]
    public void FadePath_Rects_SameWinding()
    {
        // A rect with a negative width or height is drawn from its other corner, so every subpath
        // turns the same way and overlaps union under nonzero.
        var path = ChartDotGrid.FadePath([(10, 20, 30, 40), (40, 60, -30, -40), (5, 5, 0, 10)]);

        path.ShouldBe("M10 20h30v40h-30ZM10 20h30v40h-30ZM5 5h0v10h-0Z");
        foreach (Match subpath in Regex.Matches(path, @"M[^Z]*Z"))
        {
            subpath.Value.ShouldMatch(@"^M[-\d.]+ [-\d.]+h[\d.]+v[\d.]+h-[\d.]+Z$");
        }
    }

    [Fact]
    public void FadePath_Values_InvariantTwoDecimals()
    {
        var culture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");

            ChartDotGrid.FadePath([(1.234, 5.678, 10.5, 2.001)]).ShouldBe("M1.23 5.68h10.5v2h-10.5Z");
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }

    [Fact]
    public void Style_InsetsWidenedByHalfDot()
    {
        ChartDotGrid.Style().ShouldBe("top:-0.75px; right:-0.75px; bottom:0.75px; left:0.75px");
    }
}
