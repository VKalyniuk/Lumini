using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Parameters;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Bff.IntegrationTests;

// The LAB12 page (spec Q-040, task 5): static SSR around a prerendered WebAssembly island whose
// second root is the paper header (Carr and Madan 1999, English); the stage, headed by the
// shared-model line with the Q badge, draws the price chart, the error chart and the integrand
// chart as inline SVG, the readouts end with the grid facts, and there is no playback bar. Runs
// stay at n <= 12 and paths <= 50 000, except the SVG budget at n 16 and the above-level page at
// 100 000 paths, which computes no path; queries are built from Lab12.Definition. The listing is in the HomeLabs, Shell and MethodologyAbout parts.
public partial class QuantBffHostTests
{
    private const string FourierPath = "/labs/" + Lab12.Slug;

    private const string Lab12LabTypeName = "Kmg.Lumini.Quant.Web.Labs.Lab12Lab";

    private async Task<(HttpResponseMessage Response, string Html)> GetFourier(HttpClient client, string query = "")
    {
        var response = await client.GetAsync(FourierPath + query, Cancellation);
        var html = await response.Content.ReadAsStringAsync(Cancellation);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (response, html);
    }

    // A query of LAB12 values by parameter id, each under its link key from the definition.
    private static string Lab12Query(params (string Id, string Value)[] values) =>
        string.Join('&', values.Select(value => $"{Lab12.Definition.Parameter(value.Id).Key}={value.Value}"));

    // The start marker of the Lab12Lab island.
    private static Match Lab12IslandStart(string html) =>
        ComponentMarker.Matches(html)
            .Where(match => JsonDocument.Parse(match.Groups["json"].Value).RootElement
                .TryGetProperty("typeName", out var typeName) && typeName.GetString() == Lab12LabTypeName)
            .ToList()
            .ShouldHaveSingleItem("the page holds not exactly one Lab12Lab island marker");

    private static JsonElement Lab12IslandMarker(string html) =>
        JsonDocument.Parse(Lab12IslandStart(html).Groups["json"].Value).RootElement;

    // The island's prerendered HTML, between its start marker and the end marker of its prerender id.
    private static string Lab12IslandHtml(string html)
    {
        var start = Lab12IslandStart(html);
        var prerenderId = Lab12IslandMarker(html).GetProperty("prerenderId").GetString();
        prerenderId.ShouldNotBeNullOrEmpty();
        var end = html.IndexOf($"<!--Blazor:{{\"prerenderId\":\"{prerenderId}\"}}-->", start.Index + start.Length, StringComparison.Ordinal);
        end.ShouldBeGreaterThan(start.Index, "the island's end marker is not in the page");
        return html[(start.Index + start.Length)..end];
    }

    // The stage figure: from its opening tag to its end.
    private static string Lab12StageFigure(string island)
    {
        var start = Regex.Match(island, """<figure\b[^>]*\bdata-lab-stage\b[^>]*>""");
        start.Success.ShouldBeTrue("the stage is not in the island");
        var end = island.IndexOf("</figure>", start.Index, StringComparison.Ordinal);
        end.ShouldBeGreaterThan(start.Index);
        return island[start.Index..(end + "</figure>".Length)];
    }

    // The wrapper of a LAB12 chart (data-chart="price", "error" or "integrand"): up to the next chart or the legend.
    private static string Lab12Chart(string island, string chart)
    {
        var start = Regex.Match(island, $"""<div\b[^>]*\bdata-chart="{chart}"[^>]*>""");
        start.Success.ShouldBeTrue($"the {chart} chart is not in the island");
        var next = island.IndexOf("data-chart=", start.Index + start.Length, StringComparison.Ordinal);
        var end = next < 0 ? island.IndexOf("<figcaption", start.Index, StringComparison.Ordinal) : next;
        end.ShouldBeGreaterThan(start.Index);
        return island[start.Index..end];
    }

    // The paper header's content: from its root element to the stage.
    private static string Lab12Paper(string island)
    {
        var root = Regex.Match(island, """<div\b[^>]*\bdata-lab-paper\b[^>]*>""");
        root.Success.ShouldBeTrue("the paper header is not in the island");
        var end = island.IndexOf("data-lab-stage", root.Index, StringComparison.Ordinal);
        end.ShouldBeGreaterThan(root.Index);
        return island[root.Index..end];
    }

    // The readouts section, from its root to its end.
    private static string Lab12Readouts(string island)
    {
        var readouts = Regex.Match(island, """<section\b[^>]*\baria-labelledby="lab12-readouts-heading"[^>]*>.*?</section>""", RegexOptions.Singleline);
        readouts.Success.ShouldBeTrue("the readouts are not in the island");
        return readouts.Value;
    }

    // The summary sentence the charts are described by (A11Y-04).
    private static string Lab12Summary(string island)
    {
        var summary = Regex.Match(island, """<p\b[^>]*\bid="lab12-summary"[^>]*>(?<text>.*?)</p>""", RegexOptions.Singleline);
        summary.Success.ShouldBeTrue("the summary is not in the island");
        return Text(summary.Groups["text"].Value).Trim();
    }

    // The field of a LAB12 parameter.
    private static string Lab12Field(string island, string id) =>
        Tags(island, "input").Single(tag => tag.Contains($"id=\"lab12-{id}-field\""));

    // The session the prerender opens for a query, its shown result and its chart model.
    private static (Lab12Session Session, Lab12Result Shown, Lab12ChartModel Model) Lab12Prerendered(string? query)
    {
        var session = Lab12Session.Open(En, query);
        var shown = session.Shown.ShouldNotBeNull();
        return (session, shown, Lab12ChartModel.From(shown.Snapshot, shown.Parameters));
    }

    [Fact]
    public async Task Get_Lab12_RendersTitlePaperExplanationAndFormulasOnTheServer()
    {
        using var client = CreateClient();

        var (response, html) = await GetFourier(client);
        using var _ = response;
        var text = Text(html);

        text.ShouldContain($"<title>{En.Catalogue.Lab12Title} - Quant</title>");
        Regex.IsMatch(text, $"""<meta\s+name="description"\s+content="{Regex.Escape(En.Lab12.Description)}"\s*/?>""")
            .ShouldBeTrue("the meta description is not in the page");
        Regex.IsMatch(text, $@"<h1\b[^>]*>{Regex.Escape(En.Catalogue.Lab12Title)}</h1>").ShouldBeTrue("the static h1 is not in the page");

        // Caveats are static, after the island.
        var island = Lab12IslandHtml(html);
        var after = Text(html[(html.IndexOf(island, StringComparison.Ordinal) + island.Length)..]);
        after.ShouldContain("Caveats");
        foreach (var caveat in En.Lab12.Caveats)
        {
            after.ShouldContain(caveat);
        }

        // The paper section (Carr and Madan 1999; spec Q-072): the summary, every paragraph of
        // the essay, the citation - About's reference (DEC-376) - with no language after it.
        var paper = Lab12Paper(island);
        var year = Regex.Match(paper, """<summary\b[^>]*>(?<year>.*?)</summary>""", RegexOptions.Singleline);
        year.Success.ShouldBeTrue("the paper section has no summary");
        PlainText(year.Groups["year"].Value).ShouldBe("1999 · About the paper");
        foreach (var paragraph in En.Lab12.PaperParagraphs)
        {
            PlainText(paper).ShouldContain(PlainText(paragraph));
        }

        foreach (Match line in Regex.Matches(paper, """<p\b[^>]*\bdata-paper-link\b[^>]*>(?<content>.*?)</p>""", RegexOptions.Singleline))
        {
            PlainText(line.Groups["content"].Value).ShouldBe(PlainText(AboutText.References[4]));
        }

        // What you see, Theory and Try this are in the island's prerender, in reading order, after
        // the readouts.
        var islandText = Text(island);
        islandText.ShouldContain(En.Lab12.WhatYouSee);
        var whatYouSee = island.IndexOf("id=\"lab12-whatyousee-heading\"", StringComparison.Ordinal);
        var theory = island.IndexOf("id=\"lab12-theory-heading\"", StringComparison.Ordinal);
        var tryThis = island.IndexOf("id=\"lab12-trythis-heading\"", StringComparison.Ordinal);
        whatYouSee.ShouldBeGreaterThan(island.IndexOf("id=\"lab12-readouts-heading\"", StringComparison.Ordinal));
        theory.ShouldBeGreaterThan(whatYouSee);
        tryThis.ShouldBeGreaterThan(theory);
        foreach (var item in Lab12.Definition.TryThis)
        {
            islandText.ShouldContain(En.Lab12.TryThisTitle(item.Id));
        }

        // Theory: the lead, the formulas as MathML, then the paragraphs.
        islandText.ShouldContain(En.Lab12.TheoryLead);
        foreach (var paragraph in En.Lab12.Theory)
        {
            islandText.ShouldContain(paragraph);
        }

        Regex.Matches(island, """<math xmlns="http://www.w3.org/1998/Math/MathML" display="(block|inline)">""").Count
            .ShouldBe(En.Formulas.Lab12Theory.Count, "the formulas are not MathML in the server's HTML");
        foreach (var formula in En.Formulas.Lab12Theory)
        {
            island.ShouldContain(formula.Value);
        }
    }

    [Fact]
    public async Task Get_Lab12_PaperCitationIsPlainTextWithoutScript()
    {
        using var client = CreateClient();

        var (response, html) = await GetFourier(client);
        using var _ = response;
        var paper = Lab12Paper(Lab12IslandHtml(html));

        // The one citation as plain text, no lead (spec Q-048, P2; DEC-418; spec Q-072): no anchor, no address
        // and no handler, so it reads the same before the island is live and without script.
        Tags(paper, "a").ShouldBeEmpty();
        paper.ShouldNotContain("href", Case.Insensitive);
        paper.ShouldNotContain("doi", Case.Insensitive);
        Tags(paper, "script").ShouldBeEmpty();
        var lines = Regex.Matches(paper, """<p\b[^>]*\bdata-paper-link\b[^>]*>(?<content>.*?)</p>""", RegexOptions.Singleline);
        lines.Count.ShouldBe(1);
        foreach (Match line in lines)
        {
            line.Value.ShouldNotContain("onclick");
            PlainText(line.Groups["content"].Value).ShouldBe(PlainText(AboutText.References[4]));
        }

        Tags(html, "a").ShouldNotContain(tag => tag.Contains("doi.org"));
    }

    [Fact]
    public async Task Get_Lab12_PrerendersTheIslandAsWebAssemblyComponent()
    {
        using var client = CreateClient();

        var (response, html) = await GetFourier(client);
        using var _ = response;

        var marker = Lab12IslandMarker(html);
        marker.GetProperty("type").GetString().ShouldBe("webassembly");
        marker.GetProperty("assembly").GetString().ShouldBe("Kmg.Lumini.Quant.Web");
        marker.GetProperty("prerenderId").GetString().ShouldNotBeNullOrEmpty();
        var island = Lab12IslandHtml(html);
        island.ShouldContain("<svg");
        island.ShouldContain("data-lab-stage");
        island.ShouldContain("data-lab-paper");
        island.ShouldContain("data-shared-model");

        // The h1 stays static, outside the island; the canvas is not rendered before the module loads.
        island.ShouldNotContain("<h1");
        island.ShouldNotContain("<canvas");
    }

    [Fact]
    public async Task Get_Lab12_PrerendersControlsDisabled()
    {
        using var client = CreateClient();

        var (response, html) = await GetFourier(client);
        using var _ = response;
        var island = Lab12IslandHtml(html);

        var controls = Tags(island, "button").Concat(Tags(island, "input")).Concat(Tags(island, "select")).ToList();
        controls.Count.ShouldBeGreaterThan(20);
        controls.Where(tag => !Regex.IsMatch(tag, @"\sdisabled[\s=>/]")).ShouldBeEmpty("a control is not disabled");

        Regex.IsMatch(island, """<button\b[^>]*\baria-label="Share link"[^>]*>""").ShouldBeTrue("Share is not in the island");

        // The nine sliders in definition order, with the ids the perf tooling drives.
        var sliders = Lab12.Definition.Parameters.Where(p => p.Kind != ParameterKind.Choice).Select(p => p.Id).ToList();
        sliders.Count.ShouldBe(9);
        Tags(island, "input").Where(tag => tag.Contains("type=\"range\"") && tag.Contains("data-lab-param="))
            .Select(tag => Regex.Match(tag, "data-lab-param=\"([^\"]*)\"").Groups[1].Value)
            .ShouldBe(sliders);

        // The labels, the two segmented controls and the four presets.
        var text = Text(island);
        foreach (var id in Lab12Controls.PanelParameterIds)
        {
            text.ShouldContain(En.Lab12.ParameterLabelParts(id).Name);
        }

        foreach (var id in new[] { Lab12.QuadratureId, Lab12.InterpolationId })
        {
            Tags(island, "button").Count(tag => tag.Contains("role=\"radio\"") && tag.Contains($"data-lab-param=\"{id}\"")).ShouldBe(2, id);
        }

        Tags(island, "button").Count(tag => tag.Contains("data-preset=")).ShouldBe(4);
        foreach (var preset in Lab12.Definition.Presets)
        {
            text.ShouldContain(En.Lab12.PresetLabel(preset.Id));
        }

        // Grid size shows N, never n (DEC-376): the field, the range labels and aria-valuetext.
        Text(Lab12Field(island, Lab12.GridExponentId)).ShouldContain($"value=\"{NumberFormat.Plain(4_096)}\"");
        Text(Tags(island, "input").Single(tag => tag.Contains($"id=\"lab12-{Lab12.GridExponentId}-range\"")))
            .ShouldContain($"aria-valuetext=\"{NumberFormat.Plain(4_096)}\"");
        text.ShouldContain(NumberFormat.Plain(65_536));

        // K* shows the multiple with its price beside it; no warning line at the defaults.
        Lab12Field(island, Lab12.IntegrandStrikeId).ShouldContain("value=\"1\"");
        Regex.Match(island, """<p\b[^>]*\bdata-kstar-price\b[^>]*>(?<text>[^<]*)</p>""").Groups["text"].Value.ShouldBe("= 100");
        island.ShouldNotContain("data-work-warning");
    }

    [Fact]
    public async Task Get_Lab12_WithQuery_PrerendersThatState()
    {
        using var client = CreateClient();

        var query = Lab12Query(
            (Lab12.SpotId, "120"),
            (Lab12.RateId, "0.031"),
            (Lab12.VolatilityId, "0.3"),
            (Lab12.MaturityId, "2"),
            (Lab12.GridExponentId, "10"),
            (Lab12.FrequencyStepId, "0.5"),
            (Lab12.DampingId, "2"),
            (Lab12.QuadratureId, "trapezoid"),
            (Lab12.InterpolationId, "linear"),
            (Lab12.PathsId, "2000"),
            (Lab12.IntegrandStrikeId, "1.2")) + "&s=00c0ffee";
        var (response, html) = await GetFourier(client, "?" + query);
        using var _ = response;
        var island = Lab12IslandHtml(html);

        // The fields: r and sigma in percent (Q-044), N for the grid exponent (DEC-376), the rest plain.
        Lab12Field(island, Lab12.SpotId).ShouldContain("value=\"120\"");
        Lab12Field(island, Lab12.RateId).ShouldContain("value=\"3.1\"");
        Lab12Field(island, Lab12.VolatilityId).ShouldContain("value=\"30\"");
        Lab12Field(island, Lab12.MaturityId).ShouldContain("value=\"2\"");
        Text(Lab12Field(island, Lab12.GridExponentId)).ShouldContain($"value=\"{NumberFormat.Plain(1_024)}\"");
        Lab12Field(island, Lab12.FrequencyStepId).ShouldContain("value=\"0.5\"");
        Lab12Field(island, Lab12.DampingId).ShouldContain("value=\"2\"");
        Text(Lab12Field(island, Lab12.PathsId)).ShouldContain($"value=\"{NumberFormat.Plain(2_000)}\"");
        Lab12Field(island, Lab12.IntegrandStrikeId).ShouldContain("value=\"1.2\"");
        Tags(island, "button").Single(tag => tag.Contains($"data-lab-param=\"{Lab12.QuadratureId}\"") && tag.Contains("aria-checked=\"true\""))
            .ShouldContain($"data-choice=\"{Lab12.Trapezoid}\"");
        Tags(island, "button").Single(tag => tag.Contains($"data-lab-param=\"{Lab12.InterpolationId}\"") && tag.Contains("aria-checked=\"true\""))
            .ShouldContain($"data-choice=\"{Lab12.Linear}\"");
        Regex.Match(island, """<p\b[^>]*\bdata-kstar-price\b[^>]*>(?<text>[^<]*)</p>""").Groups["text"].Value.ShouldBe("= 144");

        // The shared-model line, the summary, the integrand heading and the readouts are the session's own.
        var (_, shown, _) = Lab12Prerendered(query);
        PlainText(Lab12StageFigure(island)).ShouldContain(PlainText(En.Lab12.SharedModelLine(shown.Parameters)));
        Lab12Summary(island).ShouldBe(Text(Lab12StageFrame.Summary(shown.Snapshot, shown.Parameters, En.Lab12)));
        PlainText(Lab12Chart(island, "integrand")).ShouldContain(En.Lab12.IntegrandHeading(144));
        Text(island).ShouldContain(En.Lab12.AtKStar(144));
        island.ShouldNotContain("data-notice=", Case.Sensitive, "a clean link shows a notice");
    }

    [Fact]
    public async Task Get_Lab12_InvalidQuery_PrerendersTheNotice()
    {
        using var client = CreateClient();

        var damping = Lab12.Definition.Parameter(Lab12.DampingId);
        var (response, html) = await GetFourier(client, $"?{damping.Key}=9&s=xyz&paths=2000");
        using var _ = response;
        var island = Lab12IslandHtml(html);

        var notice = Regex.Match(island, """<div\b[^>]*\bdata-notice="rejected"[^>]*>(?<content>.*?)</button>""", RegexOptions.Singleline);
        notice.Success.ShouldBeTrue("the rejected notice is not in the prerender");
        var content = Text(notice.Groups["content"].Value);
        content.ShouldContain("Some settings in this link were not valid, so their default values are used:");
        content.ShouldContain(En.Lab12.RejectedKeyLabel(damping.Key, damping.Id));
        content.ShouldContain("Seed");
        notice.Groups["content"].Value.ShouldContain("aria-label=\"Dismiss notice\"");

        // The default is used.
        damping.Default.ShouldBe(1.5);
        Lab12Field(island, Lab12.DampingId).ShouldContain("value=\"1.5\"");
    }

    [Fact]
    public async Task Get_Lab12_HasNoscriptNotice()
    {
        using var client = CreateClient();

        var (response, html) = await GetFourier(client);
        using var _ = response;

        var noscript = Regex.Match(html, @"<noscript\b[^>]*>(?<content>.*?)</noscript>", RegexOptions.Singleline);
        noscript.Success.ShouldBeTrue("the page has no <noscript>");
        Text(noscript.Groups["content"].Value)
            .ShouldContain("The interactive lab needs JavaScript. Without it you see this view as a still picture.");
        Lab12IslandHtml(html).ShouldNotContain("<noscript");
    }

    [Fact]
    public async Task Get_Lab12_SharedModelLineCarriesTheQBadge()
    {
        using var client = CreateClient();

        var (response, html) = await GetFourier(client, "?" + Lab12Query((Lab12.MaturityId, "2"), (Lab12.PathsId, "2000")));
        using var _ = response;
        var stage = Lab12StageFigure(Lab12IslandHtml(html));

        // One line, the stage's heading, directly above the price chart: the Q badge, then the model
        // in words with its parameters, rate and sigma in percent, "years" at T = 2 (FIN-05).
        var line = Regex.Match(stage, """<p\b[^>]*\bdata-shared-model\b[^>]*>(?<content>.*?)</p>""", RegexOptions.Singleline);
        line.Success.ShouldBeTrue("the shared-model line is not in the stage");
        line.Groups["content"].Value.ShouldContain($"aria-label=\"{En.Lab.MeasureQ}\"");
        PlainText(line.Groups["content"].Value).ShouldEndWith(
            PlainText("European call price · geometric Brownian motion, no dividends · S₀ = 100 · r = 3 % · σ = 20 % · T = 2 years"));
        line.Index.ShouldBeLessThan(stage.IndexOf("data-chart=\"price\"", StringComparison.Ordinal));

        // No chart repeats the parameters.
        PlainText(Lab12Chart(stage, "price")).ShouldNotContain("geometric Brownian motion");
    }

    [Fact]
    public async Task Get_Lab12_ErrorIntegrandAndReadoutHeadingsCarryTheQBadge()
    {
        using var client = CreateClient();

        var (response, html) = await GetFourier(client);
        using var _ = response;
        var island = Lab12IslandHtml(html);

        // The error and integrand charts' headings carry the Q pill; the price chart has no heading
        // of its own - the shared-model line heads it (rule 4).
        foreach (var chart in new[] { "error", "integrand" })
        {
            var heading = Regex.Match(Lab12Chart(island, chart), """<span\b[^>]*\bdata-heading\b[^>]*>.*?</svg>\s*</span>""", RegexOptions.Singleline);
            heading.Success.ShouldBeTrue($"the {chart} chart has no heading");
            heading.Value.ShouldContain("data-measure-pill=\"Q\"");
        }

        Lab12Chart(island, "price").ShouldNotContain("data-measure-pill");
        PlainText(Lab12Chart(island, "error")).ShouldContain(En.Lab12.ErrorHeading);

        // The readouts block is headed with the Q badge; the grid facts carry none.
        var readouts = Lab12Readouts(island);
        var header = readouts[..readouts.IndexOf("id=\"lab12-summary\"", StringComparison.Ordinal)];
        header.ShouldContain("id=\"lab12-readouts-heading\"");
        header.ShouldContain($"aria-label=\"{En.Lab.MeasureQ}\"");
        var facts = Regex.Match(readouts, """<dl\b[^>]*\bdata-grid-facts\b[^>]*>.*?</dl>""", RegexOptions.Singleline);
        facts.Success.ShouldBeTrue("the grid facts are not in the readouts");
        facts.Value.ShouldNotContain($"aria-label=\"{En.Lab.MeasureQ}\"");
    }

    [Fact]
    public async Task Get_Lab12_HasNoPlaybackBarOrPlaybackShortcuts()
    {
        using var client = CreateClient();

        var (response, html) = await GetFourier(client);
        using var _ = response;
        var island = Lab12IslandHtml(html);

        // No progress (spec Q-032): no playback bar, scrubber, speed, seed controls or shortcut hint.
        island.ShouldNotContain($"aria-label=\"{En.Lab.Playback}\"");
        island.ShouldNotContain($"aria-label=\"{En.Lab.Progress}\"");
        island.ShouldNotContain("id=\"lab12-scrubber\"");
        island.ShouldNotContain("data-playback=");
        island.ShouldNotContain($"aria-label=\"{En.Lab.NewSeed}\"");
        Text(island).ShouldNotContain(En.Lab.KeyboardShortcuts);
        Tags(island, "select").ShouldBeEmpty();
        island.ShouldNotContain("popovertarget=");
    }

    [Fact]
    public async Task Get_Lab12_PrerendersPriceErrorAndIntegrandCharts()
    {
        using var client = CreateClient();

        var (response, html) = await GetFourier(client);
        using var _ = response;
        var island = Lab12IslandHtml(html);
        var (_, shown, model) = Lab12Prerendered(null);

        // The price chart: the dashed analytic curve, a dot per drawn node, the K* marker labelled,
        // the seven Monte Carlo diamonds with their bars.
        var price = Lab12Chart(island, "price");
        price.ShouldContain($"aria-label=\"{En.Lab12.StageChartLabel}\"");
        price.ShouldContain("aria-describedby=\"lab12-summary\"");
        Tags(price, "polyline").ShouldContain(tag => tag.Contains("data-formula") && tag.Contains("stroke-dasharray=\"8 5\""));
        Tags(price, "circle").Count(tag => tag.Contains("data-node")).ShouldBe(model.DrawnNodeCount - model.NodesOffChart);
        Tags(price, "line").ShouldContain(tag => tag.Contains("data-kstar"));
        PlainText(price).ShouldContain(Lab12Text.KStarMarker);
        PlainText(price).ShouldContain(En.Lab12.PriceAxisX);
        Tags(price, "polygon").Count(tag => tag.Contains("data-mc")).ShouldBe(Lab12ChartModel.McMarkCount);
        Tags(price, "path").ShouldContain(tag => tag.Contains("data-mc-bars"));

        // The error chart: the accuracy band labelled, the interpolated error line, the node errors,
        // the Monte Carlo standard errors, the log axis labelled as powers of ten.
        var error = Lab12Chart(island, "error");
        error.ShouldContain($"aria-label=\"{En.Lab12.ErrorChartLabel}\"");
        Tags(error, "rect").ShouldContain(tag => tag.Contains("data-accuracy"));
        PlainText(error).ShouldContain(En.Lab12.AccuracyWindowLabel);
        Tags(error, "polyline").ShouldContain(tag => tag.Contains("data-interpolated-error"));
        Tags(error, "circle").Count(tag => tag.Contains("data-node-error")).ShouldBeGreaterThan(0);
        Tags(error, "polygon").Count(tag => tag.Contains("data-mc-error")).ShouldBe(Lab12ChartModel.McMarkCount);
        PlainText(error).ShouldContain("10⁻¹²");

        // The integrand chart: the dashed integrand (DEC-376), the quadrature dots, the truncation
        // line or its end label beyond the axis.
        var integrand = Lab12Chart(island, "integrand");
        integrand.ShouldContain($"aria-label=\"{En.Lab12.IntegrandChartLabel}\"");
        PlainText(integrand).ShouldContain(En.Lab12.IntegrandHeading(100));
        Tags(integrand, "polyline").ShouldContain(tag => tag.Contains("data-integrand") && tag.Contains("stroke-dasharray=\"8 5\""));
        Tags(integrand, "circle").Count(tag => tag.Contains("data-quadrature")).ShouldBe(model.QuadratureNodeCount);
        if (model.TruncationBeyondAxis)
        {
            PlainText(integrand).ShouldContain(PlainText(En.Lab12.TruncationBeyond(Math.Round(model.TruncationPoint, 2))));
        }
        else
        {
            Tags(integrand, "line").ShouldContain(tag => tag.Contains("data-truncation"));
        }

        // The summary describes all three; the legend names every mark.
        Lab12Summary(island).ShouldBe(Text(Lab12StageFrame.Summary(shown.Snapshot, shown.Parameters, En.Lab12)));
        var stage = Lab12StageFigure(island);
        var legend = PlainText(stage[stage.IndexOf("<figcaption", StringComparison.Ordinal)..]);
        foreach (var entry in new[]
        {
            En.Lab12.LegendFormula, En.Lab12.LegendNodes, En.Lab12.LegendMonteCarlo, En.Lab12.LegendKStar,
            En.Lab12.LegendNodeErrors, En.Lab12.LegendInterpolatedError, En.Lab12.LegendMonteCarloStandardError,
            En.Lab12.LegendAccuracyWindow, En.Lab12.LegendIntegrand, En.Lab12.LegendGridFrequencies, En.Lab12.LegendTruncation,
        })
        {
            legend.ShouldContain(PlainText(entry));
        }
    }

    [Fact]
    public async Task Get_Lab12_PrerendersGridFactsNextToTheComparison()
    {
        using var client = CreateClient();

        var (response, html) = await GetFourier(client);
        using var _ = response;
        var island = Lab12IslandHtml(html);
        var (_, shown, _) = Lab12Prerendered(null);
        var strip = shown.Snapshot.Strip;

        // LAB12-5: the grid facts sit in the readouts, after the comparison and before What you see.
        var readouts = Lab12Readouts(island);
        var facts = Regex.Match(readouts, """<dl\b[^>]*\bdata-grid-facts\b[^>]*>(?<content>.*?)</dl>""", RegexOptions.Singleline);
        facts.Success.ShouldBeTrue("the grid facts are not in the readouts");
        facts.Index.ShouldBeGreaterThan(readouts.IndexOf("data-readout=\"montecarloatmoney\"", StringComparison.Ordinal));
        island.IndexOf("data-grid-facts", StringComparison.Ordinal)
            .ShouldBeLessThan(island.IndexOf("id=\"lab12-whatyousee-heading\"", StringComparison.Ordinal));

        var content = facts.Groups["content"].Value;
        Regex.Matches(content, @"<dt\b[^>]*>(?<name>[^<]*)</dt>").Select(match => Text(match.Groups["name"].Value))
            .ShouldBe(
            [
                En.Lab12.GridFactGridSize, En.Lab12.GridFactFrequencyStep, En.Lab12.GridFactStrikeSpacing,
                En.Lab12.GridFactStrikeGap, En.Lab12.GridFactStrikeRange, Lab12Text.GridFactSpacingProduct,
                En.Lab12.GridFactTruncation, En.Lab12.GridFactWindowStrikes, En.Lab12.GridFactQuadrature,
                En.Lab12.GridFactInterpolation,
            ]);
        string Fact(string key) =>
            PlainText(Regex.Match(content, $"""<dd\b[^>]*\bdata-grid-fact="{key}"[^>]*>(?<value>.*?)</dd>""", RegexOptions.Singleline).Groups["value"].Value);
        Fact("grid-size").ShouldBe(PlainText(NumberFormat.Integer(4_096)));
        Fact("frequency-step").ShouldBe("0.25");
        Fact("strike-spacing").ShouldBe(PlainText(NumberFormat.Real(strip.Lambda) + " " + En.Lab12.GridFactStrikeSpacingNote));
        Fact("truncation").ShouldBe(PlainText(NumberFormat.Real(1_024)));
        Fact("window-strikes").ShouldBe(PlainText(NumberFormat.Integer(strip.LastWindowNode - strip.FirstWindowNode + 1)));
        Fact("quadrature").ShouldBe("Simpson");
        Fact("interpolation").ShouldBe("Cubic");
    }

    [Fact]
    public async Task Get_Lab12_AboveLevel_PrerendersDeterministicChartsWithoutMonteCarloAndCaption()
    {
        using var client = CreateClient();

        // The first paths rung above the work level: no Monte Carlo is computed in advance (spec
        // Q-040, rule 2; DEC-54), the deterministic strip, curve, errors and integrand are.
        var paths = (int)Lab12Controls.Spec(Lab12.PathsId).Ladder!.First(rung => rung > Lab12.WorkWarningLevel);
        paths.ShouldBe(100_000);
        var query = Lab12Query((Lab12.PathsId, paths.ToString(CultureInfo.InvariantCulture)));
        var session = Lab12Session.Open(En, query);
        session.Shown.ShouldBeNull();
        var (response, html) = await GetFourier(client, "?" + query);
        using var _ = response;
        var island = Lab12IslandHtml(html);

        // The price chart: the formula curve, the nodes and the K* marker with the above-level
        // caption; no Monte Carlo diamond or bar.
        var price = Lab12Chart(island, "price");
        Tags(price, "polyline").ShouldContain(tag => tag.Contains("data-formula"));
        Tags(price, "circle").ShouldContain(tag => tag.Contains("data-node"));
        Tags(price, "line").ShouldContain(tag => tag.Contains("data-kstar"));
        PlainText(price).ShouldContain(En.Lab.AboveLevelCaption);
        Tags(price, "polygon").ShouldNotContain(tag => tag.Contains("data-mc"));
        price.ShouldNotContain("data-mc-bars");

        // The error chart keeps the FFT errors and drops the Monte Carlo standard errors; the
        // integrand chart is drawn.
        var error = Lab12Chart(island, "error");
        Tags(error, "polyline").ShouldContain(tag => tag.Contains("data-interpolated-error"));
        Tags(error, "circle").ShouldContain(tag => tag.Contains("data-node-error"));
        error.ShouldNotContain("data-mc-error");
        Tags(Lab12Chart(island, "integrand"), "polyline").ShouldContain(tag => tag.Contains("data-integrand"));

        // The Monte Carlo readout "—" with the above-level reason, the deterministic ones their
        // values; the above-level summary and the work-warning line under the paths.
        var tooltips = Tooltips(island);
        tooltips["lab12-readout-tip-montecarloatmoney"].ShouldBe(En.Lab.AboveLevelReason);
        tooltips.ShouldNotContainKey("lab12-readout-tip-maxnodeerror");
        tooltips.ShouldNotContainKey("lab12-readout-tip-kstarfft");
        var strip = Lab12Strip.For(session.Parameters);
        Lab12Summary(island).ShouldBe(Text(En.Lab12.AboveLevelSummary(
            session.Parameters,
            strip.LastWindowNode - strip.FirstWindowNode + 1,
            Lab12ChartModel.DrawnNodeCountOf(strip),
            Lab12ReadoutRoll.FormatSpoken(Lab12Readout.MaxNodeError, strip.MaxNodeError.Value, En.Lab12))));
        Text(island).ShouldContain(En.Lab12.WorkWarning(paths));
    }

    [Fact]
    public async Task Get_Lab12_Defaults_SvgIsAtMost512KB()
    {
        using var client = CreateClient();

        // The defaults, and n 16 - the node subset and the densest grid.
        foreach (var query in new[] { string.Empty, "?" + Lab12Query((Lab12.GridExponentId, "16"), (Lab12.PathsId, "1000")) })
        {
            var (response, html) = await GetFourier(client, query);
            using var _ = response;
            Encoding.UTF8.GetByteCount(Lab12StageFigure(Lab12IslandHtml(html))).ShouldBeLessThanOrEqualTo(512 * 1024, query);
        }
    }

    [Fact]
    public async Task Get_Lab12_CarriesNonceNoindexAndNoSetCookie()
    {
        using var client = CreateClient();

        var (response, html) = await GetFourier(client);
        using var _ = response;

        BootScriptNonce(html).ShouldBe(NonceFromHeader(response));
        Regex.IsMatch(html, """<meta\s+name="robots"\s+content="noindex"\s*/?>""")
            .ShouldBeTrue("the robots noindex meta is not in the page");
        response.Headers.Contains("Set-Cookie").ShouldBeFalse();
        ShouldBePrivateAndNoCache(response);
    }

    // The timing readouts' group (spec Q-043): from its root to the end of its note line.
    private static string Lab12TimingGroup(string readouts)
    {
        var group = Regex.Match(
            readouts,
            """<div\b[^>]*\bdata-readout-group="timings"[^>]*>.*?<p\b[^>]*\bdata-timings-note\b[^>]*>.*?</p>""",
            RegexOptions.Singleline);
        group.Success.ShouldBeTrue("the timing readouts are not in the readouts");
        return group.Value;
    }

    private static string Lab12TimingKey(Lab12TimingReadout readout) => "timing-" + readout.ToString().ToLowerInvariant();

    [Fact]
    public async Task Get_Lab12_TimingsAreDashWithReasonInPrerender()
    {
        using var client = CreateClient();

        var (response, html) = await GetFourier(client);
        using var _ = response;
        var island = Lab12IslandHtml(html);
        var readouts = Lab12Readouts(island);
        var group = Lab12TimingGroup(readouts);
        var tooltips = Tooltips(island);

        // After the Monte Carlo comparison and before the grid facts: the four timings in order,
        // each "—" with the browser reason (ENG-54), then the note line once.
        var at = readouts.IndexOf(group, StringComparison.Ordinal);
        at.ShouldBeGreaterThan(readouts.IndexOf("data-readout=\"montecarloformula\"", StringComparison.Ordinal));
        at.ShouldBeLessThan(readouts.IndexOf("data-grid-facts", StringComparison.Ordinal));
        var names = Regex.Matches(
            group,
            """<span\b[^>]*\bdata-readout-name="(?<key>[^"]*)"[^>]*>(?<content>.*?)</span>\s*<span\b[^>]*\bdata-readout=""",
            RegexOptions.Singleline);
        names.Select(match => match.Groups["key"].Value)
            .ShouldBe(Enum.GetValues<Lab12TimingReadout>().Select(Lab12TimingKey));
        var shownNames = names.Select(match => PlainText(match.Groups["content"].Value)).ToList();
        shownNames[0].ShouldBe(En.Lab12.FormulaPerStrike);
        shownNames[1].ShouldBe(PlainText(En.Lab12.FftWholeStrip(4_096)));
        shownNames[2].ShouldBe(En.Lab12.FftPerStrike);
        shownNames[3].ShouldStartWith(En.Lab12.MonteCarloPerStrike);
        tooltips["lab12-name-tip-timing-montecarloperstrike"].ShouldBe(En.Lab12.MonteCarloPerStrikeTooltip);

        foreach (var readout in Enum.GetValues<Lab12TimingReadout>())
        {
            var key = Lab12TimingKey(readout);
            var value = Regex.Match(
                group, $"data-readout=\"{key}\"[^>]*>(?<shown>.*?)<span id=\"lab12-readout-tip-{key}\"", RegexOptions.Singleline);
            value.Success.ShouldBeTrue($"the {key} readout shows no dash with a reason");
            PlainText(value.Groups["shown"].Value).ShouldBe(NumberFormat.Undefined);
            tooltips[$"lab12-readout-tip-{key}"].ShouldBe(En.Lab12.TimingBrowserReason);
        }

        Regex.Matches(island, @"\bdata-timings-note\b").Count.ShouldBe(1);
        var note = Regex.Match(group, """<p\b[^>]*\bdata-timings-note\b[^>]*>(?<note>.*?)</p>""", RegexOptions.Singleline);
        PlainText(note.Groups["note"].Value).ShouldBe(En.Lab12.TimingsNote);
        group.ShouldNotContain(En.Lab12.TimingSettleReason);
    }

    [Fact]
    public async Task Get_Lab12_TimingReadoutsCarryNoQBadge()
    {
        using var client = CreateClient();

        var (response, html) = await GetFourier(client);
        using var _ = response;
        var readouts = Lab12Readouts(Lab12IslandHtml(html));
        var group = Lab12TimingGroup(readouts);

        // The readouts block is headed with the Q badge once (rule 4); the timings, measured on
        // this device, carry none of their own.
        var badge = $"aria-label=\"{En.Lab.MeasureQ}\"";
        Regex.Matches(readouts, Regex.Escape(badge)).Count.ShouldBe(1);
        readouts.IndexOf(badge, StringComparison.Ordinal).ShouldBeLessThan(readouts.IndexOf(group, StringComparison.Ordinal));
        group.ShouldNotContain(badge);
        group.ShouldNotContain("data-measure-pill");
    }
}
