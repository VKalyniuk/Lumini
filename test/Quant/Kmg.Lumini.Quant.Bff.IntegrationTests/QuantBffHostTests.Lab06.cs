using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Text;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Kmg.Lumini.Quant.Bff.IntegrationTests;

// The LAB06 page (spec Q-022, task 8): static SSR around a prerendered WebAssembly island, the
// paths chart over the position chart and the time-above-zero chart as inline SVG. The route is
// also covered by Get_EveryComponentRoute_SetsOnlyAllowListedCookies (QuantBffHostTests.cs).
// Sizes stay small (K <= 300, M <= 50; the DS-14 case M = 250 with K <= 20) or the defaults; the
// above-level cases compute nothing.
public partial class QuantBffHostTests
{
    private const string RandomWalksPath = "/labs/random-walks";

    private const string Lab06LabTypeName = "Kmg.Lumini.Quant.Web.Labs.Lab06Lab";

    private async Task<(HttpResponseMessage Response, string Html)> GetRandomWalks(HttpClient client, string query = "")
    {
        var response = await client.GetAsync(RandomWalksPath + query, Cancellation);
        var html = await response.Content.ReadAsStringAsync(Cancellation);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (response, html);
    }

    // The start marker of the Lab06Lab island.
    private static Match Lab06IslandStart(string html) =>
        ComponentMarker.Matches(html)
            .Where(match => JsonDocument.Parse(match.Groups["json"].Value).RootElement
                .TryGetProperty("typeName", out var typeName) && typeName.GetString() == Lab06LabTypeName)
            .ToList()
            .ShouldHaveSingleItem("the page holds not exactly one Lab06Lab island marker");

    private static JsonElement Lab06IslandMarker(string html) =>
        JsonDocument.Parse(Lab06IslandStart(html).Groups["json"].Value).RootElement;

    // The island's prerendered HTML, between its start marker and the end marker of its prerender id.
    private static string Lab06IslandHtml(string html)
    {
        var start = Lab06IslandStart(html);
        var prerenderId = Lab06IslandMarker(html).GetProperty("prerenderId").GetString();
        prerenderId.ShouldNotBeNullOrEmpty();
        var end = html.IndexOf($"<!--Blazor:{{\"prerenderId\":\"{prerenderId}\"}}-->", start.Index + start.Length, StringComparison.Ordinal);
        end.ShouldBeGreaterThan(start.Index, "the island's end marker is not in the page");
        return html[(start.Index + start.Length)..end];
    }

    // The full-form wrapper of a LAB06 chart (data-chart="paths", "positions" or "time"): its text
    // and its plot, up to the next chart or the legend.
    private static string Lab06Chart(string island, string chart)
    {
        var start = Regex.Match(island, $"""<div\b[^>]*\bdata-chart="{chart}"[^>]*>""");
        start.Success.ShouldBeTrue($"the {chart} chart is not in the island");
        var next = island.IndexOf("data-chart=", start.Index + start.Length, StringComparison.Ordinal);
        var end = next < 0 ? island.IndexOf("<figcaption", start.Index, StringComparison.Ordinal) : next;
        end.ShouldBeGreaterThan(start.Index);
        return island[start.Index..end];
    }

    // The plot SVG of a LAB06 chart: the chart's 800 x 400 viewBox.
    private static string Lab06Plot(string island, string chart)
    {
        var plot = Regex.Match(Lab06Chart(island, chart), """<svg\b[^>]*\bviewBox="0 0 800 400"[^>]*>.*?</svg>""", RegexOptions.Singleline);
        plot.Success.ShouldBeTrue($"the {chart} chart's plot is not in the island");
        return plot.Value;
    }

    // The text of a readout's large value in the table (data-readout="meanposition" and so on), up
    // to the end of its cell or its second line.
    private static string Lab06Readout(string island, string readout)
    {
        var value = Regex.Match(
            island,
            $"""<span\b[^>]*\bdata-readout="{readout}"[^>]*>(?<content>.*?)</span>\s*(?=</td>|<span\b[^>]*\bdata-readout-counts)""",
            RegexOptions.Singleline);
        value.Success.ShouldBeTrue($"the readout '{readout}' is not in the island");
        return PlainText(value.Groups["content"].Value);
    }

    // The text of the Steps readout, "k / K steps".
    private static string Lab06Steps(string island)
    {
        var value = Regex.Match(island, """<span\b[^>]*\bdata-readout="steps"[^>]*>(?<content>.*?)</span>""", RegexOptions.Singleline);
        value.Success.ShouldBeTrue("the Steps readout is not in the island");
        return PlainText(value.Groups["content"].Value);
    }

    // The share's second line, "{count} / {M} paths above 0"; null when it is not shown.
    private static string? Lab06Counts(string island)
    {
        var value = Regex.Match(island, """<span\b[^>]*\bdata-readout-counts="paths"[^>]*>(?<content>.*?)</span>\s*</td>""", RegexOptions.Singleline);
        return value.Success ? PlainText(value.Groups["content"].Value) : null;
    }

    // The summary sentence the charts are described by (A11Y-05).
    private static string Lab06Summary(string island)
    {
        var summary = Regex.Match(island, """<p\b[^>]*\bid="lab06-summary"[^>]*>(?<text>.*?)</p>""", RegexOptions.Singleline);
        summary.Success.ShouldBeTrue("the summary is not in the island");
        return Text(summary.Groups["text"].Value).Trim();
    }

    // The text of a span marked with a data attribute (data-paths-caption, data-counter="below" ...).
    private static string? Lab06Marked(string html, string attribute)
    {
        var match = Regex.Match(html, $"""<span\b[^>]*\b{attribute}(?=[\s>])[^>]*>(?<content>.*?)</span>""", RegexOptions.Singleline);
        return match.Success ? PlainText(match.Groups["content"].Value) : null;
    }

    // The model the prerender draws for a query at or below the level (the session filled it).
    private static (Lab06Session Session, Lab06Result Shown, Lab06ChartModel Model) Lab06Prerendered(string query)
    {
        var session = Lab06Session.Open(En, query);
        var shown = session.Shown.ShouldNotBeNull();
        return (session, shown, Lab06ChartModel.From(shown.Snapshot, shown.Parameters, session.Computation));
    }

    [Fact]
    public async Task Get_RandomWalks_RendersTitlePaperExplanationAndFormulasOnTheServer()
    {
        using var client = CreateClient();

        var (response, html) = await GetRandomWalks(client);
        using var _ = response;
        var text = Text(html);

        text.ShouldContain("<title>Random walks - Quant</title>");
        Regex.IsMatch(text, """<meta\s+name="description"\s+content="Follow hundreds of coin-flip walks step by step, compare one walk with the crowd, and see how far a walk wanders: its spread grows like the square root of the number of steps\."\s*/?>""")
            .ShouldBeTrue("the meta description is not in the page");
        Regex.IsMatch(html, @"<h1\b[^>]*>Random walks</h1>").ShouldBeTrue("the static h1 is not in the page");

        // Caveats are static, after the island.
        var island = Lab06IslandHtml(html);
        var after = Text(html[(html.IndexOf(island, StringComparison.Ordinal) + island.Length)..]);
        after.ShouldContain("Caveats");
        foreach (var caveat in En.Lab06.Caveats)
        {
            after.ShouldContain(caveat);
        }

        // The paper section in the island's prerender (spec Q-049, B1, E1): the heading, every
        // paragraph of the essay, the citation line.
        ShouldRenderPaperSection(island, En.Lab06.Paper);

        // What you see, Theory and Try this are in the island's prerender, in reading order.
        var islandText = Text(island);
        islandText.ShouldContain("Each path is a random walk: it starts at 0 and at every step moves up by 1 with probability p");
        var whatYouSee = island.IndexOf("id=\"lab06-whatyousee-heading\"", StringComparison.Ordinal);
        var theory = island.IndexOf("id=\"lab06-theory-heading\"", StringComparison.Ordinal);
        var tryThis = island.IndexOf("id=\"lab06-trythis-heading\"", StringComparison.Ordinal);
        whatYouSee.ShouldBeGreaterThan(island.IndexOf("aria-label=\"Playback\"", StringComparison.Ordinal));
        theory.ShouldBeGreaterThan(whatYouSee);
        tryThis.ShouldBeGreaterThan(theory);
        islandText.ShouldContain("One walk, then a crowd");
        islandText.ShouldContain("No randomness at p = 1");

        // Theory: the lead, the formulas as MathML, then the paragraphs (spread, LAB06-2, arcsine).
        islandText.ShouldContain("A random walk adds up independent steps of +1 and −1.");
        islandText.ShouldContain("The spread grows like √k, not like k.");
        islandText.ShouldContain("One walk against the crowd.");
        islandText.ShouldContain("Every readout and both small charts use all M walks, not only those drawn.");
        islandText.ShouldContain("For large k the share of time above 0 follows the arcsine law");
        Regex.Matches(island, """<math xmlns="http://www.w3.org/1998/Math/MathML" display="(block|inline)">""").Count
            .ShouldBe(En.Formulas.Lab06Theory.Count, "the formulas are not MathML in the server's HTML");
        En.Formulas.Lab06Theory.Count.ShouldBe(7);
        foreach (var formula in En.Formulas.Lab06Theory)
        {
            island.ShouldContain(formula.Value);
        }
    }

    [Fact]
    public async Task Get_RandomWalks_PrerendersTheIslandAsWebAssemblyComponent()
    {
        using var client = CreateClient();

        var (response, html) = await GetRandomWalks(client);
        using var _ = response;

        var marker = Lab06IslandMarker(html);
        marker.GetProperty("type").GetString().ShouldBe("webassembly");
        marker.GetProperty("assembly").GetString().ShouldBe("Kmg.Lumini.Quant.Web");
        marker.GetProperty("prerenderId").GetString().ShouldNotBeNullOrEmpty();
        var island = Lab06IslandHtml(html);
        island.ShouldContain("<svg");
        island.ShouldContain("data-lab-stage");

        // The h1 stays static, outside the island; the canvas is not rendered before the module loads.
        island.ShouldNotContain("<h1");
        island.ShouldNotContain("<canvas");
    }

    [Fact]
    public async Task Get_RandomWalks_PrerendersControlsDisabled()
    {
        using var client = CreateClient();

        var (response, html) = await GetRandomWalks(client);
        using var _ = response;
        var island = Lab06IslandHtml(html);

        var controls = Tags(island, "button").Concat(Tags(island, "input")).Concat(Tags(island, "select")).ToList();
        controls.Count.ShouldBeGreaterThan(20);
        controls.Where(tag => !Regex.IsMatch(tag, @"\sdisabled[\s=>/]")).ShouldBeEmpty("a control is not disabled");

        Regex.IsMatch(island, """<button\b[^>]*\baria-label="Share link"[^>]*>""").ShouldBeTrue("Share is not in the island");

        // Every parameter a slider with its static range, in definition order; K and M on their
        // ladders; no segmented control.
        Tags(island, "input").Where(tag => tag.Contains("type=\"range\"") && tag.Contains("data-lab-param="))
            .Select(tag => Regex.Match(tag, "data-lab-param=\"([^\"]*)\"").Groups[1].Value)
            .ShouldBe(["p", "steps", "paths"]);
        var p = Tags(island, "input").Single(tag => tag.Contains("data-lab-param=\"p\""));
        p.ShouldContain("min=\"0\"");
        p.ShouldContain("max=\"1\"");
        var steps = Tags(island, "input").Single(tag => tag.Contains("data-lab-param=\"steps\""));
        steps.ShouldContain("min=\"0\"");
        steps.ShouldContain($"max=\"{Lab06Controls.StepsLadder.Count - 1}\"");
        Text(steps).ShouldContain("aria-valuetext=\"500\"");
        var paths = Tags(island, "input").Single(tag => tag.Contains("data-lab-param=\"paths\""));
        paths.ShouldContain($"max=\"{Lab06Controls.PathsLadder.Count - 1}\"");
        Text(paths).ShouldContain("aria-valuetext=\"200\"");
        Text(island).ShouldContain("Up-probability");
        Text(island).ShouldContain("Paths");
        Tags(island, "button").Count(tag => tag.Contains("role=\"radio\"")).ShouldBe(0);

        // The four presets.
        Tags(island, "button").Count(tag => tag.Contains("data-preset=")).ShouldBe(4);
        Text(island).ShouldContain("Fair coin (p = 0.5)");
        Text(island).ShouldContain("Strong drift (p = 0.75)");

        Tags(island, "select").ShouldHaveSingleItem();
        Tags(island, "input").Count(tag => tag.Contains("aria-label=\"Progress\"")).ShouldBe(1);
    }

    [Fact]
    public async Task Get_RandomWalks_WithQuery_PrerendersThatState()
    {
        using var client = CreateClient();

        const string Query = "p=0.55&steps=200&paths=50&t=120&s=00c0ffee";
        var (response, html) = await GetRandomWalks(client, "?" + Query);
        using var _ = response;
        var island = Lab06IslandHtml(html);
        var text = Text(island);

        Tags(island, "input").Single(tag => tag.Contains("id=\"lab06-p-field\"")).ShouldContain("value=\"0.55\"");
        Tags(island, "input").Single(tag => tag.Contains("id=\"lab06-steps-field\"")).ShouldContain("value=\"200\"");
        Tags(island, "input").Single(tag => tag.Contains("id=\"lab06-paths-field\"")).ShouldContain("value=\"50\"");
        text.ShouldContain("00c0ffee");

        // 120 of 200 steps, and the scrubber there.
        Lab06Steps(island).ShouldBe("120 / 200 steps");
        var scrubber = Tags(island, "input").Single(tag => tag.Contains("aria-label=\"Progress\""));
        scrubber.ShouldContain("max=\"200\"");
        scrubber.ShouldContain("value=\"120\"");

        // Each readout the session's own: the empirical values at the prefix, the theory at k.
        var (_, shown, model) = Lab06Prerendered(Query);
        var snapshot = shown.Snapshot;
        var theory = snapshot.Theory;
        snapshot.Prefix.ShouldBe(120);
        Lab06Readout(island, "meanposition").ShouldEndWith(NumberFormat.Real(snapshot.Mean.Value));
        Lab06Readout(island, "expectedposition").ShouldBe(NumberFormat.Real(theory.MeanAt(120)));
        Lab06Readout(island, "varianceofpositions").ShouldEndWith(NumberFormat.Real(snapshot.Variance.Value));
        Lab06Readout(island, "positionvariance").ShouldBe(NumberFormat.Real(theory.VarianceAt(120)));
        Lab06Readout(island, "shareabovezero").ShouldEndWith(NumberFormat.Real(snapshot.PositiveShare.Value));
        Lab06Readout(island, "positiveprobability").ShouldBe(NumberFormat.Real(theory.PositiveShareAt(120)));
        Lab06Counts(island).ShouldNotBeNull().ShouldEndWith($"{snapshot.PositiveCount} / 50 paths above 0");

        // p ≠ 0.5: no arcsine curve; the position caption names the step; the summary.
        Lab06Plot(island, "time").ShouldNotContain("data-arcsine");
        Lab06Marked(Lab06Chart(island, "positions"), "data-positions-caption").ShouldBe("Step 120 of 200");
        model.Prefix.ShouldBe(120);
        Lab06Summary(island).ShouldBe(Text(En.Lab06.ChartSummary(
            120, shown.Parameters, theory, snapshot.Mean.Value, snapshot.PositiveCount)));
        island.ShouldNotContain("data-notice=", Case.Sensitive, "a clean link shows a notice");
        Regex.IsMatch(island, """<div\b[^>]*\brole="status"[^>]*\baria-atomic="false"[^>]*\[grid-area:notices\][^>]*\bmt-0\b[^>]*>\s*</div>""")
            .ShouldBeTrue("the empty notices live region is not rendered");
    }

    [Fact]
    public async Task Get_RandomWalks_InvalidQuery_PrerendersTheNotice()
    {
        using var client = CreateClient();

        var (response, html) = await GetRandomWalks(client, "?p=2&paths=0&s=xyz");
        using var _ = response;
        var island = Lab06IslandHtml(html);

        var notice = Regex.Match(island, """<div\b[^>]*\bdata-notice="rejected"[^>]*>(?<content>.*?)</button>""", RegexOptions.Singleline);
        notice.Success.ShouldBeTrue("the rejected notice is not in the prerender");
        Text(notice.Groups["content"].Value)
            .ShouldContain("Some settings in this link were not valid, so their default values are used: Up-probability p, Paths M, Seed.");
        notice.Groups["content"].Value.ShouldContain("aria-label=\"Dismiss notice\"");

        // The defaults are used.
        Text(island).ShouldContain("3f9a01c2");
        Tags(island, "input").Single(tag => tag.Contains("id=\"lab06-p-field\"")).ShouldContain("value=\"0.5\"");
        Tags(island, "input").Single(tag => tag.Contains("id=\"lab06-paths-field\"")).ShouldContain("value=\"200\"");
    }

    [Fact]
    public async Task Get_RandomWalks_OverTheProductLimit_PrerendersPathsNotice()
    {
        using var client = CreateClient();

        // K × M = 10 000 × 1 000 = 10 M, over the product limit: M is rejected and its default kept
        // (DEC-59, R4). 10 000 × 200 is above the work level, so nothing is computed.
        var (response, html) = await GetRandomWalks(client, "?steps=10000&paths=1000");
        using var _ = response;
        var island = Lab06IslandHtml(html);

        var notice = Regex.Match(island, """<div\b[^>]*\bdata-notice="rejected"[^>]*>(?<content>.*?)</button>""", RegexOptions.Singleline);
        notice.Success.ShouldBeTrue("the rejected notice is not in the prerender");
        Text(notice.Groups["content"].Value)
            .ShouldContain("Some settings in this link were not valid, so their default values are used: Paths M.");

        Text(Tags(island, "input").Single(tag => tag.Contains("data-lab-param=\"steps\""))).ShouldContain($"aria-valuetext=\"10{Nnbsp}000\"");
        Text(Tags(island, "input").Single(tag => tag.Contains("data-lab-param=\"paths\""))).ShouldContain("aria-valuetext=\"200\"");
    }

    [Fact]
    public async Task Get_RandomWalks_HasNoscriptNotice()
    {
        using var client = CreateClient();

        var (response, html) = await GetRandomWalks(client);
        using var _ = response;

        var noscript = Regex.Match(html, @"<noscript\b[^>]*>(?<content>.*?)</noscript>", RegexOptions.Singleline);
        noscript.Success.ShouldBeTrue("the page has no <noscript>");
        Text(noscript.Groups["content"].Value)
            .ShouldContain("The interactive lab needs JavaScript. Without it you see this view as a still picture.");
        Lab06IslandHtml(html).ShouldNotContain("<noscript");
    }

    [Fact]
    public async Task Get_RandomWalks_PrerendersPathsPositionsAndTimeAbove()
    {
        using var client = CreateClient();

        // p = 0.5 (the default), 50 walks of 200 steps, all taken.
        const string Query = "steps=200&paths=50&t=200";
        var (response, html) = await GetRandomWalks(client, "?" + Query);
        using var _ = response;
        var island = Lab06IslandHtml(html);
        var text = Text(island);
        var (_, shown, model) = Lab06Prerendered(Query);
        var snapshot = shown.Snapshot;

        // The three charts in reading order, the small pair under the paths chart, side by side from md:.
        island.ShouldContain("flex flex-col gap-6 md:grid md:grid-cols-2");
        island.IndexOf("data-chart=\"paths\"", StringComparison.Ordinal)
            .ShouldBeLessThan(island.IndexOf("data-chart=\"positions\"", StringComparison.Ordinal));
        island.IndexOf("data-chart=\"positions\"", StringComparison.Ordinal)
            .ShouldBeLessThan(island.IndexOf("data-chart=\"time\"", StringComparison.Ordinal));
        Regex.IsMatch(html, @"<style\b").ShouldBeFalse("the page holds a <style> element");

        // The paths chart: every one of the 50 paths, path 1 highlighted last; the band with its
        // edges; the dashed mean line; no text in a plot (DEC-40); no "Showing" caption at M <= 200.
        var paths = Lab06Plot(island, "paths");
        var drawn = Tags(paths, "polyline").Where(tag => tag.Contains("data-path")).ToList();
        drawn.Count.ShouldBe(50);
        drawn.Last().ShouldContain("data-highlight");
        drawn.Count(tag => tag.Contains("data-highlight")).ShouldBe(1);
        drawn.Last().ShouldContain("stroke-highlight");
        drawn.First().ShouldContain("stroke-empirical [stroke-opacity:var(--quant-others-alpha)]");
        Tags(paths, "polygon").ShouldContain(tag => tag.Contains("data-band"));
        Tags(paths, "polyline").Count(tag => tag.Contains("data-band-edge")).ShouldBe(2);
        Tags(paths, "line").Single(tag => tag.Contains("data-mean")).ShouldContain("stroke-dasharray=\"8 5\"");
        Tags(paths, "text").ShouldBeEmpty();
        var pathsChart = Lab06Chart(island, "paths");
        Lab06Marked(pathsChart, "data-paths-caption").ShouldBeNull();
        pathsChart.ShouldContain("aria-describedby=\"lab06-summary\"");
        var pathsText = Text(pathsChart);
        pathsText.ShouldContain(">Step k<");
        pathsText.ShouldContain(">Position S<");
        pathsText.ShouldContain("aria-label=\"Random walks over the steps, with the expected position and a band of two standard deviations\"");
        island.ShouldNotContain("data-caption=");
        island.ShouldNotContain("data-caption ");

        // The position chart: the bars, the outlined binomial markers, the caption and the counters
        // only when walks lie beyond the axis.
        var positions = Lab06Plot(island, "positions");
        Tags(positions, "rect").Count(tag => tag.Contains("data-bar")).ShouldBe(model.PositionBars.Count(bar => bar.Height > 0));
        Tags(positions, "rect").Count(tag => tag.Contains("data-bar")).ShouldBeGreaterThan(0);
        var masses = Tags(positions, "circle").Where(tag => tag.Contains("data-mass")).ToList();
        masses.Count.ShouldBe(model.PositionMasses.Count);
        masses.ShouldAllBe(tag => tag.Contains("fill=\"none\"") && tag.Contains("stroke-theory"));
        var positionsChart = Lab06Chart(island, "positions");
        Lab06Marked(positionsChart, "data-positions-caption").ShouldBe("Step 200 of 200");
        Lab06Marked(positionsChart, "data-counter=\"below\"").ShouldBe(model.BelowLabel(En.Lab06));
        Lab06Marked(positionsChart, "data-counter=\"above\"").ShouldBe(model.AboveLabel(En.Lab06));
        var positionsText = Text(positionsChart);
        positionsText.ShouldContain(">Positions at step k<");
        positionsText.ShouldContain(">Position Sₖ<");
        positionsText.ShouldContain(">Probability<");

        // Time above 0: the density bars, the dashed arcsine curve labelled, no caption at p = 0.5.
        var time = Lab06Plot(island, "time");
        Tags(time, "rect").Count(tag => tag.Contains("data-time-bar")).ShouldBe(model.TimeBars.Count(bar => bar.Height > 0));
        Tags(time, "polyline").Single(tag => tag.Contains("data-arcsine")).ShouldContain("stroke-dasharray=\"8 5\"");
        var timeChart = Lab06Chart(island, "time");
        Lab06Marked(timeChart, "data-curve-label=\"arcsine\"").ShouldBe("arcsine (large k)");
        Lab06Marked(timeChart, "data-time-caption").ShouldBeNull();
        var timeText = Text(timeChart);
        timeText.ShouldContain(">Time above 0<");
        timeText.ShouldContain(">Share of steps above 0<");
        timeText.ShouldContain(">Density<");

        // The legend after all three charts, in three groups.
        island.IndexOf("<figcaption", StringComparison.Ordinal)
            .ShouldBeGreaterThan(island.IndexOf("data-chart=\"time\"", StringComparison.Ordinal));
        Regex.Matches(island, """data-legend-group="(?<group>[^"]*)""").Select(match => match.Groups["group"].Value)
            .ShouldBe(["paths", "positions", "time"]);
        text.ShouldContain("Path 1 (highlighted)");
        text.ShouldContain("Binomial probability (outlined markers)");
        text.ShouldContain("Arcsine law, p = 0.5 only (dashed)");

        // The readouts: each empirical value against its theory, the share's second line.
        text.ShouldContain("Mean position");
        text.ShouldContain("Variance of positions");
        text.ShouldContain("P(Sₖ > 0)");
        Lab06Steps(island).ShouldBe("200 / 200 steps");
        Lab06Readout(island, "meanposition").ShouldEndWith(NumberFormat.Real(snapshot.Mean.Value));
        Lab06Counts(island).ShouldNotBeNull().ShouldEndWith($"{snapshot.PositiveCount} / 50 paths above 0");
        Lab06Summary(island).ShouldBe(Text(En.Lab06.ChartSummary(
            200, shown.Parameters, snapshot.Theory, snapshot.Mean.Value, snapshot.PositiveCount)));

        // The phone strip: Steps, then the mean pair and the share pair.
        text.ShouldContain("Mean | theory");
        text.IndexOf("Mean | theory", StringComparison.Ordinal).ShouldBeLessThan(text.IndexOf("Above 0 | theory", StringComparison.Ordinal));

        // The canvas the island renders once the module is loaded carries every word the module
        // draws (Canvas words): rendered here with a canvas id, as the live island does.
        var canvas = Regex.Match(await RenderLab06StageWithCanvas(), """<canvas\b[^>]*>""");
        canvas.Success.ShouldBeTrue("the stage renders no canvas with a canvas id");
        var attributes = Regex.Matches(Text(canvas.Value), """\b(?<name>data-[a-z-]+)="(?<value>[^"]*)""")
            .ToDictionary(match => match.Groups["name"].Value, match => match.Groups["value"].Value, StringComparer.Ordinal);
        attributes.ShouldBe(new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["data-axis-x"] = "Step k",
            ["data-axis-y"] = "Position S",
            ["data-positions-axis-x"] = "Position Sₖ",
            ["data-positions-axis-y"] = "Probability",
            ["data-time-axis-x"] = "Share of steps above 0",
            ["data-time-axis-y"] = "Density",
            ["data-positions-heading"] = "Positions at step k",
            ["data-time-heading"] = "Time above 0",
            ["data-showing"] = "Showing 200 of {0} paths",
            ["data-counter-below"] = "◂ {0} below",
            ["data-counter-above"] = "above {0} ▸",
            ["data-step-of"] = "Step {0} of {1}",
            ["data-label-arcsine"] = "arcsine (large k)",
            ["data-arcsine-only"] = "The arcsine curve applies only at p = 0.5.",
            ["data-no-steps"] = "No steps yet.",
            ["data-caption"] = AboveLevelCaption,
            ["data-tag-preview-wide"] = "Preview: first {0} of {1} steps",
            ["data-tag-preview-narrow"] = En.Lab.PreviewTagNarrow,
            ["data-tag-updating"] = En.Lab.UpdatingTag,
        }, ignoreOrder: true);
        canvas.Value.ShouldContain("aria-label=\"Random walks, their positions and their time above 0\"");
        canvas.Value.ShouldContain("aria-describedby=\"lab06-summary\"");
    }

    [Fact]
    public async Task Get_RandomWalks_OtherPaths_UseTheOthersAlphaInSvgAndLegend()
    {
        using var client = CreateClient();

        // The other walks at --quant-others-alpha (DEC-184, spec Q-026), never a fixed alpha, in
        // the SVG and in the legend's swatch; path 1 stays at full colour.
        var (response, html) = await GetRandomWalks(client, "?steps=200&paths=50&t=200");
        using var _ = response;
        var island = Lab06IslandHtml(html);
        var others = Tags(Lab06Plot(island, "paths"), "polyline")
            .Where(tag => tag.Contains("data-path") && !tag.Contains("data-highlight"))
            .ToList();
        others.Count.ShouldBe(49);
        others.ShouldAllBe(tag => tag.Contains("class=\"stroke-empirical [stroke-opacity:var(--quant-others-alpha)]\""));
        island.ShouldNotContain("empirical/45");

        var legend = Regex.Match(island, """<span\b[^>]*\bdata-legend="others"[^>]*>\s*<span\b(?<swatch>[^>]*)>""", RegexOptions.Singleline);
        legend.Success.ShouldBeTrue("the others legend entry is not in the island");
        legend.Groups["swatch"].Value.ShouldContain("border-empirical opacity-(--quant-others-alpha)");
    }

    [Fact]
    public async Task Get_RandomWalks_Defaults_PathsSvgIsAtMost512KB()
    {
        using var client = CreateClient();

        // The default sizes (K 500, M 500) run to the end, the most the defaults draw: the default
        // link opens at step 0, with no path points.
        var (response, html) = await GetRandomWalks(client, "?t=500");
        using var _ = response;
        var island = Lab06IslandHtml(html);
        Lab06Steps(island).ShouldBe("500 / 500 steps");

        // The paths chart's SVG stand-in: 200 paths, each thinned to at most SvgMaxPoints points,
        // within the budget (DEC-150).
        var paths = Lab06Plot(island, "paths");
        System.Text.Encoding.UTF8.GetByteCount(paths).ShouldBeLessThanOrEqualTo(512 * 1024);
        var drawn = Tags(paths, "polyline").Where(tag => tag.Contains("data-path")).ToList();
        drawn.Count.ShouldBe(Lab06ChartModel.MaxDrawnPaths);
        drawn.ShouldAllBe(tag => Regex.Match(tag, @"\bpoints=""(?<p>[^""]*)""").Groups["p"].Value
            .Split(' ', StringSplitOptions.RemoveEmptyEntries).Length <= Lab06ChartModel.SvgMaxPoints);
    }

    [Fact]
    public async Task Get_RandomWalks_PrerendersAtMost200PathsWithCaption()
    {
        using var client = CreateClient();

        // M = 250 > 200 (DS-14), K = 20: the first 200 paths drawn, path 1 highlighted.
        var (response, html) = await GetRandomWalks(client, "?steps=20&paths=250&t=20");
        using var _ = response;
        var island = Lab06IslandHtml(html);

        var drawn = Tags(Lab06Plot(island, "paths"), "polyline").Where(tag => tag.Contains("data-path")).ToList();
        drawn.Count.ShouldBe(Lab06ChartModel.MaxDrawnPaths);
        drawn.Count(tag => tag.Contains("data-highlight")).ShouldBe(1);
        Lab06Marked(Lab06Chart(island, "paths"), "data-paths-caption").ShouldBe("Showing 200 of 250 paths");

        // Every walk counts in the readouts and the small charts: the count line is out of 250.
        var (_, shown, _) = Lab06Prerendered("steps=20&paths=250&t=20");
        Lab06Counts(island).ShouldNotBeNull().ShouldEndWith($"{shown.Snapshot.PositiveCount} / 250 paths above 0");
        Lab06Summary(island).ShouldContain("the first 200 drawn, ");

        // At the default M 200 (DEC-151) every walk is drawn and there is no caption.
        var (defaultResponse, defaultHtml) = await GetRandomWalks(client, "?t=500");
        using var __ = defaultResponse;
        var defaultIsland = Lab06IslandHtml(defaultHtml);
        Tags(Lab06Plot(defaultIsland, "paths"), "polyline").Count(tag => tag.Contains("data-path")).ShouldBe(200);
        Lab06Marked(Lab06Chart(defaultIsland, "paths"), "data-paths-caption").ShouldBeNull();
    }

    [Fact]
    public async Task Get_RandomWalks_PrerendersArcsineOnlyAtHalf()
    {
        using var client = CreateClient();

        // p = 0.5: the dashed arcsine curve with its label, no caption.
        var (fairResponse, fairHtml) = await GetRandomWalks(client, "?steps=100&paths=20&t=100");
        using var _ = fairResponse;
        var fair = Lab06IslandHtml(fairHtml);
        Tags(Lab06Plot(fair, "time"), "polyline").Single(tag => tag.Contains("data-arcsine")).ShouldContain("stroke-theory");
        Lab06Marked(Lab06Chart(fair, "time"), "data-curve-label=\"arcsine\"").ShouldBe("arcsine (large k)");
        Lab06Marked(Lab06Chart(fair, "time"), "data-time-caption").ShouldBeNull();
        Lab06Summary(fair).ShouldEndWith(" against the arcsine law.");

        // p = 0.55: no curve, no label, the caption instead; the bars stay.
        var (driftResponse, driftHtml) = await GetRandomWalks(client, "?p=0.55&steps=100&paths=20&t=100");
        using var __ = driftResponse;
        var drift = Lab06IslandHtml(driftHtml);
        var time = Lab06Plot(drift, "time");
        time.ShouldNotContain("data-arcsine");
        Tags(time, "rect").ShouldContain(tag => tag.Contains("data-time-bar"));
        var chart = Lab06Chart(drift, "time");
        chart.ShouldNotContain("data-curve-label");
        Lab06Marked(chart, "data-time-caption").ShouldBe("The arcsine curve applies only at p = 0.5.");
        Lab06Summary(drift).ShouldNotContain("arcsine");

        // At k = 0 no bars and "No steps yet." whatever p.
        var (zeroResponse, zeroHtml) = await GetRandomWalks(client, "?steps=100&paths=20&t=0");
        using var ___ = zeroResponse;
        var zero = Lab06IslandHtml(zeroHtml);
        Lab06Plot(zero, "time").ShouldNotContain("data-time-bar");
        Lab06Marked(Lab06Chart(zero, "time"), "data-time-caption").ShouldBe("No steps yet.");
    }

    [Fact]
    public async Task Get_RandomWalks_DefaultQuery_HasNoWorkWarning()
    {
        using var client = CreateClient();

        var (response, html) = await GetRandomWalks(client);
        using var _ = response;
        var island = Lab06IslandHtml(html);

        island.ShouldNotContain("data-work-warning");
        Text(island).ShouldNotContain("K × M =");
        island.ShouldNotContain("data-caption");
    }

    // K = 1 000 with M just above Lab06.WorkWarningLevel / K, built from the level, never a literal
    // (spec Q-022, Domain): nothing is computed in advance (DEC-54).
    private const int Lab06AboveLevelSteps = 1000;

    private static int Lab06AboveLevelPaths => (Lab06.WorkWarningLevel / Lab06AboveLevelSteps) + 1;

    private static string Lab06AboveLevelQuery => $"?steps={Lab06AboveLevelSteps}&paths={Lab06AboveLevelPaths}";

    [Fact]
    public async Task Get_RandomWalks_AboveWarningLevel_PrerendersWorkWarning()
    {
        using var client = CreateClient();

        var (response, html) = await GetRandomWalks(client, Lab06AboveLevelQuery);
        using var _ = response;
        var island = Lab06IslandHtml(html);

        // Under the Paths control, muted, not announced (DEC-49).
        var total = (long)Lab06AboveLevelSteps * Lab06AboveLevelPaths;
        total.ShouldBeGreaterThan(Lab06.WorkWarningLevel);
        total.ShouldBeLessThanOrEqualTo(Lab06.WorkLimit);
        var warning = Regex.Match(island, """<p\b[^>]*\bdata-work-warning[^>]*>(?<text>[^<]*)</p>""");
        warning.Success.ShouldBeTrue("the work-warning line is not in the prerender");
        Text(warning.Groups["text"].Value).ShouldBe($"K × M = {NumberFormat.Prose.WorkTotal(total)} steps");
        warning.Value.ShouldContain("text-text-muted");
        warning.Value.ShouldNotContain("aria-live");
        warning.Index.ShouldBeGreaterThan(island.IndexOf("data-lab-param=\"paths\"", StringComparison.Ordinal));
        warning.Index.ShouldBeLessThan(island.IndexOf("data-preset=", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Get_RandomWalks_AboveWarningLevel_PrerendersNoDataWithCaptionAndTheoryReadouts()
    {
        using var client = CreateClient();

        var (response, html) = await GetRandomWalks(client, Lab06AboveLevelQuery + "&t=100");
        using var _ = response;
        var island = Lab06IslandHtml(html);

        // The paths chart: the band and the mean line, no paths, and the caption in it only (DEC-54,
        // rule 3); NoData: no "Showing" caption although M > 200.
        var paths = Lab06Plot(island, "paths");
        Tags(paths, "polyline").ShouldNotContain(tag => tag.Contains("data-path"));
        Tags(paths, "polygon").ShouldContain(tag => tag.Contains("data-band"));
        Tags(paths, "line").ShouldContain(tag => tag.Contains("data-mean"));
        var chart = Lab06Chart(island, "paths");
        var caption = Regex.Match(chart, """<p\b[^>]*\bdata-caption[^>]*>(?<text>[^<]*)</p>""");
        caption.Success.ShouldBeTrue("the paths chart has no caption");
        Text(caption.Groups["text"].Value).ShouldBe(AboveLevelCaption);
        Regex.Matches(island, @"\bdata-caption\b").Count.ShouldBe(1);
        Lab06Marked(chart, "data-paths-caption").ShouldBeNull();

        // The position chart: the binomial markers at the shown step, no bars, no counters; the time
        // chart: the arcsine curve at p = 0.5, no bars.
        var positions = Lab06Plot(island, "positions");
        Tags(positions, "rect").ShouldNotContain(tag => tag.Contains("data-bar"));
        Tags(positions, "circle").Count(tag => tag.Contains("data-mass")).ShouldBeGreaterThan(0);
        Lab06Chart(island, "positions").ShouldNotContain("data-counter");
        Lab06Marked(Lab06Chart(island, "positions"), "data-positions-caption").ShouldBe(PlainText(En.Lab06.StepOf(100, Lab06AboveLevelSteps)));
        var time = Lab06Plot(island, "time");
        time.ShouldNotContain("data-time-bar");
        time.ShouldContain("data-arcsine");

        // Steps k / K and the three theory values shown; the empirical readouts "—" with the reason.
        var parameters = Lab06Parameters.From(Lab06.Definition.Defaults()) with
        {
            Steps = Lab06AboveLevelSteps,
            Paths = Lab06AboveLevelPaths,
        };
        var theory = Lab06Theory.For(parameters);
        Lab06Steps(island).ShouldBe(PlainText(En.Lab06.StepsProgress(100, Lab06AboveLevelSteps)));
        Lab06Readout(island, "expectedposition").ShouldBe(NumberFormat.Real(theory.MeanAt(100)));
        Lab06Readout(island, "positionvariance").ShouldBe(NumberFormat.Real(theory.VarianceAt(100)));
        Lab06Readout(island, "positiveprobability").ShouldBe(NumberFormat.Real(theory.PositiveShareAt(100)));
        foreach (var readout in new[] { "meanposition", "varianceofpositions", "shareabovezero" })
        {
            var value = Lab06Readout(island, readout);
            value.ShouldContain("—");
            value.ShouldContain(En.Lab.AboveLevelReason);
        }

        island.ShouldNotContain("data-readout-counts");

        // The summary is the above-level sentence with the progress the Steps readout shows.
        Lab06Summary(island).ShouldBe(Text(En.Lab06.AboveLevelSummary(100, parameters)));
    }

    [Fact]
    public async Task Get_RandomWalks_CarriesNonceNoindexAndNoSetCookie()
    {
        using var client = CreateClient();

        var (response, html) = await GetRandomWalks(client, "?p=0.45&steps=50&paths=10&t=10");
        using var _ = response;

        BootScriptNonce(html).ShouldBe(NonceFromHeader(response));
        Regex.IsMatch(html, """<meta\s+name="robots"\s+content="noindex"\s*/?>""")
            .ShouldBeTrue("the robots noindex meta is not in the page");
        response.Headers.Contains("Set-Cookie").ShouldBeFalse();
        ShouldBePrivateAndNoCache(response);
    }

    [Fact]
    public async Task Get_Lab06_AxisLabelsCarryStageBands()
    {
        // A state whose tick labels flip above 48rem: K 100, M 100, p 0.6 (spec Q-045, A5).
        using var client = CreateClient();

        var (response, html) = await GetRandomWalks(client, "?steps=100&paths=100&p=0.6");
        using var _ = response;

        StageOnlyBandClass.IsMatch(Lab06IslandHtml(html)).ShouldBeTrue("no LAB06 tick label thins above 48rem");
    }

    // Lab06Stage rendered as the live island renders it once the stage module is loaded: with a
    // canvas id, so the canvas and its data attributes are in the HTML.
    private static async Task<string> RenderLab06StageWithCanvas()
    {
        var services = new ServiceCollection().AddLogging().BuildServiceProvider();
        await using var _ = services;
        await using var renderer = new HtmlRenderer(services, services.GetRequiredService<ILoggerFactory>());
        var model = Lab06ChartModel.NotComputed(Lab06Parameters.From(Lab06.Definition.Defaults()), 0, caption: false);
        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var output = await RenderInIsland<Lab06Stage>(renderer, new Dictionary<string, object?>
            {
                [nameof(Lab06Stage.Model)] = model,
                [nameof(Lab06Stage.CanvasId)] = "lab06-stage-canvas",
            });
            return output.ToHtmlString();
        });
    }
}
