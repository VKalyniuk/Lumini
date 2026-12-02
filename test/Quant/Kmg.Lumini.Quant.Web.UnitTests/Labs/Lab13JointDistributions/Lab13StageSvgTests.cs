using System.Globalization;
using System.Text.RegularExpressions;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB13's SVG stand-in (spec Q-064, The joint chart: SVG stand-in): the circles in whole viewBox
// units in two groups by the slice, the bars and paths with two decimals, formatted invariant
// whatever the current culture.
public class Lab13StageSvgTests
{
    [Fact]
    public void Circles_SwedishCulture_WritesWholeUnitsOnly()
    {
        var model = Lab13ChartModelTests.ModelOf(Lab13ChartModelTests.Defaults() with { ScaleX = 1.3 }, 500);
        var circles = InSwedish(() => Lab13StageSvg.Dots(model));

        // Every point within the axes, in point order within its group, each a whole unit.
        var inside = Enumerable.Range(0, model.PointCount).Where(model.IsPointInside).ToArray();
        inside.Length.ShouldBeGreaterThan(400);
        circles.Out.Concat(circles.In).Count().ShouldBe(inside.Length);
        circles.Out.Select(dot => (dot.Cx, dot.Cy)).ShouldBe(inside.Where(t => !model.IsPointInSlice(t)).Select(t => Whole(model, t)));
        circles.In.Select(dot => (dot.Cx, dot.Cy)).ShouldBe(inside.Where(model.IsPointInSlice).Select(t => Whole(model, t)));
        circles.Out.Concat(circles.In).ShouldAllBe(dot => Regex.IsMatch(dot.Cx, "^[0-9]+$") && Regex.IsMatch(dot.Cy, "^[0-9]+$"));

        // No dots under NoData.
        var none = Lab13StageSvg.Dots(Lab13ChartModel.NotComputed(Lab13ChartModelTests.Defaults(), 500));
        (none.Out.Length, none.In.Length).ShouldBe((0, 0));
    }

    [Fact]
    public void Circles_AreTwoGroupsBySlice()
    {
        var model = Lab13ChartModelTests.ModelOf(Lab13ChartModelTests.Defaults(), 500);

        var (outside, inSlice) = Lab13StageSvg.Dots(model);

        var inside = Enumerable.Range(0, 500).Where(model.IsPointInside).ToArray();
        inSlice.Length.ShouldBe(inside.Count(model.IsPointInSlice));
        outside.Length.ShouldBe(inside.Count(t => !model.IsPointInSlice(t)));
        inSlice.Length.ShouldBeGreaterThan(0);
        outside.Length.ShouldBeGreaterThan(inSlice.Length);

        // A compact stage has no slice highlight: every dot in the one group.
        var compact = Lab13StageSvg.Dots(model, compact: true);
        compact.In.ShouldBeEmpty();
        compact.Out.Length.ShouldBe(inside.Length);
    }

    [Fact]
    public void Paths_Default_WriteTwoDecimals()
    {
        var model = Lab13ChartModelTests.ModelOf(Lab13ChartModelTests.Defaults() with { Correlation = 0.73, ScaleY = 1.37 }, 500);

        var (ellipses, theory, marginals, slice, band) = InSwedish(() => (
            Lab13StageSvg.EllipsePaths(model),
            Lab13StageSvg.SliceTheoryPath(model),
            Lab13StageSvg.MarginalBars(model),
            Lab13StageSvg.SliceBars(model),
            Lab13StageSvg.Band(model)));

        ellipses.Length.ShouldBe(2);
        ellipses.ShouldAllBe(path => path.StartsWith('M') && path.EndsWith('Z'));
        theory.ShouldNotBeNull();
        theory.Count(c => c == 'L').ShouldBe(40);
        marginals.Length.ShouldBeGreaterThan(36);
        slice.ShouldNotBeEmpty();
        band.ShouldNotBeNull();
        var numbers = ellipses.Append(theory)
            .SelectMany(path => Regex.Matches(path, @"[^MLZ ]+").Select(match => match.Value))
            .Concat(marginals.Concat(slice).Append(band.Value).SelectMany(rect => new[] { rect.X, rect.Y, rect.Width, rect.Height }))
            .ToArray();
        numbers.ShouldAllBe(text => Regex.IsMatch(text, @"^-?[0-9]+(\.[0-9]{1,2})?$"));
        numbers.ShouldContain(text => text.Contains('.'));

        // The ellipses only under flag bit 2, the theory only under flag bit 3.
        var studentT = Lab13ChartModelTests.ModelOf(Lab13ChartModelTests.Defaults() with { Family = Lab13Family.StudentT }, 500);
        Lab13StageSvg.EllipsePaths(studentT).ShouldBeEmpty();
        Lab13StageSvg.SliceTheoryPath(studentT).ShouldBeNull();
    }

    [Fact]
    public void YLabelChars_IsWidestScatterOrSliceLabelWithAddedEnds()
    {
        // One y label column for both plots, as the joint kind's one gutter (review round 1, V2):
        // at the defaults the slice's density labels are wider than the scatter's.
        var model = Lab13ChartModelTests.ModelOf(Lab13ChartModelTests.Defaults(), 500);
        static int Widest(IReadOnlyList<double> grid, IReadOnlyList<double> labels) =>
            labels.Select(label => (grid.Contains(label) ? NumberFormat.Plain(label) : ChartTicks.EndLabel(label, count: false)).Length)
                .DefaultIfEmpty(0).Max();
        var scatter = Widest(model.YTicks(), model.YLabelTicks());
        var slice = Widest(model.SliceYTicks(), model.SliceYLabelTicks());
        slice.ShouldBeGreaterThan(scatter);

        Lab13StageSvg.YLabelChars(model).ShouldBe(slice);
    }

    private static T InSwedish<T>(Func<T> action)
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("sv-SE");
            return action();
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    private static (string, string) Whole(Lab13ChartModel model, int t) =>
        (W(model.ViewX(model.PointX(t))), W(model.ViewY(model.PointY(t))));

    private static string W(double value) =>
        ((long)Math.Round(value, MidpointRounding.AwayFromZero)).ToString(CultureInfo.InvariantCulture);
}
