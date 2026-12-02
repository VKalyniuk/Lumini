using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Bff.IntegrationTests;

// The LAB15 page (spec Q-069, task 6): static SSR around a prerendered WebAssembly island whose
// second root is the paper header (Heston 1993, English); the stage, headed by the shared-model line
// with the Q badge, draws the smile, the term structure and the surface as inline SVG, the readouts
// end with the Feller readout. Q-070 lists the page: the catalogue card, the Labs menu, About and
// Methodology; and (task 7) adds the tab strip "Smile", "Paths", the Paths tab's charts, check
// readouts and controls, and its playback bar, none on Smile. Runs stay at the 41 Smile items or
// 100 paths of 52 steps; queries are built from Lab15.Definition.
public partial class QuantBffHostTests
{
    private const string HestonPath = "/labs/" + Lab15.Slug;

    private const string Lab15LabTypeName = "Kmg.Lumini.Quant.Web.Labs.Lab15Lab";

    // The masked cells' state (the copy's Manual verification): xi 1.5, T 0.1.
    private static readonly string MaskedQuery = Lab15Query((Lab15.VolOfVolId, "1.5"), (Lab15.MaturityId, "0.1"));

    // The Paths tab below the level (spec Q-070, *Acceptance*), at its end: 100 paths of 52 steps
    // played to 100 (a link without t opens Paths at 0).
    private const string Lab15PathsQuery = "tab=paths&paths=100&steps=52&t=100";

    private async Task<(HttpResponseMessage Response, string Html)> GetHeston(HttpClient client, string query = "")
    {
        var response = await client.GetAsync(HestonPath + query, Cancellation);
        var html = await response.Content.ReadAsStringAsync(Cancellation);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (response, html);
    }

    // A query of LAB15 values by parameter id, each under its link key from the definition.
    private static string Lab15Query(params (string Id, string Value)[] values) =>
        string.Join('&', values.Select(value => $"{Lab15.Definition.Parameter(value.Id).Key}={value.Value}"));

    // The start marker of the Lab15Lab island.
    private static Match Lab15IslandStart(string html) =>
        ComponentMarker.Matches(html)
            .Where(match => JsonDocument.Parse(match.Groups["json"].Value).RootElement
                .TryGetProperty("typeName", out var typeName) && typeName.GetString() == Lab15LabTypeName)
            .ToList()
            .ShouldHaveSingleItem("the page holds not exactly one Lab15Lab island marker");

    private static JsonElement Lab15IslandMarker(string html) =>
        JsonDocument.Parse(Lab15IslandStart(html).Groups["json"].Value).RootElement;

    // The island's prerendered HTML, between its start marker and the end marker of its prerender id.
    private static string Lab15IslandHtml(string html)
    {
        var start = Lab15IslandStart(html);
        var prerenderId = Lab15IslandMarker(html).GetProperty("prerenderId").GetString();
        prerenderId.ShouldNotBeNullOrEmpty();
        var end = html.IndexOf($"<!--Blazor:{{\"prerenderId\":\"{prerenderId}\"}}-->", start.Index + start.Length, StringComparison.Ordinal);
        end.ShouldBeGreaterThan(start.Index, "the island's end marker is not in the page");
        return html[(start.Index + start.Length)..end];
    }

    // The stage figure: from its opening tag to its end.
    private static string Lab15StageFigure(string island)
    {
        var start = Regex.Match(island, """<figure\b[^>]*\bdata-lab-stage\b[^>]*>""");
        start.Success.ShouldBeTrue("the stage is not in the island");
        var end = island.IndexOf("</figure>", start.Index, StringComparison.Ordinal);
        end.ShouldBeGreaterThan(start.Index);
        return island[start.Index..(end + "</figure>".Length)];
    }

    // The wrapper of a LAB15 chart (data-chart="smile", "term" or "surface"): up to the next chart or the legend.
    private static string Lab15Chart(string island, string chart)
    {
        var start = Regex.Match(island, $"""<div\b[^>]*\bdata-chart="{chart}"[^>]*>""");
        start.Success.ShouldBeTrue($"the {chart} chart is not in the island");
        var next = island.IndexOf("data-chart=", start.Index + start.Length, StringComparison.Ordinal);
        var end = next < 0 ? island.IndexOf("<figcaption", start.Index, StringComparison.Ordinal) : next;
        end.ShouldBeGreaterThan(start.Index);
        return island[start.Index..end];
    }

    // The paper header's content: from its root element to the tab strip.
    private static string Lab15Paper(string island)
    {
        var root = Regex.Match(island, """<div\b[^>]*\bdata-lab-paper\b[^>]*>""");
        root.Success.ShouldBeTrue("the paper header is not in the island");
        var end = island.IndexOf("role=\"tablist\"", root.Index, StringComparison.Ordinal);
        end.ShouldBeGreaterThan(root.Index);
        return island[root.Index..end];
    }

    // The readouts section, from its root to its end.
    private static string Lab15Readouts(string island)
    {
        var readouts = Regex.Match(island, """<section\b[^>]*\baria-labelledby="lab15-readouts-heading"[^>]*>.*?</section>""", RegexOptions.Singleline);
        readouts.Success.ShouldBeTrue("the readouts are not in the island");
        return readouts.Value;
    }

    // The summary sentence the charts are described by (A11Y-04).
    private static string Lab15Summary(string island)
    {
        var summary = Regex.Match(island, """<p\b[^>]*\bid="lab15-summary"[^>]*>(?<text>.*?)</p>""", RegexOptions.Singleline);
        summary.Success.ShouldBeTrue("the summary is not in the island");
        return Text(summary.Groups["text"].Value).Trim();
    }

    // The field of a LAB15 parameter.
    private static string Lab15Field(string island, string id) =>
        Tags(island, "input").Single(tag => tag.Contains($"id=\"lab15-{id}-field\""));

    // The secondary text beside a LAB15 field (LabSlider.SecondaryText).
    private static string Lab15Secondary(string island, string id)
    {
        var secondary = Regex.Match(island, $"""<span\b[^>]*\bid="lab15-{id}-secondary"[^>]*>(?<text>[^<]*)</span>""");
        secondary.Success.ShouldBeTrue($"the {id} field has no secondary text");
        return Text(secondary.Groups["text"].Value);
    }

    // The session the prerender opens for a query, its shown result and its chart model.
    private static (Lab15Session Session, Lab15Result Shown, Lab15ChartModel Model) Lab15Prerendered(string? query)
    {
        var session = Lab15Session.Open(En, query);
        var shown = session.Shown.ShouldNotBeNull();
        return (session, shown, Lab15ChartModel.From(shown.Snapshot, shown.Parameters, computation: session.Computation));
    }

    // The tabs of the strip, in order: each a link with role="tab".
    private static IReadOnlyList<string> Lab15Tabs(string island) =>
        Tags(island, "a").Where(tag => tag.Contains("role=\"tab\"")).ToList();

    // The id of the selected tab.
    private static string Lab15SelectedTab(string island) =>
        Regex.Match(Lab15Tabs(island).Single(tag => tag.Contains("aria-selected=\"true\"")), "\\bid=\"([^\"]*)\"").Groups[1].Value;

    // The stage figure's opening tag.
    private static string Lab15StageTag(string island) =>
        Tags(island, "figure").Where(tag => tag.Contains("data-lab-stage")).ShouldHaveSingleItem();

    [Fact]
    public async Task Get_Lab15_RendersTitlePaperExplanationAndFormulasOnTheServer()
    {
        using var client = CreateClient();

        var (response, html) = await GetHeston(client);
        using var _ = response;
        var text = Text(html);

        text.ShouldContain($"<title>{En.Catalogue.Lab15Title} - Quant</title>");
        Regex.IsMatch(text, $"""<meta\s+name="description"\s+content="{Regex.Escape(En.Lab15.Description)}"\s*/?>""")
            .ShouldBeTrue("the meta description is not in the page");
        Regex.IsMatch(text, $@"<h1\b[^>]*>{Regex.Escape(En.Catalogue.Lab15Title)}</h1>").ShouldBeTrue("the static h1 is not in the page");

        // Caveats are static, after the island.
        var island = Lab15IslandHtml(html);
        var after = Text(html[(html.IndexOf(island, StringComparison.Ordinal) + island.Length)..]);
        after.ShouldContain("Caveats");
        foreach (var caveat in En.Lab15.Caveats)
        {
            after.ShouldContain(caveat);
        }

        // The paper section (Heston 1993; DEC-454; DEC-596): the summary, every paragraph of the essay, the
        // citation as plain text with no language after it.
        var paper = Lab15Paper(island);
        var year = Regex.Match(paper, """<summary\b[^>]*>(?<year>.*?)</summary>""", RegexOptions.Singleline);
        year.Success.ShouldBeTrue("the paper section has no summary");
        PlainText(year.Groups["year"].Value).ShouldBe("1993 · About the paper");
        foreach (var paragraph in En.Lab15.PaperParagraphs)
        {
            PlainText(paper).ShouldContain(PlainText(paragraph));
        }

        foreach (Match line in Regex.Matches(paper, """<p\b[^>]*\bdata-paper-link\b[^>]*>(?<content>.*?)</p>""", RegexOptions.Singleline))
        {
            PlainText(line.Groups["content"].Value).ShouldBe(PlainText(Lab15Text.PaperCitation));
        }

        // What you see, Theory and Try this are in the island's prerender, in reading order, after
        // the readouts; Try this lists the Smile items only (DEC-274).
        var islandText = Text(island);
        foreach (var item in En.Lab15.WhatYouSee)
        {
            islandText.ShouldContain(item);
        }

        var whatYouSee = island.IndexOf("id=\"lab15-whatyousee-heading\"", StringComparison.Ordinal);
        var theory = island.IndexOf("id=\"lab15-theory-heading\"", StringComparison.Ordinal);
        var tryThis = island.IndexOf("id=\"lab15-trythis-heading\"", StringComparison.Ordinal);
        whatYouSee.ShouldBeGreaterThan(island.IndexOf("id=\"lab15-readouts-heading\"", StringComparison.Ordinal));
        theory.ShouldBeGreaterThan(whatYouSee);
        tryThis.ShouldBeGreaterThan(theory);
        var offered = Lab15Session.Open(En, null).TryThisOffered.Select(item => item.Id).ToList();
        offered.Count.ShouldBe(5);
        Tags(island, "button").Where(tag => tag.Contains("data-try-this="))
            .Select(tag => Regex.Match(tag, "data-try-this=\"([^\"]*)\"").Groups[1].Value)
            .ShouldBe(offered);
        foreach (var id in offered)
        {
            islandText.ShouldContain(En.Lab15.TryThisTitle(id));
        }

        // Theory: the dynamics, the formulas as MathML in the copy's order with the note and the
        // lead, then the paragraphs after their titles (rule 11).
        islandText.ShouldContain(En.Lab15.TheoryDynamics);
        islandText.ShouldContain(En.Lab15.PriceFormulaNote);
        islandText.ShouldContain(En.Lab15.LewisFormulaLead);
        foreach (var (title, paragraph) in En.Lab15.Theory)
        {
            islandText.ShouldContain(title);
            islandText.ShouldContain(paragraph);
        }

        Regex.Matches(island, """<math xmlns="http://www.w3.org/1998/Math/MathML" display="(block|inline)">""").Count
            .ShouldBe(En.Formulas.Lab15Theory.Count, "the formulas are not MathML in the server's HTML");
        var at = -1;
        foreach (var formula in En.Formulas.Lab15Theory)
        {
            var next = island.IndexOf(formula.Value, StringComparison.Ordinal);
            next.ShouldBeGreaterThan(at);
            at = next;
        }
    }

    [Fact]
    public async Task Get_Lab15_PaperCitationIsPlainTextWithoutScript()
    {
        using var client = CreateClient();

        var (response, html) = await GetHeston(client);
        using var _ = response;
        var paper = Lab15Paper(Lab15IslandHtml(html));

        // The one citation as plain text, no lead (DEC-418; DEC-596): no anchor, no address and no handler,
        // so it reads the same before the island is live and without script.
        Tags(paper, "a").ShouldBeEmpty();
        paper.ShouldNotContain("href", Case.Insensitive);
        paper.ShouldNotContain("doi", Case.Insensitive);
        Tags(paper, "script").ShouldBeEmpty();
        var lines = Regex.Matches(paper, """<p\b[^>]*\bdata-paper-link\b[^>]*>(?<content>.*?)</p>""", RegexOptions.Singleline);
        lines.Count.ShouldBe(1);
        foreach (Match line in lines)
        {
            line.Value.ShouldNotContain("onclick");
            line.Value.ShouldNotContain("lang=");
            PlainText(line.Groups["content"].Value).ShouldBe(PlainText(Lab15Text.PaperCitation));
        }

        Tags(html, "a").ShouldNotContain(tag => tag.Contains("doi.org"));
    }

    [Fact]
    public async Task Get_Lab15_PrerendersTheIslandAsWebAssemblyComponent()
    {
        using var client = CreateClient();

        var (response, html) = await GetHeston(client);
        using var _ = response;

        var marker = Lab15IslandMarker(html);
        marker.GetProperty("type").GetString().ShouldBe("webassembly");
        marker.GetProperty("assembly").GetString().ShouldBe("Kmg.Lumini.Quant.Web");
        marker.GetProperty("prerenderId").GetString().ShouldNotBeNullOrEmpty();
        var island = Lab15IslandHtml(html);
        island.ShouldContain("<svg");
        island.ShouldContain("data-lab-stage");
        island.ShouldContain("data-lab-paper");
        island.ShouldContain("data-shared-model");

        // The h1 stays static, outside the island; the canvas is not rendered before the module loads.
        island.ShouldNotContain("<h1");
        island.ShouldNotContain("<canvas");
    }

    [Fact]
    public async Task Get_Lab15_PrerendersControlsDisabled()
    {
        using var client = CreateClient();

        var (response, html) = await GetHeston(client);
        using var _ = response;
        var island = Lab15IslandHtml(html);

        var controls = Tags(island, "button").Concat(Tags(island, "input")).Concat(Tags(island, "select")).ToList();
        controls.Count.ShouldBeGreaterThan(20);
        controls.Where(tag => !Regex.IsMatch(tag, @"\sdisabled[\s=>/]")).ShouldBeEmpty("a control is not disabled");

        Regex.IsMatch(island, """<button\b[^>]*\baria-label="Share link"[^>]*>""").ShouldBeTrue("Share is not in the island");

        // The eight model sliders in definition order, with the ids the perf tooling drives; on
        // Smile the Paths tab's controls are not rendered, and the tab is the tab strip's links
        // (Q-070, rule 4).
        Tags(island, "input").Where(tag => tag.Contains("type=\"range\"") && tag.Contains("data-lab-param="))
            .Select(tag => Regex.Match(tag, "data-lab-param=\"([^\"]*)\"").Groups[1].Value)
            .ShouldBe(Lab15Controls.PanelParameterIds);
        foreach (var id in Lab15Controls.PathsParameterIds)
        {
            island.ShouldNotContain($"data-lab-param=\"{id}\"", Case.Sensitive, id);
        }

        Tags(island, "input").Concat(Tags(island, "button"))
            .ShouldNotContain(tag => tag.Contains($"data-lab-param=\"{Lab15.TabId}\""));

        // The labels and the four presets.
        var text = Text(island);
        foreach (var id in Lab15Controls.PanelParameterIds)
        {
            text.ShouldContain(En.Lab15.ParameterLabelParts(id).Name);
        }

        Tags(island, "button").Count(tag => tag.Contains("data-preset=")).ShouldBe(4);
        foreach (var preset in Lab15.Definition.Presets)
        {
            text.ShouldContain(En.Lab15.PresetLabel(preset.Id));
        }

        // r in percent; v0 and theta show the variance with the approximate volatility beside it (rule 6).
        Lab15Field(island, Lab15.RateId).ShouldContain("value=\"3\"");
        foreach (var id in Lab15Controls.VarianceParameterIds)
        {
            Lab15Field(island, id).ShouldContain("value=\"0.04\"");
            Lab15Field(island, id).ShouldContain($"lab15-{id}-secondary");
            Lab15Secondary(island, id).ShouldBe(En.Lab15.ApproximateVolatility(0.04));
        }

        island.ShouldNotContain($"lab15-{Lab15.SpotId}-secondary");
    }

    [Fact]
    public async Task Get_Lab15_WithQuery_PrerendersThatState()
    {
        using var client = CreateClient();

        var query = Lab15Query(
            (Lab15.SpotId, "120"),
            (Lab15.RateId, "0.031"),
            (Lab15.InitialVarianceId, "0.09"),
            (Lab15.LongRunVarianceId, "0.0625"),
            (Lab15.MeanReversionId, "3"),
            (Lab15.VolOfVolId, "0.5"),
            (Lab15.CorrelationId, "-0.3"),
            (Lab15.MaturityId, "2")) + "&s=00c0ffee";
        var (response, html) = await GetHeston(client, "?" + query);
        using var _ = response;
        var island = Lab15IslandHtml(html);

        // The fields: r in percent (Q-044), the variances as stored (rule 6), the rest plain.
        Lab15Field(island, Lab15.SpotId).ShouldContain("value=\"120\"");
        Lab15Field(island, Lab15.RateId).ShouldContain("value=\"3.1\"");
        Lab15Field(island, Lab15.InitialVarianceId).ShouldContain("value=\"0.09\"");
        Lab15Field(island, Lab15.LongRunVarianceId).ShouldContain("value=\"0.0625\"");
        Lab15Field(island, Lab15.MeanReversionId).ShouldContain("value=\"3\"");
        Lab15Field(island, Lab15.VolOfVolId).ShouldContain("value=\"0.5\"");
        Text(Lab15Field(island, Lab15.CorrelationId)).ShouldContain("value=\"−0.3\"");
        Lab15Field(island, Lab15.MaturityId).ShouldContain("value=\"2\"");
        Lab15Secondary(island, Lab15.InitialVarianceId).ShouldBe(En.Lab15.ApproximateVolatility(0.09));
        Lab15Secondary(island, Lab15.LongRunVarianceId).ShouldBe(En.Lab15.ApproximateVolatility(0.0625));

        // The shared-model line, the summary and the legend's maturities are the session's own.
        var (_, shown, _) = Lab15Prerendered(query);
        var stage = Lab15StageFigure(island);
        PlainText(stage).ShouldContain(PlainText(En.Lab15.SharedModelLine(shown.Parameters)));
        Lab15Summary(island).ShouldBe(Text(En.Lab15.Summary(shown.Parameters, shown.Snapshot.Surface!.UndefinedCount)));
        var legend = PlainText(stage[stage.IndexOf("<figcaption", StringComparison.Ordinal)..]);
        foreach (var entry in En.Lab15.LegendSmiles(2))
        {
            legend.ShouldContain(PlainText(entry));
        }

        island.ShouldNotContain("data-notice=", Case.Sensitive, "a clean link shows a notice");
    }

    [Fact]
    public async Task Get_Lab15_InvalidQuery_PrerendersTheNotice()
    {
        using var client = CreateClient();

        var xi = Lab15.Definition.Parameter(Lab15.VolOfVolId);
        var (response, html) = await GetHeston(client, $"?{xi.Key}=9&s=xyz");
        using var _ = response;
        var island = Lab15IslandHtml(html);

        var notice = Regex.Match(island, """<div\b[^>]*\bdata-notice="rejected"[^>]*>(?<content>.*?)</button>""", RegexOptions.Singleline);
        notice.Success.ShouldBeTrue("the rejected notice is not in the prerender");
        var content = Text(notice.Groups["content"].Value);
        content.ShouldContain("Some settings in this link were not valid, so their default values are used:");
        content.ShouldContain(En.Lab15.RejectedKeyLabel(xi.Key, xi.Id));
        content.ShouldContain("Seed");
        notice.Groups["content"].Value.ShouldContain("aria-label=\"Dismiss notice\"");

        // The default is used.
        xi.Default.ShouldBe(0.3);
        Lab15Field(island, Lab15.VolOfVolId).ShouldContain("value=\"0.3\"");
    }

    [Fact]
    public async Task Get_Lab15_HasNoscriptNotice()
    {
        using var client = CreateClient();

        var (response, html) = await GetHeston(client);
        using var _ = response;

        var noscript = Regex.Match(html, @"<noscript\b[^>]*>(?<content>.*?)</noscript>", RegexOptions.Singleline);
        noscript.Success.ShouldBeTrue("the page has no <noscript>");
        Text(noscript.Groups["content"].Value)
            .ShouldContain("The interactive lab needs JavaScript. Without it you see this view as a still picture.");
        Lab15IslandHtml(html).ShouldNotContain("<noscript");
    }

    [Fact]
    public async Task Get_Lab15_SharedModelLineCarriesTheQBadge()
    {
        using var client = CreateClient();

        var (response, html) = await GetHeston(client, "?" + Lab15Query((Lab15.MaturityId, "2")));
        using var _ = response;
        var stage = Lab15StageFigure(Lab15IslandHtml(html));

        // One line, the stage's heading, directly above the smile chart: the Q badge, then the model
        // in words with its parameters, the rate in percent, the variances as stored, "years" at
        // T = 2 (FIN-05, LAB15-5).
        var line = Regex.Match(stage, """<p\b[^>]*\bdata-shared-model\b[^>]*>(?<content>.*?)</p>""", RegexOptions.Singleline);
        line.Success.ShouldBeTrue("the shared-model line is not in the stage");
        line.Groups["content"].Value.ShouldContain($"aria-label=\"{En.Lab.MeasureQ}\"");
        PlainText(line.Groups["content"].Value).ShouldEndWith(PlainText(
            "European call prices · Heston model under Q, no dividends · S₀ = 100 · r = 3 % · v₀ = 0.04 · θ = 0.04 · "
            + "κ = 2 · ξ = 0.3 · ρ = −0.7 · T = 2 years"));
        line.Index.ShouldBeLessThan(stage.IndexOf("data-chart=\"smile\"", StringComparison.Ordinal));

        // No chart repeats the parameters.
        PlainText(Lab15Chart(stage, "smile")).ShouldNotContain("Heston model");
    }

    [Fact]
    public async Task Get_Lab15_SmallChartAndReadoutHeadingsCarryTheQBadge()
    {
        using var client = CreateClient();

        var (response, html) = await GetHeston(client);
        using var _ = response;
        var island = Lab15IslandHtml(html);

        // The term structure's and the surface's headings carry the Q pill; the smile chart has no
        // heading of its own - the shared-model line heads it (rule 4).
        foreach (var (chart, title) in new[] { ("term", En.Lab15.TermHeading), ("surface", En.Lab15.SurfaceHeading) })
        {
            var heading = Regex.Match(Lab15Chart(island, chart), """<span\b[^>]*\bdata-heading\b[^>]*>.*?</svg>\s*</span>""", RegexOptions.Singleline);
            heading.Success.ShouldBeTrue($"the {chart} chart has no heading");
            heading.Value.ShouldContain("data-measure-pill=\"Q\"");
            PlainText(heading.Value).ShouldContain(title);
        }

        Lab15Chart(island, "smile").ShouldNotContain("data-measure-pill");

        // The readouts block is headed with the Q badge; the Feller readout is a child of it and
        // carries no badge of its own (LAB15-5, DEC-563).
        var readouts = Lab15Readouts(island);
        var header = readouts[..readouts.IndexOf("id=\"lab15-summary\"", StringComparison.Ordinal)];
        header.ShouldContain("id=\"lab15-readouts-heading\"");
        header.ShouldContain($"aria-label=\"{En.Lab.MeasureQ}\"");
        var feller = Regex.Match(readouts, """<div\b[^>]*\bdata-readout-group="feller"[^>]*>.*?</div>""", RegexOptions.Singleline);
        feller.Success.ShouldBeTrue("the Feller readout is not in the readouts block");
        feller.Value.ShouldNotContain($"aria-label=\"{En.Lab.MeasureQ}\"");
        feller.Value.ShouldNotContain("data-measure-pill");
    }

    [Fact]
    public async Task Get_Lab15_SmileTab_HasNoPlaybackBar()
    {
        using var client = CreateClient();

        var (response, html) = await GetHeston(client);
        using var _ = response;
        var island = Lab15IslandHtml(html);

        // No progress on Smile (spec Q-032): no playback bar, scrubber, speed, seed controls or
        // shortcut hint; and none of the Paths tab's controls (rule 4).
        Lab15SelectedTab(island).ShouldBe("lab15-tab-smile");
        island.ShouldNotContain($"aria-label=\"{En.Lab.Playback}\"");
        island.ShouldNotContain($"aria-label=\"{En.Lab.Progress}\"");
        island.ShouldNotContain("id=\"lab15-scrubber\"");
        island.ShouldNotContain("data-playback=");
        island.ShouldNotContain($"aria-label=\"{En.Lab.NewSeed}\"");
        Text(island).ShouldNotContain(En.Lab.KeyboardShortcuts);
        Tags(island, "select").ShouldBeEmpty();
        island.ShouldNotContain("popovertarget=");
        island.ShouldNotContain("data-tab-section");
        foreach (var id in Lab15Controls.PathsParameterIds)
        {
            Tags(island, "input").ShouldNotContain(tag => tag.Contains($"id=\"lab15-{id}-field\""), id);
        }
    }

    [Fact]
    public async Task Get_Lab15_TabPaths_HasPlaybackBar()
    {
        using var client = CreateClient();

        var (response, html) = await GetHeston(client, "?" + Lab15PathsQuery);
        using var _ = response;
        var island = Lab15IslandHtml(html);

        // Paths has progress, one unit a path (spec Q-070, rule 4): the playback bar with its
        // scrubber, its progress "k / N paths" and the seed controls, all disabled until live.
        Lab15SelectedTab(island).ShouldBe("lab15-tab-paths");
        island.ShouldContain($"aria-label=\"{En.Lab.Playback}\"");
        island.ShouldContain("id=\"lab15-scrubber\"");
        Text(island).ShouldContain(En.Lab15.PathsProgress(100, 100));
        island.ShouldContain($"aria-label=\"{En.Lab.NewSeed}\"");

        // The Paths section below the shared sliders: K/S0 with the strike beside it, the paths and
        // the steps with the rung name beside the value; no work warning below the level.
        island.ShouldContain("data-tab-section");
        foreach (var id in Lab15Controls.PathsParameterIds)
        {
            Tags(island, "input").ShouldContain(tag => tag.Contains($"id=\"lab15-{id}-field\"") && tag.Contains("disabled"), id);
        }

        Text(island).ShouldContain(En.Lab15.CheckStrikePrice(100));
        Text(island).ShouldContain(En.Lab15.StepsRungName(52)!);
        island.ShouldNotContain("data-work-warning");

        // What you see and Try this follow the tab (DEC-274).
        Text(island).ShouldContain(En.Lab15.PathsWhatYouSee[0]);
        foreach (var item in Lab15.Definition.TryThis)
        {
            var offered = (Lab15Tab)(int)item.Values[Lab15.TabId] == Lab15Tab.Paths;
            Text(island).Contains(En.Lab15.TryThisTitle(item.Id), StringComparison.Ordinal).ShouldBe(offered, item.Id);
        }
    }

    [Fact]
    public async Task Get_Lab15_TabsAreSmileThenPaths()
    {
        using var client = CreateClient();

        var (response, html) = await GetHeston(client, "?" + Lab15Query((Lab15.MaturityId, "2")));
        using var _ = response;
        var island = Lab15IslandHtml(html);

        // One tablist after the paper header and before the stage, "Smile" then "Paths", each a
        // plain link - never disabled, so it works without script (Q-042, DEC-314); Smile the default.
        var tablist = Tags(island, "div").Where(tag => tag.Contains("role=\"tablist\"")).ShouldHaveSingleItem();
        tablist.ShouldContain("data-enhance-nav=\"false\"");
        var strip = island.IndexOf("role=\"tablist\"", StringComparison.Ordinal);
        strip.ShouldBeGreaterThan(island.IndexOf("data-lab-paper", StringComparison.Ordinal));
        strip.ShouldBeLessThan(island.IndexOf("data-lab-stage", StringComparison.Ordinal));

        var tabs = Lab15Tabs(island);
        tabs.Count.ShouldBe(2);
        tabs[0].ShouldContain("id=\"lab15-tab-smile\"");
        tabs[1].ShouldContain("id=\"lab15-tab-paths\"");
        PlainText(Regex.Match(island, """<a\b[^>]*\bid="lab15-tab-smile"[^>]*>(?<label>.*?)</a>""", RegexOptions.Singleline).Groups["label"].Value)
            .ShouldBe(En.Lab15.SmileTab);
        PlainText(Regex.Match(island, """<a\b[^>]*\bid="lab15-tab-paths"[^>]*>(?<label>.*?)</a>""", RegexOptions.Singleline).Groups["label"].Value)
            .ShouldBe(En.Lab15.PathsTab);
        Lab15SelectedTab(island).ShouldBe("lab15-tab-smile");
        foreach (var tab in tabs)
        {
            tab.ShouldContain("aria-controls=\"lab15-tabpanel\"");
            tab.ShouldContain("data-lab-param=\"tab\"");
            Regex.IsMatch(tab, @"\sdisabled[\s=>/]").ShouldBeFalse();
        }

        // Each link opens that tab's canonical state with the current values, on an absolute path.
        var hrefs = tabs.Select(tab => WebUtility.HtmlDecode(Regex.Match(tab, "\\bhref=\"([^\"]*)\"").Groups[1].Value)).ToList();
        hrefs.ShouldAllBe(href => href.StartsWith(HestonPath + "?", StringComparison.Ordinal));
        hrefs[0].ShouldNotContain("tab=");
        hrefs[1].ShouldContain("tab=paths");
        hrefs.ShouldAllBe(href => href.Contains("maturity=2"));

        // The stage's root figure is the one tabpanel, labelled by the active tab.
        Regex.Matches(html, """\brole="tabpanel""").Count.ShouldBe(1);
        var stage = Lab15StageTag(island);
        stage.ShouldContain("role=\"tabpanel\"");
        stage.ShouldContain("id=\"lab15-tabpanel\"");
        stage.ShouldContain("aria-labelledby=\"lab15-tab-smile\"");

        // A tab=paths link opens Paths, its tab selected and the stage labelled by it.
        var (pathsResponse, pathsHtml) = await GetHeston(client, "?" + Lab15PathsQuery);
        using var __ = pathsResponse;
        var paths = Lab15IslandHtml(pathsHtml);
        Lab15SelectedTab(paths).ShouldBe("lab15-tab-paths");
        Lab15StageTag(paths).ShouldContain("aria-labelledby=\"lab15-tab-paths\"");
    }

    [Fact]
    public async Task Get_Lab15_TabPaths_PrerendersPathsVarianceAndTerminalCharts()
    {
        using var client = CreateClient();

        var (response, html) = await GetHeston(client, "?" + Lab15PathsQuery);
        using var _ = response;
        var island = Lab15IslandHtml(html);
        var (_, shown, model) = Lab15Prerendered(Lab15PathsQuery);
        var paths = model.Paths.ShouldNotBeNull();
        paths.DrawnPathCount.ShouldBe(Lab15.DrawnPathCount);

        // The spot chart: the 50 drawn paths, none of the Smile charts.
        var spot = Lab15Chart(island, "spot");
        spot.ShouldContain($"aria-label=\"{En.Lab15.PathsChartLabel}\"");
        spot.ShouldContain("aria-describedby=\"lab15-summary\"");
        Tags(spot, "polyline").Count(tag => tag.Contains("data-path")).ShouldBeGreaterThanOrEqualTo(Lab15.DrawnPathCount);
        PlainText(spot).ShouldContain(En.Lab15.SpotAxisY);
        PlainText(spot).ShouldContain(PlainText(En.Lab15.TimeAxisX));
        island.ShouldNotContain("data-chart=\"smile\"");
        island.ShouldNotContain("data-chart=\"surface\"");

        // The variance chart: the same paths of v+, the dashed theta line labelled.
        var variance = Lab15Chart(island, "variance");
        WebUtility.HtmlDecode(variance).ShouldContain($"aria-label=\"{En.Lab15.VarianceChartLabel}\"");
        Tags(variance, "polyline").Count(tag => tag.Contains("data-path")).ShouldBeGreaterThanOrEqualTo(Lab15.DrawnPathCount);
        Tags(variance, "line").ShouldContain(tag => tag.Contains("data-theta"));
        PlainText(variance).ShouldContain(PlainText(En.Lab15.ThetaLabel));

        // The terminal chart: the bars, the dashed normal density and the check strike, labelled.
        var terminal = Lab15Chart(island, "terminal");
        WebUtility.HtmlDecode(terminal).ShouldContain($"aria-label=\"{En.Lab15.TerminalChartLabel}\"");
        Tags(terminal, "rect").Count(tag => tag.Contains("data-bar")).ShouldBeInRange(1, Lab15PathsChartModel.BinCount);
        Tags(terminal, "polyline").ShouldContain(tag => tag.Contains("data-density"));
        Tags(terminal, "line").ShouldContain(tag => tag.Contains("data-strike"));
        PlainText(terminal).ShouldContain(PlainText(paths.StrikeLabel(En.Lab15)));

        // The summary describes the three at the drawn paths' zero count; the legend names every mark.
        Lab15Summary(island).ShouldBe(Text(En.Lab15.PathsSummary(shown.Parameters, shown.Snapshot, paths.ZeroPathCount)));
        var stage = Lab15StageFigure(island);
        var legend = PlainText(stage[stage.IndexOf("<figcaption", StringComparison.Ordinal)..]);
        foreach (var entry in new[]
        {
            En.Lab15.LegendSpotGroup, En.Lab15.LegendSimulatedPaths, En.Lab15.LegendVarianceReachedZero,
            En.Lab15.LegendVariancePaths, En.Lab15.LegendTheta, En.Lab15.LegendTerminalBars,
            En.Lab15.LegendBlackScholesDensity, En.Lab15.LegendCheckStrike,
        })
        {
            legend.ShouldContain(PlainText(entry));
        }

        legend.ShouldNotContain(PlainText(En.Lab15.LegendColourScale));
    }

    [Fact]
    public async Task Get_Lab15_TabPathsAboveLevel_PrerendersTheCaption()
    {
        using var client = CreateClient();

        // Above the work level nothing is computed (DEC-54): no path, the caption over the spot plot.
        var (response, html) = await GetHeston(client, "?tab=paths&paths=20000&steps=504&maturity=3");
        using var _ = response;
        var spot = Lab15Chart(Lab15IslandHtml(html), "spot");
        Tags(spot, "polyline").ShouldNotContain(tag => tag.Contains("data-path"));
        spot.ShouldContain("data-caption");
        PlainText(spot).ShouldContain(En.Lab.AboveLevelCaption);

        // Below it the paths are drawn and there is no caption.
        var (belowResponse, belowHtml) = await GetHeston(client, "?" + Lab15PathsQuery);
        using var __ = belowResponse;
        var below = Lab15Chart(Lab15IslandHtml(belowHtml), "spot");
        below.ShouldNotContain("data-caption");
        PlainText(below).ShouldNotContain(En.Lab.AboveLevelCaption);
    }

    [Fact]
    public async Task Get_Lab15_PathsChartsAndReadoutsCarryTheQBadge()
    {
        using var client = CreateClient();

        var (response, html) = await GetHeston(client, "?" + Lab15PathsQuery);
        using var _ = response;
        var island = Lab15IslandHtml(html);

        // LAB15-5: the variance and terminal charts' headings carry the Q pill; the spot chart has
        // no heading of its own - the shared-model line, with its Q badge, heads it.
        foreach (var (chart, title) in new[] { ("variance", En.Lab15.VarianceHeading), ("terminal", En.Lab15.TerminalHeading) })
        {
            var heading = Regex.Match(Lab15Chart(island, chart), """<span\b[^>]*\bdata-heading\b[^>]*>.*?</svg>\s*</span>""", RegexOptions.Singleline);
            heading.Success.ShouldBeTrue($"the {chart} chart has no heading");
            heading.Value.ShouldContain("data-measure-pill=\"Q\"");
            PlainText(heading.Value).ShouldContain(PlainText(title));
        }

        Lab15Chart(island, "spot").ShouldNotContain("data-measure-pill");
        var line = Regex.Match(Lab15StageFigure(island), """<p\b[^>]*\bdata-shared-model\b[^>]*>(?<content>.*?)</p>""", RegexOptions.Singleline);
        line.Success.ShouldBeTrue("the shared-model line is not in the stage");
        line.Groups["content"].Value.ShouldContain($"aria-label=\"{En.Lab.MeasureQ}\"");

        // The readouts block is headed with the Q badge; the Feller readout, last, carries none.
        var readouts = Lab15Readouts(island);
        var header = readouts[..readouts.IndexOf("id=\"lab15-summary\"", StringComparison.Ordinal)];
        header.ShouldContain($"aria-label=\"{En.Lab.MeasureQ}\"");
        var feller = Regex.Match(readouts, """<div\b[^>]*\bdata-readout-group="feller"[^>]*>.*?</div>""", RegexOptions.Singleline);
        feller.Success.ShouldBeTrue("the Feller readout is not in the readouts block");
        feller.Index.ShouldBeGreaterThan(readouts.IndexOf("data-readout=\"zeroshare\"", StringComparison.Ordinal));
        feller.Value.ShouldNotContain($"aria-label=\"{En.Lab.MeasureQ}\"");
        feller.Value.ShouldNotContain("data-measure-pill");
    }

    [Fact]
    public async Task Get_Lab15_TabPaths_PrerendersTheCheckBesideTheSemiClosedForm()
    {
        using var client = CreateClient();

        var (response, html) = await GetHeston(client, "?" + Lab15PathsQuery);
        using var _ = response;
        var readouts = Lab15Readouts(Lab15IslandHtml(html));

        // FIN-05: one check group, the Monte Carlo price with "± SE" and its standard error under
        // it, then the semi-closed-form price with no error bar; then the error in standard errors
        // and the zero share. No Smile readout.
        var check = Regex.Match(readouts, """<div\b[^>]*\bdata-readout-group="check"[^>]*>""");
        check.Success.ShouldBeTrue("the check group is not in the readouts");
        var monteCarlo = readouts.IndexOf("data-readout=\"montecarloprice\"", StringComparison.Ordinal);
        var plusMinus = readouts.IndexOf("data-readout-line=\"plus-minus\"", StringComparison.Ordinal);
        var standardError = readouts.IndexOf("data-readout=\"standarderror\"", StringComparison.Ordinal);
        var semiClosed = readouts.IndexOf("data-readout=\"semiclosedprice\"", StringComparison.Ordinal);
        var error = readouts.IndexOf("data-readout=\"errorinstandarderrors\"", StringComparison.Ordinal);
        var zeroShare = readouts.IndexOf("data-readout=\"zeroshare\"", StringComparison.Ordinal);
        check.Index.ShouldBeLessThan(monteCarlo);
        monteCarlo.ShouldBeLessThan(plusMinus);
        plusMinus.ShouldBeLessThan(standardError);
        standardError.ShouldBeLessThan(semiClosed);
        semiClosed.ShouldBeLessThan(error);
        error.ShouldBeLessThan(zeroShare);
        Regex.Matches(readouts, "data-readout-line=\"plus-minus\"").Count.ShouldBe(1);
        readouts.ShouldNotContain("data-readout=\"atmvolatility\"");
        readouts.ShouldNotContain("data-readout=\"skew\"");

        var names = PlainText(readouts);
        foreach (var name in new[]
        {
            En.Lab15.MonteCarloPrice, En.Lab15.PlusMinusStandardError, En.Lab15.SemiClosedPrice,
            En.Lab15.ErrorInStandardErrors, En.Lab15.ZeroShare,
        })
        {
            names.ShouldContain(PlainText(name));
        }
    }

    [Fact]
    public async Task Get_Lab15_TabPaths_SvgIsAtMost512KB()
    {
        using var client = CreateClient();

        // The acceptance query, and the default paths and steps played to the end.
        var defaultPaths = (int)Lab15.Definition.Parameter(Lab15.PathsId).Default;
        foreach (var query in new[] { "?" + Lab15PathsQuery, $"?tab=paths&t={defaultPaths}" })
        {
            var (response, html) = await GetHeston(client, query);
            using var _ = response;
            var island = Lab15IslandHtml(html);
            Lab15SelectedTab(island).ShouldBe("lab15-tab-paths", query);
            Encoding.UTF8.GetByteCount(Lab15StageFigure(island)).ShouldBeLessThanOrEqualTo(512 * 1024, query);
        }
    }

    [Fact]
    public async Task Get_Lab15_PrerendersSmileTermAndSurface()
    {
        using var client = CreateClient();

        var (response, html) = await GetHeston(client, "?" + MaskedQuery);
        using var _ = response;
        var island = Lab15IslandHtml(html);
        var (_, shown, model) = Lab15Prerendered(MaskedQuery);

        // The smile chart: the three smiles (T solid, T/2 dashed, T/4 dotted), each labelled, the
        // dashed at-the-money line labelled, the skew readout's two dots on the T line.
        var smile = Lab15Chart(island, "smile");
        smile.ShouldContain($"aria-label=\"{En.Lab15.StageChartLabel}\"");
        smile.ShouldContain("aria-describedby=\"lab15-summary\"");
        foreach (var m in new[] { "0", "1", "2" })
        {
            Tags(smile, "polyline").ShouldContain(tag => tag.Contains($"data-smile=\"{m}\""), m);
        }

        Tags(smile, "line").ShouldContain(tag => tag.Contains("data-atm"));
        PlainText(smile).ShouldContain(En.Lab15.AtmLabel);
        PlainText(smile).ShouldContain(PlainText(En.Lab15.MaturityLabel(shown.Parameters.Maturity)));
        PlainText(smile).ShouldContain(En.Lab15.StrikeAxisX);

        // The term structure: the 40-point line, the dashed sqrt(theta) line and the sqrt(v0) dot, labelled.
        var term = Lab15Chart(island, "term");
        term.ShouldContain($"aria-label=\"{En.Lab15.TermChartLabel}\"");
        Tags(term, "polyline").ShouldContain(tag => tag.Contains("data-term"));
        Tags(term, "line").ShouldContain(tag => tag.Contains("data-root-theta"));
        Tags(term, "circle").ShouldContain(tag => tag.Contains("data-root-v0"));
        PlainText(term).ShouldContain(PlainText(En.Lab15.RootThetaLabel));
        PlainText(term).ShouldContain(PlainText(En.Lab15.RootV0Label));

        // The surface: the cells on the heat ramp, the masked ones hatched with the caption counting
        // them, the colour scale.
        var surface = Lab15Chart(island, "surface");
        surface.ShouldContain($"aria-label=\"{En.Lab15.SurfaceChartLabel}\"");
        model.HasUndefined.ShouldBeTrue("xi 1.5 at T 0.1 has masked cells");
        Tags(surface, "rect").ShouldContain(tag => tag.Contains("fill-heat-"));
        Tags(surface, "rect").ShouldContain(tag => tag.Contains("data-hatch"));
        PlainText(surface).ShouldContain(PlainText(model.Caption(En.Lab15)!));
        surface.ShouldContain("data-scale");

        // The summary describes all three; the legend names every mark.
        Lab15Summary(island).ShouldBe(Text(En.Lab15.Summary(shown.Parameters, shown.Snapshot.Surface!.UndefinedCount)));
        var stage = Lab15StageFigure(island);
        var legend = PlainText(stage[stage.IndexOf("<figcaption", StringComparison.Ordinal)..]);
        foreach (var entry in En.Lab15.LegendSmiles(shown.Parameters.Maturity).Concat(
        [
            En.Lab15.LegendAtTheMoney, En.Lab15.LegendSkewPoints, En.Lab15.LegendTermLine, En.Lab15.LegendRootTheta,
            En.Lab15.LegendRootV0, En.Lab15.LegendColourScale, En.Lab15.LegendNoImpliedVolatility,
        ]))
        {
            legend.ShouldContain(PlainText(entry));
        }
    }

    [Fact]
    public async Task Get_Lab15_PrerendersTheFellerReadout()
    {
        using var client = CreateClient();

        // The defaults: 2κθ = 0.16 against ξ² = 0.09 holds; ξ 1 violates it. The Feller readout is
        // the last readout, after the at-the-money volatility and the skew (rule 7; LAB15-4).
        foreach (var (query, holds) in new[] { (string.Empty, true), (Lab15Query((Lab15.VolOfVolId, "1")), false) })
        {
            var (response, html) = await GetHeston(client, query.Length == 0 ? string.Empty : "?" + query);
            using var _ = response;
            var readouts = Lab15Readouts(Lab15IslandHtml(html));
            var (_, shown, _) = Lab15Prerendered(query.Length == 0 ? null : query);
            var theory = shown.Snapshot.Theory;
            theory.FellerHolds.ShouldBe(holds, query);

            var group = Regex.Match(readouts, """<div\b[^>]*\bdata-readout-group="feller"[^>]*>(?<content>.*?)</div>""", RegexOptions.Singleline);
            group.Success.ShouldBeTrue("the Feller readout is not in the readouts");
            group.Index.ShouldBeGreaterThan(readouts.IndexOf("data-readout=\"skew\"", StringComparison.Ordinal));
            readouts.IndexOf("data-readout=\"skew\"", StringComparison.Ordinal)
                .ShouldBeGreaterThan(readouts.IndexOf("data-readout=\"atmvolatility\"", StringComparison.Ordinal));

            var comparison = En.Lab15.FellerComparison(
                Lab15ReadoutRoll.Format(Lab15Readout.FellerLeft, theory.FellerLeft),
                Lab15ReadoutRoll.Format(Lab15Readout.FellerRight, theory.FellerRight));
            PlainText(Regex.Match(group.Value, """<span\b[^>]*\bdata-readout="feller"[^>]*>(?<text>.*?)</span>""", RegexOptions.Singleline)
                .Groups["text"].Value).ShouldBe(PlainText(comparison));
            var line = Regex.Match(group.Value, """<span\b[^>]*\bdata-feller="(?<state>[a-z]+)"[^>]*>(?<text>[^<]*)</span>""");
            line.Groups["state"].Value.ShouldBe(holds ? "holds" : "violated");
            Text(line.Groups["text"].Value).ShouldBe(En.Lab15.FellerLine(holds));

            // A violation is a statement: no control is marked or clamped.
            Lab15Field(Lab15IslandHtml(html), Lab15.VolOfVolId).ShouldNotContain("aria-invalid=\"true\"");
        }
    }

    [Fact]
    public async Task Get_Lab15_Defaults_SvgIsAtMost512KB()
    {
        using var client = CreateClient();

        // The defaults, and the masked corner - the most surface runs.
        foreach (var query in new[] { string.Empty, "?" + MaskedQuery })
        {
            var (response, html) = await GetHeston(client, query);
            using var _ = response;
            Encoding.UTF8.GetByteCount(Lab15StageFigure(Lab15IslandHtml(html))).ShouldBeLessThanOrEqualTo(512 * 1024, query);
        }
    }

    [Fact]
    public async Task Get_Lab15_CarriesNonceNoindexAndNoSetCookie()
    {
        using var client = CreateClient();

        var (response, html) = await GetHeston(client);
        using var _ = response;

        BootScriptNonce(html).ShouldBe(NonceFromHeader(response));
        Regex.IsMatch(html, """<meta\s+name="robots"\s+content="noindex"\s*/?>""")
            .ShouldBeTrue("the robots noindex meta is not in the page");
        response.Headers.Contains("Set-Cookie").ShouldBeFalse();
        ShouldBePrivateAndNoCache(response);
    }

    [Fact]
    public async Task Get_Labs_ListsLab15BetweenLab11AndLab12()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/labs");
        var main = Main(html);

        // LAB15 follows LAB11 and comes before LAB12 in the Quantitative Finance group (spec Q-070;
        // DEC-449).
        var group = Regex.Match(main, """<h2\b[^>]*>Quantitative Finance</h2>(?<section>.*?)</section>""", RegexOptions.Singleline);
        group.Success.ShouldBeTrue("the group is not an h2");
        var section = group.Groups["section"].Value;
        Regex.Matches(section, """<a\b[^>]*\bhref="(?<href>/labs/[^"]*)"[^>]*>""").Select(match => match.Groups["href"].Value)
            .ShouldBe([
                "/labs/bachelier-and-brownian-motion", "/labs/sharpe-and-the-capm", "/labs/black-scholes-and-replication",
                "/labs/dupire-and-local-volatility", HestonPath, "/labs/carr-madan-and-fft-pricing"]);

        var card = Regex.Match(section, $$"""<a\b[^>]*\bhref="{{HestonPath}}"[^>]*>(?<content>.*?)</a>""", RegexOptions.Singleline);
        card.Success.ShouldBeTrue("LAB15's card is not one link to the lab");
        var content = card.Groups["content"].Value;
        Regex.IsMatch(content, """<div\b[^>]*\baria-hidden="true"[^>]*>\s*<div\b[^>]*>""").ShouldBeTrue("the preview is not decorative");
        Regex.IsMatch(Text(content), @"<h3\b[^>]*>Heston and stochastic volatility</h3>").ShouldBeTrue("the title is not an h3");
        PlainText(content).ShouldContain(PlainText(En.Catalogue.Lab15Question));

        var meta = Regex.Match(content, @"<dl\b[^>]*>.*?</dl>", RegexOptions.Singleline);
        meta.Success.ShouldBeTrue("the meta line is not a definition list");
        var visible = Regex.Replace(meta.Value, """<dt\b[^>]*\bclass="sr-only"[^>]*>.*?</dt>""", string.Empty);
        PlainText(visible).ShouldBe(
            "Prerequisites: option prices, implied volatility and Brownian motion; the Dupire and local volatility lab helps · About 15 min");
    }

    [Fact]
    public async Task Get_Es_Labs_ListsLab15InSpanish() =>
        await ShouldListLab15In("/es/labs", Spanish);

    [Fact]
    public async Task Get_Uk_Labs_ListsLab15InUkrainian() =>
        await ShouldListLab15In("/uk/labs", Ukrainian);

    [Theory]
    [InlineData("/")]
    [InlineData("/labs")]
    [InlineData(HestonPath)]
    [InlineData("/methodology")]
    [InlineData("/about")]
    public async Task Get_AnyPage_LabsMenuListsLab15UnderQuantitativeFinance(string path)
    {
        using var client = CreateClient();

        var html = await GetPage(client, path);
        var menu = Regex.Match(TopBar(html), """<nav\b[^>]*\bid="quant-labs-menu"[^>]*>(?<items>.*?)</nav>""", RegexOptions.Singleline);
        menu.Success.ShouldBeTrue("the Labs menu is not in the top bar");

        // LAB15 directly after LAB11 and before LAB12, under Quantitative Finance (DEC-449).
        var labs = Links(menu.Groups["items"].Value).Where(link => link.Href.StartsWith("/labs/", StringComparison.Ordinal))
            .Select(link => (link.Href, link.Text))
            .ToList();
        var lab15 = labs.IndexOf((HestonPath, "Heston and stochastic volatility"));
        lab15.ShouldBeGreaterThan(0, "LAB15 is not in the Labs menu");
        labs[lab15 - 1].Href.ShouldBe("/labs/dupire-and-local-volatility");
        labs[lab15 + 1].Href.ShouldBe("/labs/carr-madan-and-fft-pricing");
        var items = menu.Groups["items"].Value;
        items.IndexOf(HestonPath, StringComparison.Ordinal)
            .ShouldBeGreaterThan(items.IndexOf("Quantitative Finance", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Get_About_ListsLab15UnderAvailableNow()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/about");

        // Available now lists LAB15, linked by its catalogue title, after LAB11 and before LAB12
        // (spec Q-070; DEC-449); Next does not name it.
        var now = Regex.Match(html, """<dt\b[^>]*>\s*Available now\s*</dt>\s*<dd\b[^>]*>(?<content>.*?)</dd>""", RegexOptions.Singleline);
        now.Success.ShouldBeTrue("the roadmap has no 'Available now'");
        var links = Links(now.Groups["content"].Value);
        var lab15 = links.Select(link => link.Href).ToList().IndexOf(HestonPath);
        lab15.ShouldBeGreaterThan(0, "LAB15 is not under Available now");
        links[lab15].Text.ShouldBe("Heston and stochastic volatility");
        links[lab15 - 1].Href.ShouldBe("/labs/dupire-and-local-volatility");
        links[lab15 + 1].Href.ShouldBe("/labs/carr-madan-and-fft-pricing");

        var next = Regex.Match(html, """<dt\b[^>]*>\s*Next\s*</dt>\s*<dd\b[^>]*>(?<content>.*?)</dd>""", RegexOptions.Singleline);
        next.Success.ShouldBeTrue("the roadmap has no 'Next'");
        Text(next.Groups["content"].Value).ShouldNotContain("Heston", Case.Insensitive);
    }

    [Fact]
    public async Task Get_Labs_Lab15CardPreview_SvgIsAtMost128KB()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/labs");
        var card = PreviewIslands(html).Single(island => island.Parameter("LabId").GetString() == Lab15.Id);

        // The card's SVG stand-in at the hero query stays within its budget.
        var svg = StageSvg(card.Html);
        Encoding.UTF8.GetByteCount(svg).ShouldBeLessThanOrEqualTo(128 * 1024);
    }

    [Fact]
    public async Task Get_Labs_Lab15CardPreview_IsTheSmileCompactKind()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/labs");
        var card = PreviewIslands(html).Single(island => island.Parameter("LabId").GetString() == Lab15.Id);

        card.Marker.GetProperty("type").GetString().ShouldBe("webassembly");
        card.Parameter("Mode").GetInt32().ShouldBe((int)PreviewMode.Card);
        Regex.IsMatch(card.Html, $$"""^\s*<a\b[^>]*\bhref="{{HestonPath}}"[^>]*>""").ShouldBeTrue("the island does not render the card");

        // The Smile tab's compact kind (rule 5), never the paths: one SVG with the three smiles under
        // the card's own clip id - no text, at-the-money line, skew dots, term structure, surface or
        // Paths chart.
        Regex.Matches(card.Html, @"<svg\b").Count.ShouldBe(1);
        var svg = StageSvg(card.Html);
        Tags(svg, "text").ShouldBeEmpty();
        Tags(svg, "clipPath").ShouldHaveSingleItem().ShouldContain("id=\"lab15-card-clip-smile\"");
        Tags(svg, "polyline").Where(tag => tag.Contains("data-smile=")).Select(tag => Attribute(tag, "data-smile")).Distinct()
            .ShouldBe(["0", "1", "2"]);
        card.Html.ShouldContain("data-chart=\"smile\"");
        card.Html.ShouldNotContain("data-chart=\"term\"");
        card.Html.ShouldNotContain("data-chart=\"surface\"");
        card.Html.ShouldNotContain("data-chart=\"paths\"");
        card.Html.ShouldNotContain("data-atm");
        card.Html.ShouldNotContain("data-skew");
        card.Html.ShouldNotContain("data-cell");

        // The hero query opens the Smile tab, filled at once.
        var session = Lab15Session.Open(En, LabCatalogue.Get(Lab15.Id).HeroQuery);
        session.Parameters.Tab.ShouldBe(Lab15Tab.Smile);
        session.Shown.ShouldNotBeNull();
    }

    [Fact]
    public async Task Get_Methodology_HasLab15Streams()
    {
        // Streams gains LAB15's layout after LAB11's and before LAB12's (DEC-34, DEC-449), naming the
        // engine's lab id and paths stream, in every language the Methodology page is offered in.
        using var client = CreateAllLanguagesClient();

        foreach (var language in QuantLanguage.Supported)
        {
            var text = QuantText.For(language);
            text.Methodology.StreamsLab15.ShouldContain($"(\"{Lab15.Id}\", \"{Lab15.PathsStreamName}\", i)");
            if (language != QuantLanguage.En)
            {
                text.Methodology.StreamsLab15.ShouldNotBe(En.Methodology.StreamsLab15);
            }

            if (!HasLanguage(SitePaths.MethodologyPath, language))
            {
                continue;
            }

            var (status, html) = await GetAny(client, SitePaths.For(language, SitePaths.MethodologyPath));
            status.ShouldBe(HttpStatusCode.OK);
            var page = Text(html);
            var lab11 = page.IndexOf(text.Methodology.StreamsLab11, StringComparison.Ordinal);
            var lab15 = page.IndexOf(text.Methodology.StreamsLab15, StringComparison.Ordinal);
            var lab12 = page.IndexOf(text.Methodology.StreamsLab12, StringComparison.Ordinal);
            lab11.ShouldBeGreaterThanOrEqualTo(0, language.Code);
            lab15.ShouldBeGreaterThan(lab11, language.Code);
            lab12.ShouldBeGreaterThan(lab15, language.Code);
        }
    }

    // LAB15's card on a translated catalogue (DEC-455): its title, question and prerequisites in the
    // page's language, after LAB11's card and before LAB12's, its link going to the page in the
    // catalogue's language (LAB15 is offered in en, es and uk) with no hreflang and no tag, and the
    // Labs menu's item the same.
    private async Task ShouldListLab15In(string path, QuantText text)
    {
        using var client = CreateAllLanguagesClient();

        var (status, html) = await GetAny(client, path);
        var main = Main(html);

        status.ShouldBe(HttpStatusCode.OK);
        text.Catalogue.Lab15Title.ShouldNotBe(En.Catalogue.Lab15Title);
        var titles = Regex.Matches(Text(main), """<h3\b[^>]*>(?<title>[^<]*)</h3>""").Select(match => match.Groups["title"].Value).ToList();
        titles.ShouldContain(text.Catalogue.Lab15Title);
        titles.IndexOf(text.Catalogue.Lab15Title).ShouldBe(titles.IndexOf(text.Catalogue.Lab11Title) + 1);
        titles.IndexOf(text.Catalogue.Lab12Title).ShouldBe(titles.IndexOf(text.Catalogue.Lab15Title) + 1);

        var prefix = path[..path.IndexOf("/labs", StringComparison.Ordinal)];
        var card = Regex.Match(main, $$"""<a\b(?<attributes>[^>]*\bhref="{{prefix}}{{HestonPath}}"[^>]*)>(?<content>.*?)</a>""", RegexOptions.Singleline);
        card.Success.ShouldBeTrue($"LAB15's card on {path} does not link the page in the catalogue's language");
        Attribute(card.Groups["attributes"].Value, "hreflang").ShouldBeEmpty();
        var content = card.Groups["content"].Value;
        PlainText(content).ShouldContain(PlainText(text.Catalogue.Lab15Question));
        PlainText(content).ShouldNotContain(PlainText(En.Catalogue.Lab15Question));
        var meta = Regex.Match(content, @"<dl\b[^>]*>.*?</dl>", RegexOptions.Singleline);
        meta.Success.ShouldBeTrue("the meta line is not a definition list");
        PlainText(meta.Value).ShouldContain(PlainText(text.Catalogue.Lab15Prerequisites));
        PlainText(meta.Value).ShouldNotEndWith(text.Site.EnglishTag);

        var menu = Regex.Match(TopBar(html), """<nav\b[^>]*\bid="quant-labs-menu"[^>]*>.*?</nav>""", RegexOptions.Singleline).Value;
        var item = LinksWithContent(menu).Single(link => Attribute(link.Attributes, "href") == prefix + HestonPath);
        Attribute(item.Attributes, "hreflang").ShouldBeEmpty();
        PlainText(item.Content).ShouldBe(text.Catalogue.Lab15Title);
    }

    [Fact]
    public async Task Get_Methodology_HasStochasticVolatility()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/methodology");
        var text = Text(html);

        // Statistics gains the stochastic volatility paragraph right after the Fourier pricing one (DEC-34, rule 10).
        var statistics = text[text.IndexOf("How statistics are computed</h2>", StringComparison.Ordinal)..
            text.IndexOf("How histograms are built</h2>", StringComparison.Ordinal)];
        var fourier = statistics.IndexOf(En.Methodology.FourierPricing, StringComparison.Ordinal);
        var stochastic = statistics.IndexOf(En.Methodology.StochasticVolatility, StringComparison.Ordinal);
        var regression = statistics.IndexOf(En.Methodology.Regression, StringComparison.Ordinal);
        fourier.ShouldBeGreaterThanOrEqualTo(0);
        stochastic.ShouldBeGreaterThan(fourier);
        regression.ShouldBeGreaterThan(stochastic);
        statistics.ShouldContain("LAB15 prices European calls in the Heston model from the characteristic function of the log price");
        statistics.ShouldContain("The prices do not depend on the seed.");
    }
}
