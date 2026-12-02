using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB07's SVG stand-in (spec Q-056, rule 9): the small pair's x and y labels thin at the y label
// column both views draw below 768 px, SmallLabelChars, not at each plot's own column. The wide
// model is N 5 000 at R 2 (10 000 points): its spread labels reach three characters ("120") and
// the convergence's x labels, thinned at that column, part from those thinned at its own.
public class Lab07StageSvgTests
{
    [Fact]
    public void SmallLabelChars_ConvergenceNeverWider_SpreadSetsSharedColumn()
    {
        foreach (var model in Models())
        {
            var convergence = Chars(Lab07StageSvg.ConvergenceYLabels(model));
            var spread = Chars(Lab07StageSvg.SpreadYLabels(model));

            convergence.ShouldBe(1);
            spread.ShouldBeGreaterThanOrEqualTo(convergence);
            Lab07StageSvg.SmallLabelChars(model).ShouldBe(spread);
        }

        Lab07StageSvg.SmallLabelChars(Lab07ChartModelTests.ModelOf(Lab07ChartModelTests.Small(), 200, compact: true)).ShouldBe(0);
    }

    [Fact]
    public void ConvergenceAxis_SpreadLabelsWider_ThinsAtSharedColumn()
    {
        var model = Wide();
        var shared = Lab07StageSvg.SmallLabelChars(model);
        var own = Chars(Lab07StageSvg.ConvergenceYLabels(model));
        shared.ShouldBeGreaterThan(own);

        var (x, y) = Lab07StageSvg.ConvergenceAxes(model);
        var (sharedX, sharedY) = Lab07StageSvg.ConvergenceAxes(model, shared);
        var (ownX, _) = Lab07StageSvg.ConvergenceAxes(model, own);

        x.Classes.ShouldBe(sharedX.Classes);
        y.Classes.ShouldBe(sharedY.Classes);
        x.Classes.ShouldNotBe(ownX.Classes);
    }

    [Fact]
    public void SpreadAxis_ConvergenceLabelsWider_ThinsAtSharedColumn()
    {
        // The convergence's y labels are one character, so the spread's own column is the shared
        // one today; the builder still thins at the column it is given, so a wider shared column
        // set by the other plot's labels would thin the spread's labels with it.
        var model = Wide();
        var shared = Lab07StageSvg.SmallLabelChars(model);

        var (x, y) = Lab07StageSvg.SpreadAxes(model);
        var (sharedX, sharedY) = Lab07StageSvg.SpreadAxes(model, shared);
        var (widerX, _) = Lab07StageSvg.SpreadAxes(model, shared + 4);

        x.Classes.ShouldBe(sharedX.Classes);
        y.Classes.ShouldBe(sharedY.Classes);
        x.Classes.ShouldNotBe(widerX.Classes);
    }

    private static Lab07ChartModel Wide() =>
        Lab07ChartModelTests.ModelOf(Lab07ChartModelTests.Small(5_000, replicates: 2), 5_000);

    private static IEnumerable<Lab07ChartModel> Models() =>
    [
        Lab07ChartModelTests.ModelOf(Lab07ChartModelTests.Small(), 0),
        Lab07ChartModelTests.ModelOf(Lab07ChartModelTests.Small(), 400),
        Lab07ChartModelTests.ModelOf(Lab07ChartModelTests.Small(20, Lab07Estimator.MeanValue, 1), 20),
        Wide(),
    ];

    private static int Chars(Lab02StageSvg.AxisLabels axis) =>
        axis.Texts.Select(label => label.Length).DefaultIfEmpty(0).Max();
}
