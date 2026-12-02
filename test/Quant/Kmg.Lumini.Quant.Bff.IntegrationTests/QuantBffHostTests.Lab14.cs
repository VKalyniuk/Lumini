using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Bff.IntegrationTests;

// The LAB14 page (spec Q-066, task 6): static SSR around a prerendered WebAssembly island whose
// second root is the paper section (Legendre 1805, a book, its citation marked French), the
// scatter over the SSE map and the residual plot as inline SVG. Sizes stay small (n <= 200) or
// the defaults, except the SVG-size gate at n 1 000; no above-level query exists while the level
// is the largest n (spec Q-066, Domain). The page is offered in en, es and uk (translation by recipe).
public partial class QuantBffHostTests
{
    private const string RegressionPath = "/labs/linear-regression-and-least-squares";

    private const string Lab14LabTypeName = "Kmg.Lumini.Quant.Web.Labs.Lab14Lab";

    private async Task<(HttpResponseMessage Response, string Html)> GetRegression(HttpClient client, string query = "")
    {
        var response = await client.GetAsync(RegressionPath + query, Cancellation);
        var html = await response.Content.ReadAsStringAsync(Cancellation);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (response, html);
    }

    // The start marker of the Lab14Lab island.
    private static Match Lab14IslandStart(string html) =>
        ComponentMarker.Matches(html)
            .Where(match => JsonDocument.Parse(match.Groups["json"].Value).RootElement
                .TryGetProperty("typeName", out var typeName) && typeName.GetString() == Lab14LabTypeName)
            .ToList()
            .ShouldHaveSingleItem("the page holds not exactly one Lab14Lab island marker");

    private static JsonElement Lab14IslandMarker(string html) =>
        JsonDocument.Parse(Lab14IslandStart(html).Groups["json"].Value).RootElement;

    // The island's prerendered HTML, between its start marker and the end marker of its prerender id.
    private static string Lab14IslandHtml(string html)
    {
        var start = Lab14IslandStart(html);
        var prerenderId = Lab14IslandMarker(html).GetProperty("prerenderId").GetString();
        prerenderId.ShouldNotBeNullOrEmpty();
        var end = html.IndexOf($"<!--Blazor:{{\"prerenderId\":\"{prerenderId}\"}}-->", start.Index + start.Length, StringComparison.Ordinal);
        end.ShouldBeGreaterThan(start.Index, "the island's end marker is not in the page");
        return html[(start.Index + start.Length)..end];
    }

    // The wrapper of a LAB14 chart (data-chart="scatter", "map" or "residuals"): its text and its
    // plot, up to the next chart or the legend.
    private static string Lab14Chart(string island, string chart)
    {
        var start = Regex.Match(island, $"""<div\b[^>]*\bdata-chart="{chart}"[^>]*>""");
        start.Success.ShouldBeTrue($"the {chart} chart is not in the island");
        var next = island.IndexOf("data-chart=", start.Index + start.Length, StringComparison.Ordinal);
        var end = next < 0 ? island.IndexOf("<figcaption", start.Index, StringComparison.Ordinal) : next;
        end.ShouldBeGreaterThan(start.Index);
        return island[start.Index..end];
    }

    // The stage figure: every chart, the SVG stand-in and the legend.
    private static string Lab14StageFigure(string island)
    {
        var start = Regex.Match(island, """<figure\b[^>]*\bdata-lab-stage[^>]*>""");
        start.Success.ShouldBeTrue("the stage is not in the island");
        var end = island.IndexOf("</figure>", start.Index, StringComparison.Ordinal);
        end.ShouldBeGreaterThan(start.Index);
        return island[start.Index..(end + "</figure>".Length)];
    }

    // The text of a readout's large value in the table (data-readout="slopeestimate" and so on), up
    // to the end of its cell.
    private static string Lab14Value(string island, string readout)
    {
        var value = Regex.Match(
            island,
            $"""<span\b[^>]*\bdata-readout="{readout}"[^>]*>(?<content>.*?)</span>\s*(?=</td>)""",
            RegexOptions.Singleline);
        value.Success.ShouldBeTrue($"the readout '{readout}' is not in the island");
        return PlainText(value.Groups["content"].Value);
    }

    // The Points readout, "k / n points".
    private static string Lab14Points(string island)
    {
        var points = Regex.Match(island, """<span\b[^>]*\bdata-readout="points"[^>]*>(?<content>.*?)</span>""", RegexOptions.Singleline);
        points.Success.ShouldBeTrue("the Points readout is not in the island");
        return PlainText(points.Groups["content"].Value);
    }

    // The summary sentence the charts are described by (A11Y-04).
    private static string Lab14Summary(string island)
    {
        var summary = Regex.Match(island, """<p\b[^>]*\bid="lab14-summary"[^>]*>(?<text>.*?)</p>""", RegexOptions.Singleline);
        summary.Success.ShouldBeTrue("the summary is not in the island");
        return Text(summary.Groups["text"].Value).Trim();
    }

    // The paper section's content: from its root element to the start of the stage.
    private static string Lab14Paper(string island)
    {
        var root = Regex.Match(island, """<div\b[^>]*\bdata-lab-paper\b[^>]*>""");
        root.Success.ShouldBeTrue("the paper section is not in the island");
        var end = island.IndexOf("data-lab-stage", root.Index, StringComparison.Ordinal);
        end.ShouldBeGreaterThan(root.Index);
        return island[root.Index..end];
    }

    // The Theory block: from its heading to the end of its section.
    private static string Lab14Theory(string island)
    {
        var start = island.IndexOf("id=\"lab14-theory-heading\"", StringComparison.Ordinal);
        start.ShouldBeGreaterThan(0, "the Theory block is not in the island");
        var end = island.IndexOf("</section>", start, StringComparison.Ordinal);
        end.ShouldBeGreaterThan(start);
        return island[start..end];
    }

    // The model the prerender draws for a query at or below the level (the session filled it).
    private static (Lab14Session Session, Lab14Result Shown, Lab14ChartModel Model) Lab14Prerendered(string query)
    {
        var session = Lab14Session.Open(En, query);
        var shown = session.Shown.ShouldNotBeNull();
        return (session, shown, Lab14ChartModel.From(shown.Snapshot, shown.Parameters, session.Computation));
    }

    // The field of a LAB14 parameter.
    private static string Lab14Field(string island, string id) =>
        Tags(island, "input").Single(tag => tag.Contains($"id=\"lab14-{id}-field\""));

    // The checkbox of a LAB14 switch.
    private static string Lab14Switch(string island, string id) =>
        Tags(island, "input").Single(tag => tag.Contains($"data-lab-view=\"{id}\""));

    private static bool Lab14IsChecked(string tag) => Regex.IsMatch(tag, @"\schecked[\s=>/]");

    [Fact]
    public async Task Get_Lab14_RendersTitlePaperExplanationAndFormulasOnTheServer()
    {
        using var client = CreateClient();

        var (response, html) = await GetRegression(client);
        using var _ = response;
        var text = Text(html);

        text.ShouldContain("<title>Linear regression and least squares - Quant</title>");
        Regex.IsMatch(text, $"""<meta\s+name="description"\s+content="{Regex.Escape(En.Lab14.Description)}"\s*/?>""")
            .ShouldBeTrue("the meta description is not in the page");
        Regex.IsMatch(html, @"<h1\b[^>]*>Linear regression and least squares</h1>").ShouldBeTrue("the static h1 is not in the page");

        // Caveats are static, after the island.
        var island = Lab14IslandHtml(html);
        var after = Text(html[(html.IndexOf(island, StringComparison.Ordinal) + island.Length)..]);
        after.ShouldContain("Caveats");
        foreach (var caveat in En.Lab14.Caveats)
        {
            after.ShouldContain(caveat);
        }

        // What you see, Theory and Try this are in the island's prerender, in reading order.
        var islandText = Text(island);
        islandText.ShouldContain(En.Lab14.WhatYouSee);
        var whatYouSee = island.IndexOf("id=\"lab14-whatyousee-heading\"", StringComparison.Ordinal);
        var theory = island.IndexOf("id=\"lab14-theory-heading\"", StringComparison.Ordinal);
        var tryThis = island.IndexOf("id=\"lab14-trythis-heading\"", StringComparison.Ordinal);
        whatYouSee.ShouldBeGreaterThan(island.IndexOf("aria-label=\"Playback\"", StringComparison.Ordinal));
        theory.ShouldBeGreaterThan(whatYouSee);
        tryThis.ShouldBeGreaterThan(theory);
        foreach (var tryThisItem in Lab14.Definition.TryThis)
        {
            islandText.ShouldContain(En.Lab14.TryThisTitle(tryThisItem.Id));
        }

        // The formulas as MathML in the server's HTML.
        Regex.Matches(island, """<math xmlns="http://www.w3.org/1998/Math/MathML" display="(block|inline)">""").Count
            .ShouldBe(En.Formulas.Lab14Theory.Count, "the formulas are not MathML in the server's HTML");
        foreach (var formula in En.Formulas.Lab14Theory)
        {
            island.ShouldContain(formula.Value);
        }
    }

    [Fact]
    public async Task Lab14_Page_RendersIslandPrerenderAndPaperInFrench()
    {
        using var client = CreateClient();

        var (response, html) = await GetRegression(client);
        using var _ = response;
        var island = Lab14IslandHtml(html);

        // The island is prerendered with the stage's SVG; the paper section is its second root.
        Lab14IslandMarker(html).GetProperty("type").GetString().ShouldBe("webassembly");
        island.ShouldContain("data-lab-paper");
        island.ShouldContain("<svg");

        // A book (DEC-422): "1805 · About the book", every paragraph of the essay, and the one line
        // "{citation} (in French)" (DEC-596), the citation marked French as a whole (DEC-445), plain
        // text with no link or address (spec Q-048, P2).
        Lab14Text.PaperIsBook.ShouldBeTrue();
        En.Lab14.Paper.CitationLanguage.ShouldBe("fr");
        ShouldRenderPaperSection(island, En.Lab14.Paper, En.Lab14.PaperLanguage, Lab14Text.PaperIsBook);
        En.Lab14.PaperLanguage.ShouldBe("in French");

        var paper = Lab14Paper(island);
        var marked = Regex.Matches(paper, """<span lang="fr">(?<citation>.*?)</span>""", RegexOptions.Singleline);
        marked.Count.ShouldBe(1, "the citation line is not marked French");
        marked.ShouldAllBe(match => PlainText(match.Groups["citation"].Value) == PlainText(En.Lab14.Paper.Citation));
        Tags(paper, "a").ShouldBeEmpty();
        paper.ShouldNotContain("href", Case.Insensitive);
        Tags(paper, "script").ShouldBeEmpty();
    }

    [Fact]
    public async Task Lab14_TheoryBlock_StatesLeastSquaresNormalEquationsRAndLab09Link()
    {
        using var client = CreateClient();

        var (response, html) = await GetRegression(client);
        using var _ = response;
        var theory = Lab14Theory(Lab14IslandHtml(html));
        var text = Text(theory);

        // The copy's five paragraphs, each after its bold title, in order (LAB14-6).
        var titles = Regex.Matches(theory, """<strong\b[^>]*>(?<title>.*?)</strong>""", RegexOptions.Singleline)
            .Select(match => PlainText(match.Groups["title"].Value))
            .ToList();
        titles.ShouldBe([
            En.Lab14.TheoryLeastSquaresTitle, En.Lab14.TheoryHowSureTitle, En.Lab14.TheoryCorrelationTitle,
            En.Lab14.TheoryWhatBreaksItTitle, En.Lab14.TheoryInFinanceTitle,
        ]);
        foreach (var (_, paragraph) in En.Lab14.Theory)
        {
            text.ShouldContain(paragraph);
        }

        // Least squares and the normal equations; correlation with r and the regression of x on y.
        En.Lab14.TheoryLeastSquares.ShouldContain("least squares picks the line with the smallest SSE");
        En.Lab14.TheoryLeastSquares.ShouldContain("normal equations");
        En.Lab14.TheoryCorrelation.ShouldContain("b̂₁ = r·sᵧ/sₓ");
        En.Lab14.TheoryCorrelation.ShouldContain("multiply to r²");

        // In finance: the link to LAB09, whose text is that lab's exact title.
        var links = Regex.Matches(theory, """<a\b(?<attributes>[^>]*)>(?<content>.*?)</a>""", RegexOptions.Singleline);
        var link = links.ShouldHaveSingleItem();
        Attribute(link.Groups["attributes"].Value, "href").ShouldBe("/labs/sharpe-and-the-capm");
        PlainText(link.Groups["content"].Value).ShouldBe(En.Catalogue.Lab09Title);
        var (before, after) = En.Lab14.TheoryInFinanceParts;
        PlainText(theory).ShouldContain(PlainText(before + En.Catalogue.Lab09Title + after));
    }

    [Fact]
    public async Task Get_Lab14_PrerendersTheIslandAsWebAssemblyComponent()
    {
        using var client = CreateClient();

        var (response, html) = await GetRegression(client);
        using var _ = response;

        var marker = Lab14IslandMarker(html);
        marker.GetProperty("type").GetString().ShouldBe("webassembly");
        marker.GetProperty("assembly").GetString().ShouldBe("Kmg.Lumini.Quant.Web");
        marker.GetProperty("prerenderId").GetString().ShouldNotBeNullOrEmpty();
        var island = Lab14IslandHtml(html);
        island.ShouldContain("<svg");
        island.ShouldContain("data-lab-stage");
        island.ShouldContain("data-lab-paper");

        // The h1 stays static, outside the island; the canvas is not rendered before the module loads.
        island.ShouldNotContain("<h1");
        island.ShouldNotContain("<canvas");
    }

    [Fact]
    public async Task Get_Lab14_PrerendersControlsDisabled()
    {
        using var client = CreateClient();

        var (response, html) = await GetRegression(client);
        using var _ = response;
        var island = Lab14IslandHtml(html);

        var controls = Tags(island, "button").Concat(Tags(island, "input")).Concat(Tags(island, "select")).ToList();
        controls.Count.ShouldBeGreaterThan(20);
        controls.Where(tag => !Regex.IsMatch(tag, @"\sdisabled[\s=>/]")).ShouldBeEmpty("a control is not disabled");

        Regex.IsMatch(island, """<button\b[^>]*\baria-label="Share link"[^>]*>""").ShouldBeTrue("Share is not in the island");

        // Every number a slider in the copy's groups, with the ids the perf tooling drives; the
        // extra point's sliders hidden while it is off; n on its ladder.
        Tags(island, "input").Where(tag => tag.Contains("type=\"range\"") && tag.Contains("data-lab-param="))
            .Select(tag => Regex.Match(tag, "data-lab-param=\"([^\"]*)\"").Groups[1].Value)
            .ShouldBe(["b0", "b1", "noise", "h", "n", "c0", "c1"]);
        foreach (var id in new[] { "lab14-b1-range", "lab14-c1-range", "lab14-n-range", "lab14-scrubber" })
        {
            Tags(island, "input").ShouldContain(tag => tag.Contains($"id=\"{id}\""), $"#{id} is not in the island");
        }

        var points = Tags(island, "input").Single(tag => tag.Contains("id=\"lab14-n-range\""));
        points.ShouldContain($"max=\"{Lab14Controls.PointsLadder.Count - 1}\"");
        Text(points).ShouldContain("aria-valuetext=\"50\"");
        var text = Text(island);
        foreach (var group in new[] { En.Lab14.DataGroup, En.Lab14.TrialLineGroup, En.Lab14.ExtraPointGroup, En.Lab14.ShowGroup })
        {
            text.ShouldContain(group);
        }

        // Fit OLS under the trial sliders; at the start no point is drawn, so its hint is the
        // fit's undefined reason (rule 5).
        var fitOls = Tags(island, "button").Single(tag => tag.Contains("data-fit-ols"));
        fitOls.ShouldContain("aria-describedby=\"lab14-fit-ols-hint\"");
        island.IndexOf("data-fit-ols", StringComparison.Ordinal)
            .ShouldBeGreaterThan(island.IndexOf("data-lab-param=\"c1\"", StringComparison.Ordinal));
        text.ShouldContain(En.Lab14.NeedsTwoPoints);
        text.ShouldNotContain(En.Lab14.FitOlsTooltip);
        island.ShouldNotContain("data-clamp-note");

        // The three switches as checkboxes: the extra point, then the two views, all off.
        Tags(island, "input").Where(tag => tag.Contains("type=\"checkbox\"") && tag.Contains("data-lab-view="))
            .Select(tag => Regex.Match(tag, "data-lab-view=\"([^\"]*)\"").Groups[1].Value)
            .ShouldBe(["extra", "squares", "reverse"]);
        foreach (var id in new[] { "extra", "squares", "reverse" })
        {
            Lab14IsChecked(Lab14Switch(island, id)).ShouldBeFalse();
            text.ShouldContain(En.Lab14.ParameterLabel(id));
        }

        // The four presets.
        Tags(island, "button").Count(tag => tag.Contains("data-preset=")).ShouldBe(4);
        foreach (var preset in Lab14.Definition.Presets)
        {
            text.ShouldContain(En.Lab14.PresetLabel(preset.Id));
        }

        // The playback speed is the only select.
        Tags(island, "select").Count.ShouldBe(1);
        Tags(island, "input").Count(tag => tag.Contains("aria-label=\"Progress\"")).ShouldBe(1);
    }

    [Fact]
    public async Task Get_Lab14_WithQuery_PrerendersThatState()
    {
        using var client = CreateClient();

        const string Query = "b0=0.5&b1=1.2&noise=0.8&h=0.5&n=200&c0=0.5&c1=0.3&extra=on&xo=4&yo=-3&squares=on&reverse=on&t=150&s=00c0ffee";
        var (response, html) = await GetRegression(client, "?" + Query);
        using var _ = response;
        var island = Lab14IslandHtml(html);

        Lab14Field(island, "b0").ShouldContain("value=\"0.5\"");
        Lab14Field(island, "b1").ShouldContain("value=\"1.2\"");
        Lab14Field(island, "n").ShouldContain("value=\"200\"");
        Lab14Field(island, "c1").ShouldContain("value=\"0.3\"");
        Lab14Field(island, "xo").ShouldContain("value=\"4\"");
        Text(Lab14Field(island, "yo")).ShouldContain($"value=\"{NumberFormat.Plain(-3)}\"");
        foreach (var id in new[] { "extra", "squares", "reverse" })
        {
            Lab14IsChecked(Lab14Switch(island, id)).ShouldBeTrue();
        }

        Text(island).ShouldContain("00c0ffee");

        // With a defined fit Fit OLS is described by what it does.
        Text(Regex.Match(island, """<p\b[^>]*\bdata-fit-ols-hint\b[^>]*>(?<text>.*?)</p>""", RegexOptions.Singleline).Groups["text"].Value)
            .ShouldBe(En.Lab14.FitOlsTooltip);

        // 150 of 200 points, and the scrubber there.
        Lab14Points(island).ShouldBe(PlainText(En.Lab14.PointsProgress(150, 200)));
        var scrubber = Tags(island, "input").Single(tag => tag.Contains("aria-label=\"Progress\""));
        scrubber.ShouldContain("max=\"200\"");
        scrubber.ShouldContain("value=\"150\"");

        // Each readout the session's own; the reverse and the extra rows shown; the constant-noise
        // note at h > 0 (LAB14-5).
        var (_, shown, model) = Lab14Prerendered(Query);
        var snapshot = shown.Snapshot;
        Lab14Value(island, "slopeestimate").TrimStart('≈')
            .ShouldBe(Lab14ReadoutRoll.Format(Lab14Readout.SlopeEstimate, snapshot.Fit.Slope.Value));
        Lab14Value(island, "trueslope").ShouldBe(Lab14ReadoutRoll.Format(Lab14Readout.TrueSlope, 1.2));
        Lab14Value(island, "trialsse").TrimStart('≈')
            .ShouldBe(Lab14ReadoutRoll.Format(Lab14Readout.TrialSse, Lab14ReadoutRoll.TargetOf(Lab14Readout.TrialSse, snapshot)!.Value));
        Lab14Value(island, "reverseslope").ShouldNotBeNullOrWhiteSpace();
        Lab14Value(island, "extraleverage").ShouldNotBeNullOrWhiteSpace();
        Lab14Value(island, "slopelower").TrimStart('≈').ShouldContain(" to ");
        Regex.IsMatch(island, """<p\b[^>]*\bdata-readout-note="constant-noise"[^>]*>""").ShouldBeTrue("the constant-noise note is not shown");
        Text(island).ShouldContain(En.Lab14.ConstantNoiseNote);

        // The charts: the squares, the extra point and the reverse line; the summary at the prefix.
        model.ShowSquares.ShouldBeTrue();
        var scatter = Lab14Chart(island, "scatter");
        scatter.ShouldContain("data-squares");
        scatter.ShouldContain("data-extra-point");
        scatter.ShouldContain("data-reverse-line");
        Lab14Summary(island).ShouldBe(Text(En.Lab14.ChartSummary(snapshot.Prefix, shown.Parameters, snapshot)));
        island.ShouldNotContain("data-notice=", Case.Sensitive, "a clean link shows a notice");
    }

    [Fact]
    public async Task Get_Lab14_InvalidQuery_PrerendersTheNotice()
    {
        using var client = CreateClient();

        var (response, html) = await GetRegression(client, "?b1=9&n=1&s=xyz");
        using var _ = response;
        var island = Lab14IslandHtml(html);

        var notice = Regex.Match(island, """<div\b[^>]*\bdata-notice="rejected"[^>]*>(?<content>.*?)</button>""", RegexOptions.Singleline);
        notice.Success.ShouldBeTrue("the rejected notice is not in the prerender");
        var content = Text(notice.Groups["content"].Value);
        content.ShouldContain("Some settings in this link were not valid, so their default values are used:");
        content.ShouldContain(En.Lab14.ParameterLabel(Lab14.SlopeId));
        content.ShouldContain(En.Lab14.ParameterLabel(Lab14.PointsId));
        content.ShouldContain("Seed");
        notice.Groups["content"].Value.ShouldContain("aria-label=\"Dismiss notice\"");

        // The defaults are used.
        Text(island).ShouldContain("3f9a01c2");
        Lab14Field(island, "b1").ShouldContain("value=\"0.8\"");
        Lab14Field(island, "n").ShouldContain("value=\"50\"");
    }

    [Fact]
    public async Task Get_Lab14_HasNoscriptNotice()
    {
        using var client = CreateClient();

        var (response, html) = await GetRegression(client);
        using var _ = response;

        var noscript = Regex.Match(html, @"<noscript\b[^>]*>(?<content>.*?)</noscript>", RegexOptions.Singleline);
        noscript.Success.ShouldBeTrue("the page has no <noscript>");
        Text(noscript.Groups["content"].Value)
            .ShouldContain("The interactive lab needs JavaScript. Without it you see this view as a still picture.");
        Lab14IslandHtml(html).ShouldNotContain("<noscript");
    }

    [Fact]
    public async Task Get_Lab14_CarriesNonceNoindexAndNoSetCookie()
    {
        using var client = CreateClient();

        var (response, html) = await GetRegression(client, "?b1=0.3&n=50&t=30");
        using var _ = response;

        BootScriptNonce(html).ShouldBe(NonceFromHeader(response));
        Regex.IsMatch(html, """<meta\s+name="robots"\s+content="noindex"\s*/?>""")
            .ShouldBeTrue("the robots noindex meta is not in the page");
        response.Headers.Contains("Set-Cookie").ShouldBeFalse();
        ShouldBePrivateAndNoCache(response);
    }

    [Fact]
    public async Task Get_Lab14_PrerendersScatterMapAndResiduals()
    {
        using var client = CreateClient();

        const string Query = "n=100&t=100";
        var (response, html) = await GetRegression(client, "?" + Query);
        using var _ = response;
        var island = Lab14IslandHtml(html);
        var (_, shown, model) = Lab14Prerendered(Query);

        // The scatter as the stage, then the SSE map and the residual plot under it.
        var scatterAt = island.IndexOf("data-chart=\"scatter\"", StringComparison.Ordinal);
        var mapAt = island.IndexOf("data-chart=\"map\"", StringComparison.Ordinal);
        var residualsAt = island.IndexOf("data-chart=\"residuals\"", StringComparison.Ordinal);
        scatterAt.ShouldBeGreaterThan(0);
        mapAt.ShouldBeGreaterThan(scatterAt);
        residualsAt.ShouldBeGreaterThan(mapAt);

        // The scatter: the true, least-squares and trial lines, the errors, the two handles and
        // the dots inside the axes, the newest on top.
        var scatter = Lab14Chart(island, "scatter");
        Text(scatter).ShouldContain($">{En.Lab14.ScatterAxisX}</span>");
        Tags(scatter, "line").Count(tag => tag.Contains("data-true-line")).ShouldBe(1);
        Tags(scatter, "line").Count(tag => tag.Contains("data-ols-line")).ShouldBe(1);
        Tags(scatter, "line").Count(tag => tag.Contains("data-trial-line")).ShouldBe(1);
        scatter.ShouldContain("data-errors");
        Tags(scatter, "circle").Count(tag => tag.Contains("data-handle")).ShouldBe(2);
        var (dots, newest) = Lab14StageSvg.Dots(model);
        var dotGroup = Regex.Match(scatter, """<g\b[^>]*\bdata-dots\b[^>]*>(?<content>.*?)</g>""", RegexOptions.Singleline);
        Tags(dotGroup.Groups["content"].Value, "circle").Count.ShouldBe(dots.Length);
        Tags(scatter, "circle").Count(tag => tag.Contains("data-newest")).ShouldBe(newest is null ? 0 : 1);

        // The map: its heading, the cells, the contours, the ring and the trial point.
        var map = Lab14Chart(island, "map");
        Text(map).ShouldContain(En.Lab14.MapHeading);
        map.ShouldContain("data-map-cells");
        map.ShouldContain("data-contours");
        map.ShouldContain("data-ols-ring");
        map.ShouldContain("data-map-point");
        Text(map).ShouldContain(En.Lab14.MapContours);

        // The residuals: their heading, the zero line and one dot per point.
        var residuals = Lab14Chart(island, "residuals");
        Text(residuals).ShouldContain(En.Lab14.ResidualsHeading);
        residuals.ShouldContain("data-zero-line");
        residuals.ShouldContain("data-residuals");

        // The summary at the prefix; the legend after every chart, in its three groups.
        Lab14Summary(island).ShouldBe(Text(En.Lab14.ChartSummary(100, shown.Parameters, shown.Snapshot)));
        var figure = Lab14StageFigure(island);
        figure.IndexOf("<figcaption", StringComparison.Ordinal)
            .ShouldBeGreaterThan(figure.IndexOf("data-chart=\"residuals\"", StringComparison.Ordinal));
        foreach (var group in new[] { "scatter", "map", "residuals" })
        {
            figure.ShouldContain($"data-legend-group=\"{group}\"");
        }

        figure.ShouldNotContain("data-legend=\"extra-point\"");
    }

    [Fact]
    public async Task Get_Lab14_MaxPoints_SvgIsAtMost256KB()
    {
        using var client = CreateClient();

        // The largest n run to its end: the most dots the page prerenders.
        var (response, html) = await GetRegression(client, "?n=1000&t=1000");
        using var _ = response;
        var island = Lab14IslandHtml(html);
        Lab14Points(island).ShouldBe(PlainText(En.Lab14.PointsProgress(1_000, 1_000)));

        System.Text.Encoding.UTF8.GetByteCount(Lab14StageFigure(island)).ShouldBeLessThanOrEqualTo(256 * 1024);
        Tags(Lab14Chart(island, "scatter"), "circle").Count.ShouldBeGreaterThan(500);
    }

    [Fact]
    public async Task Get_Lab14_PointsAreOneGroupOfCircles()
    {
        using var client = CreateClient();

        var (response, html) = await GetRegression(client, "?n=100&t=100");
        using var _ = response;
        var scatter = Lab14Chart(Lab14IslandHtml(html), "scatter");

        // One <g> carries the class and the opacity; each circle holds only cx, cy and r, in whole
        // viewBox units.
        var groups = Regex.Matches(scatter, """<g\b[^>]*\bdata-dots\b[^>]*>(?<content>.*?)</g>""", RegexOptions.Singleline);
        var group = groups.ShouldHaveSingleItem();
        var opening = Regex.Match(group.Value, """<g\b[^>]*>""").Value;
        opening.ShouldContain("fill-opacity=");
        opening.ShouldContain("class=");
        var circles = Tags(group.Groups["content"].Value, "circle");
        circles.Count.ShouldBeGreaterThan(50);
        circles.ShouldAllBe(circle => Regex.IsMatch(circle, """^<circle cx="\d+" cy="\d+" r="[\d.]+"\s*/?>$"""));
    }

    [Fact]
    public async Task Get_Lab14_DefaultQuery_HasNoWorkWarning()
    {
        using var client = CreateClient();

        var (response, html) = await GetRegression(client);
        using var _ = response;
        var island = Lab14IslandHtml(html);

        island.ShouldNotContain("data-work-warning");
        island.ShouldNotContain("data-caption=\"above-level\"");
        island.ShouldNotContain("data-readout-note=\"constant-noise\"");
    }

    [Fact]
    public async Task Get_Lab14_ShowsNoMeasureBadge()
    {
        using var client = CreateClient();

        var (response, html) = await GetRegression(client);
        using var _ = response;
        var island = Lab14IslandHtml(html);

        // No P/Q badge: FIN-03's badges belong to the pricing labs.
        island.ShouldNotContain("measure-p");
        island.ShouldNotContain("measure-q");
        island.ShouldNotContain("data-measure");
    }

    [Fact]
    public async Task Lab14_EsAndUkUrls_AreOfferedInTheirLanguage()
    {
        // Every language is enabled and LAB14's page text has its Spanish and Ukrainian translations
        // (the recipe; DEC-437): the prefixed URLs serve the page in that language with the query,
        // and the Labs menu of a translated page links the page in its language, with no tag.
        using var client = CreateAllLanguagesClient();
        HasLanguage(RegressionPath, QuantLanguage.Es).ShouldBeTrue();
        HasLanguage(RegressionPath, QuantLanguage.Uk).ShouldBeTrue();

        foreach (var (prefix, text, code) in new[] { ("/es", Spanish, "es"), ("/uk", Ukrainian, "uk") })
        {
            var (pageStatus, page) = await GetAny(client, prefix + RegressionPath + "?n=20");
            pageStatus.ShouldBe(HttpStatusCode.OK);
            HtmlLang(page).ShouldBe(code);
            text.Lab14.WhatYouSee.ShouldNotBe(En.Lab14.WhatYouSee);
            PlainText(page).ShouldContain(PlainText(text.Lab14.WhatYouSee));

            var (status, html) = await GetAny(client, prefix + "/labs");
            status.ShouldBe(HttpStatusCode.OK);
            var menu = Regex.Match(TopBar(html), """<nav\b[^>]*\bid="quant-labs-menu"[^>]*>.*?</nav>""", RegexOptions.Singleline).Value;
            var item = LinksWithContent(menu).Single(link => Attribute(link.Attributes, "href") == prefix + RegressionPath);
            Attribute(item.Attributes, "hreflang").ShouldBeEmpty();
            PlainText(item.Content).ShouldBe(text.Catalogue.Lab14Title);
        }
    }

    [Fact]
    public async Task Catalogue_EsAndUk_ShowLab14CardTranslated()
    {
        // LAB14's card text ships in all three languages with the page (DEC-455): on a translated
        // catalogue its title, question and prerequisites are in that language, after LAB13's
        // card, its link going to the page in the catalogue's language (LAB14 is offered in en, es
        // and uk), with no hreflang and no tag.
        using var client = CreateAllLanguagesClient();

        foreach (var (path, text) in new[] { ("/es/labs", Spanish), ("/uk/labs", Ukrainian) })
        {
            var (status, html) = await GetAny(client, path);
            var main = Main(html);

            status.ShouldBe(HttpStatusCode.OK);
            text.Catalogue.Lab14Title.ShouldNotBe(En.Catalogue.Lab14Title);
            var titles = Regex.Matches(Text(main), """<h3\b[^>]*>(?<title>[^<]*)</h3>""").Select(match => match.Groups["title"].Value).ToList();
            titles.ShouldContain(text.Catalogue.Lab14Title);
            titles.IndexOf(text.Catalogue.Lab14Title).ShouldBe(titles.IndexOf(text.Catalogue.Lab13Title) + 1);

            var prefix = path[..path.IndexOf("/labs", StringComparison.Ordinal)];
            var card = Regex.Match(main, $$"""<a\b(?<attributes>[^>]*\bhref="{{prefix}}{{RegressionPath}}"[^>]*)>(?<content>.*?)</a>""", RegexOptions.Singleline);
            card.Success.ShouldBeTrue($"LAB14's card does not link the page in the language of {path}");
            Attribute(card.Groups["attributes"].Value, "hreflang").ShouldBeEmpty();
            var content = card.Groups["content"].Value;
            PlainText(content).ShouldContain(PlainText(text.Catalogue.Lab14Question));
            PlainText(content).ShouldNotContain(PlainText(En.Catalogue.Lab14Question));
            var meta = Regex.Match(content, @"<dl\b[^>]*>.*?</dl>", RegexOptions.Singleline);
            meta.Success.ShouldBeTrue("the meta line is not a definition list");
            PlainText(meta.Value).ShouldContain(PlainText(text.Catalogue.Lab14Prerequisites));
            PlainText(meta.Value).ShouldNotContain(text.Site.EnglishTag);
        }
    }

    [Fact]
    public async Task Methodology_EveryLanguage_HasStreamsLab14()
    {
        // Streams gains LAB14's layout after LAB13's (DEC-34), naming the engine's lab id and both
        // streams, in every language the Methodology page is offered in.
        using var client = CreateAllLanguagesClient();

        foreach (var language in QuantLanguage.Supported)
        {
            var text = QuantText.For(language);
            text.Methodology.StreamsLab14.ShouldContain($"(\"{Lab14.Id}\", \"{Lab14.XStreamName}\", 0)");
            text.Methodology.StreamsLab14.ShouldContain($"(\"{Lab14.Id}\", \"{Lab14.NoiseStreamName}\", 0)");
            if (language != QuantLanguage.En)
            {
                text.Methodology.StreamsLab14.ShouldNotBe(En.Methodology.StreamsLab14);
            }

            if (!HasLanguage(SitePaths.MethodologyPath, language))
            {
                continue;
            }

            var (status, html) = await GetAny(client, SitePaths.For(language, SitePaths.MethodologyPath));
            status.ShouldBe(HttpStatusCode.OK);
            var page = Text(html);
            var lab13 = page.IndexOf(text.Methodology.StreamsLab13, StringComparison.Ordinal);
            var lab14 = page.IndexOf(text.Methodology.StreamsLab14, StringComparison.Ordinal);
            var lab06 = page.IndexOf(text.Methodology.StreamsLab06, StringComparison.Ordinal);
            lab13.ShouldBeGreaterThanOrEqualTo(0);
            lab14.ShouldBeGreaterThan(lab13);
            lab06.ShouldBeGreaterThan(lab14);
        }
    }
}
