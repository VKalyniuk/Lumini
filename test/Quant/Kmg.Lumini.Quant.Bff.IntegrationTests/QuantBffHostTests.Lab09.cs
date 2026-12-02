using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Bff.IntegrationTests;

// The LAB09 page (spec Q-031, task 5): static SSR around a prerendered WebAssembly island whose
// second root is the paper header (Sharpe 1964, no language), the scatter over the risk
// decomposition and the Security Market Line as inline SVG. Sizes stay small (n <= 120) or the
// defaults, except the SVG-size gate at n 2 000; no above-level query exists while the level is
// the largest n (spec Q-031, Domain).
public partial class QuantBffHostTests
{
    private const string SharpeAndTheCapmPath = "/labs/sharpe-and-the-capm";

    private const string Lab09LabTypeName = "Kmg.Lumini.Quant.Web.Labs.Lab09Lab";

    private async Task<(HttpResponseMessage Response, string Html)> GetSharpe(HttpClient client, string query = "")
    {
        var response = await client.GetAsync(SharpeAndTheCapmPath + query, Cancellation);
        var html = await response.Content.ReadAsStringAsync(Cancellation);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (response, html);
    }

    // The start marker of the Lab09Lab island.
    private static Match Lab09IslandStart(string html) =>
        ComponentMarker.Matches(html)
            .Where(match => JsonDocument.Parse(match.Groups["json"].Value).RootElement
                .TryGetProperty("typeName", out var typeName) && typeName.GetString() == Lab09LabTypeName)
            .ToList()
            .ShouldHaveSingleItem("the page holds not exactly one Lab09Lab island marker");

    private static JsonElement Lab09IslandMarker(string html) =>
        JsonDocument.Parse(Lab09IslandStart(html).Groups["json"].Value).RootElement;

    // The island's prerendered HTML, between its start marker and the end marker of its prerender id.
    private static string Lab09IslandHtml(string html)
    {
        var start = Lab09IslandStart(html);
        var prerenderId = Lab09IslandMarker(html).GetProperty("prerenderId").GetString();
        prerenderId.ShouldNotBeNullOrEmpty();
        var end = html.IndexOf($"<!--Blazor:{{\"prerenderId\":\"{prerenderId}\"}}-->", start.Index + start.Length, StringComparison.Ordinal);
        end.ShouldBeGreaterThan(start.Index, "the island's end marker is not in the page");
        return html[(start.Index + start.Length)..end];
    }

    // The full-form wrapper of a LAB09 chart (data-chart="scatter", "decomposition" or "sml"): its
    // text and its plot, up to the next chart or the legend.
    private static string Lab09Chart(string island, string chart)
    {
        var start = Regex.Match(island, $"""<div\b[^>]*\bdata-chart="{chart}"[^>]*>""");
        start.Success.ShouldBeTrue($"the {chart} chart is not in the island");
        var next = island.IndexOf("data-chart=", start.Index + start.Length, StringComparison.Ordinal);
        var end = next < 0 ? island.IndexOf("<figcaption", start.Index, StringComparison.Ordinal) : next;
        end.ShouldBeGreaterThan(start.Index);
        return island[start.Index..end];
    }

    // The stage figure: every chart, the SVG stand-in and the legend.
    private static string Lab09StageFigure(string island)
    {
        var start = Regex.Match(island, """<figure\b[^>]*\bdata-lab-stage[^>]*>""");
        start.Success.ShouldBeTrue("the stage is not in the island");
        var end = island.IndexOf("</figure>", start.Index, StringComparison.Ordinal);
        end.ShouldBeGreaterThan(start.Index);
        return island[start.Index..(end + "</figure>".Length)];
    }

    // The text of a readout's large value in the table (data-readout="betaestimate" and so on),
    // its unit and standard error included, up to the end of its cell or its test line.
    private static string Lab09Value(string island, string readout)
    {
        var value = Regex.Match(
            island,
            $"""<span\b[^>]*\bdata-readout="{readout}"[^>]*>(?<content>.*?)</span>\s*(?=</td>|<span\b[^>]*\bdata-readout-(test|label))""",
            RegexOptions.Singleline);
        value.Success.ShouldBeTrue($"the readout '{readout}' is not in the island");
        return PlainText(value.Groups["content"].Value);
    }

    // The text of a span marked with a data attribute (data-readout-test="alpha" ...); null when absent.
    private static string? Lab09Marked(string html, string attribute)
    {
        var match = Regex.Match(html, $"""<span\b[^>]*\b{attribute}(?=[\s>])[^>]*>(?<content>.*?)</span>\s*(?=</td>|<span)""", RegexOptions.Singleline);
        return match.Success ? PlainText(match.Groups["content"].Value) : null;
    }

    // The Periods readout, "k / n months".
    private static string Lab09Periods(string island)
    {
        var periods = Regex.Match(island, """<span\b[^>]*\bdata-readout="periods"[^>]*>(?<content>.*?)</span>""", RegexOptions.Singleline);
        periods.Success.ShouldBeTrue("the Periods readout is not in the island");
        return PlainText(periods.Groups["content"].Value);
    }

    // The summary sentence the charts are described by (A11Y-04).
    private static string Lab09Summary(string island)
    {
        var summary = Regex.Match(island, """<p\b[^>]*\bid="lab09-summary"[^>]*>(?<text>.*?)</p>""", RegexOptions.Singleline);
        summary.Success.ShouldBeTrue("the summary is not in the island");
        return Text(summary.Groups["text"].Value).Trim();
    }

    // The paper header's content: from its root element to the start of the notices or the stage.
    private static string Lab09Paper(string island)
    {
        var root = Regex.Match(island, """<div\b[^>]*\bdata-lab-paper\b[^>]*>""");
        root.Success.ShouldBeTrue("the paper header is not in the island");
        var end = island.IndexOf("data-lab-stage", root.Index, StringComparison.Ordinal);
        end.ShouldBeGreaterThan(root.Index);
        return island[root.Index..end];
    }

    // The model the prerender draws for a query at or below the level (the session filled it).
    private static (Lab09Session Session, Lab09Result Shown, Lab09ChartModel Model) Lab09Prerendered(string query)
    {
        var session = Lab09Session.Open(En, query);
        var shown = session.Shown.ShouldNotBeNull();
        return (session, shown, Lab09ChartModel.From(shown.Snapshot, shown.Parameters, session.Computation));
    }

    // The field of a LAB09 parameter.
    private static string Lab09Field(string island, string id) =>
        Tags(island, "input").Single(tag => tag.Contains($"id=\"lab09-{id}-field\""));

    [Fact]
    public async Task Get_Lab09_RendersTitlePaperExplanationAndFormulasOnTheServer()
    {
        using var client = CreateClient();

        var (response, html) = await GetSharpe(client);
        using var _ = response;
        var text = Text(html);

        text.ShouldContain("<title>Sharpe and the CAPM - Quant</title>");
        Regex.IsMatch(text, $"""<meta\s+name="description"\s+content="{Regex.Escape(En.Lab09.Description)}"\s*/?>""")
            .ShouldBeTrue("the meta description is not in the page");
        Regex.IsMatch(html, @"<h1\b[^>]*>Sharpe and the CAPM</h1>").ShouldBeTrue("the static h1 is not in the page");

        // Caveats are static, after the island.
        var island = Lab09IslandHtml(html);
        var after = Text(html[(html.IndexOf(island, StringComparison.Ordinal) + island.Length)..]);
        after.ShouldContain("Caveats");
        foreach (var caveat in En.Lab09.Caveats)
        {
            after.ShouldContain(caveat);
        }

        // The paper section in the island's prerender (spec Q-072, DEC-596): the summary and every
        // paragraph of the essay.
        var paper = Lab09Paper(island);
        var year = Regex.Match(paper, """<summary\b[^>]*>(?<year>.*?)</summary>""", RegexOptions.Singleline);
        year.Success.ShouldBeTrue("the paper section has no summary");
        PlainText(year.Groups["year"].Value).ShouldBe("1964 · About the paper");
        foreach (var paragraph in En.Lab09.PaperParagraphs)
        {
            PlainText(paper).ShouldContain(PlainText(paragraph));
        }

        // What you see, Theory and Try this are in the island's prerender, in reading order.
        var islandText = Text(island);
        islandText.ShouldContain(En.Lab09.WhatYouSee);
        var whatYouSee = island.IndexOf("id=\"lab09-whatyousee-heading\"", StringComparison.Ordinal);
        var theory = island.IndexOf("id=\"lab09-theory-heading\"", StringComparison.Ordinal);
        var tryThis = island.IndexOf("id=\"lab09-trythis-heading\"", StringComparison.Ordinal);
        whatYouSee.ShouldBeGreaterThan(island.IndexOf("aria-label=\"Playback\"", StringComparison.Ordinal));
        theory.ShouldBeGreaterThan(whatYouSee);
        tryThis.ShouldBeGreaterThan(theory);
        foreach (var tryThisItem in Lab09.Definition.TryThis)
        {
            islandText.ShouldContain(En.Lab09.TryThisTitle(tryThisItem.Id));
        }

        // Theory (LAB09-1): the lead that keeps the CAPM apart from the regression, before the
        // formulas as MathML, then the risk split.
        islandText.ShouldContain(En.Lab09.TheoryLead);
        islandText.ShouldContain(En.Lab09.TheoryRiskSplit);
        var lead = island.IndexOf(WebUtility.HtmlEncode(En.Lab09.TheoryLead)[..40], StringComparison.Ordinal);
        lead.ShouldBeGreaterThan(theory);
        lead.ShouldBeLessThan(island.IndexOf("<math", theory, StringComparison.Ordinal));
        Regex.Matches(island, """<math xmlns="http://www.w3.org/1998/Math/MathML" display="(block|inline)">""").Count
            .ShouldBe(En.Formulas.Lab09Theory.Count, "the formulas are not MathML in the server's HTML");
        foreach (var formula in En.Formulas.Lab09Theory)
        {
            island.ShouldContain(formula.Value);
        }
    }

    [Fact]
    public async Task Get_Lab09_PaperCitationIsPlainTextWithoutLanguage()
    {
        using var client = CreateClient();

        var (response, html) = await GetSharpe(client);
        using var _ = response;
        var paper = Lab09Paper(Lab09IslandHtml(html));

        // The one citation line, plain text without a lead (spec Q-048, P2; DEC-418; spec Q-072): no
        // link and no address; the line ends with the citation, with no language after it (an
        // English paper).
        Tags(paper, "a").ShouldBeEmpty();
        paper.ShouldNotContain("href", Case.Insensitive);
        paper.ShouldNotContain("doi", Case.Insensitive);

        var lines = Regex.Matches(paper, """<p\b[^>]*\bdata-paper-link\b[^>]*>(?<content>.*?)</p>""", RegexOptions.Singleline);
        lines.Count.ShouldBe(1);
        foreach (Match line in lines)
        {
            PlainText(line.Groups["content"].Value).ShouldBe(PlainText(AboutText.References[1]));
        }

        Tags(paper, "script").ShouldBeEmpty();
        Tags(html, "a").ShouldNotContain(tag => tag.Contains("doi.org"));
    }

    [Fact]
    public async Task Get_Lab09_PrerendersTheIslandAsWebAssemblyComponent()
    {
        using var client = CreateClient();

        var (response, html) = await GetSharpe(client);
        using var _ = response;

        var marker = Lab09IslandMarker(html);
        marker.GetProperty("type").GetString().ShouldBe("webassembly");
        marker.GetProperty("assembly").GetString().ShouldBe("Kmg.Lumini.Quant.Web");
        marker.GetProperty("prerenderId").GetString().ShouldNotBeNullOrEmpty();
        var island = Lab09IslandHtml(html);
        island.ShouldContain("<svg");
        island.ShouldContain("data-lab-stage");
        island.ShouldContain("data-lab-paper");

        // The h1 stays static, outside the island; the canvas is not rendered before the module loads.
        island.ShouldNotContain("<h1");
        island.ShouldNotContain("<canvas");
    }

    [Fact]
    public async Task Get_Lab09_PrerendersControlsDisabled()
    {
        using var client = CreateClient();

        var (response, html) = await GetSharpe(client);
        using var _ = response;
        var island = Lab09IslandHtml(html);

        var controls = Tags(island, "button").Concat(Tags(island, "input")).Concat(Tags(island, "select")).ToList();
        controls.Count.ShouldBeGreaterThan(20);
        controls.Where(tag => !Regex.IsMatch(tag, @"\sdisabled[\s=>/]")).ShouldBeEmpty("a control is not disabled");

        Regex.IsMatch(island, """<button\b[^>]*\baria-label="Share link"[^>]*>""").ShouldBeTrue("Share is not in the island");

        // Every number a slider in definition order, with the ids the perf tooling drives; n on its ladder.
        Tags(island, "input").Where(tag => tag.Contains("type=\"range\"") && tag.Contains("data-lab-param="))
            .Select(tag => Regex.Match(tag, "data-lab-param=\"([^\"]*)\"").Groups[1].Value)
            .ShouldBe(["mx", "sx", "beta", "alpha", "se", "rf", "n"]);
        foreach (var id in new[] { "lab09-beta-range", "lab09-se-range", "lab09-n-range", "lab09-scrubber" })
        {
            Tags(island, "input").ShouldContain(tag => tag.Contains($"id=\"{id}\""), $"#{id} is not in the island");
        }

        var periods = Tags(island, "input").Single(tag => tag.Contains("data-lab-param=\"n\""));
        periods.ShouldContain($"max=\"{Lab09Controls.PeriodsLadder.Count - 1}\"");
        Text(periods).ShouldContain("aria-valuetext=\"120\"");
        var text = Text(island);
        foreach (var parameter in Lab09.Definition.Parameters.Where(p => p.Id != Lab09.RawId))
        {
            var (name, _) = En.Lab09.ParameterLabelParts(parameter.Id);
            text.ShouldContain(name);
        }

        // Raw returns as a checkbox, off by default, after the sliders.
        var raw = Tags(island, "input").Where(tag => tag.Contains("type=\"checkbox\"") && tag.Contains("data-lab-view=")).ShouldHaveSingleItem();
        raw.ShouldContain("data-lab-view=\"raw\"");
        Regex.IsMatch(raw, @"\schecked[\s=>/]").ShouldBeFalse();
        text.ShouldContain(En.Lab09.ParameterLabel(Lab09.RawId));
        island.IndexOf("data-lab-view=\"raw\"", StringComparison.Ordinal)
            .ShouldBeGreaterThan(island.IndexOf("data-lab-param=\"n\"", StringComparison.Ordinal));

        // The four presets.
        Tags(island, "button").Count(tag => tag.Contains("data-preset=")).ShouldBe(4);
        foreach (var preset in Lab09.Definition.Presets)
        {
            text.ShouldContain(En.Lab09.PresetLabel(preset.Id));
        }

        Tags(island, "select").ShouldHaveSingleItem();
        Tags(island, "input").Count(tag => tag.Contains("aria-label=\"Progress\"")).ShouldBe(1);
    }

    [Fact]
    public async Task Get_Lab09_WithQuery_PrerendersThatState()
    {
        using var client = CreateClient();

        const string Query = "mx=0.01&sx=0.05&beta=0.8&alpha=0.002&se=0.04&rf=0.003&n=60&raw=on&t=40&s=00c0ffee";
        var (response, html) = await GetSharpe(client, "?" + Query);
        using var _ = response;
        var island = Lab09IslandHtml(html);

        // The fields in percent for the returns (Q-044), beta and n plain.
        Lab09Field(island, "mx").ShouldContain("value=\"1\"");
        Lab09Field(island, "sx").ShouldContain("value=\"5\"");
        Lab09Field(island, "beta").ShouldContain("value=\"0.8\"");
        Lab09Field(island, "alpha").ShouldContain("value=\"0.2\"");
        Lab09Field(island, "se").ShouldContain("value=\"4\"");
        Lab09Field(island, "rf").ShouldContain("value=\"0.3\"");
        Lab09Field(island, "n").ShouldContain("value=\"60\"");
        Regex.IsMatch(Tags(island, "input").Single(tag => tag.Contains("data-lab-view=\"raw\"")), @"\schecked[\s=>/]").ShouldBeTrue();
        Text(island).ShouldContain("00c0ffee");

        // 40 of 60 months, and the scrubber there.
        Lab09Periods(island).ShouldBe("40 / 60 months");
        var scrubber = Tags(island, "input").Single(tag => tag.Contains("aria-label=\"Progress\""));
        scrubber.ShouldContain("max=\"60\"");
        scrubber.ShouldContain("value=\"40\"");

        // Each readout the session's own: the estimates at the prefix, the theory values; raw
        // returns change none (R4).
        var (_, shown, model) = Lab09Prerendered(Query);
        var snapshot = shown.Snapshot;
        snapshot.Prefix.ShouldBe(40);
        var beta = Lab09Value(island, "betaestimate").TrimStart('≈');
        beta.ShouldStartWith(Lab09ReadoutRoll.Format(Lab09Readout.BetaEstimate, snapshot.Beta.Value));
        beta.ShouldEndWith($"(SE {Lab09ReadoutRoll.Format(Lab09Readout.BetaStandardError, snapshot.BetaStandardError.Value)})");
        Lab09Value(island, "truebeta").ShouldBe(Lab09ReadoutRoll.Format(Lab09Readout.TrueBeta, 0.8));
        var alpha = Lab09Value(island, "alphaestimate").TrimStart('≈');
        alpha.ShouldStartWith($"{Lab09ReadoutRoll.Format(Lab09Readout.AlphaEstimate, snapshot.Alpha.Value)} %");
        alpha.ShouldEndWith($"(SE {Lab09ReadoutRoll.Format(Lab09Readout.AlphaStandardError, snapshot.AlphaStandardError.Value)} %)");
        Lab09Value(island, "truealpha").ShouldBe($"{Lab09ReadoutRoll.Format(Lab09Readout.TrueAlpha, 0.002)} %");
        Lab09Marked(island, "data-readout-test=\"alpha\"").ShouldNotBeNull().TrimStart('≈').ShouldBe(PlainText(En.Lab09.AlphaTest(
            Lab09ReadoutRoll.Format(Lab09Readout.AlphaT, snapshot.AlphaT.Value),
            Lab09ReadoutRoll.Format(Lab09Readout.AlphaPValue, snapshot.AlphaPValue.Value))));
        Lab09Marked(island, "data-readout-label=\"alpha\"").ShouldBe(En.Lab09.AlphaLabel(snapshot.AlphaSignificant, 0.002));
        Lab09Value(island, "rsquared").TrimStart('≈').ShouldBe(Lab09ReadoutRoll.Format(Lab09Readout.RSquared, snapshot.RSquared.Value));
        Lab09Value(island, "theoryrsquared").ShouldBe(Lab09ReadoutRoll.Format(Lab09Readout.TheoryRSquared, snapshot.Theory.RSquared.Value));

        // The scatter drawn raw, its 40 points; the summary ends with the raw sentence.
        model.ShowRaw.ShouldBeTrue();
        model.PointCount.ShouldBe(40);
        Lab09Chart(island, "scatter").ShouldContain(En.Lab09.ScatterAxisXRaw);
        Lab09Summary(island).ShouldBe(Text(En.Lab09.ChartSummary(40, shown.Parameters, snapshot.Beta)));
        Lab09Summary(island).ShouldEndWith(En.Lab09.RawSentence(shown.Parameters));
        island.ShouldNotContain("data-notice=", Case.Sensitive, "a clean link shows a notice");
    }

    [Fact]
    public async Task Get_Lab09_InvalidQuery_PrerendersTheNotice()
    {
        using var client = CreateClient();

        var (response, html) = await GetSharpe(client, "?beta=9&n=1&s=xyz");
        using var _ = response;
        var island = Lab09IslandHtml(html);

        var notice = Regex.Match(island, """<div\b[^>]*\bdata-notice="rejected"[^>]*>(?<content>.*?)</button>""", RegexOptions.Singleline);
        notice.Success.ShouldBeTrue("the rejected notice is not in the prerender");
        Text(notice.Groups["content"].Value)
            .ShouldContain("Some settings in this link were not valid, so their default values are used: True beta β, Periods n (months), Seed.");
        notice.Groups["content"].Value.ShouldContain("aria-label=\"Dismiss notice\"");

        // The defaults are used.
        Text(island).ShouldContain("3f9a01c2");
        Lab09Field(island, "beta").ShouldContain("value=\"1.2\"");
        Lab09Field(island, "n").ShouldContain("value=\"120\"");
    }

    [Fact]
    public async Task Get_Lab09_HasNoscriptNotice()
    {
        using var client = CreateClient();

        var (response, html) = await GetSharpe(client);
        using var _ = response;

        var noscript = Regex.Match(html, @"<noscript\b[^>]*>(?<content>.*?)</noscript>", RegexOptions.Singleline);
        noscript.Success.ShouldBeTrue("the page has no <noscript>");
        Text(noscript.Groups["content"].Value)
            .ShouldContain("The interactive lab needs JavaScript. Without it you see this view as a still picture.");
        Lab09IslandHtml(html).ShouldNotContain("<noscript");
    }

    [Fact]
    public async Task Get_Lab09_CarriesNonceNoindexAndNoSetCookie()
    {
        using var client = CreateClient();

        var (response, html) = await GetSharpe(client, "?beta=1.5&n=60&t=30");
        using var _ = response;

        BootScriptNonce(html).ShouldBe(NonceFromHeader(response));
        Regex.IsMatch(html, """<meta\s+name="robots"\s+content="noindex"\s*/?>""")
            .ShouldBeTrue("the robots noindex meta is not in the page");
        response.Headers.Contains("Set-Cookie").ShouldBeFalse();
        ShouldBePrivateAndNoCache(response);
    }

    [Fact]
    public async Task Get_Lab09_PrerendersScatterDecompositionAndSml()
    {
        using var client = CreateClient();

        const string Query = "n=60&t=60";
        var (response, html) = await GetSharpe(client, "?" + Query);
        using var _ = response;
        var island = Lab09IslandHtml(html);
        var (_, shown, model) = Lab09Prerendered(Query);

        // The scatter as the stage, then the decomposition left and the SML right under it.
        var scatterAt = island.IndexOf("data-chart=\"scatter\"", StringComparison.Ordinal);
        var decompositionAt = island.IndexOf("data-chart=\"decomposition\"", StringComparison.Ordinal);
        var smlAt = island.IndexOf("data-chart=\"sml\"", StringComparison.Ordinal);
        scatterAt.ShouldBeGreaterThan(0);
        decompositionAt.ShouldBeGreaterThan(scatterAt);
        smlAt.ShouldBeGreaterThan(decompositionAt);

        // The scatter: the true and the fitted line, the dots inside the axes, the newest on top.
        var scatter = Lab09Chart(island, "scatter");
        scatter.ShouldContain(En.Lab09.ScatterAxisXExcess);
        Text(scatter).ShouldContain(En.Lab09.ScatterAxisYExcess);
        Tags(scatter, "line").Count(tag => tag.Contains("data-true-line")).ShouldBe(1);
        Tags(scatter, "line").Count(tag => tag.Contains("data-ols-line")).ShouldBe(1);
        var (dots, newest) = Lab09StageSvg.Dots(model);
        Tags(scatter, "circle").Count(tag => !tag.Contains("data-newest")).ShouldBe(dots.Length);
        Tags(scatter, "circle").Count(tag => tag.Contains("data-newest")).ShouldBe(newest is null ? 0 : 1);

        // The decomposition: the theory and the sample bar, each in two parts, a share above each.
        var decomposition = Lab09Chart(island, "decomposition");
        Text(decomposition).ShouldContain(En.Lab09.DecompositionHeading);
        Tags(decomposition, "rect").Count(tag => tag.Contains("data-bar-part=")).ShouldBe(4);
        Tags(decomposition, "span").Count(tag => tag.Contains("data-share=")).ShouldBe(2);
        Regex.IsMatch(decomposition, @"\bdata-decomposition-caption\b(?!s)").ShouldBeFalse("the sample bar has a caption");

        // The SML: its line, a true tick per SML asset, the five assets' dots and the studied asset.
        var sml = Lab09Chart(island, "sml");
        Text(sml).ShouldContain(En.Lab09.SmlHeading);
        Tags(sml, "line").Count(tag => tag.Contains("data-sml-line")).ShouldBe(1);
        var ticks = Regex.Match(sml, """<g\b[^>]*\bdata-sml-ticks\b[^>]*>(?<content>.*?)</g>""", RegexOptions.Singleline);
        ticks.Success.ShouldBeTrue("the SML has no theory ticks");
        Tags(ticks.Groups["content"].Value, "line").Count.ShouldBe(Lab09ChartModel.StudiedAssetIndex);
        var smlDots = Regex.Match(sml, """<g\b[^>]*\bdata-sml-dots\b[^>]*>(?<content>.*?)</g>""", RegexOptions.Singleline);
        smlDots.Success.ShouldBeTrue("the SML has no asset dots");
        Tags(smlDots.Groups["content"].Value, "circle").Count
            .ShouldBe(Enumerable.Range(0, Lab09ChartModel.StudiedAssetIndex).Count(i => model.SmlPoint(i) is not null));
        Tags(sml, "circle").Count(tag => tag.Contains("data-studied")).ShouldBe(model.SmlPoint(Lab09ChartModel.StudiedAssetIndex) is null ? 0 : 1);

        // The summary at the prefix; the legend after every chart.
        Lab09Summary(island).ShouldBe(Text(En.Lab09.ChartSummary(60, shown.Parameters, shown.Snapshot.Beta)));
        Lab09StageFigure(island).IndexOf("<figcaption", StringComparison.Ordinal).ShouldBeGreaterThan(
            Lab09StageFigure(island).IndexOf("data-chart=\"sml\"", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Get_Lab09_MaxPeriods_SvgIsAtMost256KB()
    {
        using var client = CreateClient();

        // The largest n run to its end: the most dots the page prerenders (question 15).
        var (response, html) = await GetSharpe(client, "?n=2000&t=2000");
        using var _ = response;
        var island = Lab09IslandHtml(html);
        Lab09Periods(island).ShouldBe(PlainText(En.Lab09.PeriodsProgress(2_000, 2_000)));

        System.Text.Encoding.UTF8.GetByteCount(Lab09StageFigure(island)).ShouldBeLessThanOrEqualTo(256 * 1024);
        Tags(Lab09Chart(island, "scatter"), "circle").Count.ShouldBeGreaterThan(1_000);
    }

    [Fact]
    public async Task Get_Lab09_PointsAreOneGroupOfCircles()
    {
        using var client = CreateClient();

        var (response, html) = await GetSharpe(client, "?t=120");
        using var _ = response;
        var scatter = Lab09Chart(Lab09IslandHtml(html), "scatter");

        // One <g> carries the class and the opacity; each circle holds only cx, cy and r, in whole
        // viewBox units (question 15).
        var groups = Regex.Matches(scatter, """<g\b[^>]*\bdata-dots\b[^>]*>(?<content>.*?)</g>""", RegexOptions.Singleline);
        var group = groups.ShouldHaveSingleItem();
        var opening = Regex.Match(group.Value, """<g\b[^>]*>""").Value;
        opening.ShouldContain("fill-opacity=");
        opening.ShouldContain("class=");
        var circles = Tags(group.Groups["content"].Value, "circle");
        circles.Count.ShouldBeGreaterThan(50);
        circles.ShouldAllBe(circle => Regex.IsMatch(circle, """^<circle cx="\d+" cy="\d+" r="\d+"\s*/?>$"""));
    }

    [Fact]
    public async Task Get_Lab09_DefaultQuery_HasNoWorkWarning()
    {
        using var client = CreateClient();

        var (response, html) = await GetSharpe(client);
        using var _ = response;
        var island = Lab09IslandHtml(html);

        island.ShouldNotContain("data-work-warning");
        Text(island).ShouldNotContain("months</p>");
        island.ShouldNotContain("data-caption=\"above-level\"");
    }

    [Fact]
    public async Task Get_Lab09_PercentControl_ShowsPercentFieldValueTextAndAllowedRange()
    {
        using var client = CreateClient();

        var (response, html) = await GetSharpe(client);
        using var _ = response;
        var island = Lab09IslandHtml(html);
        var spec = Lab09Controls.Spec(Lab09.MarketMeanId);

        // m_x stored 0.006 (DEC-240) shows 0.6: the field a bare number, aria-valuetext and the
        // allowed range with "%", the range input in stored units (Q-044 rule 4).
        Lab09Field(island, "mx").ShouldContain("value=\"0.6\"");
        var range = Tags(island, "input").Single(tag => tag.Contains("id=\"lab09-mx-range\""));
        Text(range).ShouldContain($"aria-valuetext=\"{spec.DisplayText(0.006)}\"");
        spec.DisplayText(0.006).ShouldEndWith("%");
        range.ShouldContain("min=\"-0.02\"");
        range.ShouldContain("max=\"0.03\"");
        var allowed = Regex.Match(island, """<span\b[^>]*\bid="lab09-mx-allowed"[^>]*>(?<text>[^<]*)</span>""");
        allowed.Success.ShouldBeTrue("the allowed range of m_x is not in the island");
        Text(allowed.Groups["text"].Value).ShouldBe(En.Lab.AllowedRange(-2, 3, Lab09Controls.PercentUnit));
        var (min, max) = Lab09Controls.RangeLabels(Lab09.MarketMeanId);
        Text(island).ShouldContain(min);
        Text(island).ShouldContain(max);
        min.ShouldEndWith("%");
    }

    [Fact]
    public async Task Get_Lab09_ShowsNoMeasureBadge()
    {
        using var client = CreateClient();

        var (response, html) = await GetSharpe(client);
        using var _ = response;
        var island = Lab09IslandHtml(html);

        // No P/Q badge (question 2): FIN-03's badges start with LAB10.
        island.ShouldNotContain("measure-p");
        island.ShouldNotContain("measure-q");
        island.ShouldNotContain("data-measure");
    }
}
