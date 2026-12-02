using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Text;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Kmg.Lumini.Quant.Bff.IntegrationTests;

// The LAB02 page (spec Q-011, task 14): static SSR around a prerendered WebAssembly island, both
// charts as inline SVG, the DEC-54 state above Lab02.WorkWarningLevel. The route is also covered
// by Get_EveryComponentRoute_SetsOnlyAllowListedCookies (QuantBffHostTests.cs).
public partial class QuantBffHostTests
{
    private const string LawOfLargeNumbersPath = "/labs/law-of-large-numbers";

    private const string Lab02LabTypeName = "Kmg.Lumini.Quant.Web.Labs.Lab02Lab";

    // n × M above the level (5 M > 100 000): nothing is computed in advance (DEC-54).
    private const string AboveLevelQuery = "?n=100000&seqs=50";

    private const string AboveLevelCaption = "Too many draws to compute in advance - this run is computed in your browser.";

    private async Task<(HttpResponseMessage Response, string Html)> GetLawOfLargeNumbers(HttpClient client, string query = "")
    {
        var response = await client.GetAsync(LawOfLargeNumbersPath + query, Cancellation);
        var html = await response.Content.ReadAsStringAsync(Cancellation);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (response, html);
    }

    // The start marker of the Lab02Lab island.
    private static Match Lab02IslandStart(string html) =>
        ComponentMarker.Matches(html)
            .Where(match => JsonDocument.Parse(match.Groups["json"].Value).RootElement
                .TryGetProperty("typeName", out var typeName) && typeName.GetString() == Lab02LabTypeName)
            .ToList()
            .ShouldHaveSingleItem("the page holds not exactly one Lab02Lab island marker");

    private static JsonElement Lab02IslandMarker(string html) =>
        JsonDocument.Parse(Lab02IslandStart(html).Groups["json"].Value).RootElement;

    // The island's prerendered HTML, between its start marker and the end marker of its prerender id.
    private static string Lab02IslandHtml(string html)
    {
        var start = Lab02IslandStart(html);
        var prerenderId = Lab02IslandMarker(html).GetProperty("prerenderId").GetString();
        prerenderId.ShouldNotBeNullOrEmpty();
        var end = html.IndexOf($"<!--Blazor:{{\"prerenderId\":\"{prerenderId}\"}}-->", start.Index + start.Length, StringComparison.Ordinal);
        end.ShouldBeGreaterThan(start.Index, "the island's end marker is not in the page");
        return html[(start.Index + start.Length)..end];
    }

    // The plot SVG of a LAB02 chart by its viewBox height: 400 Running means, 200 Error.
    private static string Lab02Plot(string island, int height)
    {
        var plot = Regex.Match(island, $"""<svg\b[^>]*\bviewBox="0 0 800 {height}"[^>]*>.*?</svg>""", RegexOptions.Singleline);
        plot.Success.ShouldBeTrue($"the chart on the 800 x {height} viewBox is not in the island");
        return plot.Value;
    }

    // The full-form wrapper of a LAB02 chart (data-chart="running" or "error"): its text and its plot.
    private static string Lab02Chart(string island, string chart)
    {
        var start = Regex.Match(island, $"""<div\b[^>]*\bdata-chart="{chart}"[^>]*>""");
        start.Success.ShouldBeTrue($"the {chart} chart is not in the island");
        var next = island.IndexOf("data-chart=", start.Index + start.Length, StringComparison.Ordinal);
        var end = next < 0 ? island.IndexOf("<figcaption", start.Index, StringComparison.Ordinal) : next;
        end.ShouldBeGreaterThan(start.Index);
        return island[start.Index..end];
    }

    // The Error chart's overlay over the whole chart (spec Q-025, DEC-191): the grid's last child,
    // over the y title, the y labels, the plot and the x-tick row, from its start to the chart's end.
    private static string Lab02ErrorOverlay(string island)
    {
        var chart = Lab02Chart(island, "error");
        var start = Regex.Match(chart, """<div\b[^>]*\bclass="relative col-span-3 col-start-1 row-span-2 row-start-1 pointer-events-none"[^>]*>""");
        start.Success.ShouldBeTrue("the Error chart has no overlay over the whole chart");
        return chart[start.Index..];
    }

    // The text of a readout's large value (data-readout="mean" and so on).
    private static string Lab02Readout(string island, string readout)
    {
        var value = Regex.Match(island, $"""<span\b[^>]*\bdata-readout="{readout}"[^>]*>(?<content>.*?)</span>\s*</td>""", RegexOptions.Singleline);
        value.Success.ShouldBeTrue($"the readout '{readout}' is not in the island");
        return PlainText(value.Groups["content"].Value);
    }

    [Fact]
    public async Task Get_LawOfLargeNumbers_RendersTitlePaperExplanationAndFormulasOnTheServer()
    {
        using var client = CreateClient();

        var (response, html) = await GetLawOfLargeNumbers(client);
        using var _ = response;
        var text = Text(html);

        text.ShouldContain("<title>Law of large numbers - Quant</title>");
        Regex.IsMatch(text, """<meta\s+name="description"\s+content="Watch running averages of random draws settle on the true mean, see how fast the error shrinks, and meet a distribution where they never settle\."\s*/?>""")
            .ShouldBeTrue("the meta description is not in the page");
        Regex.IsMatch(html, @"<h1\b[^>]*>Law of large numbers</h1>").ShouldBeTrue("the static h1 is not in the page");

        // Caveats are static, after the island.
        var island = Lab02IslandHtml(html);
        var after = Text(html[(html.IndexOf(island, StringComparison.Ordinal) + island.Length)..]);
        after.ShouldContain("Caveats");
        after.ShouldContain("The band is a normal approximation");
        after.ShouldContain("over a long run most paths leave it at some point.");

        // The paper section in the island's prerender (spec Q-049, B1, E1): the summary, every
        // paragraph of the essay, the citation line.
        ShouldRenderPaperSection(island, En.Lab02.Paper, En.Lab02.PaperLanguage, Lab02Text.PaperIsBook);

        // What you see, Theory and Try this are in the island's prerender, in reading order.
        var islandText = Text(island);
        islandText.ShouldContain("Each line is one sequence of independent draws from the distribution you choose.");
        var whatYouSee = island.IndexOf("id=\"lab02-whatyousee-heading\"", StringComparison.Ordinal);
        var theory = island.IndexOf("id=\"lab02-theory-heading\"", StringComparison.Ordinal);
        var tryThis = island.IndexOf("id=\"lab02-trythis-heading\"", StringComparison.Ordinal);
        whatYouSee.ShouldBeGreaterThan(island.IndexOf("aria-label=\"Playback\"", StringComparison.Ordinal));
        theory.ShouldBeGreaterThan(whatYouSee);
        tryThis.ShouldBeGreaterThan(theory);
        islandText.ShouldContain("Most paths stay in the band");

        // Theory: the lead, then the default Exponential's formulas as MathML - the running mean,
        // the band, E[X] and σ (Q11).
        islandText.ShouldContain("their running average converges to that mean as k grows - the law of large numbers.");
        Regex.Matches(island, """<math xmlns="http://www.w3.org/1998/Math/MathML" display="(block|inline)">""").Count
            .ShouldBe(4, "the running mean, the band, E[X] and σ are not MathML in the server's HTML");
    }

    [Fact]
    public async Task Get_LawOfLargeNumbers_PrerendersTheIslandAsWebAssemblyComponent()
    {
        using var client = CreateClient();

        var (response, html) = await GetLawOfLargeNumbers(client);
        using var _ = response;

        var marker = Lab02IslandMarker(html);
        marker.GetProperty("type").GetString().ShouldBe("webassembly");
        marker.GetProperty("assembly").GetString().ShouldBe("Kmg.Lumini.Quant.Web");
        marker.GetProperty("prerenderId").GetString().ShouldNotBeNullOrEmpty();
        var island = Lab02IslandHtml(html);
        island.ShouldContain("<svg");
        island.ShouldContain("data-lab-stage");

        // The h1 stays static, outside the island.
        island.ShouldNotContain("<h1");
    }

    [Fact]
    public async Task Get_LawOfLargeNumbers_PrerendersControlsDisabled()
    {
        using var client = CreateClient();

        var (response, html) = await GetLawOfLargeNumbers(client);
        using var _ = response;
        var island = Lab02IslandHtml(html);

        var controls = Tags(island, "button").Concat(Tags(island, "input")).Concat(Tags(island, "select")).ToList();
        controls.Count.ShouldBeGreaterThan(20);
        controls.Where(tag => !Regex.IsMatch(tag, @"\sdisabled[\s=>/]")).ShouldBeEmpty("a control is not disabled");

        Regex.IsMatch(island, """<button\b[^>]*\baria-label="Share link"[^>]*>""").ShouldBeTrue("Share is not in the island");
        Regex.IsMatch(island, """<div\b[^>]*\brole="radiogroup"[^>]*\bdata-lab-choice="dist"[^>]*>""")
            .ShouldBeTrue("the distribution control is not a radio group");

        // Six distributions and the x-axis's Log / Linear.
        Tags(island, "button").Count(tag => tag.Contains("role=\"radio\"")).ShouldBe(8);

        // The default Exponential's rate, then Observations n (the ladder) and Sequences M.
        Tags(island, "input").Where(tag => tag.Contains("type=\"range\"") && tag.Contains("data-lab-param="))
            .Select(tag => Regex.Match(tag, "data-lab-param=\"([^\"]*)\"").Groups[1].Value)
            .ShouldBe(["exp-rate", "n", "seqs"]);
        var observations = Tags(island, "input").Single(tag => tag.Contains("data-lab-param=\"n\""));
        observations.ShouldContain("min=\"0\"");
        observations.ShouldContain("max=\"15\"");
        Text(observations).ShouldContain($"aria-valuetext=\"2{Nnbsp}000\"");
        var sequences = Tags(island, "input").Single(tag => tag.Contains("data-lab-param=\"seqs\""));
        sequences.ShouldContain("min=\"1\"");
        sequences.ShouldContain("max=\"50\"");
        sequences.ShouldContain("value=\"5\"");
        Text(island).ShouldContain("Sequences");

        // Show band, a checkbox, checked by default.
        var band = Tags(island, "input").Single(tag => tag.Contains("type=\"checkbox\""));
        band.ShouldContain("data-lab-band");
        band.ShouldContain("checked");
        Text(island).ShouldContain("Show band");

        Tags(island, "select").ShouldHaveSingleItem();
        Tags(island, "input").Count(tag => tag.Contains("aria-label=\"Progress\"")).ShouldBe(1);
    }

    [Fact]
    public async Task Get_LawOfLargeNumbers_WithQuery_PrerendersThatState()
    {
        using var client = CreateClient();

        var (response, html) = await GetLawOfLargeNumbers(client, "?dist=normal&mu=1&sigma=2&n=200&seqs=3&t=150&s=00c0ffee");
        using var _ = response;
        var island = Lab02IslandHtml(html);
        var text = Text(island);

        Regex.IsMatch(island, """<button\b[^>]*\brole="radio"[^>]*\baria-checked="true"[^>]*>\s*Normal\s*</button>""")
            .ShouldBeTrue("the Normal is not the checked distribution");
        Tags(island, "input").Single(tag => tag.Contains("data-lab-param=\"mu\"")).ShouldContain("value=\"1\"");
        text.ShouldContain("00c0ffee");

        // 150 of 200 observations: three paths, sequence 1 highlighted, on both charts.
        text.ShouldContain("150 / 200 observations");
        var scrubber = Tags(island, "input").Single(tag => tag.Contains("aria-label=\"Progress\""));
        scrubber.ShouldContain("max=\"200\"");
        scrubber.ShouldContain("value=\"150\"");
        var running = Lab02Plot(island, 400);
        var paths = Tags(running, "polyline").Where(tag => tag.Contains("data-path")).ToList();
        paths.Count.ShouldBe(3);
        paths.Count(tag => tag.Contains("data-highlight")).ShouldBe(1);
        Tags(Lab02Plot(island, 200), "polyline").ShouldContain(tag => tag.Contains("data-error-path"));
        Lab02Readout(island, "mean").ShouldBe("1.000");
        Lab02Readout(island, "runningmean").ShouldNotContain("—");
        island.ShouldNotContain("data-notice=", Case.Sensitive, "a clean link shows a notice");
        Regex.IsMatch(island, """<div\b[^>]*\brole="status"[^>]*\baria-atomic="false"[^>]*\[grid-area:notices\][^>]*\bmt-0\b[^>]*>\s*</div>""")
            .ShouldBeTrue("the empty notices live region is not rendered");
    }

    [Fact]
    public async Task Get_LawOfLargeNumbers_InvalidQuery_PrerendersTheNotice()
    {
        using var client = CreateClient();

        var (response, html) = await GetLawOfLargeNumbers(client, "?seqs=abc&s=xyz");
        using var _ = response;
        var island = Lab02IslandHtml(html);

        var notice = Regex.Match(island, """<div\b[^>]*\bdata-notice="rejected"[^>]*>(?<content>.*?)</button>""", RegexOptions.Singleline);
        notice.Success.ShouldBeTrue("the rejected notice is not in the prerender");
        Text(notice.Groups["content"].Value)
            .ShouldContain("Some settings in this link were not valid, so their default values are used: Sequences M, Seed.");
        notice.Groups["content"].Value.ShouldContain("aria-label=\"Dismiss notice\"");

        // The defaults are used.
        Text(island).ShouldContain("3f9a01c2");
        Tags(island, "input").Single(tag => tag.Contains("data-lab-param=\"seqs\"")).ShouldContain("value=\"5\"");
    }

    [Fact]
    public async Task Get_LawOfLargeNumbers_HasNoscriptNotice()
    {
        using var client = CreateClient();

        var (response, html) = await GetLawOfLargeNumbers(client);
        using var _ = response;

        var noscript = Regex.Match(html, @"<noscript\b[^>]*>(?<content>.*?)</noscript>", RegexOptions.Singleline);
        noscript.Success.ShouldBeTrue("the page has no <noscript>");
        Text(noscript.Groups["content"].Value)
            .ShouldContain("The interactive lab needs JavaScript. Without it you see this view as a still picture.");
        Lab02IslandHtml(html).ShouldNotContain("<noscript");
    }

    [Fact]
    public async Task Get_LawOfLargeNumbers_PrerendersBothChartsWithLineBandAndUndefinedReadouts()
    {
        using var client = CreateClient();

        var (response, html) = await GetLawOfLargeNumbers(client);
        using var _ = response;
        var island = Lab02IslandHtml(html);
        var text = Text(island);

        // Running means on 800 x 400: the band (fill and two edges) and the dashed E[X] line, no
        // paths at progress 0; strokes that do not scale; no text in the plot (DEC-40).
        var running = Lab02Plot(island, 400);
        Tags(running, "polygon").ShouldHaveSingleItem().ShouldContain("data-band");
        Tags(running, "polyline").Count(tag => tag.Contains("data-band-edge")).ShouldBe(2);
        var mean = Tags(running, "line").Single(tag => tag.Contains("data-mean"));
        mean.ShouldContain("stroke-dasharray=");
        Tags(running, "polyline").ShouldNotContain(tag => tag.Contains("data-path"));
        running.ShouldContain("vector-effect=\"non-scaling-stroke\"");
        Tags(running, "text").ShouldBeEmpty();

        // Error on 800 x 200, its own: the reference line σ/√k, no paths, no message at progress 0.
        var error = Lab02Plot(island, 200);
        Tags(error, "polyline").Single(tag => tag.Contains("data-reference")).ShouldContain("stroke-dasharray=");
        Tags(error, "polyline").ShouldNotContain(tag => tag.Contains("data-error-path"));
        Tags(error, "text").ShouldBeEmpty();
        island.ShouldNotContain("data-error-message");
        island.ShouldNotContain("data-caption");

        // Each chart's titles are HTML around its plot.
        var runningText = Text(Lab02Chart(island, "running"));
        runningText.ShouldContain(">Observations k<");
        runningText.ShouldContain(">Running mean x̄ₖ<");
        Text(Lab02Chart(island, "error")).ShouldContain(">Error |x̄ₖ − E[X]|<");
        Regex.IsMatch(html, @"<style\b").ShouldBeFalse("the page holds a <style> element");

        // The legend: sequence 1, the other sequences, the line, the band, the reference line.
        text.ShouldContain("Sequence 1");
        text.ShouldContain("Other sequences");
        text.ShouldContain("≈ 95 % band (normal approximation)");
        text.ShouldContain("Typical error σ/√k");

        // The readouts at progress 0 of 2 000: E[X] shown, the rest "—" with their reasons.
        text.ShouldContain($"0 / 2{Nnbsp}000 observations");
        Lab02Readout(island, "mean").ShouldBe("1.000");
        Lab02Readout(island, "runningmean").ShouldContain("—");
        Lab02Readout(island, "error").ShouldContain("—");
        Lab02Readout(island, "standarderror").ShouldContain("—");
        Lab02Readout(island, "insidebandshare").ShouldContain("—");
        text.ShouldContain("Needs at least 1 observation.");
        text.ShouldContain("≈ 0.95");
        text.ShouldContain("3f9a01c2");
    }

    [Fact]
    public async Task Get_LawOfLargeNumbers_HasNoViewControl()
    {
        using var client = CreateClient();

        var (response, html) = await GetLawOfLargeNumbers(client);
        using var _ = response;
        var island = Lab02IslandHtml(html);

        // Both charts are always shown (DEC-50): the only segmented controls are the distribution
        // and the Running means x-axis.
        Regex.Matches(island, """<div\b[^>]*\brole="radiogroup"[^>]*\bdata-lab-choice="(?<id>[^"]*)"[^>]*>""")
            .Select(match => match.Groups["id"].Value)
            .ShouldBe(["dist", "x"]);
        Regex.IsMatch(island, """\bdata-lab-param="view"|\bdata-lab-choice="view""").ShouldBeFalse("a view control is in the island");
        Lab02Plot(island, 400).ShouldNotBeNullOrEmpty();
        Lab02Plot(island, 200).ShouldNotBeNullOrEmpty();
    }

    [Fact]
    public async Task Get_LawOfLargeNumbers_ExplanationBlocksUseLabProseNotMaxWProse()
    {
        using var client = CreateClient();

        var (response, html) = await GetLawOfLargeNumbers(client);
        using var _ = response;

        // The four explanation blocks carry .quant-lab-prose, which keeps the 65ch measure below
        // 1200 px and fills its grid track from there; the max-w-prose utility would beat the
        // grid's release (spec Q-027, rule 11, DEC-196). What you see and Theory stand in one
        // wrapper in the explain area, Try this and Caveats in their own areas (Review UI-1).
        ExplanationColumnsShouldBeLaidOut(html, "lab02");
    }

    // The HTML tick labels of a LAB02 chart's axis ("x" or "y"), in tick order (ascending values).
    private static IReadOnlyList<string> Lab02AxisLabels(string island, string chart, string axis)
    {
        var start = axis == "y" ? "absolute right-0 -translate-y-1/2" : "absolute top-0 -translate-x-1/2";
        return Regex.Matches(Lab02Chart(island, chart), $"""<span\b[^>]*\bclass="{Regex.Escape(start)}[^"]*"[^>]*>(?<text>[^<]*)</span>""")
            .Select(match => Text(match.Groups["text"].Value))
            .ToList();
    }

    [Fact]
    public async Task Get_LawOfLargeNumbers_SvgLabelsBothEndsOfEveryAxis()
    {
        using var client = CreateClient();

        var (response, html) = await GetLawOfLargeNumbers(client);
        using var _ = response;
        var island = Lab02IslandHtml(html);

        // At the default Exp(1), n = 2 000 every axis labels both ends (spec Q-027 rule 9, DS-20):
        // an added end's text is EndLabel - k exact and grouped, a real value at 3 significant digits.
        var runningY = Lab02AxisLabels(island, "running", "y");
        runningY[0].ShouldBe("0");
        runningY[^1].ShouldBe("3.2");
        var runningX = Lab02AxisLabels(island, "running", "x");
        runningX[0].ShouldBe("1");
        runningX[^1].ShouldBe($"2{Nnbsp}000");
        var errorY = Lab02AxisLabels(island, "error", "y");
        errorY[0].ShouldBe("0.0153");
        errorY[^1].ShouldBe("1.46");
        var errorX = Lab02AxisLabels(island, "error", "x");
        errorX[0].ShouldBe("1");
        errorX[^1].ShouldBe($"2{Nnbsp}000");
    }

    [Fact]
    public async Task Get_LawOfLargeNumbers_AddedEndHasTickMark()
    {
        using var client = CreateClient();

        var (response, html) = await GetLawOfLargeNumbers(client);
        using var _ = response;
        var island = Lab02IslandHtml(html);

        // Running means on [0, 3.2]: the added end 3.2 (the plot's top, y = 0) has a tick mark
        // (spec Q-027 rule 9); the plot draws no grid lines, its grid is the dot overlay (spec
        // Q-056, rule 5).
        var running = Lab02Plot(island, 400);
        Tags(running, "line")
            .ShouldContain(tag => tag.Contains("y1=\"0\"") && tag.Contains("x2=\"0\" y2=\"0\""), "the added end 3.2 has no tick mark");
    }

    [Fact]
    public async Task Get_LawOfLargeNumbers_BandClippedToExactPlot()
    {
        using var client = CreateClient();

        var (response, html) = await GetLawOfLargeNumbers(client);
        using var _ = response;
        var running = Lab02Plot(Lab02IslandHtml(html), 400);

        // The band has its own clip, the exact plot (spec Q-027 rule 10, DS-19): nothing of it shows
        // outside the plot at a support bound; the paths and E[X] keep the inflated clip.
        Regex.IsMatch(running, """<clipPath id="lab02-clip-running-band">\s*<rect x="0" y="0" width="800" height="400"\s*/?>""")
            .ShouldBeTrue("the band's clip is not the exact plot");
        var band = Regex.Match(running, """<g clip-path="url\(#lab02-clip-running-band\)">(?<content>.*?)</g>""", RegexOptions.Singleline);
        band.Success.ShouldBeTrue("the band is not inside its own clip");
        Tags(band.Groups["content"].Value, "polygon").ShouldHaveSingleItem().ShouldContain("data-band");
        Tags(band.Groups["content"].Value, "polyline").Count(tag => tag.Contains("data-band-edge")).ShouldBe(2);
        var data = Regex.Match(running, """<g clip-path="url\(#lab02-clip-running\)">(?<content>.*?)</g>""", RegexOptions.Singleline);
        data.Success.ShouldBeTrue("the data have no inflated clip");
        data.Groups["content"].Value.ShouldContain("data-mean");
        data.Groups["content"].Value.ShouldNotContain("data-band");
    }

    // The zero-length subpaths ("M{x} {y}h0") of a plot's dot paths carrying attribute.
    private static IReadOnlyList<string> Lab02Dots(string plot, string attribute, bool highlight) =>
        Tags(plot, "path")
            .Where(tag => Regex.IsMatch(tag, $@"\s{attribute}[\s=/>]") && tag.Contains("data-highlight") == highlight)
            .SelectMany(tag => Regex.Matches(Regex.Match(tag, "\\bd=\"(?<d>[^\"]*)\"").Groups["d"].Value, @"M[^M]*h0").Select(match => match.Value))
            .ToList();

    [Fact]
    public async Task Get_LawOfLargeNumbers_FirstFrame_PrerendersDots()
    {
        using var client = CreateClient();

        var (response, html) = await GetLawOfLargeNumbers(client, "?t=1");
        using var _ = response;
        var island = Lab02IslandHtml(html);

        // At t = 1 of n = 2 000 every path has one drawn point on both charts: a dot each, after the
        // axes, 6px for sequence 1 and 4px for the other four (spec Q-027 rule 7, DEC-199).
        foreach (var (height, attribute) in new[] { (400, "data-dot"), (200, "data-error-dot") })
        {
            var plot = Lab02Plot(island, height);
            Lab02Dots(plot, attribute, highlight: true).Count.ShouldBe(1, $"{attribute}: sequence 1 has not exactly one dot");
            Lab02Dots(plot, attribute, highlight: false).Count.ShouldBe(4, $"{attribute}: the other sequences have not one dot each");

            var dots = Tags(plot, "path").Where(tag => tag.Contains(attribute)).ToList();
            dots.ShouldAllBe(tag => tag.Contains("stroke-linecap=\"round\"") && tag.Contains("vector-effect=\"non-scaling-stroke\""));
            dots.Single(tag => tag.Contains("data-highlight")).ShouldContain("stroke-width=\"6\"");
            dots.Single(tag => !tag.Contains("data-highlight")).ShouldContain("stroke-width=\"4\"");

            // Drawn over the axes: after the last axis line in the plot.
            plot.IndexOf(attribute, StringComparison.Ordinal)
                .ShouldBeGreaterThan(plot.LastIndexOf("stroke-text-muted", StringComparison.Ordinal), $"{attribute} is not after the axes");
        }
    }

    [Fact]
    public async Task Get_LawOfLargeNumbers_ObservationsOne_ShowsTooFewMessageAndWhisker()
    {
        using var client = CreateClient();

        var (response, html) = await GetLawOfLargeNumbers(client, "?n=1&t=1");
        using var _ = response;
        var island = Lab02IslandHtml(html);

        // Running means at n = 1 on the linear [0, 2] axis (spec Q-027 rule 8): the dots mid-plot at
        // k = 1, and the band as a whisker there instead of the polygon - Exp(1): E[X] ∓ 1.96 is
        // clamped to the support bound 0 below (no cap) and inside 3.2 above (one cap).
        var running = Lab02Plot(island, 400);
        var dots = Lab02Dots(running, "data-dot", highlight: true).Concat(Lab02Dots(running, "data-dot", highlight: false)).ToList();
        dots.Count.ShouldBe(5);
        dots.ShouldAllBe(dot => dot.StartsWith("M400 ", StringComparison.Ordinal));
        running.ShouldNotContain("data-band");
        var whisker = Tags(running, "path").Where(tag => tag.Contains("data-whisker")).ShouldHaveSingleItem();
        whisker.ShouldContain("class=\"stroke-theory\"");
        whisker.ShouldContain("stroke-width=\"1\"");
        var d = Regex.Match(whisker, "\\bd=\"(?<d>[^\"]*)\"").Groups["d"].Value;
        d.ShouldStartWith("M400 ");
        d.ShouldContain("V400");
        Regex.Matches(d, "h8").Count.ShouldBe(1, "the whisker has not exactly one cap");
        running.ShouldContain("data-mean");

        // The legend keeps its band entry.
        island.ShouldContain("data-legend=\"band\"");

        // Error: no paths, dots or reference; the too-few message over the whole chart (DEC-203).
        var error = Lab02Plot(island, 200);
        Tags(error, "polyline").ShouldBeEmpty();
        error.ShouldNotContain("data-error-dot");
        var message = Regex.Match(Lab02ErrorOverlay(island), """<p\b[^>]*\bdata-error-message[^>]*>(?<text>[^<]*)</p>""");
        message.Success.ShouldBeTrue("the Error chart's message is not in the prerender");
        Text(message.Groups["text"].Value).ShouldBe("Needs at least 2 observations to show a trend.");
    }

    [Fact]
    public async Task Get_LawOfLargeNumbers_CauchyQuery_PrerendersNoLineNoBandAndEmptyErrorChart()
    {
        using var client = CreateClient();

        var (response, html) = await GetLawOfLargeNumbers(client, "?dist=cauchy&t=100");
        using var _ = response;
        var island = Lab02IslandHtml(html);
        var text = Text(island);

        // The running means are drawn, with no line and no band.
        var running = Lab02Plot(island, 400);
        Tags(running, "polyline").Count(tag => tag.Contains("data-path")).ShouldBe(5);
        island.ShouldNotContain("data-mean");
        island.ShouldNotContain("data-band");

        // The Error chart is empty with "Undefined - LLN does not apply.".
        var error = Lab02Plot(island, 200);
        Tags(error, "polyline").ShouldBeEmpty();
        var message = Regex.Match(Lab02ErrorOverlay(island), """<p\b[^>]*\bdata-error-message[^>]*>(?<text>[^<]*)</p>""");
        message.Success.ShouldBeTrue("the Error chart's message is not in the prerender");
        Text(message.Groups["text"].Value).ShouldBe("Undefined - LLN does not apply.");

        // Show band: shown, not selectable, with its reason.
        var band = Tags(island, "input").Single(tag => tag.Contains("type=\"checkbox\""));
        band.ShouldContain("aria-describedby=\"lab02-band-reason\"");
        band.ShouldNotContain("checked");
        text.ShouldContain("No band: Cauchy has no finite mean.");

        // E[X] and everything derived from it: "—" with the reason.
        Lab02Readout(island, "mean").ShouldContain("—");
        Lab02Readout(island, "error").ShouldContain("—");
        Lab02Readout(island, "runningmean").ShouldNotContain("—");
        Regex.Matches(text, "Undefined - LLN does not apply\\.").Count.ShouldBeGreaterThanOrEqualTo(4);

        // Theory: the running mean only, the Cauchy text.
        text.ShouldContain("E[X] and σ are undefined.");
        text.ShouldContain("The Cauchy distribution has no finite mean");
    }

    [Fact]
    public async Task Get_LawOfLargeNumbers_ErrorMessageOverlaysWholeChart()
    {
        using var client = CreateClient();

        var (response, html) = await GetLawOfLargeNumbers(client, "?dist=cauchy&t=100");
        using var _ = response;
        var island = Lab02IslandHtml(html);
        var chart = Lab02Chart(island, "error");

        // The message is not in the plot cell: the overlay is the grid's last child, after the
        // x title, spanning the y title, the y labels, the plot and the x-tick row (DEC-191).
        var overlay = Lab02ErrorOverlay(island);
        Regex.Matches(chart, @"\bdata-error-message\b").Count.ShouldBe(1);
        var xTitle = chart.IndexOf(">Observations k<", StringComparison.Ordinal);
        xTitle.ShouldBeGreaterThan(0);
        (chart.Length - overlay.Length).ShouldBeGreaterThan(xTitle, "the overlay is not after the x title");
        overlay.ShouldContain("absolute inset-0");

        // Wrapped within the chart's width, on a solid surface backing, in caption size.
        var message = Regex.Match(overlay, """<p\b[^>]*\bdata-error-message[^>]*>""");
        message.Success.ShouldBeTrue("the Error chart's message is not in the overlay");
        var classes = Regex.Match(message.Value, """\bclass="(?<classes>[^"]*)""").Groups["classes"].Value.Split(' ');
        classes.ShouldContain("max-w-full");
        classes.ShouldContain("bg-surface");
        classes.ShouldContain("text-caption");
        classes.ShouldContain("text-center");
        classes.ShouldNotContain("max-w-md");
        classes.ShouldNotContain("bg-surface/85");
        classes.ShouldNotContain("text-label");

        // The Running means chart keeps its text over its plot: no whole-chart overlay there.
        Lab02Chart(island, "running").ShouldNotContain("col-span-3");
    }

    [Fact]
    public async Task Get_LawOfLargeNumbers_BandSwatchUsesBandAlphaToken()
    {
        using var client = CreateClient();

        var (response, html) = await GetLawOfLargeNumbers(client);
        using var _ = response;
        var island = Lab02IslandHtml(html);

        // The band swatch's fill takes the band's own alpha token (F12) and the other sequences'
        // swatch the others token (F14), never a raw alpha.
        var band = Regex.Match(island, """<span\b[^>]*\bdata-legend="band"[^>]*>.*?<span class="normal-case">""", RegexOptions.Singleline);
        band.Success.ShouldBeTrue("the legend has no band entry");
        band.Value.ShouldContain("bg-theory opacity-(--quant-band-fill-alpha)");
        band.Value.ShouldNotContain("bg-theory/");
        var others = Regex.Match(island, """<span\b[^>]*\bdata-legend="others"[^>]*>.*?<span class="normal-case">""", RegexOptions.Singleline);
        others.Success.ShouldBeTrue("the legend has no others entry");
        others.Value.ShouldContain("border-empirical opacity-(--quant-others-alpha)");
        island.ShouldNotContain("empirical/45");
    }

    [Fact]
    public async Task Get_LawOfLargeNumbers_StageCanvasNamesBothCharts()
    {
        // The canvas draws both charts, so its name names both (F15).
        var canvas = Regex.Match(await RenderLab02StageWithCanvas(), """<canvas\b[^>]*>""");
        canvas.Success.ShouldBeTrue("the stage renders no canvas with a canvas id");
        canvas.Value.ShouldContain(
            "aria-label=\"Running means of the sequences, and below, errors of the running means on log-log axes\"");
        canvas.Value.ShouldContain("aria-describedby=\"lab02-summary\"");
    }

    [Fact]
    public async Task Get_LawOfLargeNumbers_AboveWarningLevel_PrerendersWorkWarning()
    {
        using var client = CreateClient();

        var (response, html) = await GetLawOfLargeNumbers(client, AboveLevelQuery);
        using var _ = response;
        var island = Lab02IslandHtml(html);

        // Under the Sequences control, muted, not announced (DEC-49): 100 000 × 50 = 5.0 M.
        var warning = Regex.Match(island, """<p\b[^>]*\bdata-work-warning[^>]*>(?<text>[^<]*)</p>""");
        warning.Success.ShouldBeTrue("the work-warning line is not in the prerender");
        Text(warning.Groups["text"].Value).ShouldBe("n × M = 5.0 M draws");
        warning.Value.ShouldContain("text-text-muted");
        warning.Value.ShouldNotContain("aria-live");
        warning.Index.ShouldBeGreaterThan(island.IndexOf("data-lab-param=\"seqs\"", StringComparison.Ordinal));
        warning.Index.ShouldBeLessThan(island.IndexOf("data-lab-choice=\"x\"", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Get_LawOfLargeNumbers_AboveWarningLevel_PrerendersNoPathsWithCaptionAndTheoryReadouts()
    {
        using var client = CreateClient();

        var (response, html) = await GetLawOfLargeNumbers(client, AboveLevelQuery + "&t=100");
        using var _ = response;
        var island = Lab02IslandHtml(html);
        var text = Text(island);

        // Both charts: axes, the line and the band, no paths, and the caption in each (DEC-54).
        island.ShouldNotContain("data-path");
        island.ShouldNotContain("data-error-path");
        Tags(Lab02Plot(island, 400), "line").ShouldContain(tag => tag.Contains("data-mean"));
        Tags(Lab02Plot(island, 400), "polygon").ShouldContain(tag => tag.Contains("data-band"));
        foreach (var chart in new[] { "running", "error" })
        {
            var caption = Regex.Match(Lab02Chart(island, chart), """<p\b[^>]*\bdata-caption[^>]*>(?<text>[^<]*)</p>""");
            caption.Success.ShouldBeTrue($"the {chart} chart has no caption");
            Text(caption.Groups["text"].Value).ShouldBe(AboveLevelCaption);
        }

        // Observations, E[X] and σ/√k have their values; the draw-dependent readouts "—" with the reason.
        text.ShouldContain($"100 / 100{Nnbsp}000 observations");
        Lab02Readout(island, "mean").ShouldBe("1.000");
        Lab02Readout(island, "standarderror").ShouldBe("0.1000");
        foreach (var readout in new[] { "runningmean", "error", "insidebandshare" })
        {
            var value = Lab02Readout(island, readout);
            value.ShouldContain("—");
            value.ShouldContain("Too many draws to compute in advance.");
        }
    }

    [Fact]
    public async Task Get_LawOfLargeNumbers_DefaultQuery_HasNoWorkWarning()
    {
        using var client = CreateClient();

        var (response, html) = await GetLawOfLargeNumbers(client);
        using var _ = response;
        var island = Lab02IslandHtml(html);

        island.ShouldNotContain("data-work-warning");
        Text(island).ShouldNotContain("n × M =");
        island.ShouldNotContain("data-caption");
    }

    [Fact]
    public async Task Get_LawOfLargeNumbers_CarriesNonceNoindexAndNoSetCookie()
    {
        using var client = CreateClient();

        var (response, html) = await GetLawOfLargeNumbers(client, "?dist=binom&m=30&p=0.4&t=10");
        using var _ = response;

        BootScriptNonce(html).ShouldBe(NonceFromHeader(response));
        Regex.IsMatch(html, """<meta\s+name="robots"\s+content="noindex"\s*/?>""")
            .ShouldBeTrue("the robots noindex meta is not in the page");
        response.Headers.Contains("Set-Cookie").ShouldBeFalse();
        ShouldBePrivateAndNoCache(response);
    }

    [Fact]
    public async Task Get_Lab02_PaperSectionNamesTheBook()
    {
        using var client = CreateClient();

        var (response, html) = await GetLawOfLargeNumbers(client);
        using var _ = response;
        var (_, paper) = Lab08Paper(Lab02IslandHtml(html));

        // Ars conjectandi is a book (spec Q-049, B2; DEC-422): the summary names it so, the one
        // citation line has no lead (spec Q-072, DEC-596), and nothing calls it a paper.
        var (_, details) = PaperDetails(paper);
        var summary = Regex.Match(details, """<summary\b[^>]*>(?<title>.*?)</summary>""", RegexOptions.Singleline);
        summary.Success.ShouldBeTrue("the paper has no summary");
        PlainText(summary.Groups["title"].Value).ShouldBe("1713 · About the book");

        var line = Regex.Match(details, """<p\b[^>]*\bdata-paper-link\b[^>]*>(?<content>.*?)</p>""", RegexOptions.Singleline);
        line.Success.ShouldBeTrue("the paper has no citation line");
        PlainText(line.Groups["content"].Value)
            .ShouldBe("J. Bernoulli, \"Ars conjectandi\", Thurneysen, Basel, 1713. (in Latin)");
        PlainText(paper).ShouldNotContain("Book:");

        PlainText(paper).ShouldNotContain("About the paper");
        PlainText(paper).ShouldNotContain("Paper:");
    }

    // Lab02Stage rendered as the live island renders it once the stage module is loaded: with a
    // canvas id, so the canvas and its attributes are in the HTML.
    private static async Task<string> RenderLab02StageWithCanvas()
    {
        var services = new ServiceCollection().AddLogging().BuildServiceProvider();
        await using var _ = services;
        await using var renderer = new HtmlRenderer(services, services.GetRequiredService<ILoggerFactory>());
        var model = Lab02ChartModel.NotComputed(Lab02Parameters.From(Lab02.Definition.Defaults()), 0, caption: false);
        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var output = await RenderInIsland<Lab02Stage>(renderer, new Dictionary<string, object?>
            {
                [nameof(Lab02Stage.Model)] = model,
                [nameof(Lab02Stage.CanvasId)] = "lab02-stage-canvas",
            });
            return output.ToHtmlString();
        });
    }
}
