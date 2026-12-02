using System.Text.RegularExpressions;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Bff.IntegrationTests;

// LAB02's one-point marks after review round 1 of spec Q-027 (DEC-205): a dot off the y range is
// clamped to the nearest edge with LAB07's open chevron (CR-1), and a zero-length whisker is not
// drawn (CR-2). After round 2 (UI-2) the chevron is a fixed 6 x 3 px inline SVG in the plot's HTML
// overlay, placed at the dot's centre by percentages and moved in px to the plot side. The seeds are found from the model at the default Exp(1), n = 2 000, 5 sequences:
// at k = 1 the Running means y range is [0, 3.2] and the Error range [0.0153, 1.46].
public partial class QuantBffHostTests
{
    // Sequence 1 draws 5.02 first (error 4.02): above both charts.
    private const string FirstDrawAboveSeed = "00000003";

    // Sequence 1's first error is 0.0133: below the Error chart.
    private const string FirstErrorBelowSeed = "0000003b";

    // Sequence 4's first error is 1.98 (others only): above the Error chart.
    private const string OtherErrorAboveSeed = "00000005";

    // The d of the one path tag of a plot carrying attribute (and data-highlight or not); empty
    // when there is none.
    private static string Lab02MarkPath(string plot, string attribute, bool highlight) =>
        Tags(plot, "path")
            .Where(tag => Regex.IsMatch(tag, $@"\s{attribute}[\s=/>]") && tag.Contains("data-highlight") == highlight)
            .Select(tag => Regex.Match(tag, "\\bd=\"(?<d>[^\"]*)\"").Groups["d"].Value)
            .SingleOrDefault() ?? string.Empty;

    // The off-scale chevrons of a chart (its data-chart wrapper) carrying attribute, in document
    // order: each its inline svg's tag and its polyline's tag.
    private static IReadOnlyList<(string Svg, string Polyline)> Lab02Chevrons(string chart, string attribute) =>
        Regex.Matches(chart, $@"(?<svg><svg\b[^>]*\s{attribute}[\s=/>][^>]*>)\s*(?<polyline><polyline\b[^>]*>)")
            .Select(match => (match.Groups["svg"].Value, match.Groups["polyline"].Value))
            .ToList();

    // The one chevron of a chart with attribute and data-highlight or not; null when there is none.
    private static (string Svg, string Polyline)? Lab02Chevron(string chart, string attribute, bool highlight) =>
        Lab02Chevrons(chart, attribute)
            .Where(chevron => chevron.Svg.Contains("data-highlight") == highlight)
            .Select(chevron => ((string Svg, string Polyline)?)chevron)
            .SingleOrDefault();

    // A chevron's place, its box and its stroke: at the dot's centre (left and top in % of the plot),
    // moved by a margin of offset px; pointing up ("0,3 3,0 6,3") or down ("0,0 3,3 6,0").
    private static void ShouldBeChevron((string Svg, string Polyline)? chevron, string left, string top, string offset, string points, string strokeClass)
    {
        chevron.ShouldNotBeNull();
        var (svg, polyline) = chevron.Value;
        svg.ShouldContain($"style=\"left:{left}%;top:{top}%;margin-top:{offset}px\"");
        svg.ShouldContain("viewBox=\"0 0 6 3\"");
        svg.ShouldContain("width=\"6\"");
        svg.ShouldContain("height=\"3\"");
        svg.ShouldContain("aria-hidden=\"true\"");
        svg.ShouldContain("-translate-x-1/2");
        polyline.ShouldContain($"points=\"{points}\"");
        polyline.ShouldContain($"class=\"{strokeClass}\"");
        polyline.ShouldContain("stroke-width=\"1.5\"");
        polyline.ShouldContain("fill=\"none\"");
    }

    private const string ChevronUp = "0,3 3,0 6,3";
    private const string ChevronDown = "0,0 3,3 6,0";
    private const string HighlightStroke = "stroke-highlight";
    private const string OthersStroke = "stroke-empirical [stroke-opacity:var(--quant-others-alpha)]";

    [Fact]
    public async Task Get_LawOfLargeNumbers_FirstFrameDotAboveAxis_ClampedWithChevron()
    {
        using var client = CreateClient();

        var (response, html) = await GetLawOfLargeNumbers(client, $"?s={FirstDrawAboveSeed}&t=1");
        using var _ = response;
        var island = Lab02IslandHtml(html);
        var plot = Lab02Plot(island, 400);
        var chart = Lab02Chart(island, "running");

        // Sequence 1's dot whole with its centre on the top edge, and below it, on the plot side,
        // an open chevron pointing up in px, not viewBox units (UI-2): its box from 3 + 2 px under
        // the centre (the tip), 6 x 3 px.
        Lab02MarkPath(plot, "data-dot", highlight: true).ShouldBe("M0 0h0");
        ShouldBeChevron(Lab02Chevron(chart, "data-dot-chevron", highlight: true), "0", "0", "5", ChevronUp, HighlightStroke);

        // No chevron left in the plot's viewBox: it is in the HTML overlay, after the plot.
        plot.ShouldNotContain("data-dot-chevron");
        chart.IndexOf("data-dot-chevron", StringComparison.Ordinal).ShouldBeGreaterThan(chart.IndexOf("</svg>", StringComparison.Ordinal));

        // The other four are inside the range: four dots, no chevron.
        Lab02Dots(plot, "data-dot", highlight: false).Count.ShouldBe(4);
        Lab02Chevron(chart, "data-dot-chevron", highlight: false).ShouldBeNull();
        Lab02Chevrons(chart, "data-error-dot-chevron").ShouldBeEmpty();

        // Sequence 1 last: its dot after the others' dots.
        var order = Tags(plot, "path")
            .Where(tag => Regex.IsMatch(tag, @"\sdata-dot[\s=/>]"))
            .Select(tag => tag.Contains("data-highlight"))
            .ToList();
        order.ShouldBe([false, true]);
    }

    [Fact]
    public async Task Get_LawOfLargeNumbers_FirstFrameErrorDotsOffScale_ClampedWithChevron()
    {
        using var client = CreateClient();

        // Above: sequence 1's error 4.02 on the top edge, the chevron below it pointing up.
        var (aboveResponse, aboveHtml) = await GetLawOfLargeNumbers(client, $"?s={FirstDrawAboveSeed}&t=1");
        using (aboveResponse)
        {
            var island = Lab02IslandHtml(aboveHtml);
            var plot = Lab02Plot(island, 200);
            var chart = Lab02Chart(island, "error");
            Lab02MarkPath(plot, "data-error-dot", highlight: true).ShouldBe("M0 0h0");
            ShouldBeChevron(Lab02Chevron(chart, "data-error-dot-chevron", highlight: true), "0", "0", "5", ChevronUp, HighlightStroke);
            plot.ShouldNotContain("data-error-dot-chevron");
            Lab02Dots(plot, "data-error-dot", highlight: false).Count.ShouldBe(4);
        }

        // Below: sequence 1's error 0.0133 on the bottom edge, the chevron above it pointing down.
        var (belowResponse, belowHtml) = await GetLawOfLargeNumbers(client, $"?s={FirstErrorBelowSeed}&t=1");
        using (belowResponse)
        {
            var island = Lab02IslandHtml(belowHtml);
            var plot = Lab02Plot(island, 200);
            var chart = Lab02Chart(island, "error");
            Lab02MarkPath(plot, "data-error-dot", highlight: true).ShouldBe("M0 200h0");
            // The box ends at the tip, 3 + 2 px above the centre: it starts 3 px higher.
            ShouldBeChevron(Lab02Chevron(chart, "data-error-dot-chevron", highlight: true), "0", "100", "-8", ChevronDown, HighlightStroke);
            Lab02Chevron(chart, "data-error-dot-chevron", highlight: false).ShouldBeNull();
        }

        // Another sequence above: a 4px dot (radius 2) with its chevron in the empirical role at
        // the others' alpha.
        var (otherResponse, otherHtml) = await GetLawOfLargeNumbers(client, $"?s={OtherErrorAboveSeed}&t=1");
        using (otherResponse)
        {
            var island = Lab02IslandHtml(otherHtml);
            var plot = Lab02Plot(island, 200);
            var chart = Lab02Chart(island, "error");
            Lab02Dots(plot, "data-error-dot", highlight: false).ShouldContain("M0 0h0");
            ShouldBeChevron(Lab02Chevron(chart, "data-error-dot-chevron", highlight: false), "0", "0", "4", ChevronUp, OthersStroke);
            Lab02Chevron(chart, "data-error-dot-chevron", highlight: true).ShouldBeNull();
        }
    }

    [Fact]
    public async Task Get_LawOfLargeNumbers_ObservationsOneZeroSigma_NoWhisker()
    {
        using var client = CreateClient();

        // Binomial p = 1: σ = 0, the band's half-width at k = 1 is 0 (DEC-205, CR-2).
        var (response, html) = await GetLawOfLargeNumbers(client, "?dist=binom&p=1&n=1&t=1");
        using var _ = response;
        var island = Lab02IslandHtml(html);
        var running = Lab02Plot(island, 400);

        running.ShouldNotContain("data-whisker");
        running.ShouldNotContain("data-band");
        running.ShouldContain("data-mean");
        (Lab02Dots(running, "data-dot", highlight: true).Count + Lab02Dots(running, "data-dot", highlight: false).Count).ShouldBe(5);

        // The text alternative names no band either (DEC-203 amended, UX-1).
        var summary = Regex.Match(island, """<p\b[^>]*\bid="lab02-summary"[^>]*>(?<text>.*?)</p>""", RegexOptions.Singleline);
        summary.Success.ShouldBeTrue("the chart summary is not in the island");
        var text = Text(summary.Groups["text"].Value);
        text.ShouldContain("the mean E[X] as a dashed line;");
        text.ShouldNotContain("vertical bar");
        text.ShouldContain("the error chart is empty: it needs at least 2 observations to show a trend.");
    }

    [Fact]
    public async Task Get_LawOfLargeNumbers_ZeroSigma_NoBandAndSummaryNamesEmptyErrorChart()
    {
        using var client = CreateClient();

        // Binomial p = 1: σ = 0, every running mean is E[X] and every error 0 (DEC-397).
        var (response, html) = await GetLawOfLargeNumbers(client, "?dist=binom&p=1&n=200&t=200");
        using var _ = response;
        var island = Lab02IslandHtml(html);
        var running = Lab02Plot(island, 400);

        running.ShouldNotContain("data-band");
        running.ShouldContain("data-mean");
        Text(island).ShouldNotContain("≈ 95 % band (normal approximation)");
        Text(island).ShouldContain(En.Lab02.ErrorAllZero);

        var summary = Regex.Match(island, """<p\b[^>]*\bid="lab02-summary"[^>]*>(?<text>.*?)</p>""", RegexOptions.Singleline);
        summary.Success.ShouldBeTrue("the chart summary is not in the island");
        var text = Text(summary.Groups["text"].Value);
        text.ShouldContain("the mean E[X] as a dashed line;");
        text.ShouldNotContain("shaded");
        text.ShouldContain("below, the error chart is empty: every error is 0, so there is nothing to show on a log scale.");
    }
}
