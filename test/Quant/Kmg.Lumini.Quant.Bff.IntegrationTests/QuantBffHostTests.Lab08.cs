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

// The LAB08 page (spec Q-029, task 5): static SSR around a prerendered WebAssembly island whose
// second root is the paper header, the paths chart over the distribution of Sₜ and, with the
// increments on, the shocks and the moments of W as inline SVG. The route is also covered by
// Get_EveryComponentRoute_SetsOnlyAllowListedCookies (QuantBffHostTests.cs). Sizes stay small
// (K <= 100, M <= 50; the DS-14 case M = 250 with K <= 20) or the defaults and the DEC-227 gates;
// the above-level cases compute nothing.
public partial class QuantBffHostTests
{
    private const string BachelierPath = "/labs/bachelier-and-brownian-motion";

    private const string Lab08LabTypeName = "Kmg.Lumini.Quant.Web.Labs.Lab08Lab";

    // try-gbm-diverges (DEC-212) run to its end: the twins drawn, the widest prices.
    private const string Lab08GbmDivergesQuery = "gbm=on&s0=40&sigma=20&nu=0&horizon=5&steps=250&paths=400&t=250";

    private async Task<(HttpResponseMessage Response, string Html)> GetBachelier(HttpClient client, string query = "")
    {
        var response = await client.GetAsync(BachelierPath + query, Cancellation);
        var html = await response.Content.ReadAsStringAsync(Cancellation);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (response, html);
    }

    // The start marker of the Lab08Lab island.
    private static Match Lab08IslandStart(string html) =>
        ComponentMarker.Matches(html)
            .Where(match => JsonDocument.Parse(match.Groups["json"].Value).RootElement
                .TryGetProperty("typeName", out var typeName) && typeName.GetString() == Lab08LabTypeName)
            .ToList()
            .ShouldHaveSingleItem("the page holds not exactly one Lab08Lab island marker");

    private static JsonElement Lab08IslandMarker(string html) =>
        JsonDocument.Parse(Lab08IslandStart(html).Groups["json"].Value).RootElement;

    // The island's prerendered HTML, between its start marker and the end marker of its prerender id.
    private static string Lab08IslandHtml(string html)
    {
        var start = Lab08IslandStart(html);
        var prerenderId = Lab08IslandMarker(html).GetProperty("prerenderId").GetString();
        prerenderId.ShouldNotBeNullOrEmpty();
        var end = html.IndexOf($"<!--Blazor:{{\"prerenderId\":\"{prerenderId}\"}}-->", start.Index + start.Length, StringComparison.Ordinal);
        end.ShouldBeGreaterThan(start.Index, "the island's end marker is not in the page");
        return html[(start.Index + start.Length)..end];
    }

    // The full-form wrapper of a LAB08 chart (data-chart="paths", "distribution", "increments" or
    // "moments"): its text and its plot, up to the next chart or the legend.
    private static string Lab08Chart(string island, string chart)
    {
        var start = Regex.Match(island, $"""<div\b[^>]*\bdata-chart="{chart}"[^>]*>""");
        start.Success.ShouldBeTrue($"the {chart} chart is not in the island");
        var next = island.IndexOf("data-chart=", start.Index + start.Length, StringComparison.Ordinal);
        var end = next < 0 ? island.IndexOf("<figcaption", start.Index, StringComparison.Ordinal) : next;
        end.ShouldBeGreaterThan(start.Index);
        return island[start.Index..end];
    }

    // The plot SVG of a LAB08 chart: 800 x 400, or 800 x 200 for the distribution.
    private static string Lab08Plot(string island, string chart)
    {
        var height = chart == "distribution" ? "200" : "400";
        var plot = Regex.Match(Lab08Chart(island, chart), $"""<svg\b[^>]*\bviewBox="0 0 800 {height}"[^>]*>.*?</svg>""", RegexOptions.Singleline);
        plot.Success.ShouldBeTrue($"the {chart} chart's plot is not in the island");
        return plot.Value;
    }

    // The stage figure: every chart, the SVG stand-in and the legend.
    private static string Lab08StageFigure(string island)
    {
        var start = Regex.Match(island, """<figure\b[^>]*\bdata-lab-stage[^>]*>""");
        start.Success.ShouldBeTrue("the stage is not in the island");
        var end = island.IndexOf("</figure>", start.Index, StringComparison.Ordinal);
        end.ShouldBeGreaterThan(start.Index);
        return island[start.Index..(end + "</figure>".Length)];
    }

    // The text of a readout's large value in the table (data-readout="meanprice" and so on), its
    // unit included, up to the end of its cell or its second line.
    private static string Lab08Value(string island, string readout)
    {
        var value = Regex.Match(
            island,
            $"""<span\b[^>]*\bdata-readout="{readout}"[^>]*>(?<content>.*?)</span>\s*(?=</td>|<span\b[^>]*\bdata-readout-counts)""",
            RegexOptions.Singleline);
        value.Success.ShouldBeTrue($"the readout '{readout}' is not in the island");
        return PlainText(value.Groups["content"].Value);
    }

    // The Time readout, "t / T years", and its second line, "step k of K".
    private static (string Time, string Step) Lab08Time(string island)
    {
        var time = Regex.Match(island, """<span\b[^>]*\bdata-readout="time"[^>]*>(?<content>.*?)</span>""", RegexOptions.Singleline);
        time.Success.ShouldBeTrue("the Time readout is not in the island");
        var step = Regex.Match(island, """<span\b[^>]*\bdata-readout-step[^>]*>(?<content>.*?)</span>""", RegexOptions.Singleline);
        step.Success.ShouldBeTrue("the Time readout's step line is not in the island");
        return (PlainText(time.Groups["content"].Value), PlainText(step.Groups["content"].Value));
    }

    // The share's second line, "{n} / {M} paths below 0"; null when it is not shown.
    private static string? Lab08Counts(string island)
    {
        var value = Regex.Match(island, """<span\b[^>]*\bdata-readout-counts="paths"[^>]*>(?<content>.*?)</span>\s*</td>""", RegexOptions.Singleline);
        return value.Success ? PlainText(value.Groups["content"].Value) : null;
    }

    // The summary sentence the charts are described by (A11Y-04).
    private static string Lab08Summary(string island)
    {
        var summary = Regex.Match(island, """<p\b[^>]*\bid="lab08-summary"[^>]*>(?<text>.*?)</p>""", RegexOptions.Singleline);
        summary.Success.ShouldBeTrue("the summary is not in the island");
        return Text(summary.Groups["text"].Value).Trim();
    }

    // The text of a span marked with a data attribute (data-paths-caption, data-counter="below" ...).
    private static string? Lab08Marked(string html, string attribute)
    {
        var match = Regex.Match(html, $"""<span\b[^>]*\b{attribute}(?=[\s>])[^>]*>(?<content>.*?)</span>""", RegexOptions.Singleline);
        return match.Success ? PlainText(match.Groups["content"].Value) : null;
    }

    // The paper header: its root element's opening tag and its content up to its matching end
    // (the nested divs balanced).
    private static (Match Root, string Content) Lab08Paper(string island)
    {
        var root = Regex.Match(island, """<div\b[^>]*\bdata-lab-paper\b[^>]*>""");
        root.Success.ShouldBeTrue("the paper header is not in the island");
        var depth = 1;
        foreach (Match tag in Regex.Matches(island[(root.Index + root.Length)..], """<div\b[^>]*>|</div>"""))
        {
            depth += tag.Value.StartsWith("</", StringComparison.Ordinal) ? -1 : 1;
            if (depth == 0)
            {
                return (root, island.Substring(root.Index + root.Length, tag.Index));
            }
        }

        throw new ShouldAssertException("the paper header has no end");
    }

    // The paper header's single <details> (spec Q-072, rule 1; DEC-596), at every width: its
    // opening tag and its content.
    private static (string Tag, string Content) PaperDetails(string paper)
    {
        Tags(paper, "details").ShouldHaveSingleItem("the paper header is not one <details>");
        var match = Regex.Match(paper, """(?<tag><details\b[^>]*>)(?<content>.*?)</details>""", RegexOptions.Singleline);
        match.Success.ShouldBeTrue("the paper header has no <details>");
        return (match.Groups["tag"].Value, match.Groups["content"].Value);
    }

    // The text of each essay paragraph (data-paper-note) in some HTML, in order.
    private static List<string> Lab08PaperNotes(string html) =>
        Regex.Matches(html, """<p\b[^>]*\bdata-paper-note\b[^>]*>(?<text>.*?)</p>""", RegexOptions.Singleline)
            .Select(match => PlainText(match.Groups["text"].Value))
            .ToList();

    // The points of a polyline.
    private static int Lab08PointCount(string polyline) =>
        Regex.Match(polyline, @"\bpoints=""(?<p>[^""]*)""").Groups["p"].Value
            .Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;

    // The model the prerender draws for a query at or below the level (the session filled it).
    private static (Lab08Session Session, Lab08Result Shown, Lab08ChartModel Model) Lab08Prerendered(string query)
    {
        var session = Lab08Session.Open(En, query);
        var shown = session.Shown.ShouldNotBeNull();
        return (session, shown, Lab08ChartModel.From(shown.Snapshot, shown.Parameters, session.Computation));
    }

    [Fact]
    public async Task Get_Lab08_RendersTitlePaperExplanationAndFormulasOnTheServer()
    {
        using var client = CreateClient();

        var (response, html) = await GetBachelier(client);
        using var _ = response;
        var text = Text(html);

        text.ShouldContain("<title>Bachelier and Brownian motion - Quant</title>");
        Regex.IsMatch(text, """<meta\s+name="description"\s+content="Watch prices follow Brownian motion as Bachelier modelled them in 1900: see the spread grow like the square root of time, prices fall below zero, and a geometric model part ways with the arithmetic one\."\s*/?>""")
            .ShouldBeTrue("the meta description is not in the page");
        Regex.IsMatch(html, @"<h1\b[^>]*>Bachelier and Brownian motion</h1>").ShouldBeTrue("the static h1 is not in the page");

        // Caveats are static, after the island.
        var island = Lab08IslandHtml(html);
        var after = Text(html[(html.IndexOf(island, StringComparison.Ordinal) + island.Length)..]);
        after.ShouldContain("Caveats");
        foreach (var caveat in En.Lab08.Caveats)
        {
            after.ShouldContain(caveat);
        }

        // The paper section in the island's prerender (DEC-216; spec Q-072, DEC-596): the summary,
        // every paragraph of the essay, the citation line.
        var (_, paper) = Lab08Paper(island);
        var year = Regex.Match(paper, """<summary\b[^>]*>(?<year>.*?)</summary>""", RegexOptions.Singleline);
        year.Success.ShouldBeTrue("the paper section has no summary");
        PlainText(year.Groups["year"].Value).ShouldBe("1900 · About the paper");
        foreach (var paragraph in En.Lab08.PaperParagraphs)
        {
            PlainText(paper).ShouldContain(PlainText(paragraph));
        }

        PlainText(paper).ShouldContain(
            "L. Bachelier, \"Théorie de la spéculation\", Annales scientifiques de l'École Normale Supérieure, 1900. (in French)");

        // What you see, Theory and Try this are in the island's prerender, in reading order.
        var islandText = Text(island);
        islandText.ShouldContain(En.Lab08.WhatYouSee);
        var whatYouSee = island.IndexOf("id=\"lab08-whatyousee-heading\"", StringComparison.Ordinal);
        var theory = island.IndexOf("id=\"lab08-theory-heading\"", StringComparison.Ordinal);
        var tryThis = island.IndexOf("id=\"lab08-trythis-heading\"", StringComparison.Ordinal);
        whatYouSee.ShouldBeGreaterThan(island.IndexOf("aria-label=\"Playback\"", StringComparison.Ordinal));
        theory.ShouldBeGreaterThan(whatYouSee);
        tryThis.ShouldBeGreaterThan(theory);
        islandText.ShouldContain("One path is not a distribution");
        islandText.ShouldContain("Long and wild: the models part");

        // Theory: the lead, the formulas as MathML, then the paragraphs (LAB08-1, scaling, GBM).
        islandText.ShouldContain(En.Lab08.TheoryLead);
        islandText.ShouldContain(En.Lab08.TheoryNegativePrices);
        islandText.ShouldContain(En.Lab08.TheoryScaling);
        islandText.ShouldContain(En.Lab08.TheoryGbm);
        Regex.Matches(island, """<math xmlns="http://www.w3.org/1998/Math/MathML" display="(block|inline)">""").Count
            .ShouldBe(En.Formulas.Lab08Theory.Count, "the formulas are not MathML in the server's HTML");
        En.Formulas.Lab08Theory.Count.ShouldBe(7);
        foreach (var formula in En.Formulas.Lab08Theory)
        {
            island.ShouldContain(formula.Value);
        }
    }

    [Fact]
    public async Task Get_Lab08_PaperCitationIsPlainTextWithoutScript()
    {
        using var client = CreateClient();

        var (response, html) = await GetBachelier(client);
        using var _ = response;
        var island = Lab08IslandHtml(html);
        var (_, paper) = Lab08Paper(island);

        // One citation line in the <details> (spec Q-072, DEC-596), plain text (spec Q-048, P2;
        // DEC-418): "{citation} (in French)", no lead, no link and no address.
        var details = PaperDetails(paper).Content;
        var line = Regex.Match(details, """<p\b[^>]*\bdata-paper-link\b[^>]*>(?<content>.*?)</p>""", RegexOptions.Singleline);
        line.Success.ShouldBeTrue("the paper has no citation line");
        PlainText(line.Groups["content"].Value)
            .ShouldBe($"{PlainText(AboutText.References[0])} ({En.Lab08.PaperLanguage})");
        Tags(details, "a").ShouldBeEmpty();

        paper.ShouldNotContain("href", Case.Insensitive);
        paper.ShouldNotContain("doi", Case.Insensitive);

        // No embed and no script anywhere in the section; the page loads no third-party script.
        foreach (var element in new[] { "script", "iframe", "embed", "object", "img" })
        {
            Tags(paper, element).ShouldBeEmpty($"the paper section holds a <{element}>");
        }

        Tags(html, "script").ShouldNotContain(tag => tag.Contains("doi.org") || tag.Contains("numdam"));
        Tags(html, "a").ShouldNotContain(tag => tag.Contains("doi.org") || tag.Contains("numdam"));
    }

    [Fact]
    public async Task Get_Lab08_PaperHeaderFollowsShareInTheIsland()
    {
        using var client = CreateClient();

        // An invalid link, so the notices area is rendered too.
        var (response, html) = await GetBachelier(client, "?sigma=0");
        using var _ = response;
        var island = Lab08IslandHtml(html);

        // Share is the island's first root, the paper header its second: no other grid item lies
        // between them; the notices and the stage follow (WCAG 1.3.2).
        var share = island.IndexOf("quant-lab-share", StringComparison.Ordinal);
        var (root, _) = Lab08Paper(island);
        share.ShouldBeGreaterThanOrEqualTo(0);
        root.Index.ShouldBeGreaterThan(share);
        Regex.Matches(island[share..root.Index], @"\[grid-area:").Count.ShouldBe(1, "a grid item stands between Share and the paper header");
        island.IndexOf("data-notice=", StringComparison.Ordinal).ShouldBeGreaterThan(root.Index);
        island.IndexOf("data-lab-stage", StringComparison.Ordinal).ShouldBeGreaterThan(island.IndexOf("data-notice=", StringComparison.Ordinal));

        // The static h1 and the no-script notice precede the island in the DOM.
        var islandAt = html.IndexOf(island, StringComparison.Ordinal);
        html.IndexOf("<h1", StringComparison.Ordinal).ShouldBeLessThan(islandAt);
        html.IndexOf("<noscript", StringComparison.Ordinal).ShouldBeLessThan(islandAt);
    }

    [Fact]
    public async Task Get_Lab08_PaperRootCarriesGridAreaPaper()
    {
        using var client = CreateClient();

        var (response, html) = await GetBachelier(client);
        using var _ = response;
        var island = Lab08IslandHtml(html);

        var (root, _) = Lab08Paper(island);
        root.Value.ShouldContain("[grid-area:paper]");
        Regex.Matches(html, @"\[grid-area:paper\]").Count.ShouldBe(1);

        // Each paragraph keeps a reading measure of at most 75 ch, one column at every width (DS-16,
        // DS-17; spec Q-072, rule 2).
        Tags(island, "p").Where(tag => tag.Contains("data-paper-note")).ShouldAllBe(tag => tag.Contains("max-w-[75ch]"));
    }

    [Fact]
    public async Task Get_Lab08_PaperIsClosedDetailsWithYearSummary()
    {
        using var client = CreateClient();

        var (response, html) = await GetBachelier(client);
        using var _ = response;
        var (_, paper) = Lab08Paper(Lab08IslandHtml(html));

        // At every width (spec Q-072, DEC-596): a native <details>, closed, no script; its summary
        // "1900 · About the paper", a target of at least 44 px in muted label type; every paragraph,
        // in order, then the citation line inside (spec Q-048, P1, P3).
        var (tag, content) = PaperDetails(paper);
        Regex.IsMatch(tag, @"\sopen[\s=>]").ShouldBeFalse("the paper is open");
        En.Lab.AboutThePaper.ShouldBe("About the paper");
        var summary = Regex.Match(content, """^\s*(?<tag><summary\b[^>]*>)(?<text>.*?)</summary>""", RegexOptions.Singleline);
        summary.Success.ShouldBeTrue("the paper has no summary first");
        PlainText(summary.Groups["text"].Value).ShouldBe("1900 · About the paper");
        summary.Groups["tag"].Value.ShouldContain("min-h-11");
        summary.Groups["tag"].Value.ShouldContain("text-text-muted");
        summary.Groups["tag"].Value.ShouldContain("text-label");
        Lab08PaperNotes(content).ShouldBe(En.Lab08.PaperParagraphs.Select(PlainText));
        content.IndexOf("data-paper-link", StringComparison.Ordinal)
            .ShouldBeGreaterThan(content.LastIndexOf("data-paper-note", StringComparison.Ordinal));
        Tags(content, "a").ShouldBeEmpty();
        content.ShouldNotContain("data-paper-year");
        Tags(paper, "details").ShouldHaveSingleItem();
        Tags(paper, "script").ShouldBeEmpty();
    }

    [Fact]
    public async Task Get_Lab08_PaperParagraphsAppearOnce()
    {
        using var client = CreateClient();

        var (response, html) = await GetBachelier(client);
        using var _ = response;
        var island = Lab08IslandHtml(html);
        var (_, paper) = Lab08Paper(island);

        // Each paragraph once in the island, inside the <details> (spec Q-072, DEC-596; spec Q-048,
        // P1), each its own <p>, and nowhere else.
        foreach (var paragraph in En.Lab08.PaperParagraphs.Select(PlainText))
        {
            Count(PlainText(island), paragraph).ShouldBe(1);
            Count(PlainText(PaperDetails(paper).Content), paragraph).ShouldBe(1);
        }

        Tags(island, "p").Count(tag => tag.Contains("data-paper-note")).ShouldBe(En.Lab08.PaperParagraphs.Count);

        static int Count(string text, string value) =>
            Regex.Matches(text, Regex.Escape(value)).Count;
    }

    [Fact]
    public async Task Get_Lab08_GbmOnAtZeroInitialPrice_SummaryAndCheckboxCarryReason()
    {
        using var client = CreateClient();

        // DEC-231: the summary ends with the reason, and the checkbox - checked, and disabled only as
        // every control is until the island is live - is described by it, in the prerender and
        // without script.
        var (response, html) = await GetBachelier(client, "?s0=0&gbm=on&steps=50&paths=20&t=50");
        using var _ = response;
        var island = Lab08IslandHtml(html);
        Lab08Summary(island).ShouldEndWith(" " + En.Lab08.GbmUndefinedCaption);
        var checkbox = Tags(island, "input").Single(tag => tag.Contains("data-lab-view=\"gbm\""));
        checkbox.ShouldContain("aria-describedby=\"lab08-gbm-reason\"");
        Regex.IsMatch(checkbox, @"\schecked[\s=>/]").ShouldBeTrue("the GBM checkbox is not checked");
        var reason = Regex.Match(island, """<p\b(?<attributes>[^>]*)\bid="lab08-gbm-reason"(?<more>[^>]*)>(?<text>.*?)</p>""", RegexOptions.Singleline);
        reason.Success.ShouldBeTrue("the GBM reason is not in the island");
        (reason.Groups["attributes"].Value + reason.Groups["more"].Value).ShouldContain("text-caption text-text-muted");
        Text(reason.Groups["text"].Value).ShouldBe("The GBM overlay needs S₀ > 0.");
        reason.Index.ShouldBeGreaterThan(island.IndexOf(checkbox, StringComparison.Ordinal));

        // At the step 0 of the same state too.
        var (zeroResponse, zeroHtml) = await GetBachelier(client, "?s0=0&gbm=on&steps=50&paths=20");
        using var __ = zeroResponse;
        Lab08Summary(Lab08IslandHtml(zeroHtml)).ShouldEndWith(" " + En.Lab08.GbmUndefinedCaption);
    }

    [Fact]
    public async Task Get_Lab08_DefaultsAndGbmDefined_NoGbmReason()
    {
        using var client = CreateClient();

        // The defaults (overlay off) and the overlay on with S₀ > 0: no reason anywhere (DEC-231).
        foreach (var query in new[] { string.Empty, "?gbm=on&steps=50&paths=20&t=50" })
        {
            var (response, html) = await GetBachelier(client, query);
            using var _ = response;
            var island = Lab08IslandHtml(html);
            Lab08Summary(island).ShouldNotContain(En.Lab08.GbmUndefinedCaption);
            island.ShouldNotContain("lab08-gbm-reason");
            Tags(island, "input").Single(tag => tag.Contains("data-lab-view=\"gbm\"")).ShouldNotContain("aria-describedby");
        }
    }

    [Fact]
    public async Task Get_Lab08_Defaults_PathsSvgIsAtMost512KB()
    {
        using var client = CreateClient();

        // The default sizes (K 250, M 400) run to the end, the most the defaults draw: the default
        // link opens at step 0, with no path points.
        var (response, html) = await GetBachelier(client, "?t=250");
        using var _ = response;
        var island = Lab08IslandHtml(html);
        Lab08Time(island).Step.ShouldBe("step 250 of 250");

        // The stage's SVG stand-in: 200 paths, each thinned to at most SvgMaxPoints points, within
        // the budget (DEC-227).
        System.Text.Encoding.UTF8.GetByteCount(Lab08StageFigure(island)).ShouldBeLessThanOrEqualTo(512 * 1024);
        var paths = Lab08Plot(island, "paths");
        var drawn = Tags(paths, "polyline").Where(tag => tag.Contains("data-path")).ToList();
        drawn.Count.ShouldBe(Lab08ChartModel.MaxDrawnPaths);
        drawn.ShouldAllBe(tag => Lab08PointCount(tag) <= Lab08ChartModel.SvgMaxPoints);
        drawn.Max(Lab08PointCount).ShouldBeGreaterThan(Lab08ChartModel.GbmSvgMaxPoints);
        Tags(paths, "polyline").ShouldNotContain(tag => tag.Contains("data-twin"));
    }

    [Fact]
    public async Task Get_Lab08_GbmDiverges_PathsSvgIsAtMost512KB()
    {
        using var client = CreateClient();

        var (response, html) = await GetBachelier(client, "?" + Lab08GbmDivergesQuery);
        using var _ = response;
        var island = Lab08IslandHtml(html);

        // 200 paths and their 200 twins, each at most GbmSvgMaxPoints points (DEC-227).
        System.Text.Encoding.UTF8.GetByteCount(Lab08StageFigure(island)).ShouldBeLessThanOrEqualTo(512 * 1024);
        var polylines = Tags(Lab08Plot(island, "paths"), "polyline");
        var drawn = polylines.Where(tag => tag.Contains("data-path")).ToList();
        var twins = polylines.Where(tag => tag.Contains("data-twin")).ToList();
        drawn.Count.ShouldBe(Lab08ChartModel.MaxDrawnPaths);
        twins.Count.ShouldBe(Lab08ChartModel.MaxDrawnPaths);
        drawn.Concat(twins).ShouldAllBe(tag => Lab08PointCount(tag) <= Lab08ChartModel.GbmSvgMaxPoints);
    }

    [Fact]
    public async Task Get_Lab08_PrerendersTheIslandAsWebAssemblyComponent()
    {
        using var client = CreateClient();

        var (response, html) = await GetBachelier(client);
        using var _ = response;

        var marker = Lab08IslandMarker(html);
        marker.GetProperty("type").GetString().ShouldBe("webassembly");
        marker.GetProperty("assembly").GetString().ShouldBe("Kmg.Lumini.Quant.Web");
        marker.GetProperty("prerenderId").GetString().ShouldNotBeNullOrEmpty();
        var island = Lab08IslandHtml(html);
        island.ShouldContain("<svg");
        island.ShouldContain("data-lab-stage");
        island.ShouldContain("data-lab-paper");

        // The h1 stays static, outside the island; the canvas is not rendered before the module loads.
        island.ShouldNotContain("<h1");
        island.ShouldNotContain("<canvas");
    }

    [Fact]
    public async Task Get_Lab08_PrerendersControlsDisabled()
    {
        using var client = CreateClient();

        var (response, html) = await GetBachelier(client);
        using var _ = response;
        var island = Lab08IslandHtml(html);

        var controls = Tags(island, "button").Concat(Tags(island, "input")).Concat(Tags(island, "select")).ToList();
        controls.Count.ShouldBeGreaterThan(20);
        controls.Where(tag => !Regex.IsMatch(tag, @"\sdisabled[\s=>/]")).ShouldBeEmpty("a control is not disabled");

        Regex.IsMatch(island, """<button\b[^>]*\baria-label="Share link"[^>]*>""").ShouldBeTrue("Share is not in the island");

        // Every number a slider with its static range, in definition order; K and M on their ladders.
        Tags(island, "input").Where(tag => tag.Contains("type=\"range\"") && tag.Contains("data-lab-param="))
            .Select(tag => Regex.Match(tag, "data-lab-param=\"([^\"]*)\"").Groups[1].Value)
            .ShouldBe(["s0", "sigma", "nu", "horizon", "steps", "paths"]);
        var steps = Tags(island, "input").Single(tag => tag.Contains("data-lab-param=\"steps\""));
        steps.ShouldContain($"max=\"{Lab08Controls.StepsLadder.Count - 1}\"");
        Text(steps).ShouldContain("aria-valuetext=\"250\"");
        var paths = Tags(island, "input").Single(tag => tag.Contains("data-lab-param=\"paths\""));
        paths.ShouldContain($"max=\"{Lab08Controls.PathsLadder.Count - 1}\"");
        Text(paths).ShouldContain("aria-valuetext=\"400\"");
        var text = Text(island);
        text.ShouldContain("Initial price");
        text.ShouldContain("σ (price/√yr)");
        text.ShouldContain("ν (price/yr)");
        text.ShouldContain("T (years)");

        // The two views as checkboxes, off by default, after the sliders.
        var checkboxes = Tags(island, "input").Where(tag => tag.Contains("type=\"checkbox\"") && tag.Contains("data-lab-view=")).ToList();
        checkboxes.Select(tag => Regex.Match(tag, "data-lab-view=\"([^\"]*)\"").Groups[1].Value).ShouldBe(["gbm", "incr"]);
        checkboxes.ShouldAllBe(tag => !Regex.IsMatch(tag, @"\schecked[\s=>/]"));
        text.ShouldContain("GBM overlay");
        text.ShouldContain("Show increments");
        island.IndexOf("data-lab-view=\"gbm\"", StringComparison.Ordinal)
            .ShouldBeGreaterThan(island.IndexOf("data-lab-param=\"paths\"", StringComparison.Ordinal));

        // The four presets.
        Tags(island, "button").Count(tag => tag.Contains("data-preset=")).ShouldBe(4);
        text.ShouldContain("Standard (S₀ = 100, σ = 20)");
        text.ShouldContain("Near zero (S₀ = 20)");

        Tags(island, "select").ShouldHaveSingleItem();
        Tags(island, "input").Count(tag => tag.Contains("aria-label=\"Progress\"")).ShouldBe(1);
    }

    [Fact]
    public async Task Get_Lab08_WithQuery_PrerendersThatState()
    {
        using var client = CreateClient();

        const string Query = "s0=80&sigma=10&nu=5&horizon=2&steps=100&paths=50&gbm=on&t=60&s=00c0ffee";
        var (response, html) = await GetBachelier(client, "?" + Query);
        using var _ = response;
        var island = Lab08IslandHtml(html);

        Tags(island, "input").Single(tag => tag.Contains("id=\"lab08-s0-field\"")).ShouldContain("value=\"80\"");
        Tags(island, "input").Single(tag => tag.Contains("id=\"lab08-sigma-field\"")).ShouldContain("value=\"10\"");
        Tags(island, "input").Single(tag => tag.Contains("id=\"lab08-nu-field\"")).ShouldContain("value=\"5\"");
        Tags(island, "input").Single(tag => tag.Contains("id=\"lab08-horizon-field\"")).ShouldContain("value=\"2\"");
        Tags(island, "input").Single(tag => tag.Contains("id=\"lab08-steps-field\"")).ShouldContain("value=\"100\"");
        Tags(island, "input").Single(tag => tag.Contains("id=\"lab08-paths-field\"")).ShouldContain("value=\"50\"");
        Regex.IsMatch(Tags(island, "input").Single(tag => tag.Contains("data-lab-view=\"gbm\"")), @"\schecked[\s=>/]").ShouldBeTrue();
        Regex.IsMatch(Tags(island, "input").Single(tag => tag.Contains("data-lab-view=\"incr\"")), @"\schecked[\s=>/]").ShouldBeFalse();
        Text(island).ShouldContain("00c0ffee");

        // 60 of 100 steps over 2 years, and the scrubber there.
        Lab08Time(island).ShouldBe(("1.200 / 2.000 years", "step 60 of 100"));
        var scrubber = Tags(island, "input").Single(tag => tag.Contains("aria-label=\"Progress\""));
        scrubber.ShouldContain("max=\"100\"");
        scrubber.ShouldContain("value=\"60\"");

        // Each readout the session's own: the empirical values at the prefix, the theory at k.
        var (_, shown, model) = Lab08Prerendered(Query);
        var snapshot = shown.Snapshot;
        var theory = snapshot.Theory;
        snapshot.Prefix.ShouldBe(60);
        Lab08Value(island, "meanprice").ShouldEndWith(NumberFormat.Real(snapshot.PriceMean.Value));
        Lab08Value(island, "expectedprice").ShouldBe(NumberFormat.Real(theory.PriceMeanAt(60)));
        Lab08Value(island, "varianceofprices").ShouldEndWith($"{NumberFormat.Real(snapshot.PriceVariance.Value)} price²");
        Lab08Value(island, "pricevariance").ShouldBe(NumberFormat.Real(theory.PriceVarianceAt(60)));
        Lab08Value(island, "varianceofw").ShouldEndWith($"{NumberFormat.Real(snapshot.BrownianVariance.Value)} years");
        Lab08Value(island, "wvariance").ShouldBe(NumberFormat.Real(theory.BrownianVarianceAt(60)));
        Lab08Value(island, "negativeprobability").ShouldStartWith(NumberFormat.Real(theory.NegativeShareAt(60)));
        Lab08Counts(island).ShouldNotBeNull().ShouldEndWith($"{snapshot.NegativeCount} / 50 paths below 0");

        // The twins drawn; the distribution's caption names the time and the step; the summary.
        Tags(Lab08Plot(island, "paths"), "polyline").Count(tag => tag.Contains("data-twin")).ShouldBe(50);
        Lab08Marked(Lab08Chart(island, "distribution"), "data-distribution-caption").ShouldBe("At t = 1.200 years, step 60 of 100");
        model.Prefix.ShouldBe(60);
        Lab08Summary(island).ShouldBe(Text(En.Lab08.ChartSummary(60, shown.Parameters, snapshot.PriceMean.Value, snapshot.NegativeCount)));
        Lab08Summary(island).ShouldContain(", each with its geometric twin");
        island.ShouldNotContain("data-notice=", Case.Sensitive, "a clean link shows a notice");
        Regex.IsMatch(island, """<div\b[^>]*\brole="status"[^>]*\baria-atomic="false"[^>]*\[grid-area:notices\][^>]*\bmt-0\b[^>]*>\s*</div>""")
            .ShouldBeTrue("the empty notices live region is not rendered");
    }

    [Fact]
    public async Task Get_Lab08_InvalidQuery_PrerendersTheNotice()
    {
        using var client = CreateClient();

        var (response, html) = await GetBachelier(client, "?sigma=0&paths=0&s=xyz");
        using var _ = response;
        var island = Lab08IslandHtml(html);

        var notice = Regex.Match(island, """<div\b[^>]*\bdata-notice="rejected"[^>]*>(?<content>.*?)</button>""", RegexOptions.Singleline);
        notice.Success.ShouldBeTrue("the rejected notice is not in the prerender");
        Text(notice.Groups["content"].Value)
            .ShouldContain("Some settings in this link were not valid, so their default values are used: Volatility σ (price/√yr), Paths M, Seed.");
        notice.Groups["content"].Value.ShouldContain("aria-label=\"Dismiss notice\"");

        // The defaults are used.
        Text(island).ShouldContain("3f9a01c2");
        Tags(island, "input").Single(tag => tag.Contains("id=\"lab08-sigma-field\"")).ShouldContain("value=\"20\"");
        Text(Tags(island, "input").Single(tag => tag.Contains("id=\"lab08-paths-field\""))).ShouldContain($"value=\"{NumberFormat.Plain(400)}\"");
    }

    [Fact]
    public async Task Get_Lab08_HasNoscriptNotice()
    {
        using var client = CreateClient();

        var (response, html) = await GetBachelier(client);
        using var _ = response;

        var noscript = Regex.Match(html, @"<noscript\b[^>]*>(?<content>.*?)</noscript>", RegexOptions.Singleline);
        noscript.Success.ShouldBeTrue("the page has no <noscript>");
        Text(noscript.Groups["content"].Value)
            .ShouldContain("The interactive lab needs JavaScript. Without it you see this view as a still picture.");
        Lab08IslandHtml(html).ShouldNotContain("<noscript");
    }

    [Fact]
    public async Task Get_Lab08_PrerendersPathsAndDistribution()
    {
        using var client = CreateClient();

        // The default model, 50 paths of 100 steps, all taken.
        const string Query = "steps=100&paths=50&t=100";
        var (response, html) = await GetBachelier(client, "?" + Query);
        using var _ = response;
        var island = Lab08IslandHtml(html);
        var text = Text(island);
        var (_, shown, model) = Lab08Prerendered(Query);
        var snapshot = shown.Snapshot;

        // The paths chart over the distribution; no increments row while it is off.
        island.IndexOf("data-chart=\"paths\"", StringComparison.Ordinal)
            .ShouldBeLessThan(island.IndexOf("data-chart=\"distribution\"", StringComparison.Ordinal));
        island.ShouldNotContain("data-chart=\"increments\"");
        island.ShouldNotContain("data-chart=\"moments\"");
        Regex.IsMatch(html, @"<style\b").ShouldBeFalse("the page holds a <style> element");

        // The paths chart: every one of the 50 paths, path 1 highlighted last; the band with its
        // edges; the dashed mean line; no twins; no zero line at the defaults' range (DS-18); no text
        // in a plot (DEC-40); no caption at M <= 200.
        var paths = Lab08Plot(island, "paths");
        var drawn = Tags(paths, "polyline").Where(tag => tag.Contains("data-path")).ToList();
        drawn.Count.ShouldBe(50);
        drawn.Last().ShouldContain("data-highlight");
        drawn.Count(tag => tag.Contains("data-highlight")).ShouldBe(1);
        drawn.Last().ShouldContain("stroke-highlight");
        Tags(paths, "polygon").ShouldContain(tag => tag.Contains("data-band"));
        Tags(paths, "polyline").Count(tag => tag.Contains("data-band-edge")).ShouldBe(2);
        Tags(paths, "line").Single(tag => tag.Contains("data-mean")).ShouldContain("stroke-dasharray=\"8 5\"");
        paths.ShouldNotContain("data-twin");
        paths.ShouldNotContain("data-zero-line");
        Tags(paths, "text").ShouldBeEmpty();
        var pathsChart = Lab08Chart(island, "paths");
        Lab08Marked(pathsChart, "data-paths-caption").ShouldBeNull();
        pathsChart.ShouldContain("aria-describedby=\"lab08-summary\"");
        var pathsText = Text(pathsChart);
        pathsText.ShouldContain(">Time t (years)<");
        pathsText.ShouldContain(">Price S<");
        pathsText.ShouldContain($"aria-label=\"{En.Lab08.StageChartLabel}\"");
        island.ShouldNotContain("data-caption=");

        // The distribution: the bars at their own edges, the dashed normal density, the caption and
        // the counters only when prices lie beyond the axis.
        var distribution = Lab08Plot(island, "distribution");
        Tags(distribution, "rect").Count(tag => tag.Contains("data-bar")).ShouldBe(model.PriceBars.Count(bar => bar.Height > 0));
        Tags(distribution, "rect").Count(tag => tag.Contains("data-bar")).ShouldBeGreaterThan(0);
        Tags(distribution, "polyline").Single(tag => tag.Contains("data-price-curve")).ShouldContain("stroke-theory");
        var distributionChart = Lab08Chart(island, "distribution");
        Lab08Marked(distributionChart, "data-distribution-caption").ShouldBe("At t = 1.000 years, step 100 of 100");
        Lab08Marked(distributionChart, "data-counter=\"below\"").ShouldBe(model.PriceBelowLabel(En.Lab08));
        Lab08Marked(distributionChart, "data-counter=\"above\"").ShouldBe(model.PriceAboveLabel(En.Lab08));
        var distributionText = Text(distributionChart);
        distributionText.ShouldContain(">Distribution of Sₜ<");
        distributionText.ShouldContain(">Density<");
        distributionText.ShouldContain($"aria-label=\"{En.Lab08.DistributionChartLabel}\"");

        // The legend after every chart, in two groups while the increments are off; no twins entry.
        island.IndexOf("<figcaption", StringComparison.Ordinal)
            .ShouldBeGreaterThan(island.IndexOf("data-chart=\"distribution\"", StringComparison.Ordinal));
        Regex.Matches(island, """data-legend-group="(?<group>[^"]*)""").Select(match => match.Groups["group"].Value)
            .ShouldBe(["paths", "distribution"]);
        text.ShouldContain("Path 1 (highlighted)");
        text.ShouldContain("Normal density (dashed)");
        text.ShouldNotContain("GBM twins (dashed)");

        // The readouts: each empirical value against its theory, the share's second line.
        text.ShouldContain("Mean price");
        text.ShouldContain("Variance of prices");
        text.ShouldContain("Mean of W");
        text.ShouldContain("Variance of W");
        text.ShouldContain("P(Sₜ < 0)");
        Lab08Time(island).ShouldBe(("1.000 / 1.000 years", "step 100 of 100"));
        Lab08Value(island, "meanprice").ShouldEndWith(NumberFormat.Real(snapshot.PriceMean.Value));
        Lab08Value(island, "meanofw").ShouldEndWith(NumberFormat.Real(snapshot.BrownianMean.Value));
        Lab08Counts(island).ShouldNotBeNull().ShouldEndWith($"{snapshot.NegativeCount} / 50 paths below 0");
        Lab08Summary(island).ShouldBe(Text(En.Lab08.ChartSummary(100, shown.Parameters, snapshot.PriceMean.Value, snapshot.NegativeCount)));

        // The phone strip: Time, then the mean pair and the share pair.
        text.ShouldContain("Mean | theory");
        text.IndexOf("Mean | theory", StringComparison.Ordinal).ShouldBeLessThan(text.IndexOf("Below 0 | theory", StringComparison.Ordinal));

        // The canvas the island renders once the module is loaded carries every word the module
        // draws, exactly the list above measureBrownian in lab-stage/kinds/brownian.js: rendered here with a canvas
        // id, as the live island does.
        var canvas = Regex.Match(await RenderLab08StageWithCanvas(), """<canvas\b[^>]*>""");
        canvas.Success.ShouldBeTrue("the stage renders no canvas with a canvas id");
        var attributes = Regex.Matches(Text(canvas.Value), """\b(?<name>data-[a-z-]+)="(?<value>[^"]*)""")
            .ToDictionary(match => match.Groups["name"].Value, match => match.Groups["value"].Value, StringComparer.Ordinal);
        attributes.ShouldBe(new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["data-axis-x"] = "Time t (years)",
            ["data-axis-y"] = "Price S",
            ["data-distribution-axis-x"] = "Price S",
            ["data-distribution-axis-y"] = "Density",
            ["data-distribution-heading"] = "Distribution of Sₜ",
            ["data-distribution-caption"] = "At t = {0} years, step {1} of {2}",
            ["data-increments-axis-x"] = "Shock Z",
            ["data-increments-axis-y"] = "Density",
            ["data-increments-heading"] = "Shocks Z",
            ["data-moments-axis-x"] = "Time t (years)",
            ["data-moments-axis-y"] = "Mean (√yr) and variance (yr) of Wₜ",
            ["data-moments-heading"] = "Moments of Wₜ",
            ["data-showing"] = "Showing 200 of {0} paths",
            ["data-gbm-undefined"] = "The GBM overlay needs S₀ > 0.",
            ["data-caption"] = AboveLevelCaption,
            ["data-counter-below"] = "◂ {0} below",
            ["data-counter-above"] = "above {0} ▸",
            ["data-no-steps"] = "No steps yet.",
            ["data-label-normal"] = "N(0, 1)",
            ["data-label-variance"] = "Var(Wₜ)",
            ["data-label-t"] = "t",
            ["data-label-mean"] = "mean of Wₜ",
            ["data-tag-preview-wide"] = "Preview: first {0} of {1} steps",
            ["data-tag-preview-narrow"] = En.Lab.PreviewTagNarrow,
            ["data-tag-updating"] = En.Lab.UpdatingTag,
        }, ignoreOrder: true);
        canvas.Value.ShouldContain("aria-label=\"Price paths, their distribution and their shocks\"");
        canvas.Value.ShouldContain("aria-describedby=\"lab08-summary\"");
    }

    [Fact]
    public async Task Get_Lab08_IncrementsOn_PrerendersIncrementsAndMoments()
    {
        using var client = CreateClient();

        const string Query = "steps=100&paths=50&t=100&incr=on";
        var (response, html) = await GetBachelier(client, "?" + Query);
        using var _ = response;
        var island = Lab08IslandHtml(html);
        var (_, shown, model) = Lab08Prerendered(Query);

        // The small pair under the distribution, side by side from md:, the shocks left.
        island.ShouldContain("flex flex-col gap-6 md:grid md:grid-cols-2");
        island.IndexOf("data-chart=\"distribution\"", StringComparison.Ordinal)
            .ShouldBeLessThan(island.IndexOf("data-chart=\"increments\"", StringComparison.Ordinal));
        island.IndexOf("data-chart=\"increments\"", StringComparison.Ordinal)
            .ShouldBeLessThan(island.IndexOf("data-chart=\"moments\"", StringComparison.Ordinal));

        // Shocks Z: the density bars, N(0, 1) dashed and labelled, no caption at k >= 1.
        var increments = Lab08Plot(island, "increments");
        Tags(increments, "rect").Count(tag => tag.Contains("data-increment-bar")).ShouldBe(model.IncrementBars.Count(bar => bar.Height > 0));
        Tags(increments, "rect").Count(tag => tag.Contains("data-increment-bar")).ShouldBeGreaterThan(0);
        Tags(increments, "polyline").Single(tag => tag.Contains("data-normal-curve")).ShouldContain("stroke-dasharray=\"8 5\"");
        var incrementsChart = Lab08Chart(island, "increments");
        Lab08Marked(incrementsChart, "data-curve-label=\"normal\"").ShouldBe("N(0, 1)");
        Lab08Marked(incrementsChart, "data-increments-caption").ShouldBeNull();
        Text(incrementsChart).ShouldContain(">Shocks Z<");
        Text(incrementsChart).ShouldContain(">Shock Z<");

        // Moments of Wₜ: the theory lines t and 0, the variance and the mean of W, the end labels.
        var moments = Lab08Plot(island, "moments");
        Tags(moments, "line").ShouldContain(tag => tag.Contains("data-moment-theory=\"t\""));
        Tags(moments, "line").ShouldContain(tag => tag.Contains("data-moment-theory=\"zero\""));
        Tags(moments, "polyline").ShouldContain(tag => tag.Contains("data-moment=\"variance\""));
        Tags(moments, "polyline").ShouldContain(tag => tag.Contains("data-moment=\"mean\""));
        var momentsChart = Lab08Chart(island, "moments");
        Text(momentsChart).ShouldContain(">Moments of Wₜ<");
        Regex.Matches(momentsChart, """data-end-label="[^"]*""").Count.ShouldBe(4);

        // The legend's increments group; the summary names the shocks and the moments.
        Regex.Matches(island, """data-legend-group="(?<group>[^"]*)""").Select(match => match.Groups["group"].Value)
            .ShouldBe(["paths", "distribution", "increments"]);
        Lab08Summary(island).ShouldEndWith(", and the shocks and the moments of W.");
        Lab08Summary(island).ShouldBe(Text(En.Lab08.ChartSummary(
            100, shown.Parameters, shown.Snapshot.PriceMean.Value, shown.Snapshot.NegativeCount)));

        // At k = 0 no shock bars and "No steps yet.".
        var (zeroResponse, zeroHtml) = await GetBachelier(client, "?steps=100&paths=50&t=0&incr=on");
        using var __ = zeroResponse;
        var zero = Lab08IslandHtml(zeroHtml);
        Lab08Plot(zero, "increments").ShouldNotContain("data-increment-bar");
        Lab08Marked(Lab08Chart(zero, "increments"), "data-increments-caption").ShouldBe("No steps yet.");
    }

    [Fact]
    public async Task Get_Lab08_GbmOnAtZeroInitialPrice_PrerendersCaption()
    {
        using var client = CreateClient();

        // S0 = 0: no twins, the caption instead (R5, DEC-209); the legend names no twins.
        var (response, html) = await GetBachelier(client, "?gbm=on&s0=0&steps=50&paths=20&t=50");
        using var _ = response;
        var island = Lab08IslandHtml(html);
        Lab08Plot(island, "paths").ShouldNotContain("data-twin");
        Lab08Marked(Lab08Chart(island, "paths"), "data-paths-caption").ShouldBe("The GBM overlay needs S₀ > 0.");
        island.ShouldNotContain("data-legend=\"twins\"");
        Lab08Summary(island).ShouldNotContain("geometric twin");

        // S0 > 0: every drawn path's twin, path 1's in the highlight role; no caption.
        var (onResponse, onHtml) = await GetBachelier(client, "?gbm=on&steps=50&paths=20&t=50");
        using var __ = onResponse;
        var on = Lab08IslandHtml(onHtml);
        var twins = Tags(Lab08Plot(on, "paths"), "polyline").Where(tag => tag.Contains("data-twin")).ToList();
        twins.Count.ShouldBe(20);
        twins.Single(tag => tag.Contains("data-highlight")).ShouldContain("stroke-highlight");
        Lab08Marked(Lab08Chart(on, "paths"), "data-paths-caption").ShouldBeNull();
        on.ShouldContain("data-legend=\"twins\"");
    }

    [Fact]
    public async Task Get_Lab08_PrerendersAtMost200PathsWithCaption()
    {
        using var client = CreateClient();

        // M = 250 > 200 (DS-14), K = 20: the first 200 paths drawn, path 1 highlighted.
        const string Query = "steps=20&paths=250&t=20";
        var (response, html) = await GetBachelier(client, "?" + Query);
        using var _ = response;
        var island = Lab08IslandHtml(html);

        var drawn = Tags(Lab08Plot(island, "paths"), "polyline").Where(tag => tag.Contains("data-path")).ToList();
        drawn.Count.ShouldBe(Lab08ChartModel.MaxDrawnPaths);
        drawn.Count(tag => tag.Contains("data-highlight")).ShouldBe(1);
        Lab08Marked(Lab08Chart(island, "paths"), "data-paths-caption").ShouldBe("Showing 200 of 250 paths");

        // Every path counts in the readouts and the histogram: the count line is out of 250.
        var (_, shown, _) = Lab08Prerendered(Query);
        Lab08Counts(island).ShouldNotBeNull().ShouldEndWith($"{shown.Snapshot.NegativeCount} / 250 paths below 0");
        Lab08Summary(island).ShouldContain("the first 200 drawn, ");
    }

    [Fact]
    public async Task Get_Lab08_DefaultQuery_HasNoWorkWarning()
    {
        using var client = CreateClient();

        var (response, html) = await GetBachelier(client);
        using var _ = response;
        var island = Lab08IslandHtml(html);

        island.ShouldNotContain("data-work-warning");
        Text(island).ShouldNotContain("K × M =");
        island.ShouldNotContain("data-caption");
    }

    // K = 1 000 with M just above Lab08.WorkWarningLevel / K, built from the level, never a literal
    // (spec Q-029, Domain): nothing is computed in advance (DEC-54).
    private const int Lab08AboveLevelSteps = 1000;

    private static int Lab08AboveLevelPaths => (Lab08.WorkWarningLevel / Lab08AboveLevelSteps) + 1;

    private static string Lab08AboveLevelQuery => $"?steps={Lab08AboveLevelSteps}&paths={Lab08AboveLevelPaths}";

    [Fact]
    public async Task Get_Lab08_AboveWarningLevel_PrerendersNoDataWithCaptionAndTheoryReadouts()
    {
        using var client = CreateClient();

        var (response, html) = await GetBachelier(client, Lab08AboveLevelQuery + "&t=100");
        using var _ = response;
        var island = Lab08IslandHtml(html);

        // The work-warning line under Paths M, muted, not announced (DEC-49).
        var total = (long)Lab08AboveLevelSteps * Lab08AboveLevelPaths;
        total.ShouldBeGreaterThan(Lab08.WorkWarningLevel);
        var warning = Regex.Match(island, """<p\b[^>]*\bdata-work-warning[^>]*>(?<text>[^<]*)</p>""");
        warning.Success.ShouldBeTrue("the work-warning line is not in the prerender");
        Text(warning.Groups["text"].Value).ShouldBe($"K × M = {NumberFormat.Prose.WorkTotal(total)} steps");
        warning.Index.ShouldBeGreaterThan(island.IndexOf("data-lab-param=\"paths\"", StringComparison.Ordinal));

        // The paths chart: the band and the mean line, no paths, and the caption in it only (DEC-54,
        // rule 3); NoData: no "Showing" caption although M > 200.
        var paths = Lab08Plot(island, "paths");
        Tags(paths, "polyline").ShouldNotContain(tag => tag.Contains("data-path"));
        Tags(paths, "polygon").ShouldContain(tag => tag.Contains("data-band"));
        Tags(paths, "line").ShouldContain(tag => tag.Contains("data-mean"));
        var chart = Lab08Chart(island, "paths");
        Lab08Marked(chart, "data-paths-caption").ShouldBe(AboveLevelCaption);
        Regex.Matches(island, @"\bdata-caption=").Count.ShouldBe(1);
        chart.ShouldNotContain("Showing 200 of");

        // The distribution: its axes and the normal density at the shown step, no bars, no counters.
        var distribution = Lab08Plot(island, "distribution");
        distribution.ShouldNotContain("data-bar");
        distribution.ShouldContain("data-price-curve");
        Lab08Chart(island, "distribution").ShouldNotContain("data-counter");

        // The time and the theory values shown; the empirical readouts "—" with the reason.
        var parameters = Lab08Parameters.From(Lab08.Definition.Defaults()) with
        {
            Steps = Lab08AboveLevelSteps,
            Paths = Lab08AboveLevelPaths,
        };
        var theory = Lab08Theory.For(parameters);
        Lab08Time(island).ShouldBe(("0.100 / 1.000 years", PlainText(En.Lab08.StepOfSteps(100, Lab08AboveLevelSteps))));
        Lab08Value(island, "expectedprice").ShouldBe(NumberFormat.Real(theory.PriceMeanAt(100)));
        Lab08Value(island, "pricevariance").ShouldBe(NumberFormat.Real(theory.PriceVarianceAt(100)));
        Lab08Value(island, "wvariance").ShouldBe(NumberFormat.Real(theory.BrownianVarianceAt(100)));
        Lab08Value(island, "negativeprobability").ShouldStartWith(NumberFormat.Real(theory.NegativeShareAt(100)));
        foreach (var readout in new[] { "meanprice", "varianceofprices", "meanofw", "varianceofw", "sharebelowzero" })
        {
            var value = Lab08Value(island, readout);
            value.ShouldContain("—");
            value.ShouldContain(En.Lab.AboveLevelReason);
        }

        island.ShouldNotContain("data-readout-counts");

        // The summary is the above-level sentence at the time the Time readout shows.
        Lab08Summary(island).ShouldBe(Text(En.Lab08.AboveLevelSummary(100, parameters)));
    }

    [Fact]
    public async Task Get_Lab08_CarriesNonceNoindexAndNoSetCookie()
    {
        using var client = CreateClient();

        var (response, html) = await GetBachelier(client, "?s0=50&steps=50&paths=10&t=10");
        using var _ = response;

        BootScriptNonce(html).ShouldBe(NonceFromHeader(response));
        Regex.IsMatch(html, """<meta\s+name="robots"\s+content="noindex"\s*/?>""")
            .ShouldBeTrue("the robots noindex meta is not in the page");
        response.Headers.Contains("Set-Cookie").ShouldBeFalse();
        ShouldBePrivateAndNoCache(response);
    }

    // Lab08Stage rendered as the live island renders it once the stage module is loaded: with a
    // canvas id, so the canvas and its data attributes are in the HTML.
    private static async Task<string> RenderLab08StageWithCanvas()
    {
        var services = new ServiceCollection().AddLogging().BuildServiceProvider();
        await using var _ = services;
        await using var renderer = new HtmlRenderer(services, services.GetRequiredService<ILoggerFactory>());
        var model = Lab08ChartModel.NotComputed(Lab08Parameters.From(Lab08.Definition.Defaults()), 0, caption: false);
        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var output = await RenderInIsland<Lab08Stage>(renderer, new Dictionary<string, object?>
            {
                [nameof(Lab08Stage.Model)] = model,
                [nameof(Lab08Stage.CanvasId)] = "lab08-stage-canvas",
            });
            return output.ToHtmlString();
        });
    }
}
