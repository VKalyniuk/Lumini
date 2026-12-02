using System.Globalization;
using System.Text;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB06's SVG stand-in (spec Q-022, Stage module, The paths chart): the paths' points lists in
// data coordinates, formatted invariant whatever the current culture (review round 1, CR-1).
public class Lab06StageSvgTests
{
    [Fact]
    public void WholePaths_SwedishCulture_WritesAsciiMinus()
    {
        // p 0.3: the walks drift down, so the drawn paths hold negative positions.
        var model = Lab06ChartModelTests.ModelOf(Lab06ChartModelTests.Small(), 20);
        var paths = new string[model.DrawnPathCount];
        var indices = Enumerable.Range(0, model.PointsPerPath).ToArray();
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("sv-SE");
            Lab06StageSvg.WholePaths(model, indices, paths, new StringBuilder());
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }

        string.Concat(paths).ShouldContain('-');
        paths.ShouldAllBe(points => !points.Contains('−'));
        paths.ShouldBe(Expected(model, indices));
    }

    [Fact]
    public void WholePaths_InvariantCulture_WritesWholeNumbersAsZeroFormat()
    {
        var model = Lab06ChartModelTests.ModelOf(Lab06ChartModelTests.Small(), 20);
        var paths = new string[model.DrawnPathCount];
        var indices = new[] { 0, 3, 7, model.PointsPerPath - 1 };
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            Lab06StageSvg.WholePaths(model, indices, paths, new StringBuilder());
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }

        paths.ShouldBe(Expected(model, indices));
    }

    // "k,S" pairs joined by a space, each number formatted invariant as "0".
    [Fact]
    public void PositionsXLabels_LargeKTilted_EndPrintsExactLatticeValue()
    {
        // K 10000, p 0.7: the outermost lattice position 4228 is labelled exactly, grouped, not "4230" (A4).
        var model = Lab06ChartModel.NotComputed(Lab06ChartModelTests.Small(0.7, 10000), 10000);

        var positionsX = Lab06StageSvg.PositionsXLabels(model);
        var pathsY = Lab06StageSvg.PathsYLabels(model);

        positionsX.AddedHigh.ShouldBeTrue();
        positionsX.Ticks[^1].ShouldBe(4228);
        positionsX.Texts[^1].ShouldBe("4 228");
        pathsY.Texts.ShouldBe(positionsX.Texts);
    }

    private static string[] Expected(Lab06ChartModel model, int[] indices) =>
        Enumerable.Range(0, model.DrawnPathCount)
            .Select(j => string.Join(' ', indices.Select(i => string.Create(
                CultureInfo.InvariantCulture, $"{model.PathK(i):0},{model.PathY(j, i):0}"))))
            .ToArray();
}
