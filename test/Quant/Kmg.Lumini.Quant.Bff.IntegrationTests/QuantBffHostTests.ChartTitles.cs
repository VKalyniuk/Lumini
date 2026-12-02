using System.Net;
using System.Text.RegularExpressions;

namespace Kmg.Lumini.Quant.Bff.IntegrationTests;

// The charts' y titles in the prerender and the no-script view (spec Q-025, F08, DEC-190): a
// ChartYTitle box over the plot row and the x-tick row, its title absolute and out of the row
// flow, its column's width a step from one line to two from the title's measured width.
public partial class QuantBffHostTests
{
    // The ChartYTitle box of a chart: the relative outer div, the absolute centring box and the
    // title span.
    private static readonly Regex ChartYTitleBox = new(
        """<div class="relative (?<placement>[^"]*?) text-label" style="width:(?<lines>[^"]*)">\s*"""
        + """<div class="absolute inset-0 flex flex-col items-center justify-center-safe">\s*"""
        + """<span data-y-title style="max-height:(?<extent>[^"]*)" class="(?<titleClass>[^"]*)">(?<title>[^<]*)</span>\s*"""
        + """<span class="h-6 shrink-0" aria-hidden="true"></span>""",
        RegexOptions.Singleline);

    [Fact]
    public async Task Get_Distributions_ChartYTitleOutOfRowFlow()
    {
        using var client = CreateClient();

        foreach (var (query, title, oneLine, twoLine, extent) in new[]
                 {
                     ("", "Density", "3.55em", "3.55em",
                         "calc(3.55em - clamp(0em, (3.55em - 100%) * 1000, 0em) - clamp(0em, (3.55em - 100%) * 1000, 0em))"),
                     ("?y=freq", "Frequency (share of observations)", "15.85em", "8.05em",
                         "calc(15.85em - clamp(0em, (15.85em - 100%) * 1000, 7.8em) - clamp(0em, (8.05em - 100%) * 1000, 1.6em))"),
                 })
        {
            var (response, html) = await GetDistributions(client, query);
            using var _ = response;
            var chart = StageChart(IslandHtml(html));

            // One title, spanning the plot row and the x-tick row, out of the row flow: absolute in
            // its box, so no row grows with it; never kept on one line.
            var box = ChartYTitleBox.Matches(chart).ShouldHaveSingleItem();
            box.Groups["placement"].Value.ShouldBe("col-start-1 row-start-1 row-span-2");
            box.Groups["title"].Value.ShouldBe(title);
            box.Groups["titleClass"].Value.Split(' ').ShouldNotContain("max-h-full");

            // The title's span is as tall as its widest wrapped line: L, W2 or W3 against the box's
            // height (spec Q-025, open question 23).
            WebUtility.HtmlDecode(box.Groups["extent"].Value).ShouldBe(extent);
            box.Groups["titleClass"].Value.Split(' ').ShouldNotContain("whitespace-nowrap");

            // The column steps from one line to two (L > S1) and from two to three (also W2 > S2) at
            // the title's measured widths.
            var lines = WebUtility.HtmlDecode(box.Groups["lines"].Value);
            lines.ShouldStartWith($"calc(clamp(1lh, 1lh + ({oneLine} - ((100cqw - 1lh - 1rem - ");
            lines.ShouldContain(") * 0.5 + 1.5rem)) * 1000, 2lh) + clamp(0lh, min(");
            lines.ShouldContain($"{oneLine} - ((100cqw - 1lh - 1rem - ");
            lines.ShouldContain($"{twoLine} - ((100cqw - 2lh - 1rem - ");
            lines.ShouldEndWith(") * 0.5 + 1.5rem)) * 1000, 1lh))");

            // No rotated title is left in the grid's flow.
            Regex.IsMatch(chart, """<span class="col-start-1[^"]*\brotate-180\b""").ShouldBeFalse("an in-flow rotated y title is still in the chart");
        }
    }

    [Fact]
    public async Task Get_LawOfLargeNumbers_ChartYTitleSpansPlotAndTickRows()
    {
        using var client = CreateClient();

        var (response, html) = await GetLawOfLargeNumbers(client);
        using var _ = response;
        var island = Lab02IslandHtml(html);

        string? shared = null;
        foreach (var (chart, title, extent) in new[]
                 {
                     ("running", "Running mean x̄ₖ",
                         "calc(7.65em - clamp(0em, (7.65em - 100%) * 1000, 3.8em) - clamp(0em, (3.85em - 100%) * 1000, 0em))"),
                     ("error", "Error |x̄ₖ − E[X]|",
                         "calc(6.7em - clamp(0em, (6.7em - 100%) * 1000, 3.15em) - clamp(0em, (3.55em - 100%) * 1000, 1.3em))"),
                 })
        {
            var text = Lab02Chart(island, chart);

            // One title, over the plot row (row 1) and the x-tick row (row 2) - never the x title's
            // row 3 - and out of the row flow.
            var box = ChartYTitleBox.Matches(text).ShouldHaveSingleItem($"the {chart} chart has not exactly one ChartYTitle");
            box.Groups["placement"].Value.ShouldBe("col-start-1 row-start-1 row-span-2");
            WebUtility.HtmlDecode(box.Groups["title"].Value).ShouldBe(title);
            box.Groups["titleClass"].Value.Split(' ').ShouldNotContain("max-h-full");
            WebUtility.HtmlDecode(box.Groups["extent"].Value).ShouldBe(extent, $"the {chart} title's span is not its own title's extent");
            box.Groups["titleClass"].Value.Split(' ').ShouldNotContain("whitespace-nowrap");
            Regex.IsMatch(text, """<div class="relative col-start-3 row-start-1">\s*<div\b[^>]*\bdata-dot-grid\b[^>]*></div>\s*<svg\b""").ShouldBeTrue($"the {chart} plot is not in row 1");
            Regex.IsMatch(text, """<div class="relative col-start-3 row-start-2 mt-2 h-4 """).ShouldBeTrue($"the {chart} x-tick row is not row 2");
            Regex.IsMatch(text, """<span class="col-start-1[^"]*\brotate-180\b""").ShouldBeFalse($"an in-flow rotated y title is still in the {chart} chart");

            // Both charts take one column, the wider of the two titles' columns, each stepped by its
            // own chart's span: Running means' (800 x 400) and Error's (800 x 200).
            var lines = WebUtility.HtmlDecode(box.Groups["lines"].Value);
            lines.ShouldStartWith("max(calc(clamp(1lh, 1lh + (7.65em - ((100cqw - 1lh - 1rem - ");
            lines.ShouldContain(") * 0.5 + 1.5rem)) * 1000, 2lh)");
            lines.ShouldContain("3.85em - ((100cqw - 2lh - 1rem - ");
            lines.ShouldContain("), calc(clamp(1lh, 1lh + (6.7em - ((100cqw - 1lh - 1rem - ");
            lines.ShouldContain(") * 0.25 + 1.5rem)) * 1000, 2lh)");
            lines.ShouldContain("3.55em - ((100cqw - 2lh - 1rem - ");
            lines.ShouldEndWith(") * 0.25 + 1.5rem)) * 1000, 1lh)))");
            shared ??= lines;
            lines.ShouldBe(shared, "the two charts' y title columns differ, so their x axes do not line up");
        }
    }
}
