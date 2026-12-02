using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB02's SVG stand-in (spec Q-027 rule 9, end labels "Same in the SVG and on the canvas"): the y
// labels of the Running means chart, thinned without script per band of container widths, show
// the set the canvas draws at that width, up to the widest stage.
public class Lab02StageSvgTests
{
    // The default Exp(1) Running means axis: grid ticks 0..3, the added top end 3.2, on the 800 x 400
    // viewBox; the shared y label column is six characters wide (the Error chart's "0.0153").
    private const double YMax = 3.2;
    private const double Height = 400;
    private const int YChars = 6;
    private static readonly double[] Grid = [0, 1, 2, 3];
    private static readonly double[] LabelTicks = [0, 1, 2, 3, 3.2];

    // One rem in px, as the canvas's tokens.rootPx.
    private const double RemPx = 16;

    // The chart containers at 1280, 1440 and 1920 px viewports, in rem (the stage is capped above).
    public static TheoryData<double, bool> Containers => new()
    {
        { 51.625, false },
        { 61.625, true },
        { 63.625, true },
    };

    private static double ViewY(double tick) => Height - (tick / YMax * Height);

    private static Lab02StageSvg.AxisText RunningY() =>
        Lab02StageSvg.AxisText.ForY(Lab02StageSvg.AxisLabels.Of(Grid, LabelTicks, count: false), ViewY, Height, YChars);

    // The canvas's decision (lab-stage/core.js measure and drawPlotAxes, lab-stage/kinds/*.js measure) at a container width, in px: the
    // gutter is the y title's line, the widest label measured (six mono characters) and two column
    // gaps; the plot's height half its width; y labels a tick row (1rem) high, YThinGapRem apart;
    // clearEnds then thin.
    private static HashSet<int> CanvasVisible(double containerRem)
    {
        var gutter = (Lab01ChartModel.TitleLineRem + (YChars * Lab01ChartModel.CharRem) + (2 * Lab01ChartModel.ColumnGapRem)) * RemPx;
        var plotHeight = ((containerRem * RemPx) - gutter) * Height / Lab02ChartModel.ViewBoxWidth;
        var positions = LabelTicks.Select(tick => tick / YMax * plotHeight).ToArray();
        var widths = LabelTicks.Select(_ => Lab01ChartModel.XLabelRowRem * RemPx).ToArray();
        var gap = Lab01ChartModel.YThinGapRem * RemPx;
        var axis = Lab02StageSvg.AxisLabels.Of(Grid, LabelTicks, count: false);
        return axis.Visible(positions, widths, plotHeight, gap);
    }

    // The labels a class list shows at a container width: the last band at or below it that names
    // the label decides, as the container queries cascade.
    private static HashSet<int> ShownAt(IReadOnlyList<string> classes, double containerRem)
    {
        var shown = new HashSet<int>();
        for (var i = 0; i < classes.Count; i++)
        {
            var tokens = classes[i].Split(' ', StringSplitOptions.RemoveEmptyEntries);
            bool? visible = null;
            foreach (var band in ChartTickBands.StageBands.Where(b => b.MinRem <= containerRem))
            {
                if (tokens.Contains(band.Show))
                {
                    visible = true;
                }
                else if (tokens.Contains(band.Hide))
                {
                    visible = false;
                }
            }

            visible.ShouldNotBeNull($"label {i} has no class for the floor band");
            if (visible.Value)
            {
                shown.Add(i);
            }
        }

        return shown;
    }

    [Theory]
    [MemberData(nameof(Containers))]
    public void ForY_WideStage_ShowsCanvasLabelSet(double containerRem, bool keepsThree)
    {
        var y = RunningY();

        var shown = ShownAt(y.Classes, containerRem);

        shown.Order().ShouldBe(CanvasVisible(containerRem).Order(), $"container {containerRem}rem");
        shown.Contains(3).ShouldBe(keepsThree, "the regular label 3 beside the added end 3.2");
        shown.ShouldContain(4);
    }

    [Fact]
    public void ForY_OnlyLiteralClassesFromStageBands()
    {
        var literal = ChartTickBands.StageBands.SelectMany(band => new[] { band.Show, band.Hide }).ToHashSet(StringComparer.Ordinal);

        var y = RunningY();

        y.Classes.SelectMany(list => list.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            .ShouldAllBe(name => literal.Contains(name));
    }
}
