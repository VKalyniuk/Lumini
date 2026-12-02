using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Bff.IntegrationTests;

// The LAB10 page (spec Q-035, task 5; spec Q-036, task 5): static SSR around a prerendered
// WebAssembly island whose second root is the paper header (Black and Scholes 1973, no language)
// and whose third is the tab strip "Price", "Monte Carlo" and "Hedging"; the stage, the strip's
// tabpanel, draws the active tab as inline SVG. Sizes stay small (N <= 500, M <= 100) or the
// defaults; the listing is in the HomeLabs, Shell and MethodologyAbout parts.
public partial class QuantBffHostTests
{
    private const string BlackScholesPath = "/labs/black-scholes-and-replication";

    private const string Lab10LabTypeName = "Kmg.Lumini.Quant.Web.Labs.Lab10Lab";

    // A small complete Monte Carlo run.
    private const string Lab10SmallMonteCarlo = "tab=monte-carlo&paths=200&t=200";

    // A small complete Hedging run: M 20 over T 0.25 (63 steps), at maturity.
    private const string Lab10SmallHedging = "tab=hedging&hpaths=20&maturity=0.25&t=63";

    // A readout's name with its badge: from its data-readout-name to its value (data-readout).
    private static string Lab10ReadoutName(string readouts, string readout)
    {
        var start = readouts.IndexOf($"data-readout-name=\"{readout}\"", StringComparison.Ordinal);
        start.ShouldBeGreaterThanOrEqualTo(0, $"the readout '{readout}' has no name");
        var end = readouts.IndexOf($"data-readout=\"{readout}\"", start, StringComparison.Ordinal);
        end.ShouldBeGreaterThan(start);
        return readouts[start..end];
    }

    // The number of points of a polyline's opening tag.
    private static int Lab10PointCount(string polyline) =>
        Regex.Match(polyline, @"\bpoints=""(?<p>[^""]*)""").Groups["p"].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;

    private async Task<(HttpResponseMessage Response, string Html)> GetBlackScholes(HttpClient client, string query = "")
    {
        var response = await client.GetAsync(BlackScholesPath + query, Cancellation);
        var html = await response.Content.ReadAsStringAsync(Cancellation);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (response, html);
    }

    // The start marker of the Lab10Lab island.
    private static Match Lab10IslandStart(string html) =>
        ComponentMarker.Matches(html)
            .Where(match => JsonDocument.Parse(match.Groups["json"].Value).RootElement
                .TryGetProperty("typeName", out var typeName) && typeName.GetString() == Lab10LabTypeName)
            .ToList()
            .ShouldHaveSingleItem("the page holds not exactly one Lab10Lab island marker");

    private static JsonElement Lab10IslandMarker(string html) =>
        JsonDocument.Parse(Lab10IslandStart(html).Groups["json"].Value).RootElement;

    // The island's prerendered HTML, between its start marker and the end marker of its prerender id.
    private static string Lab10IslandHtml(string html)
    {
        var start = Lab10IslandStart(html);
        var prerenderId = Lab10IslandMarker(html).GetProperty("prerenderId").GetString();
        prerenderId.ShouldNotBeNullOrEmpty();
        var end = html.IndexOf($"<!--Blazor:{{\"prerenderId\":\"{prerenderId}\"}}-->", start.Index + start.Length, StringComparison.Ordinal);
        end.ShouldBeGreaterThan(start.Index, "the island's end marker is not in the page");
        return html[(start.Index + start.Length)..end];
    }

    // The wrapper of a LAB10 chart (data-chart="price", "convergence" or "distribution"): its
    // text and its plot, up to the next chart or the legend.
    private static string Lab10Chart(string island, string chart)
    {
        var start = Regex.Match(island, $"""<div\b[^>]*\bdata-chart="{chart}"[^>]*>""");
        start.Success.ShouldBeTrue($"the {chart} chart is not in the island");
        var next = island.IndexOf("data-chart=", start.Index + start.Length, StringComparison.Ordinal);
        var end = next < 0 ? island.IndexOf("<figcaption", start.Index, StringComparison.Ordinal) : next;
        end.ShouldBeGreaterThan(start.Index);
        return island[start.Index..end];
    }

    // The stage figure's opening tag.
    private static string Lab10StageTag(string island) =>
        Tags(island, "figure").Where(tag => tag.Contains("data-lab-stage")).ShouldHaveSingleItem();

    // The summary sentence the charts are described by (A11Y-04).
    private static string Lab10Summary(string island)
    {
        var summary = Regex.Match(island, """<p\b[^>]*\bid="lab10-summary"[^>]*>(?<text>.*?)</p>""", RegexOptions.Singleline);
        summary.Success.ShouldBeTrue("the summary is not in the island");
        return Text(summary.Groups["text"].Value).Trim();
    }

    // The paper header's content: from its root element to the tab strip.
    private static string Lab10Paper(string island)
    {
        var root = Regex.Match(island, """<div\b[^>]*\bdata-lab-paper\b[^>]*>""");
        root.Success.ShouldBeTrue("the paper header is not in the island");
        var end = island.IndexOf("role=\"tablist\"", root.Index, StringComparison.Ordinal);
        end.ShouldBeGreaterThan(root.Index);
        return island[root.Index..end];
    }

    // The tabs of the strip, in order.
    private static IReadOnlyList<string> Lab10Tabs(string island) =>
        Tags(island, "a").Where(tag => tag.Contains("role=\"tab\"")).ToList();

    // The id of the selected tab.
    private static string Lab10SelectedTab(string island) =>
        Regex.Match(Lab10Tabs(island).Single(tag => tag.Contains("aria-selected=\"true\"")), "\\bid=\"([^\"]*)\"").Groups[1].Value;

    // The text of a readout's large value (data-readout="price" and so on).
    private static string Lab10Value(string island, string readout)
    {
        var value = Regex.Match(
            island,
            $"""<span\b[^>]*\bdata-readout="{readout}"[^>]*>(?<content>.*?)</span>\s*(?=</td>|<span\b[^>]*\bdata-readout-(line|name)|<span\b[^>]*\bclass="block)""",
            RegexOptions.Singleline);
        value.Success.ShouldBeTrue($"the readout '{readout}' is not in the island");
        return PlainText(value.Groups["content"].Value);
    }

    // The field of a LAB10 parameter.
    private static string Lab10Field(string island, string id) =>
        Tags(island, "input").Single(tag => tag.Contains($"id=\"lab10-{id}-field\""));

    // The session the prerender opens for a query at or below the level, and its chart model.
    private static (Lab10Session Session, Lab10Result Shown, Lab10ChartModel Model) Lab10Prerendered(string query)
    {
        var session = Lab10Session.Open(En, query);
        var shown = session.Shown.ShouldNotBeNull();
        return (session, shown, Lab10ChartModel.From(shown.Snapshot, shown.Parameters, session.Computation));
    }

    [Fact]
    public async Task Get_Lab10_RendersTitlePaperExplanationAndFormulasOnTheServer()
    {
        using var client = CreateClient();

        var (response, html) = await GetBlackScholes(client);
        using var _ = response;
        var text = Text(html);

        text.ShouldContain($"<title>{En.Catalogue.Lab10Title} - Quant</title>");
        Regex.IsMatch(text, $"""<meta\s+name="description"\s+content="{Regex.Escape(En.Lab10.Description)}"\s*/?>""")
            .ShouldBeTrue("the meta description is not in the page");
        Regex.IsMatch(text, $@"<h1\b[^>]*>{Regex.Escape(En.Catalogue.Lab10Title)}</h1>").ShouldBeTrue("the static h1 is not in the page");

        // Caveats are static, after the island.
        var island = Lab10IslandHtml(html);
        var after = Text(html[(html.IndexOf(island, StringComparison.Ordinal) + island.Length)..]);
        after.ShouldContain("Caveats");
        foreach (var caveat in En.Lab10.Caveats)
        {
            after.ShouldContain(caveat);
        }

        // The paper section in the island's prerender (DEC-238; spec Q-072, DEC-596): the summary and
        // every paragraph of the essay.
        var paper = Lab10Paper(island);
        var year = Regex.Match(paper, """<summary\b[^>]*>(?<year>.*?)</summary>""", RegexOptions.Singleline);
        year.Success.ShouldBeTrue("the paper section has no summary");
        PlainText(year.Groups["year"].Value).ShouldBe("1973 · About the paper");
        foreach (var paragraph in En.Lab10.PaperParagraphs)
        {
            PlainText(paper).ShouldContain(PlainText(paragraph));
        }

        // The paper's equations (spec Q-052, P1, P3; DEC-425): inside the one <details> (spec Q-072),
        // after the essay and before the citation, the lead and the model and the PDE as MathML.
        var details = PaperDetails(paper).Content;
        var equations = details.IndexOf("data-paper-equations", StringComparison.Ordinal);
        equations.ShouldBeGreaterThan(details.LastIndexOf("data-paper-note", StringComparison.Ordinal), "the equations are not after the essay");
        var citation = details.IndexOf("data-paper-link", StringComparison.Ordinal);
        citation.ShouldBeGreaterThan(equations, "the equations are not before the citation");
        var block = details[equations..citation];
        PlainText(block).ShouldContain(PlainText(En.Lab10.PaperEquations));
        var lead = block.IndexOf("<p", StringComparison.Ordinal);
        foreach (var formula in En.Formulas.Lab10Paper)
        {
            block.IndexOf(formula.Value, StringComparison.Ordinal).ShouldBeGreaterThan(lead, "a formula is not in the equations block after its lead");
        }

        block.IndexOf(En.Formulas.Lab10Pde.Value, StringComparison.Ordinal)
            .ShouldBeGreaterThan(block.IndexOf(En.Formulas.Lab10Model.Value, StringComparison.Ordinal));

        // What you see (the Price tab's), Theory and Try this are in the island's prerender, in
        // reading order, after the readouts; Try this offers only Price's three items (DEC-274).
        var islandText = Text(island);
        islandText.ShouldContain(En.Lab10.WhatYouSeePrice);
        islandText.ShouldNotContain(En.Lab10.WhatYouSeeMonteCarlo);
        var whatYouSee = island.IndexOf("id=\"lab10-whatyousee-heading\"", StringComparison.Ordinal);
        var theory = island.IndexOf("id=\"lab10-theory-heading\"", StringComparison.Ordinal);
        var tryThis = island.IndexOf("id=\"lab10-trythis-heading\"", StringComparison.Ordinal);
        whatYouSee.ShouldBeGreaterThan(island.IndexOf("id=\"lab10-readouts-heading\"", StringComparison.Ordinal));
        theory.ShouldBeGreaterThan(whatYouSee);
        tryThis.ShouldBeGreaterThan(theory);
        foreach (var item in Lab10.Definition.TryThis.Where(item => (Lab10Tab)(int)item.Values[Lab10.TabId] != Lab10Tab.Hedging))
        {
            var offered = (Lab10Tab)(int)item.Values[Lab10.TabId] == Lab10Tab.Price;
            islandText.Contains(En.Lab10.TryThisTitle(item.Id), StringComparison.Ordinal).ShouldBe(offered, item.Id);
        }

        // Theory: the lead, the formulas as MathML, then the paragraph on mu (LAB10-2).
        islandText.ShouldContain(En.Lab10.TheoryLead);
        islandText.ShouldContain(En.Lab10.TheoryMu);
        // The model and the PDE are in the paper section only (spec Q-052, T1): Theory holds neither.
        var theorySection = island[theory..tryThis];
        theorySection.ShouldNotContain(En.Formulas.Lab10Model.Value);
        theorySection.ShouldNotContain(En.Formulas.Lab10Pde.Value);
        Text(theorySection).IndexOf(En.Lab10.TheoryMu, StringComparison.Ordinal)
            .ShouldBeGreaterThan(Text(theorySection).IndexOf(En.Lab10.TheoryLead, StringComparison.Ordinal));
        Regex.Matches(island, """<math xmlns="http://www.w3.org/1998/Math/MathML" display="(block|inline)">""").Count
            .ShouldBe(En.Formulas.Lab10Theory.Count + En.Formulas.Lab10HedgeTheory.Count + En.Formulas.Lab10Paper.Count,
                "the formulas are not MathML in the server's HTML");
        foreach (var formula in En.Formulas.Lab10Theory)
        {
            island.ShouldContain(formula.Value);
        }
    }

    [Fact]
    public async Task Get_Lab10_PaperCitationIsPlainTextWithoutScript()
    {
        using var client = CreateClient();

        var (response, html) = await GetBlackScholes(client);
        using var _ = response;
        var paper = Lab10Paper(Lab10IslandHtml(html));

        // The one citation line, plain text without a lead (spec Q-048, P2; DEC-418; spec Q-072): no
        // link, no address, no script; the line ends with the citation, with no language after it.
        Tags(paper, "a").ShouldBeEmpty();
        paper.ShouldNotContain("href", Case.Insensitive);
        paper.ShouldNotContain("doi", Case.Insensitive);

        var lines = Regex.Matches(paper, """<p\b[^>]*\bdata-paper-link\b[^>]*>(?<content>.*?)</p>""", RegexOptions.Singleline);
        lines.Count.ShouldBe(1);
        foreach (Match line in lines)
        {
            PlainText(line.Groups["content"].Value).ShouldBe(PlainText(AboutText.References[2]));
        }

        Tags(paper, "script").ShouldBeEmpty();
        Tags(html, "a").ShouldNotContain(tag => tag.Contains("doi.org"));
    }

    [Fact]
    public async Task Get_Lab10_PrerendersTheIslandAsWebAssemblyComponent()
    {
        using var client = CreateClient();

        var (response, html) = await GetBlackScholes(client);
        using var _ = response;

        var marker = Lab10IslandMarker(html);
        marker.GetProperty("type").GetString().ShouldBe("webassembly");
        marker.GetProperty("assembly").GetString().ShouldBe("Kmg.Lumini.Quant.Web");
        marker.GetProperty("prerenderId").GetString().ShouldNotBeNullOrEmpty();
        var island = Lab10IslandHtml(html);
        island.ShouldContain("<svg");
        island.ShouldContain("data-lab-stage");
        island.ShouldContain("data-lab-paper");
        island.ShouldContain("role=\"tablist\"");

        // The h1 stays static, outside the island; the canvas is not rendered before the module loads.
        island.ShouldNotContain("<h1");
        island.ShouldNotContain("<canvas");
    }

    [Fact]
    public async Task Get_Lab10_PrerendersControlsDisabled()
    {
        using var client = CreateClient();

        var (response, html) = await GetBlackScholes(client, "?" + Lab10SmallMonteCarlo);
        using var _ = response;
        var island = Lab10IslandHtml(html);

        var controls = Tags(island, "button").Concat(Tags(island, "input")).Concat(Tags(island, "select")).ToList();
        controls.Count.ShouldBeGreaterThan(20);
        controls.Where(tag => !Regex.IsMatch(tag, @"\sdisabled[\s=>/]")).ShouldBeEmpty("a control is not disabled");

        Regex.IsMatch(island, """<button\b[^>]*\baria-label="Share link"[^>]*>""").ShouldBeTrue("Share is not in the island");

        // The shared section's sliders in definition order, then the tab section's N on its
        // ladder, with the ids the perf tooling drives.
        Tags(island, "input").Where(tag => tag.Contains("type=\"range\"") && tag.Contains("data-lab-param="))
            .Select(tag => Regex.Match(tag, "data-lab-param=\"([^\"]*)\"").Groups[1].Value)
            .ShouldBe(["s0", "strike", "maturity", "rate", "sigma", "mu", "paths"]);
        foreach (var id in new[] { "lab10-maturity-range", "lab10-sigma-range", "lab10-paths-range", "lab10-scrubber" })
        {
            Tags(island, "input").ShouldContain(tag => tag.Contains($"id=\"{id}\""), $"#{id} is not in the island");
        }

        var paths = Tags(island, "input").Single(tag => tag.Contains("data-lab-param=\"paths\"") && tag.Contains("type=\"range\""));
        paths.ShouldContain($"max=\"{Lab10Controls.PathsLadder.Count - 1}\"");

        // The option and the measure as segmented controls.
        var radios = Tags(island, "button").Where(tag => tag.Contains("role=\"radio\"")).ToList();
        radios.Count(tag => tag.Contains("data-lab-param=\"type\"")).ShouldBe(2);
        radios.Count(tag => tag.Contains("data-lab-param=\"measure\"")).ShouldBe(2);
        var text = Text(island);
        foreach (var id in Lab10Controls.SharedParameterIds.Concat(Lab10Controls.TabParameterIds(Lab10Tab.MonteCarlo)))
        {
            var (name, _) = En.Lab10.ParameterLabelParts(id);
            text.ShouldContain(name);
        }

        text.ShouldContain(En.Lab10.MonteCarloUnderQHeading);
        text.ShouldContain(En.Lab10.MuMovesNothingUnderQ);

        // The four presets.
        Tags(island, "button").Count(tag => tag.Contains("data-preset=")).ShouldBe(4);
        foreach (var preset in Lab10.Definition.Presets)
        {
            text.ShouldContain(En.Lab10.PresetLabel(preset.Id));
        }

        Tags(island, "select").ShouldHaveSingleItem();
        Tags(island, "input").Count(tag => tag.Contains("aria-label=\"Progress\"")).ShouldBe(1);
    }

    [Fact]
    public async Task Get_Lab10_WithQuery_PrerendersThatState()
    {
        using var client = CreateClient();

        const string Query = "tab=monte-carlo&type=put&s0=110&strike=95&maturity=0.5&rate=0.02&sigma=0.3&paths=500&t=300&s=00c0ffee";
        var (response, html) = await GetBlackScholes(client, "?" + Query);
        using var _ = response;
        var island = Lab10IslandHtml(html);

        // The fields in percent for r and sigma (Q-044), the rest plain.
        Lab10Field(island, "s0").ShouldContain("value=\"110\"");
        Lab10Field(island, "strike").ShouldContain("value=\"95\"");
        Lab10Field(island, "maturity").ShouldContain("value=\"0.5\"");
        Lab10Field(island, "rate").ShouldContain("value=\"2\"");
        Lab10Field(island, "sigma").ShouldContain("value=\"30\"");
        Lab10Field(island, "paths").ShouldContain("value=\"500\"");
        Tags(island, "button").Single(tag => tag.Contains("data-lab-param=\"type\"") && tag.Contains("data-choice=\"1\""))
            .ShouldContain("aria-checked=\"true\"", customMessage: "Put is not checked");
        Text(island).ShouldContain("00c0ffee");

        // 300 of 500 paths, and the scrubber there.
        Text(Regex.Match(island, """<span\b[^>]*\bdata-readout="paths"[^>]*>(?<content>[^<]*)</span>""").Groups["content"].Value)
            .ShouldBe("300 / 500");
        var scrubber = Tags(island, "input").Single(tag => tag.Contains("aria-label=\"Progress\""));
        scrubber.ShouldContain("max=\"500\"");
        scrubber.ShouldContain("value=\"300\"");

        // The readouts and the summary are the session's own; the table's caption is led by Q.
        var (_, shown, _) = Lab10Prerendered(Query);
        var monteCarlo = shown.Snapshot.MonteCarlo.ShouldNotBeNull();
        Lab10Value(island, "estimate").TrimStart('≈').ShouldBe(Lab10ReadoutRoll.Format(Lab10Readout.Estimate, monteCarlo.Estimate.Value));
        Lab10Value(island, "montecarloprice").ShouldBe(Lab10ReadoutRoll.Format(Lab10Readout.MonteCarloPrice, monteCarlo.Theory.Price));
        Lab10Summary(island).ShouldBe(Text(Lab10StageFrame.Summary(shown.Snapshot, shown.Parameters, En.Lab10)));
        Text(island).ShouldContain($"<caption class=\"sr-only\">{En.Lab10.MonteCarloReadoutCaption(Lab10Measure.Q)}</caption>");
        island.ShouldNotContain("data-notice=", Case.Sensitive, "a clean link shows a notice");
    }

    [Fact]
    public async Task Get_Lab10_InvalidQuery_PrerendersTheNotice()
    {
        using var client = CreateClient();

        var (response, html) = await GetBlackScholes(client, "?strike=999&s=xyz");
        using var _ = response;
        var island = Lab10IslandHtml(html);

        var notice = Regex.Match(island, """<div\b[^>]*\bdata-notice="rejected"[^>]*>(?<content>.*?)</button>""", RegexOptions.Singleline);
        notice.Success.ShouldBeTrue("the rejected notice is not in the prerender");
        Text(notice.Groups["content"].Value)
            .ShouldContain("Some settings in this link were not valid, so their default values are used: Strike K, Seed.");
        notice.Groups["content"].Value.ShouldContain("aria-label=\"Dismiss notice\"");

        // The defaults are used.
        Lab10Field(island, "strike").ShouldContain("value=\"100\"");
    }

    [Fact]
    public async Task Get_Lab10_HasNoscriptNotice()
    {
        using var client = CreateClient();

        var (response, html) = await GetBlackScholes(client);
        using var _ = response;

        var noscript = Regex.Match(html, @"<noscript\b[^>]*>(?<content>.*?)</noscript>", RegexOptions.Singleline);
        noscript.Success.ShouldBeTrue("the page has no <noscript>");
        Text(noscript.Groups["content"].Value)
            .ShouldContain("The interactive lab needs JavaScript. Without it you see this view as a still picture.");
        Lab10IslandHtml(html).ShouldNotContain("<noscript");
    }

    [Fact]
    public async Task Get_Lab10_CarriesNonceNoindexAndNoSetCookie()
    {
        using var client = CreateClient();

        var (response, html) = await GetBlackScholes(client, "?" + Lab10SmallMonteCarlo);
        using var _ = response;

        BootScriptNonce(html).ShouldBe(NonceFromHeader(response));
        Regex.IsMatch(html, """<meta\s+name="robots"\s+content="noindex"\s*/?>""")
            .ShouldBeTrue("the robots noindex meta is not in the page");
        response.Headers.Contains("Set-Cookie").ShouldBeFalse();
        ShouldBePrivateAndNoCache(response);
    }

    [Fact]
    public async Task Get_Lab10_TabStripIsLinksWithTablistRoles()
    {
        using var client = CreateClient();

        var (response, html) = await GetBlackScholes(client, "?strike=120");
        using var _ = response;
        var island = Lab10IslandHtml(html);

        // One tablist after the paper header and before the stage, its tabs plain links - never
        // disabled, so they work without script (DEC-314).
        var tablist = Tags(island, "div").Where(tag => tag.Contains("role=\"tablist\"")).ShouldHaveSingleItem();
        tablist.ShouldContain("data-enhance-nav=\"false\"");
        var strip = island.IndexOf("role=\"tablist\"", StringComparison.Ordinal);
        strip.ShouldBeGreaterThan(island.IndexOf("data-lab-paper", StringComparison.Ordinal));
        strip.ShouldBeLessThan(island.IndexOf("data-lab-stage", StringComparison.Ordinal));

        var tabs = Lab10Tabs(island);
        tabs.Count.ShouldBe(3);
        tabs[0].ShouldContain("id=\"lab10-tab-price\"");
        tabs[1].ShouldContain("id=\"lab10-tab-monte-carlo\"");
        PlainText(Regex.Match(island, """<a\b[^>]*\bid="lab10-tab-price"[^>]*>(?<label>.*?)</a>""", RegexOptions.Singleline).Groups["label"].Value)
            .ShouldBe(En.Lab10.PriceTab);
        PlainText(Regex.Match(island, """<a\b[^>]*\bid="lab10-tab-monte-carlo"[^>]*>(?<label>.*?)</a>""", RegexOptions.Singleline).Groups["label"].Value)
            .ShouldBe(En.Lab10.MonteCarloTab);
        tabs[0].ShouldContain("aria-selected=\"true\"");
        tabs[0].ShouldContain("tabindex=\"0\"");
        tabs[1].ShouldContain("aria-selected=\"false\"");
        tabs[1].ShouldContain("tabindex=\"-1\"");
        foreach (var tab in tabs)
        {
            tab.ShouldContain("aria-controls=\"lab10-tabpanel\"");
            tab.ShouldContain("data-lab-param=\"tab\"");
            Regex.IsMatch(tab, @"\sdisabled[\s=>/]").ShouldBeFalse();
        }

        // Each link opens that tab's canonical state with the current values (the strike kept),
        // on an absolute path.
        var hrefs = tabs.Select(tab => WebUtility.HtmlDecode(Regex.Match(tab, "\\bhref=\"([^\"]*)\"").Groups[1].Value)).ToList();
        hrefs.ShouldAllBe(href => href.StartsWith(BlackScholesPath + "?", StringComparison.Ordinal));
        hrefs[0].ShouldNotContain("tab=");
        hrefs[0].ShouldContain("strike=120");
        hrefs[1].ShouldContain("tab=monte-carlo");
        hrefs[1].ShouldContain("strike=120");
        hrefs[1].ShouldNotContain("&t=");
        Tags(island, "script").ShouldBeEmpty();
    }

    [Fact]
    public async Task Get_Lab10_MonteCarloTabQuery_PrerendersThatTabWithPlaybackBar()
    {
        using var client = CreateClient();

        var (response, html) = await GetBlackScholes(client, "?" + Lab10SmallMonteCarlo);
        using var _ = response;
        var island = Lab10IslandHtml(html);

        Lab10SelectedTab(island).ShouldBe("lab10-tab-monte-carlo");
        Lab10StageTag(island).ShouldContain("aria-labelledby=\"lab10-tab-monte-carlo\"");
        island.ShouldContain("aria-label=\"Playback\"");
        Lab10Chart(island, "convergence").ShouldContain("data-trace");
        Lab10Chart(island, "distribution").ShouldContain("data-bar");
        island.ShouldNotContain("data-chart=\"price\"");
        Text(island).ShouldContain(En.Lab10.WhatYouSeeMonteCarlo);
        Text(island).ShouldContain(En.Lab10.PathsProgress(200, 200));

        // Try this offers only the Monte Carlo tab's items (DEC-274).
        foreach (var item in Lab10.Definition.TryThis.Where(item => (Lab10Tab)(int)item.Values[Lab10.TabId] != Lab10Tab.Hedging))
        {
            var offered = (Lab10Tab)(int)item.Values[Lab10.TabId] == Lab10Tab.MonteCarlo;
            Text(island).Contains(En.Lab10.TryThisTitle(item.Id), StringComparison.Ordinal).ShouldBe(offered, item.Id);
        }
    }

    [Fact]
    public async Task Get_Lab10_PriceTab_PrerendersNoPlaybackBar()
    {
        using var client = CreateClient();

        var (response, html) = await GetBlackScholes(client, "?paths=500");
        using var _ = response;
        var island = Lab10IslandHtml(html);

        Lab10SelectedTab(island).ShouldBe("lab10-tab-price");
        island.ShouldNotContain("aria-label=\"Playback\"");
        island.ShouldNotContain("id=\"lab10-scrubber\"");
        Tags(island, "select").ShouldBeEmpty();

        // No tab section on Price (DEC-271 amended): no N, no measure; mu's line says it moves nothing.
        Tags(island, "input").ShouldNotContain(tag => tag.Contains("data-lab-param=\"paths\""));
        Tags(island, "input").ShouldNotContain(tag => tag.Contains("data-lab-param=\"measure\""));
        Text(island).ShouldContain(En.Lab10.MuMovesNothingOnPrice);
        island.ShouldNotContain("data-tab-section");
    }

    [Fact]
    public async Task Get_Lab10_TabPanelIsTheStageRegion()
    {
        using var client = CreateClient();

        var (response, html) = await GetBlackScholes(client);
        using var _ = response;
        var island = Lab10IslandHtml(html);

        // One real tabpanel element: the stage's root figure, labelled by the active tab and
        // controlled by every tab.
        Regex.Matches(html, """\brole="tabpanel""").Count.ShouldBe(1);
        var stage = Lab10StageTag(island);
        stage.ShouldContain("role=\"tabpanel\"");
        stage.ShouldContain("id=\"lab10-tabpanel\"");
        stage.ShouldContain("aria-labelledby=\"lab10-tab-price\"");
        Lab10Tabs(island).ShouldAllBe(tab => tab.Contains("aria-controls=\"lab10-tabpanel\""));
    }

    [Fact]
    public async Task Get_Lab10_PrerendersValueCurvePayoffAndMarker()
    {
        using var client = CreateClient();

        var (response, html) = await GetBlackScholes(client);
        using var _ = response;
        var island = Lab10IslandHtml(html);
        var chart = Lab10Chart(island, "price");

        // The value curve and the payoff at 241 spots in two decimals, as the session's model has them.
        var (_, shown, model) = Lab10Prerendered(string.Empty);
        var price = model.Price.ShouldNotBeNull();
        var (curve, payoff) = Lab10StageSvg.CurveAndPayoff(price);
        Tags(chart, "polyline").Single(tag => tag.Contains("data-value-curve")).ShouldContain($"points=\"{curve}\"");
        Tags(chart, "polyline").Single(tag => tag.Contains("data-payoff")).ShouldContain($"points=\"{payoff}\"");
        curve.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length.ShouldBe(Lab10PriceChartModel.CurvePointCount);

        // The marker at (S0, price) labelled with the price, the strike line and the Ke^(-rT) tick.
        Tags(chart, "circle").ShouldHaveSingleItem().ShouldContain("data-marker");
        var label = Regex.Match(chart, """<span\b[^>]*\bdata-label="value"[^>]*>(?<text>[^<]*)</span>""");
        label.Success.ShouldBeTrue("the price label is not in the chart");
        label.Groups["text"].Value.ShouldBe(NumberFormat.Plain(Math.Round(shown.Snapshot.Pricing.Price, 2, MidpointRounding.AwayFromZero)));
        Tags(chart, "line").ShouldContain(tag => tag.Contains("data-strike"));
        Tags(chart, "line").ShouldContain(tag => tag.Contains("data-parity-tick"));
        Text(chart).ShouldContain(En.Lab10.PriceHeading);
        Text(chart).ShouldContain($"aria-label=\"{En.Lab10.PriceChartLabel}\"");
        Lab10Summary(island).ShouldBe(Text(Lab10StageFrame.Summary(shown.Snapshot, shown.Parameters, En.Lab10)));
        Lab10Summary(island).ShouldStartWith(En.Lab.UnderQ);
    }

    [Fact]
    public async Task Get_Lab10_PrerendersQBadgeOnPriceAndPBadgeUnderMeasureP()
    {
        using var client = CreateClient();

        // Price: the Q pill after the heading and the Q badge on the readouts; no P anywhere.
        var (priceResponse, priceHtml) = await GetBlackScholes(client);
        using (priceResponse)
        {
            var island = Lab10IslandHtml(priceHtml);
            Lab10Chart(island, "price").ShouldContain("data-measure-pill=\"Q\"");
            island.ShouldNotContain("data-measure-pill=\"P\"");
            Text(island).ShouldContain($"aria-label=\"{En.Lab.MeasureQ}\"");
            Text(island).ShouldNotContain($"aria-label=\"{En.Lab.MeasureP}\"");
            Text(island).ShouldContain($"<caption class=\"sr-only\">{En.Lab10.PriceReadoutCaption}</caption>");
        }

        // Monte Carlo under P: the P pill after both headings, the P badge on the readouts; the
        // price line keeps its Q pill; the charts' names lead with Under P.
        var (response, html) = await GetBlackScholes(client, "?" + Lab10SmallMonteCarlo + "&measure=p");
        using var _ = response;
        var monteCarlo = Lab10IslandHtml(html);
        var convergence = Lab10Chart(monteCarlo, "convergence");
        var distribution = Lab10Chart(monteCarlo, "distribution");
        convergence.ShouldContain("data-measure-pill=\"P\"");
        convergence.ShouldContain("data-measure-pill=\"Q\"");
        distribution.ShouldContain("data-measure-pill=\"P\"");
        Text(convergence).ShouldContain($"aria-label=\"{En.Lab10.ConvergenceChartLabel(Lab10Measure.P)}\"");
        Text(distribution).ShouldContain($"aria-label=\"{En.Lab10.DistributionChartLabel(Lab10Measure.P)}\"");
        En.Lab10.ConvergenceChartLabel(Lab10Measure.P).ShouldStartWith(En.Lab.UnderP);
        Text(monteCarlo).ShouldContain($"aria-label=\"{En.Lab.MeasureP}\"");
        Text(monteCarlo).ShouldContain($"<caption class=\"sr-only\">{En.Lab10.MonteCarloReadoutCaption(Lab10Measure.P)}</caption>");
        Text(monteCarlo).ShouldContain(En.Lab10.MonteCarloUnderPHeading);
    }

    [Fact]
    public async Task Get_Lab10_UnderP_PrerendersNotTheArbitrageFreePriceCaption()
    {
        using var client = CreateClient();

        var (response, html) = await GetBlackScholes(client, "?" + Lab10SmallMonteCarlo + "&measure=p&mu=0.2");
        using var _ = response;
        var island = Lab10IslandHtml(html);

        // The convergence chart's caption row, the Expected under P line and the summary's end.
        var convergence = Lab10Chart(island, "convergence");
        PlainText(convergence).ShouldContain(En.Lab10.UnderPCaption);
        Tags(convergence, "line").ShouldContain(tag => tag.Contains("data-expected-line"));
        Lab10Summary(island).ShouldStartWith(En.Lab.UnderP);
        Lab10Summary(island).ShouldEndWith(En.Lab10.UnderPCaption);
        Lab10Value(island, "expectedunderp").ShouldNotBe(NumberFormat.Undefined);

        // Under Q the caption is not there.
        var (qResponse, qHtml) = await GetBlackScholes(client, "?" + Lab10SmallMonteCarlo);
        using (qResponse)
        {
            Text(Lab10IslandHtml(qHtml)).ShouldNotContain(En.Lab10.UnderPCaption);
        }
    }

    [Fact]
    public async Task Get_Lab10_PriceSvgIsAtMost128KB()
    {
        using var client = CreateClient();

        var (response, html) = await GetBlackScholes(client);
        using var _ = response;

        var chart = Lab10Chart(Lab10IslandHtml(html), "price");
        var svg = Regex.Match(chart, @"<svg\b[^>]*\bviewBox=""0 0 800 400""[^>]*>.*?</svg>", RegexOptions.Singleline);
        svg.Success.ShouldBeTrue("the price chart has no plot SVG");
        Encoding.UTF8.GetByteCount(svg.Value).ShouldBeLessThanOrEqualTo(128 * 1024);
    }

    [Fact]
    public async Task Get_Lab10_TabStripHasThreeTabs()
    {
        using var client = CreateClient();

        var (response, html) = await GetBlackScholes(client, "?" + Lab10SmallHedging);
        using var _ = response;
        var island = Lab10IslandHtml(html);

        // "Price", "Monte Carlo" and "Hedging" (DEC-271); a tab=hedging link opens Hedging, its tab
        // selected and the stage labelled by it.
        var tabs = Lab10Tabs(island);
        tabs.Count.ShouldBe(3);
        tabs[2].ShouldContain("id=\"lab10-tab-hedging\"");
        PlainText(Regex.Match(island, """<a\b[^>]*\bid="lab10-tab-hedging"[^>]*>(?<label>.*?)</a>""", RegexOptions.Singleline).Groups["label"].Value)
            .ShouldBe(En.Lab10.HedgingTab);
        Lab10SelectedTab(island).ShouldBe("lab10-tab-hedging");
        Lab10StageTag(island).ShouldContain("aria-labelledby=\"lab10-tab-hedging\"");
        tabs[2].ShouldContain("aria-controls=\"lab10-tabpanel\"");

        // Each tab's link keeps the current values on its own tab; the Hedging link names it.
        var hrefs = tabs.Select(tab => WebUtility.HtmlDecode(Regex.Match(tab, "\\bhref=\"([^\"]*)\"").Groups[1].Value)).ToList();
        hrefs[0].ShouldNotContain("tab=");
        hrefs[1].ShouldContain("tab=monte-carlo");
        hrefs[2].ShouldContain("tab=hedging");
        hrefs.ShouldAllBe(href => href.Contains("hpaths=20"));

        // The panel's Hedging section and the step playback bar.
        Text(island).ShouldContain(En.Lab10.HedgingHeading);
        Tags(island, "input").ShouldContain(tag => tag.Contains("id=\"lab10-hpaths-range\""));
        island.ShouldContain("data-lab-choice=\"rebal\"");
        Tags(island, "input").ShouldContain(tag => tag.Contains("id=\"lab10-hvol\"") && tag.Contains("checked"));
        Tags(island, "input").ShouldNotContain(tag => tag.Contains("id=\"lab10-sigmah-range\""));
        island.ShouldContain("aria-label=\"Playback\"");
        Text(island).ShouldContain(En.Lab06.StepsProgress(63, 63));
        Text(island).ShouldContain(En.Lab10.WhatYouSeeHedging);
    }

    [Fact]
    public async Task Get_Lab10_HedgingTabQuery_PrerendersPathRowsHistogramAndSpread()
    {
        using var client = CreateClient();

        var (response, html) = await GetBlackScholes(client, "?" + Lab10SmallHedging);
        using var _ = response;
        var island = Lab10IslandHtml(html);
        var (session, shown, model) = Lab10Prerendered(Lab10SmallHedging);
        var hedge = model.Hedge.ShouldNotBeNull();

        // The three rows on the model's points: path 1's price over the strike line, the hedge
        // and the model value, the delta; then the histogram's bars and the spread's markers and
        // reference line.
        var price = Lab10Chart(island, "hedge-price");
        Lab10PointCount(Tags(price, "polyline").Single(tag => tag.Contains("data-hedge-price"))).ShouldBe(hedge.PointCount);
        hedge.PointCount.ShouldBe(64);
        Tags(price, "line").ShouldContain(tag => tag.Contains("data-strike"));
        Tags(price, "path").ShouldContain(tag => tag.Contains("data-hedge-dates"));
        var value = Lab10Chart(island, "hedge-value");
        Tags(value, "polyline").ShouldContain(tag => tag.Contains("data-hedge-portfolio"));
        Tags(value, "polyline").ShouldContain(tag => tag.Contains("data-hedge-model-value"));
        Tags(value, "line").ShouldContain(tag => tag.Contains("data-hedge-gap"));
        Tags(Lab10Chart(island, "hedge-delta"), "polyline").ShouldContain(tag => tag.Contains("data-hedge-delta"));
        var error = Lab10Chart(island, "hedge-error");
        Tags(error, "rect").Count(tag => tag.Contains("data-bar")).ShouldBeGreaterThan(0);
        Tags(error, "rect").Count(tag => tag.Contains("data-bar")).ShouldBeLessThanOrEqualTo(Lab10HedgeChartModel.BarCount);
        PlainText(error).ShouldContain(En.Lab10.HedgeErrorCaptionAtMaturity);
        var spread = Lab10Chart(island, "hedge-spread");
        Tags(spread, "circle").Count.ShouldBe(Lab10HedgeChartModel.SpreadPointCount);
        Tags(spread, "circle").Count(tag => tag.Contains("data-hedge-marker=\"selected\"")).ShouldBe(1);
        Tags(spread, "polyline").ShouldContain(tag => tag.Contains("data-hedge-reference"));
        PlainText(spread).ShouldContain(En.Lab10.SpreadCaptionAtMaturity);
        Text(island).ShouldContain($"aria-label=\"{En.Lab10.SpreadChartLabel}\"");

        // The readouts at maturity: the time, the rebalances, the premium and the hedge error's
        // mean and spread; the summary with path 1's values.
        Lab10Value(island, "time").ShouldBe(En.Lab10.TimeProgress(0.25, 0.25));
        Lab10Value(island, "meanhedgeerror").ShouldNotBe(NumberFormat.Undefined);
        Lab10Value(island, "hedgeerrorspread").ShouldNotBe(NumberFormat.Undefined);
        var pathOne = Lab10StageFrame.PathOneOf(shown, session.Computation).ShouldNotBeNull();
        Lab10Summary(island).ShouldBe(Text(Lab10StageFrame.Summary(shown.Snapshot, shown.Parameters, En.Lab10, pathOne)));
        Lab10Summary(island).ShouldStartWith(En.Lab.UnderP);

        // Try this offers the four Hedging items only (DEC-274).
        foreach (var item in Lab10.Definition.TryThis)
        {
            var offered = (Lab10Tab)(int)item.Values[Lab10.TabId] == Lab10Tab.Hedging;
            Text(island).Contains(En.Lab10.TryThisTitle(item.Id), StringComparison.Ordinal).ShouldBe(offered, item.Id);
        }
    }

    [Fact]
    public async Task Get_Lab10_HedgingDisabled_PrerendersReasonAndNoPlaybackBar()
    {
        using var client = CreateClient();

        foreach (var query in new[] { "tab=hedging&maturity=0", "tab=hedging&sigma=0" })
        {
            var (response, html) = await GetBlackScholes(client, "?" + query);
            using var _ = response;
            var island = Lab10IslandHtml(html);

            // The disabled text in place of the charts, no playback bar, the readouts' reason and
            // the summary saying why, with no lead.
            Text(Regex.Match(island, """<div\b[^>]*\bdata-hedge-disabled\b[^>]*>(?<text>[^<]*)</div>""").Groups["text"].Value)
                .ShouldBe(En.Lab10.HedgingDisabled, query);
            island.ShouldNotContain("data-chart=\"hedge-price\"");
            island.ShouldNotContain("aria-label=\"Playback\"");
            island.ShouldNotContain("id=\"lab10-scrubber\"");
            Lab10Summary(island).ShouldBe(En.Lab10.HedgingDisabled);
            Lab10Value(island, "meanhedgeerror").ShouldStartWith(NumberFormat.Undefined);
            Text(island).ShouldContain(En.Lab10.HedgingDisabledReason);
            island.ShouldNotContain("data-legend-group=\"hedge-price\"");
        }
    }

    [Fact]
    public async Task Get_Lab10_Hedging_PrerendersPBadgesAndQOnModelValue()
    {
        using var client = CreateClient();

        // Under Q too: the tab is under P whatever the measure (DEC-296).
        var (response, html) = await GetBlackScholes(client, "?" + Lab10SmallHedging + "&measure=q");
        using var _ = response;
        var island = Lab10IslandHtml(html);

        // P on the path rows and the hedge error; on the value row P on the hedge, Q on the model value.
        Lab10Chart(island, "hedge-price").ShouldContain("data-measure-pill=\"P\"");
        Lab10Chart(island, "hedge-price").ShouldNotContain("data-measure-pill=\"Q\"");
        Lab10Chart(island, "hedge-error").ShouldContain("data-measure-pill=\"P\"");
        var value = Lab10Chart(island, "hedge-value");
        Regex.IsMatch(value, """data-curve-label="portfolio"[^>]*>\s*<svg\b[^>]*>\s*<g\b[^>]*data-measure-pill="P""").ShouldBeTrue("the hedge has no P pill");
        Regex.IsMatch(value, """data-curve-label="model-value"[^>]*>\s*<svg\b[^>]*>\s*<g\b[^>]*data-measure-pill="Q""").ShouldBeTrue("the model value has no Q pill");

        // The readouts: P badge on the table, P on the hedge error, Q on the premium; the caption under P.
        var readouts = Regex.Match(island, """<section\b[^>]*\baria-labelledby="lab10-readouts-heading".*?</section>""", RegexOptions.Singleline).Value;
        Text(readouts).ShouldContain($"<caption class=\"sr-only\">{En.Lab10.HedgingReadoutCaption}</caption>");
        Text(Lab10ReadoutName(readouts, "premium")).ShouldContain($"aria-label=\"{En.Lab.MeasureQ}\"");
        Text(Lab10ReadoutName(readouts, "premium")).ShouldNotContain($"aria-label=\"{En.Lab.MeasureP}\"");
        Text(Lab10ReadoutName(readouts, "meanhedgeerror")).ShouldContain($"aria-label=\"{En.Lab.MeasureP}\"");

        // Every chart's name leads with Under P (DEC-315).
        foreach (var (chart, label) in new[]
        {
            ("hedge-price", En.Lab10.HedgePriceChartLabel), ("hedge-value", En.Lab10.HedgeValueChartLabel),
            ("hedge-delta", En.Lab10.HedgeDeltaChartLabel), ("hedge-error", En.Lab10.HedgeErrorChartLabel),
            ("hedge-spread", En.Lab10.SpreadChartLabel),
        })
        {
            label.ShouldStartWith(En.Lab.UnderP);
            Text(Lab10Chart(island, chart)).ShouldContain($"aria-label=\"{label}\"", Case.Sensitive, chart);
        }
    }

    [Fact]
    public async Task Get_Lab10_HedgingAboveWarningLevel_PrerendersNoDataWithCaption()
    {
        using var client = CreateClient();

        // M 1 000 x 252 steps is above the hedge level: nothing computed in advance (rule 3, DEC-54).
        const string Query = "tab=hedging&hpaths=1000&t=252";
        ((long)1_000 * 252).ShouldBeGreaterThan(Lab10.HedgeWorkWarningLevel);
        var (response, html) = await GetBlackScholes(client, "?" + Query);
        using var _ = response;
        var island = Lab10IslandHtml(html);

        // The axes, the strike, the reference line and the empty histogram with the caption; no
        // path, no bar, no marker.
        var price = Lab10Chart(island, "hedge-price");
        PlainText(price).ShouldContain(En.Lab.AboveLevelCaption);
        Tags(price, "line").ShouldContain(tag => tag.Contains("data-strike"));
        island.ShouldNotContain("data-hedge-price");
        island.ShouldNotContain("data-hedge-portfolio");
        Tags(Lab10Chart(island, "hedge-error"), "rect").ShouldNotContain(tag => tag.Contains("data-bar"));
        island.ShouldNotContain("data-hedge-marker");
        Tags(Lab10Chart(island, "hedge-spread"), "polyline").ShouldContain(tag => tag.Contains("data-hedge-reference"));

        // The empirical readouts "—" with the reason, the premium its value, the summary and the
        // work-warning line under Paths M.
        Lab10Value(island, "meanhedgeerror").ShouldStartWith(NumberFormat.Undefined);
        Text(island).ShouldContain(En.Lab.AboveLevelReason);
        Lab10Value(island, "premium").ShouldNotBe(NumberFormat.Undefined);
        Lab10Summary(island).ShouldBe(Text(En.Lab10.HedgingAboveLevelSummary(Lab10Session.Open(
            En, Query).Parameters)));
        Text(island).ShouldContain(En.Lab10.HedgeWorkWarning(1_000, 252));
    }

    [Fact]
    public async Task Get_Lab10_HedgingSvgIsAtMost256KB()
    {
        using var client = CreateClient();

        // The largest SVG at or below the level: T 3 (756 steps), daily, M 33 (24 948 path-steps),
        // at maturity - every row at 756 points.
        const string Query = "tab=hedging&maturity=3&rebal=daily&hpaths=33&t=756";
        ((long)33 * 756).ShouldBeLessThanOrEqualTo(Lab10.HedgeWorkWarningLevel);
        var (response, html) = await GetBlackScholes(client, "?" + Query);
        using var _ = response;
        var island = Lab10IslandHtml(html);

        var start = island.IndexOf("data-chart=\"hedge-price\"", StringComparison.Ordinal);
        var end = island.IndexOf("<figcaption", start, StringComparison.Ordinal);
        start.ShouldBeGreaterThan(0);
        end.ShouldBeGreaterThan(start);
        var charts = island[start..end];
        foreach (var series in new[] { "data-hedge-price", "data-hedge-portfolio", "data-hedge-model-value" })
        {
            Lab10PointCount(Tags(charts, "polyline").Single(tag => tag.Contains(series))).ShouldBeGreaterThanOrEqualTo(756, series);
        }

        Encoding.UTF8.GetByteCount(charts).ShouldBeLessThanOrEqualTo(256 * 1024);
    }
}
