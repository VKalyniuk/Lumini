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

// The LAB07 page (spec Q-024, task 9): static SSR around a prerendered WebAssembly island, the unit
// square over the convergence chart and the spread chart as inline SVG. The route is also covered
// by Get_EveryComponentRoute_SetsOnlyAllowListedCookies (QuantBffHostTests.cs). Sizes stay small
// (n <= 2 000, reps <= 20) or the defaults, except the one state past the dot limit,
// n=40000&reps=1&t=40000 (the spec's test sizes); the above-level cases compute nothing.
public partial class QuantBffHostTests
{
    private const string MonteCarloPath = "/labs/monte-carlo";

    private const string Lab07LabTypeName = "Kmg.Lumini.Quant.Web.Labs.Lab07Lab";

    // The one prerender state past the dot limit (spec Q-024, Acceptance).
    private const string Lab07PastDotLimitQuery = "n=40000&reps=1&t=40000";

    private async Task<(HttpResponseMessage Response, string Html)> GetMonteCarlo(HttpClient client, string query = "")
    {
        var response = await client.GetAsync(MonteCarloPath + query, Cancellation);
        var html = await response.Content.ReadAsStringAsync(Cancellation);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (response, html);
    }

    // The start marker of the Lab07Lab island.
    private static Match Lab07IslandStart(string html) =>
        ComponentMarker.Matches(html)
            .Where(match => JsonDocument.Parse(match.Groups["json"].Value).RootElement
                .TryGetProperty("typeName", out var typeName) && typeName.GetString() == Lab07LabTypeName)
            .ToList()
            .ShouldHaveSingleItem("the page holds not exactly one Lab07Lab island marker");

    private static JsonElement Lab07IslandMarker(string html) =>
        JsonDocument.Parse(Lab07IslandStart(html).Groups["json"].Value).RootElement;

    // The island's prerendered HTML, between its start marker and the end marker of its prerender id.
    private static string Lab07IslandHtml(string html)
    {
        var start = Lab07IslandStart(html);
        var prerenderId = Lab07IslandMarker(html).GetProperty("prerenderId").GetString();
        prerenderId.ShouldNotBeNullOrEmpty();
        var end = html.IndexOf($"<!--Blazor:{{\"prerenderId\":\"{prerenderId}\"}}-->", start.Index + start.Length, StringComparison.Ordinal);
        end.ShouldBeGreaterThan(start.Index, "the island's end marker is not in the page");
        return html[(start.Index + start.Length)..end];
    }

    // The full-form wrapper of a LAB07 chart (data-chart="square", "convergence" or "spread"): its
    // text and its plot, up to the next chart or the legend.
    private static string Lab07Chart(string island, string chart)
    {
        var start = Regex.Match(island, $"""<div\b[^>]*\bdata-chart="{chart}"[^>]*>""");
        start.Success.ShouldBeTrue($"the {chart} chart is not in the island");
        var next = island.IndexOf("data-chart=", start.Index + start.Length, StringComparison.Ordinal);
        var end = next < 0 ? island.IndexOf("<figcaption", start.Index, StringComparison.Ordinal) : next;
        end.ShouldBeGreaterThan(start.Index);
        return island[start.Index..end];
    }

    // The plot SVG of a LAB07 chart: the square's 400 x 400 viewBox, a small chart's 800 x 400.
    private static string Lab07Plot(string island, string chart)
    {
        var viewBox = chart == "square" ? "0 0 400 400" : "0 0 800 400";
        var plot = Regex.Match(Lab07Chart(island, chart), $"""<svg\b[^>]*\bviewBox="{viewBox}"[^>]*>.*?</svg>""", RegexOptions.Singleline);
        plot.Success.ShouldBeTrue($"the {chart} chart's plot is not in the island");
        return plot.Value;
    }

    // The three charts' plot SVGs together: the stand-in the byte budget covers.
    private static string Lab07Plots(string island) =>
        Lab07Plot(island, "square") + Lab07Plot(island, "convergence") + Lab07Plot(island, "spread");

    // The text of a readout's large value in the table (data-readout="estimate" and so on), up to
    // the end of its cell.
    private static string Lab07Readout(string island, string readout)
    {
        var value = Regex.Match(
            island,
            $"""<span\b[^>]*\bdata-readout="{readout}"[^>]*>(?<content>.*?)</span>\s*(?=</td>)""",
            RegexOptions.Singleline);
        value.Success.ShouldBeTrue($"the readout '{readout}' is not in the island");
        return PlainText(value.Groups["content"].Value);
    }

    // The text of a one-line readout (data-readout="points" or "hits"), up to the end of its row;
    // null when it is not shown.
    private static string? Lab07Line(string island, string readout)
    {
        var value = Regex.Match(island, $"""<span\b[^>]*\bdata-readout="{readout}"[^>]*>(?<content>.*?)</span>\s*</p>""", RegexOptions.Singleline);
        return value.Success ? PlainText(value.Groups["content"].Value) : null;
    }

    // The summary sentence the charts are described by (A11Y-05).
    private static string Lab07Summary(string island)
    {
        var summary = Regex.Match(island, """<p\b[^>]*\bid="lab07-summary"[^>]*>(?<text>.*?)</p>""", RegexOptions.Singleline);
        summary.Success.ShouldBeTrue("the summary is not in the island");
        return Text(summary.Groups["text"].Value).Trim();
    }

    // The text of a span marked with a data attribute (data-square-caption, data-counter="below" ...).
    private static string? Lab07Marked(string html, string attribute)
    {
        var match = Regex.Match(html, $"""<span\b[^>]*\b{attribute}(?=[\s>])[^>]*>(?<content>.*?)</span>""", RegexOptions.Singleline);
        return match.Success ? PlainText(match.Groups["content"].Value) : null;
    }

    // The path data of the dot path marked with attribute (data-dots-hit, data-dots-miss,
    // data-dots); null when there is none.
    private static string? Lab07DotPath(string plot, string attribute)
    {
        var tag = Tags(plot, "path").SingleOrDefault(tag => Regex.IsMatch(tag, $"""\b{attribute}(?=[\s=>/])(?!-)"""));
        return tag is null ? null : Regex.Match(tag, """\bd="(?<d>[^"]*)""").Groups["d"].Value;
    }

    // The dots of a path's data, "M{x} {y}h0" each, as whole thousandths.
    private static IReadOnlyList<(int X, int Y)> Lab07Dots(string? data) =>
        data is null
            ? []
            : Regex.Matches(data, @"M(?<x>\d+) (?<y>\d+)h0")
                .Select(match => (int.Parse(match.Groups["x"].Value, System.Globalization.CultureInfo.InvariantCulture),
                    int.Parse(match.Groups["y"].Value, System.Globalization.CultureInfo.InvariantCulture)))
                .ToList();

    // The number of points of a polyline's points list.
    private static int Lab07PointCount(string tag) =>
        Regex.Match(tag, @"\bpoints=""(?<p>[^""]*)""").Groups["p"].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;

    // The session and the result the prerender draws for a query at or below the level (the
    // session filled it).
    private static (Lab07Session Session, Lab07Result Shown) Lab07Prerendered(string query)
    {
        var session = Lab07Session.Open(En, query);
        return (session, session.Shown.ShouldNotBeNull());
    }

    [Fact]
    public async Task Get_MonteCarlo_RendersTitlePaperExplanationAndFormulasOnTheServer()
    {
        using var client = CreateClient();

        var (response, html) = await GetMonteCarlo(client);
        using var _ = response;
        var text = Text(html);

        text.ShouldContain("<title>Monte Carlo - Quant</title>");
        Regex.IsMatch(text, """<meta\s+name="description"\s+content="Estimate π from random points, watch the estimate settle, and see how a better estimator and more points shrink its error\."\s*/?>""")
            .ShouldBeTrue("the meta description is not in the page");
        Regex.IsMatch(html, @"<h1\b[^>]*>Monte Carlo</h1>").ShouldBeTrue("the static h1 is not in the page");

        // Caveats are static, after the island.
        var island = Lab07IslandHtml(html);
        var after = Text(html[(html.IndexOf(island, StringComparison.Ordinal) + island.Length)..]);
        after.ShouldContain("Caveats");
        foreach (var caveat in En.Lab07.Caveats)
        {
            after.ShouldContain(caveat);
        }

        // The paper section in the island's prerender (spec Q-049, B1, E1): the heading, every
        // paragraph of the essay, the citation line.
        ShouldRenderPaperSection(island, En.Lab07.Paper);

        // What you see, Theory and Try this are in the island's prerender, in reading order.
        var islandText = Text(island);
        islandText.ShouldContain(En.Lab07.WhatYouSee);
        var whatYouSee = island.IndexOf("id=\"lab07-whatyousee-heading\"", StringComparison.Ordinal);
        var theory = island.IndexOf("id=\"lab07-theory-heading\"", StringComparison.Ordinal);
        var tryThis = island.IndexOf("id=\"lab07-trythis-heading\"", StringComparison.Ordinal);
        whatYouSee.ShouldBeGreaterThan(island.IndexOf("aria-label=\"Playback\"", StringComparison.Ordinal));
        theory.ShouldBeGreaterThan(whatYouSee);
        tryThis.ShouldBeGreaterThan(theory);
        islandText.ShouldContain("Same points, smaller error");
        islandText.ShouldContain("One long run");

        // Theory: the lead, the formulas as MathML, then the paragraphs (variance reduction,
        // LAB07-4, the rate).
        islandText.ShouldContain(En.Lab07.TheoryLead);
        foreach (var paragraph in En.Lab07.Theory)
        {
            islandText.ShouldContain(paragraph);
        }

        islandText.IndexOf(En.Lab07.TheoryLead, StringComparison.Ordinal)
            .ShouldBeLessThan(islandText.IndexOf(En.Lab07.TheoryVarianceReduction, StringComparison.Ordinal));
        Regex.Matches(island, """<math xmlns="http://www.w3.org/1998/Math/MathML" display="(block|inline)">""").Count
            .ShouldBe(En.Formulas.Lab07Theory.Count, "the formulas are not MathML in the server's HTML");
        En.Formulas.Lab07Theory.Count.ShouldBe(6);
        foreach (var formula in En.Formulas.Lab07Theory)
        {
            island.ShouldContain(formula.Value);
        }
    }

    [Fact]
    public async Task Get_MonteCarlo_PrerendersTheIslandAsWebAssemblyComponent()
    {
        using var client = CreateClient();

        var (response, html) = await GetMonteCarlo(client);
        using var _ = response;

        var marker = Lab07IslandMarker(html);
        marker.GetProperty("type").GetString().ShouldBe("webassembly");
        marker.GetProperty("assembly").GetString().ShouldBe("Kmg.Lumini.Quant.Web");
        marker.GetProperty("prerenderId").GetString().ShouldNotBeNullOrEmpty();
        var island = Lab07IslandHtml(html);
        island.ShouldContain("<svg");
        island.ShouldContain("data-lab-stage");

        // The h1 stays static, outside the island; the canvas is not rendered before the module loads.
        island.ShouldNotContain("<h1");
        island.ShouldNotContain("<canvas");
    }

    [Fact]
    public async Task Get_MonteCarlo_PrerendersControlsDisabled()
    {
        using var client = CreateClient();

        var (response, html) = await GetMonteCarlo(client);
        using var _ = response;
        var island = Lab07IslandHtml(html);

        var controls = Tags(island, "button").Concat(Tags(island, "input")).Concat(Tags(island, "select")).ToList();
        controls.Count.ShouldBeGreaterThan(20);
        controls.Where(tag => !Regex.IsMatch(tag, @"\sdisabled[\s=>/]")).ShouldBeEmpty("a control is not disabled");

        Regex.IsMatch(island, """<button\b[^>]*\baria-label="Share link"[^>]*>""").ShouldBeTrue("Share is not in the island");

        // N and R sliders on their ladders, in definition order; the estimator a segmented control.
        Tags(island, "input").Where(tag => tag.Contains("type=\"range\"") && tag.Contains("data-lab-param="))
            .Select(tag => Regex.Match(tag, "data-lab-param=\"([^\"]*)\"").Groups[1].Value)
            .ShouldBe(["n", "reps"]);
        var points = Tags(island, "input").Single(tag => tag.Contains("type=\"range\"") && tag.Contains("data-lab-param=\"n\""));
        points.ShouldContain("min=\"0\"");
        points.ShouldContain($"max=\"{Lab07Controls.PointsLadder.Count - 1}\"");
        Text(points).ShouldContain($"aria-valuetext=\"20{Nnbsp}000\"");
        var replicates = Tags(island, "input").Single(tag => tag.Contains("type=\"range\"") && tag.Contains("data-lab-param=\"reps\""));
        replicates.ShouldContain($"max=\"{Lab07Controls.ReplicatesLadder.Count - 1}\"");
        Text(replicates).ShouldContain("aria-valuetext=\"5\"");
        var radios = Tags(island, "button").Where(tag => tag.Contains("role=\"radio\"")).ToList();
        radios.Count.ShouldBe(2);
        radios.ShouldAllBe(tag => tag.Contains("data-lab-param=\"est\""));
        Text(island).ShouldContain("Hit or miss");
        Text(island).ShouldContain("Mean value");
        Text(island).ShouldContain("Points");
        Text(island).ShouldContain(En.Lab07.ReplicatesParameterTooltip);

        // The four presets.
        Tags(island, "button").Count(tag => tag.Contains("data-preset=")).ShouldBe(4);
        Text(island).ShouldContain(En.Lab07.PresetLabel("many-points"));

        Tags(island, "select").ShouldHaveSingleItem();
        Tags(island, "input").Count(tag => tag.Contains("aria-label=\"Progress\"")).ShouldBe(1);
    }

    [Fact]
    public async Task Get_MonteCarlo_WithQuery_PrerendersThatState()
    {
        using var client = CreateClient();

        const string Query = "n=2000&reps=20&t=1200&s=00c0ffee";
        var (response, html) = await GetMonteCarlo(client, "?" + Query);
        using var _ = response;
        var island = Lab07IslandHtml(html);
        var text = Text(island);

        Text(Tags(island, "input").Single(tag => tag.Contains("id=\"lab07-n-field\""))).ShouldContain($"value=\"2{Nnbsp}000\"");
        Tags(island, "input").Single(tag => tag.Contains("id=\"lab07-reps-field\"")).ShouldContain("value=\"20\"");
        text.ShouldContain("00c0ffee");

        // 1 200 of 2 000 points, and the scrubber there.
        Lab07Line(island, "points").ShouldBe(PlainText(En.Lab07.PointsProgress(1200, 2000)));
        var scrubber = Tags(island, "input").Single(tag => tag.Contains("aria-label=\"Progress\""));
        scrubber.ShouldContain("max=\"2000\"");
        scrubber.ShouldContain("value=\"1200\"");

        // Each readout the session's own: the empirical values at the prefix, the theory at k.
        var (_, shown) = Lab07Prerendered(Query);
        var snapshot = shown.Snapshot;
        var theory = snapshot.Theory;
        snapshot.Prefix.ShouldBe(1200);
        Lab07Line(island, "hits").ShouldNotBeNull().ShouldEndWith(PlainText(En.Lab07.HitsLine(snapshot.Hits, 1200)));
        Lab07Readout(island, "estimate").ShouldEndWith(NumberFormat.Real(snapshot.Estimate.Value));
        Lab07Readout(island, "pi").ShouldBe(NumberFormat.Real(Math.PI));
        Lab07Readout(island, "error").ShouldEndWith(NumberFormat.Real(snapshot.AbsoluteError.Value));
        Lab07Readout(island, "standarderror").ShouldBe(NumberFormat.Real(theory.StandardErrorAt(1200).Value));
        Lab07Readout(island, "spread").ShouldEndWith(NumberFormat.Real(snapshot.ReplicateStandardDeviation.Value));
        Lab07Readout(island, "spreadtheory").ShouldBe(NumberFormat.Real(theory.StandardErrorAt(1200).Value));

        // The spread's caption names R and k; the summary.
        Lab07Marked(Lab07Chart(island, "spread"), "data-spread-caption").ShouldBe(PlainText(En.Lab07.SpreadCaption(20, 1200)));
        Lab07Summary(island).ShouldBe(Text(En.Lab07.ChartSummary(snapshot, shown.Parameters)));
        island.ShouldNotContain("data-notice=", Case.Sensitive, "a clean link shows a notice");
        Regex.IsMatch(island, """<div\b[^>]*\brole="status"[^>]*\baria-atomic="false"[^>]*\[grid-area:notices\][^>]*\bmt-0\b[^>]*>\s*</div>""")
            .ShouldBeTrue("the empty notices live region is not rendered");
    }

    [Fact]
    public async Task Get_MonteCarlo_InvalidQuery_PrerendersTheNotice()
    {
        using var client = CreateClient();

        var (response, html) = await GetMonteCarlo(client, "?est=both&reps=0&s=xyz");
        using var _ = response;
        var island = Lab07IslandHtml(html);

        var notice = Regex.Match(island, """<div\b[^>]*\bdata-notice="rejected"[^>]*>(?<content>.*?)</button>""", RegexOptions.Singleline);
        notice.Success.ShouldBeTrue("the rejected notice is not in the prerender");
        Text(notice.Groups["content"].Value)
            .ShouldContain("Some settings in this link were not valid, so their default values are used: Estimator, Replicates R, Seed.");
        notice.Groups["content"].Value.ShouldContain("aria-label=\"Dismiss notice\"");

        // The defaults are used.
        Text(island).ShouldContain("3f9a01c2");
        Tags(island, "input").Single(tag => tag.Contains("id=\"lab07-reps-field\"")).ShouldContain("value=\"5\"");
        Tags(island, "button").Single(tag => tag.Contains("role=\"radio\"") && tag.Contains("aria-checked=\"true\""))
            .ShouldContain("data-lab-param=\"est\"");
    }

    [Fact]
    public async Task Get_MonteCarlo_OverTheProductLimit_PrerendersRepsNotice()
    {
        using var client = CreateClient();

        // N × R = 1 000 000 × 10 = 10 M, over the product limit: R is rejected and its default kept
        // (DEC-59, R5). 1 000 000 × 5 is above the work level, so nothing is computed.
        var (response, html) = await GetMonteCarlo(client, "?n=1000000&reps=10");
        using var _ = response;
        var island = Lab07IslandHtml(html);

        var notice = Regex.Match(island, """<div\b[^>]*\bdata-notice="rejected"[^>]*>(?<content>.*?)</button>""", RegexOptions.Singleline);
        notice.Success.ShouldBeTrue("the rejected notice is not in the prerender");
        Text(notice.Groups["content"].Value)
            .ShouldContain("Some settings in this link were not valid, so their default values are used: Replicates R.");

        Text(Tags(island, "input").Single(tag => tag.Contains("type=\"range\"") && tag.Contains("data-lab-param=\"n\"")))
            .ShouldContain($"aria-valuetext=\"1{Nnbsp}000{Nnbsp}000\"");
        Text(Tags(island, "input").Single(tag => tag.Contains("type=\"range\"") && tag.Contains("data-lab-param=\"reps\"")))
            .ShouldContain("aria-valuetext=\"5\"");
    }

    [Fact]
    public async Task Get_MonteCarlo_HasNoscriptNotice()
    {
        using var client = CreateClient();

        var (response, html) = await GetMonteCarlo(client);
        using var _ = response;

        var noscript = Regex.Match(html, @"<noscript\b[^>]*>(?<content>.*?)</noscript>", RegexOptions.Singleline);
        noscript.Success.ShouldBeTrue("the page has no <noscript>");
        Text(noscript.Groups["content"].Value)
            .ShouldContain("The interactive lab needs JavaScript. Without it you see this view as a still picture.");
        Lab07IslandHtml(html).ShouldNotContain("<noscript");
    }

    [Fact]
    public async Task Get_Lab07_ConvergenceThousandShownBelow20Rem()
    {
        using var client = CreateClient();

        // The default, N = 20 000: the convergence x label "1 000" is hidden at the floor and shown
        // from a band of 16..19rem: the shared column of rule 9 (the canvas draws it below 768 px
        // too) moves it from about 17 to 19rem (spec Q-056), not from 24rem.
        var (response, html) = await GetMonteCarlo(client);
        using var _ = response;
        var chart = Lab07Chart(Lab07IslandHtml(html), "convergence");
        var thousand = Regex.Matches(chart, """<span\b(?<attrs>[^>]*\s-translate-x-1/2\s[^>]*)>(?<text>[^<]*)</span>""")
            .Where(match => Text(match.Groups["text"].Value).Trim() == NumberFormat.Integer(1000))
            .ToList()
            .ShouldHaveSingleItem("the convergence x axis has not exactly one \"1 000\" label");
        var classes = Regex.Match(thousand.Groups["attrs"].Value, """\bclass="(?<c>[^"]*)""").Groups["c"].Value
            .Split(' ', StringSplitOptions.RemoveEmptyEntries);

        classes.ShouldContain("hidden");
        var shownFrom = classes
            .Select(name => Regex.Match(name, @"^@min-\[(?<rem>\d+)rem\]:inline$"))
            .Where(match => match.Success)
            .Select(match => int.Parse(match.Groups["rem"].Value, System.Globalization.CultureInfo.InvariantCulture))
            .ToList();
        shownFrom.ShouldNotBeEmpty("the \"1 000\" label is never shown");
        shownFrom.Min().ShouldBeInRange(16, 19);
    }

    [Fact]
    public async Task Get_MonteCarlo_PrerendersSquareConvergenceAndSpread()
    {
        using var client = CreateClient();

        // 20 replicates of 2 000 points, all taken, under hit or miss.
        const string Query = "n=2000&reps=20&t=2000";
        var (response, html) = await GetMonteCarlo(client, "?" + Query);
        using var _ = response;
        var island = Lab07IslandHtml(html);
        var text = Text(island);
        var (session, shown) = Lab07Prerendered(Query);
        var snapshot = shown.Snapshot;
        var model = Lab07ChartModel.From(snapshot, shown.Parameters, session.Computation);

        // The three charts in reading order, the small pair under the square, side by side from md:.
        island.ShouldContain("flex flex-col gap-6 md:grid md:grid-cols-2");
        island.IndexOf("data-chart=\"square\"", StringComparison.Ordinal)
            .ShouldBeLessThan(island.IndexOf("data-chart=\"convergence\"", StringComparison.Ordinal));
        island.IndexOf("data-chart=\"convergence\"", StringComparison.Ordinal)
            .ShouldBeLessThan(island.IndexOf("data-chart=\"spread\"", StringComparison.Ordinal));
        Regex.IsMatch(html, @"<style\b").ShouldBeFalse("the page holds a <style> element");

        // The square: the filled area, the dots, the dashed quarter circle, the frame; no text in a
        // plot (DEC-40); no caption at or below the dot limit; the y title of hit or miss.
        var square = Lab07Plot(island, "square");
        Tags(square, "path").ShouldContain(tag => tag.Contains("data-quarter-area"));
        Tags(square, "path").Single(tag => tag.Contains("data-quarter-circle")).ShouldContain("stroke-dasharray=\"8 5\"");
        Tags(square, "rect").ShouldContain(tag => tag.Contains("data-square-frame"));
        square.ShouldNotContain("data-raster");
        Tags(square, "text").ShouldBeEmpty();
        var squareChart = Lab07Chart(island, "square");
        Lab07Marked(squareChart, "data-square-caption").ShouldBeNull();
        squareChart.ShouldContain("aria-describedby=\"lab07-summary\"");
        var squareText = Text(squareChart);
        squareText.ShouldContain(">U₁<");
        squareText.ShouldContain(">U₂<");
        squareText.ShouldContain($"aria-label=\"{En.Lab07.StageChartLabel}\"");
        island.ShouldNotContain("data-caption=");
        island.ShouldNotContain("data-caption ");

        // The convergence chart: the band with its edges, the dashed line π labelled on its
        // backing, the trace in the highlight role at most SvgMaxPoints points (DEC-173).
        var convergence = Lab07Plot(island, "convergence");
        Tags(convergence, "polygon").ShouldContain(tag => tag.Contains("data-band"));
        Tags(convergence, "polyline").Count(tag => tag.Contains("data-band-edge")).ShouldBe(2);
        Tags(convergence, "polyline").Where(tag => tag.Contains("data-band-edge"))
            .ShouldAllBe(tag => Lab07PointCount(tag) <= Lab07ChartModel.SvgMaxPoints);
        Tags(convergence, "line").Single(tag => tag.Contains("data-pi")).ShouldContain("stroke-dasharray=\"8 5\"");
        var trace = Tags(convergence, "polyline").Single(tag => tag.Contains("data-trace"));
        trace.ShouldContain("stroke-highlight");
        Lab07PointCount(trace).ShouldBe(Lab07ChartModel.SvgPointIndices(model.TraceCount, Lab07ChartModel.SvgMaxPoints).Count);
        Lab07PointCount(trace).ShouldBeLessThanOrEqualTo(Lab07ChartModel.SvgMaxPoints);
        var convergenceChart = Lab07Chart(island, "convergence");
        Regex.Match(convergenceChart, """<span\b[^>]*\bdata-curve-label="pi"[^>]*>""").Value.ShouldContain("bg-surface/85");
        Lab07Marked(convergenceChart, "data-curve-label=\"pi\"").ShouldBe("π");
        var convergenceText = Text(convergenceChart);
        convergenceText.ShouldContain(">Convergence<");
        convergenceText.ShouldContain(">Points k (log)<");
        convergenceText.ShouldContain(">π̂<");

        // The spread chart: the bars, the dashed normal curve, the main run's triangle and the
        // counters only when replicates lie beyond the axis.
        var spread = Lab07Plot(island, "spread");
        Tags(spread, "rect").Count(tag => tag.Contains("data-bar")).ShouldBe(model.Bars.Count(bar => bar.Height > 0));
        Tags(spread, "rect").Count(tag => tag.Contains("data-bar")).ShouldBeGreaterThan(0);
        Tags(spread, "polyline").Single(tag => tag.Contains("data-spread-curve")).ShouldContain("stroke-dasharray=\"8 5\"");
        var spreadChart = Lab07Chart(island, "spread");
        spreadChart.ShouldContain("data-main-marker");
        Lab07Marked(spreadChart, "data-counter=\"below\"").ShouldBe(model.BelowLabel(En.Lab07));
        Lab07Marked(spreadChart, "data-counter=\"above\"").ShouldBe(model.AboveLabel(En.Lab07));
        Lab07Marked(spreadChart, "data-spread-caption").ShouldBe(PlainText(En.Lab07.SpreadCaption(20, 2000)));
        var spreadText = Text(spreadChart);
        spreadText.ShouldContain(">Spread of replicates<");
        spreadText.ShouldContain(">Density<");

        // The legend after all three charts, in three groups, the bars entry at R >= 2.
        island.IndexOf("<figcaption", StringComparison.Ordinal)
            .ShouldBeGreaterThan(island.IndexOf("data-chart=\"spread\"", StringComparison.Ordinal));
        Regex.Matches(island, """data-legend-group="(?<group>[^"]*)""").Select(match => match.Groups["group"].Value)
            .ShouldBe(["square", "convergence", "spread"]);
        text.ShouldContain(En.Lab07.LegendInside);
        text.ShouldContain(En.Lab07.LegendBand);
        text.ShouldContain(En.Lab07.LegendSpreadBars);
        text.ShouldContain(En.Lab07.LegendMainMarker);

        // The readouts and the phone strip: Points, then the estimate pair and the spread pair.
        Lab07Line(island, "points").ShouldBe(PlainText(En.Lab07.PointsProgress(2000, 2000)));
        Lab07Summary(island).ShouldBe(Text(En.Lab07.ChartSummary(snapshot, shown.Parameters)));
        text.IndexOf("π̂ | π", StringComparison.Ordinal).ShouldBeLessThan(text.IndexOf("Spread | √(v/k)", StringComparison.Ordinal));

        // The canvas the island renders once the module is loaded carries every word the module
        // draws (Canvas words): rendered here with a canvas id, as the live island does.
        var canvas = Regex.Match(await RenderLab07StageWithCanvas(), """<canvas\b[^>]*>""");
        canvas.Success.ShouldBeTrue("the stage renders no canvas with a canvas id");
        var attributes = Regex.Matches(Text(canvas.Value), """\b(?<name>data-[a-z-]+)="(?<value>[^"]*)""")
            .ToDictionary(match => match.Groups["name"].Value, match => match.Groups["value"].Value, StringComparer.Ordinal);
        attributes.ShouldBe(new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["data-axis-x"] = "U₁",
            ["data-axis-y-hit"] = "U₂",
            ["data-axis-y-mean"] = "Height √(1 − U₁²)",
            ["data-convergence-axis-x"] = "Points k (log)",
            ["data-convergence-axis-y"] = "π̂",
            ["data-spread-axis-x"] = "π̂",
            ["data-spread-axis-y"] = "Density",
            ["data-convergence-heading"] = "Convergence",
            ["data-spread-heading"] = "Spread of replicates",
            ["data-label-pi"] = "π",
            ["data-counter-below"] = "◂ {0} below",
            ["data-counter-above"] = "above {0} ▸",
            ["data-square-caption-hit"] = "First 20" + Nbsp + "000 of {0} points shown as dots; the rest as density.",
            ["data-square-caption-mean"] = "First 20" + Nbsp + "000 of {0} points shown.",
            ["data-spread-caption"] = "{0} replicates at {1} points each",
            ["data-spread-caption-one-point"] = "{0} replicates at {1} point each",
            ["data-no-points"] = "No points yet.",
            ["data-one-replicate"] = "One replicate: the spread needs at least 2.",
            ["data-caption"] = AboveLevelCaption,
            ["data-tag-updating"] = En.Lab.UpdatingTag,
        }, ignoreOrder: true);
        canvas.Value.ShouldContain($"aria-label=\"{En.Lab07.CanvasLabel}\"");
        canvas.Value.ShouldContain("aria-describedby=\"lab07-summary\"");
    }

    [Fact]
    public async Task Get_MonteCarlo_PrerendersDotsColouredByHit()
    {
        using var client = CreateClient();

        // 500 points of 2 replicates, all taken: every point a dot, each in its role by its hit flag.
        const string Query = "n=500&reps=2&t=500";
        var (response, html) = await GetMonteCarlo(client, "?" + Query);
        using var _ = response;
        var island = Lab07IslandHtml(html);
        var square = Lab07Plot(island, "square");

        var hitPath = Tags(square, "path").Single(tag => Regex.IsMatch(tag, @"\bdata-dots-hit\b"));
        var missPath = Tags(square, "path").Single(tag => Regex.IsMatch(tag, @"\bdata-dots-miss\b"));
        hitPath.ShouldContain("stroke-positive");
        missPath.ShouldContain("stroke-negative");
        foreach (var path in new[] { hitPath, missPath })
        {
            path.ShouldContain("stroke-linecap=\"round\"");
            path.ShouldContain("vector-effect=\"non-scaling-stroke\"");
        }

        Tags(square, "path").ShouldNotContain(tag => Regex.IsMatch(tag, @"\bdata-dots(?=[\s=>/])"));
        var hits = Lab07Dots(Lab07DotPath(square, "data-dots-hit"));
        var misses = Lab07Dots(Lab07DotPath(square, "data-dots-miss"));
        (hits.Count + misses.Count).ShouldBe(500);

        // The hit subpaths are the Hits readout's count, and every dot lies in its role's region.
        var (_, shown) = Lab07Prerendered(Query);
        hits.Count.ShouldBe(shown.Snapshot.Hits);
        Lab07Line(island, "hits").ShouldNotBeNull().ShouldEndWith(PlainText(En.Lab07.HitsLine(hits.Count, 500)));
        hits.ShouldAllBe(dot => dot.X >= 0 && dot.X <= 1000 && dot.Y >= 0 && dot.Y <= 1000);
        hits.ShouldAllBe(dot => Math.Pow(dot.X / 1000.0, 2) + Math.Pow(1 - (dot.Y / 1000.0), 2) <= 1.003);
        misses.ShouldAllBe(dot => Math.Pow(dot.X / 1000.0, 2) + Math.Pow(1 - (dot.Y / 1000.0), 2) >= 0.997);

        // The dots sit under one transform onto the square, at whole thousandths of its side.
        Regex.IsMatch(square, """<g transform="matrix\(0\.4 0 0 0\.4 0 0\)">\s*<path\b[^>]*\bdata-dots-hit""")
            .ShouldBeTrue("the dots are not under the square's transform");
    }

    [Fact]
    public async Task Get_MonteCarlo_PastDotLimit_CaptionRowsCarryReachableCaptionSizers()
    {
        using var client = CreateClient();

        // Each caption row holds invisible, aria-hidden sizers of every caption the run can reach,
        // at its final values, in one cell with the live caption (DEC-55, spec Q-026), so the row
        // never changes height during playback; from md: the convergence row carries the spread's.
        var (response, html) = await GetMonteCarlo(client, "?" + Lab07PastDotLimitQuery);
        using var _ = response;
        var island = Lab07IslandHtml(html);
        var (session, shown) = Lab07Prerendered(Lab07PastDotLimitQuery);
        var model = Lab07ChartModel.From(shown.Snapshot, shown.Parameters, session.Computation);

        static List<string> Sizers(string chart) =>
            Regex.Matches(chart, """<span\b(?<attrs>[^>]*\bdata-(?:square|spread)-sizer\b[^>]*)>(?<text>.*?)</span>""", RegexOptions.Singleline)
                .Select(match =>
                {
                    match.Groups["attrs"].Value.ShouldContain("invisible col-start-1 row-start-1");
                    return PlainText(match.Groups["text"].Value);
                })
                .ToList();

        var square = Lab07Chart(island, "square");
        Sizers(square).ShouldBe([PlainText(En.Lab07.SquareCaption(model.Points, model.Estimator))]);
        Regex.IsMatch(square, """<span\b[^>]*\bdata-square-sizer\b[^>]*\baria-hidden="true(?=")""").ShouldBeTrue("a square sizer is not aria-hidden");
        Regex.IsMatch(square, """<span\b[^>]*\bdata-square-caption\b[^>]*\bclass="col-start-1 row-start-1(?=")""").ShouldBeTrue("the square caption is not in the sizers' cell");

        string[] spread = model.Replicates == 1
            ? [En.Lab07.NoPointsYet, En.Lab07.OneReplicate]
            : [En.Lab07.NoPointsYet, En.Lab07.SpreadCaption(model.Replicates, 1), En.Lab07.SpreadCaption(model.Replicates, model.Points)];
        Sizers(Lab07Chart(island, "spread")).ShouldBe(spread.Select(PlainText).ToList());
        var convergence = Lab07Chart(island, "convergence");
        Sizers(convergence).ShouldBe(spread.Select(PlainText).ToList());
        convergence.ShouldContain("data-convergence-captions class=\"col-span-3 col-start-1 row-start-2 mb-1 grid min-h-5 text-caption text-text-muted\" aria-hidden=\"true\"");
        island.ShouldNotContain("min-h-10");
    }

    [Fact]
    public async Task Get_MonteCarlo_PastDotLimit_PrerendersRasterAsCells()
    {
        using var client = CreateClient();

        // 40 000 points of the main run alone, all taken: past the dot limit, at or below the level.
        (40_000 * 1).ShouldBeLessThanOrEqualTo(Lab07.WorkWarningLevel);
        var (response, html) = await GetMonteCarlo(client, "?" + Lab07PastDotLimitQuery);
        using var _ = response;
        var island = Lab07IslandHtml(html);
        var square = Lab07Plot(island, "square");

        // Exactly the first 2 000 dots in the stand-in.
        (Lab07Dots(Lab07DotPath(square, "data-dots-hit")).Count + Lab07Dots(Lab07DotPath(square, "data-dots-miss")).Count)
            .ShouldBe(Lab07ChartModel.SvgMaxDots);

        // The raster: unit cells under one transform, one group per role with crisp edges, at most
        // 25 x 25 of them, whole coordinates 0..24, opacities in hundredths at most 0.5.
        var cells = Tags(square, "rect").Where(tag => tag.Contains("width=\"1\" height=\"1\"")).ToList();
        cells.Count.ShouldBeGreaterThan(0);
        cells.Count.ShouldBeLessThanOrEqualTo(625);
        Regex.IsMatch(square, """<g data-raster transform="matrix\(16 0 0 16 0 0\)">""").ShouldBeTrue("the raster is not under its transform");
        Tags(square, "g").Where(tag => tag.Contains("data-raster-role=")).ShouldAllBe(tag => tag.Contains("shape-rendering=\"crispEdges\""));
        Tags(square, "g").ShouldContain(tag => tag.Contains("data-raster-role=\"positive\"") && tag.Contains("fill-positive"));
        foreach (var cell in cells)
        {
            var x = int.Parse(Regex.Match(cell, @"\bx=""(\d+)""").Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
            var y = int.Parse(Regex.Match(cell, @"\by=""(\d+)""").Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
            x.ShouldBeInRange(0, 24);
            y.ShouldBeInRange(0, 24);
            var opacity = double.Parse(Regex.Match(cell, @"\bfill-opacity=""([0-9.]+)""").Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
            opacity.ShouldBeInRange(0.01, 0.5);
            (Math.Round(opacity, 2) == opacity).ShouldBeTrue();
        }

        // The caption names the shown and k (DS-14).
        Lab07Marked(Lab07Chart(island, "square"), "data-square-caption")
            .ShouldBe(PlainText(En.Lab07.SquareCaption(40_000, Lab07Estimator.HitOrMiss)));
    }

    [Fact]
    public async Task Get_MonteCarlo_PastDotLimit_StandInSvgIsAtMost512KB()
    {
        using var client = CreateClient();

        var (response, html) = await GetMonteCarlo(client, "?" + Lab07PastDotLimitQuery);
        using var _ = response;
        var island = Lab07IslandHtml(html);

        // The square, convergence and spread SVGs together within the budget (DEC-172), the trace
        // thinned to at most SvgMaxPoints points (DEC-173).
        System.Text.Encoding.UTF8.GetByteCount(Lab07Plots(island)).ShouldBeLessThanOrEqualTo(512 * 1024);
        var trace = Tags(Lab07Plot(island, "convergence"), "polyline").Single(tag => tag.Contains("data-trace"));
        Lab07PointCount(trace).ShouldBeLessThanOrEqualTo(Lab07ChartModel.SvgMaxPoints);
        Lab07PointCount(trace).ShouldBeGreaterThan(1);
    }

    [Fact]
    public async Task Get_MonteCarlo_PastDotLimit_CaptionsWrapAndPhoneSquareIsFullWidth()
    {
        using var client = CreateClient();

        var (response, html) = await GetMonteCarlo(client, "?" + Lab07PastDotLimitQuery);
        using var _ = response;
        var island = Lab07IslandHtml(html);

        // The square's and the spread's captions wrap in a row from the chart's left edge across
        // its full width, its height reserved by the reachable captions' sizers (review UI-1, spec
        // Q-026): no nowrap, no
        // absolute position.
        foreach (var (chart, row, caption) in new[]
                 {
                     ("square", "data-square-captions", "data-square-caption"),
                     ("spread", "data-spread-captions", "data-spread-caption"),
                 })
        {
            var markup = Lab07Chart(island, chart);
            var rowTag = Tags(markup, "div").Single(tag => tag.Contains(row));
            rowTag.ShouldContain("col-span-3 col-start-1");
            rowTag.ShouldContain("grid min-h-5");
            rowTag.ShouldNotContain("relative");
            var captionTag = Tags(markup, "span").Single(tag => Regex.IsMatch(tag, $"""\b{caption}(?=[\s>])"""));
            captionTag.ShouldNotContain("whitespace-nowrap");
            captionTag.ShouldNotContain("absolute");
            Lab07Marked(markup, caption).ShouldNotBeNullOrEmpty();
        }

        // Narrow the square's plot is the column's full width - as wide as the convergence plot
        // under it, on the same y label column -, wide half of it (review UI-3).
        var square = Lab07Chart(island, "square");
        Tags(square, "div").Single(tag => tag.Contains("data-square-plot")).ShouldContain("w-full md:w-1/2");
        Tags(square, "div").ShouldContain(tag => tag.Contains("w-(--quant-ylabels)") && tag.Contains("md:w-[1ch]"));
        var squareChars = Regex.Match(square, @"--quant-ylabels:(\d+)ch").Groups[1].Value;
        var convergenceChars = Regex.Match(Lab07Chart(island, "convergence"), @"--quant-ylabels:(\d+)ch").Groups[1].Value;
        squareChars.ShouldNotBeEmpty();
        squareChars.ShouldBe(convergenceChars);
    }

    [Fact]
    public async Task Get_MonteCarlo_MeanValue_PrerendersDotsOnTheCurve()
    {
        using var client = CreateClient();

        var (response, html) = await GetMonteCarlo(client, "?est=mean&n=1000&reps=2&t=1000");
        using var _ = response;
        var island = Lab07IslandHtml(html);
        var square = Lab07Plot(island, "square");

        // One path in the empirical role, every dot on the curve √(1 − x²): y within 1 of
        // round(1000 (1 − √(1 − u²))) for some u that rounds to x (x is u1 rounded to a thousandth,
        // and near x = 1000 the curve is steep enough that x's rounding alone moves y by more).
        Lab07DotPath(square, "data-dots-hit").ShouldBeNull();
        Lab07DotPath(square, "data-dots-miss").ShouldBeNull();
        Tags(square, "path").Single(tag => Regex.IsMatch(tag, @"\bdata-dots(?=[\s=>/])")).ShouldContain("stroke-empirical");
        var dots = Lab07Dots(Lab07DotPath(square, "data-dots"));
        dots.Count.ShouldBe(1000);
        static double CurveY(double u) => 1000 * (1 - Math.Sqrt(1 - Math.Min(1, u * u)));
        foreach (var (x, y) in dots)
        {
            var low = (int)Math.Round(CurveY(Math.Max(0, (x - 0.5) / 1000)), MidpointRounding.AwayFromZero);
            var high = (int)Math.Round(CurveY(Math.Min(1, (x + 0.5) / 1000)), MidpointRounding.AwayFromZero);
            y.ShouldBeInRange(low - 1, high + 1, $"the dot ({x}, {y}) is off the curve");
        }

        // The y title of mean value; no hits row; no raster.
        Text(Lab07Chart(island, "square")).ShouldContain(">Height √(1 − U₁²)<");
        Lab07Line(island, "hits").ShouldBeNull();
        island.ShouldNotContain("data-readout=\"hits\"");
        square.ShouldNotContain("data-raster");
    }

    [Fact]
    public async Task Get_MonteCarlo_DefaultQuery_HasNoWorkWarning()
    {
        using var client = CreateClient();

        var (response, html) = await GetMonteCarlo(client);
        using var _ = response;
        var island = Lab07IslandHtml(html);

        island.ShouldNotContain("data-work-warning");
        Text(island).ShouldNotContain("N × R =");
        island.ShouldNotContain("data-caption");
    }

    [Fact]
    public async Task Get_MonteCarlo_ReplicatesHint_DescribesBothInputs()
    {
        using var client = CreateClient();

        var (response, html) = await GetMonteCarlo(client);
        using var _ = response;
        var island = Lab07IslandHtml(html);

        // The hint line carries the id both Replicates R inputs are described by (UX-2).
        Tags(island, "p").Single(tag => tag.Contains("data-replicates-hint")).ShouldContain("id=\"lab07-reps-hint\"");
        var range = Tags(island, "input").Single(tag => tag.Contains("id=\"lab07-reps-range\""));
        range.ShouldContain("aria-describedby=\"lab07-reps-hint\"");
        var field = Tags(island, "input").Single(tag => tag.Contains("id=\"lab07-reps-field\""));
        field.ShouldContain("aria-describedby=\"lab07-reps-allowed lab07-reps-hint\"");

        // Points N names no hint: its inputs are described as before.
        Tags(island, "input").Single(tag => tag.Contains("id=\"lab07-n-range\"")).ShouldNotContain("aria-describedby=");
        Tags(island, "input").Single(tag => tag.Contains("id=\"lab07-n-field\""))
            .ShouldContain("aria-describedby=\"lab07-n-allowed\"");

        // Another lab's sliders are unchanged: LAB06's describe only their allowed range.
        var (lab06Response, lab06Html) = await GetRandomWalks(client);
        using var __ = lab06Response;
        var lab06 = Lab06IslandHtml(lab06Html);
        Tags(lab06, "input").Single(tag => tag.Contains("id=\"lab06-steps-field\""))
            .ShouldContain("aria-describedby=\"lab06-steps-allowed\"");
        Tags(lab06, "input").Single(tag => tag.Contains("id=\"lab06-steps-range\"")).ShouldNotContain("aria-describedby=");
    }

    // R = 5 (the default) with N just above Lab07.WorkWarningLevel / R, built from the level, never
    // a literal (spec Q-024, Domain): nothing is computed in advance (DEC-54).
    private const int Lab07AboveLevelReplicates = 5;

    private static int Lab07AboveLevelPoints => (Lab07.WorkWarningLevel / Lab07AboveLevelReplicates) + 1;

    private static string Lab07AboveLevelQuery => $"?n={Lab07AboveLevelPoints}&reps={Lab07AboveLevelReplicates}";

    [Fact]
    public async Task Get_MonteCarlo_AboveWarningLevel_PrerendersWorkWarning()
    {
        using var client = CreateClient();

        var (response, html) = await GetMonteCarlo(client, Lab07AboveLevelQuery);
        using var _ = response;
        var island = Lab07IslandHtml(html);

        // Under the Replicates control, muted, not announced (DEC-49).
        var total = (long)Lab07AboveLevelPoints * Lab07AboveLevelReplicates;
        total.ShouldBeGreaterThan(Lab07.WorkWarningLevel);
        total.ShouldBeLessThanOrEqualTo(Lab07.WorkLimit);
        var warning = Regex.Match(island, """<p\b[^>]*\bdata-work-warning[^>]*>(?<text>[^<]*)</p>""");
        warning.Success.ShouldBeTrue("the work-warning line is not in the prerender");
        Text(warning.Groups["text"].Value).ShouldBe($"N × R = {NumberFormat.Prose.WorkTotal(total)} points");
        warning.Value.ShouldContain("text-text-muted");
        warning.Value.ShouldNotContain("aria-live");
        warning.Index.ShouldBeGreaterThan(island.IndexOf("data-lab-param=\"reps\"", StringComparison.Ordinal));
        warning.Index.ShouldBeLessThan(island.IndexOf("data-preset=", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Get_MonteCarlo_AboveWarningLevel_PrerendersNoDataWithCaptionAndTheoryReadouts()
    {
        using var client = CreateClient();

        var (response, html) = await GetMonteCarlo(client, Lab07AboveLevelQuery + "&t=100");
        using var _ = response;
        var island = Lab07IslandHtml(html);

        // The square: the frame and the quarter circle, no dots or raster, and the caption in it
        // only (DEC-54, rule 3).
        var square = Lab07Plot(island, "square");
        Tags(square, "path").ShouldContain(tag => tag.Contains("data-quarter-circle"));
        square.ShouldNotContain("data-dots");
        square.ShouldNotContain("data-raster");
        var chart = Lab07Chart(island, "square");
        var caption = Regex.Match(chart, """<p\b[^>]*\bdata-caption[^>]*>(?<text>[^<]*)</p>""");
        caption.Success.ShouldBeTrue("the square has no caption");
        Text(caption.Groups["text"].Value).ShouldBe(AboveLevelCaption);
        Regex.Matches(island, @"\bdata-caption\b").Count.ShouldBe(1);
        Lab07Marked(chart, "data-square-caption").ShouldBeNull();

        // The convergence chart: the line π and the band, no trace; the spread chart: the normal
        // curve at the progress, no bars, marker, counters or caption.
        var convergence = Lab07Plot(island, "convergence");
        Tags(convergence, "polygon").ShouldContain(tag => tag.Contains("data-band"));
        Tags(convergence, "line").ShouldContain(tag => tag.Contains("data-pi"));
        convergence.ShouldNotContain("data-trace");
        var spread = Lab07Plot(island, "spread");
        spread.ShouldNotContain("data-bar");
        spread.ShouldContain("data-spread-curve");
        var spreadChart = Lab07Chart(island, "spread");
        spreadChart.ShouldNotContain("data-main-marker");
        spreadChart.ShouldNotContain("data-counter");
        Lab07Marked(spreadChart, "data-spread-caption").ShouldBeNull();

        // Points k / N and the theory values shown; the empirical readouts "—" with the reason.
        var parameters = Lab07Parameters.From(Lab07.Definition.Defaults()) with
        {
            Points = Lab07AboveLevelPoints,
            Replicates = Lab07AboveLevelReplicates,
        };
        var theory = Lab07Theory.For(parameters);
        Lab07Line(island, "points").ShouldBe(PlainText(En.Lab07.PointsProgress(100, Lab07AboveLevelPoints)));
        Lab07Readout(island, "pi").ShouldBe(NumberFormat.Real(Math.PI));
        Lab07Readout(island, "standarderror").ShouldBe(NumberFormat.Real(theory.StandardErrorAt(100).Value));
        Lab07Readout(island, "spreadtheory").ShouldBe(NumberFormat.Real(theory.StandardErrorAt(100).Value));
        foreach (var readout in new[] { "estimate", "error", "spread" })
        {
            var value = Lab07Readout(island, readout);
            value.ShouldContain("—");
            value.ShouldContain(En.Lab.AboveLevelReason);
        }

        var hits = Lab07Line(island, "hits").ShouldNotBeNull();
        hits.ShouldContain("—");
        hits.ShouldContain(En.Lab.AboveLevelReason);

        // The summary is the above-level sentence with the progress the Points readout shows.
        Lab07Summary(island).ShouldBe(Text(En.Lab07.AboveLevelSummary(100, parameters)));
    }

    [Fact]
    public async Task Get_MonteCarlo_CarriesNonceNoindexAndNoSetCookie()
    {
        using var client = CreateClient();

        var (response, html) = await GetMonteCarlo(client, "?est=mean&n=200&reps=10&t=50");
        using var _ = response;

        BootScriptNonce(html).ShouldBe(NonceFromHeader(response));
        Regex.IsMatch(html, """<meta\s+name="robots"\s+content="noindex"\s*/?>""")
            .ShouldBeTrue("the robots noindex meta is not in the page");
        response.Headers.Contains("Set-Cookie").ShouldBeFalse();
        ShouldBePrivateAndNoCache(response);
    }

    [Fact]
    public async Task Get_Lab07_AxisLabelsCarryStageBands()
    {
        using var client = CreateClient();

        // A state whose spread labels flip above 48rem: an end label close to a regular tick.
        var (response, html) = await GetMonteCarlo(client, "?n=2000&reps=2&t=500");
        using var _ = response;

        StageOnlyBandClass.IsMatch(Lab07IslandHtml(html)).ShouldBeTrue("no LAB07 tick label thins above 48rem");
    }

    [Fact]
    public async Task Get_Lab07_ConvergenceBand_ClippedToExactPlot()
    {
        using var client = CreateClient();

        var (response, html) = await GetMonteCarlo(client, "?n=2000&reps=20&t=2000");
        using var _ = response;
        var convergence = Lab07Plot(Lab07IslandHtml(html), "convergence");

        // The band has its own clip, the exact plot (spec Q-045, L7a): where it passes 0 or 4 its
        // fill ends at the plot edge, no edge stroke outside it; the trace and pi keep the inflated clip.
        Regex.IsMatch(convergence, """<clipPath id="lab07-clip-convergence-band">\s*<rect x="0" y="0" width="800" height="400"\s*/?>""")
            .ShouldBeTrue("the band's clip is not the exact plot");
        var band = Regex.Match(convergence, """<g clip-path="url\(#lab07-clip-convergence-band\)">(?<content>.*?)</g>""", RegexOptions.Singleline);
        band.Success.ShouldBeTrue("the band is not inside its own clip");
        Tags(band.Groups["content"].Value, "polygon").ShouldHaveSingleItem().ShouldContain("data-band");
        Tags(band.Groups["content"].Value, "polyline").Count(tag => tag.Contains("data-band-edge")).ShouldBe(2);
        var data = Regex.Match(convergence, """<g clip-path="url\(#lab07-clip-convergence\)">(?<content>.*?)</g>""", RegexOptions.Singleline);
        data.Success.ShouldBeTrue("the data have no inflated clip");
        data.Groups["content"].Value.ShouldContain("data-trace");
        data.Groups["content"].Value.ShouldNotContain("data-band");
    }

    // Lab07Stage rendered as the live island renders it once the stage module is loaded: with a
    // canvas id, so the canvas and its data attributes are in the HTML.
    private static async Task<string> RenderLab07StageWithCanvas()
    {
        var services = new ServiceCollection().AddLogging().BuildServiceProvider();
        await using var _ = services;
        await using var renderer = new HtmlRenderer(services, services.GetRequiredService<ILoggerFactory>());
        var model = Lab07ChartModel.NotComputed(Lab07Parameters.From(Lab07.Definition.Defaults()), 0, caption: false);
        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var output = await RenderInIsland<Lab07Stage>(renderer, new Dictionary<string, object?>
            {
                [nameof(Lab07Stage.Model)] = model,
                [nameof(Lab07Stage.CanvasId)] = "lab07-stage-canvas",
            });
            return output.ToHtmlString();
        });
    }
}
