using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Bff.IntegrationTests;

// The LAB13 page (spec Q-064, task 5): static SSR around a prerendered WebAssembly island whose
// second root is the paper header (Galton 1888, no language), the joint scatter with its marginals
// over the slice histogram as inline SVG. Sizes stay small (n <= 200) or the defaults, except the
// SVG-size gate at n 5 000; no above-level query exists while the level is the largest n (spec
// Q-064, Domain).
public partial class QuantBffHostTests
{
    private const string JointDistributionsPath = "/labs/joint-distributions-covariance-and-correlation";

    private const string Lab13LabTypeName = "Kmg.Lumini.Quant.Web.Labs.Lab13Lab";

    private async Task<(HttpResponseMessage Response, string Html)> GetJoint(HttpClient client, string query = "")
    {
        var response = await client.GetAsync(JointDistributionsPath + query, Cancellation);
        var html = await response.Content.ReadAsStringAsync(Cancellation);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (response, html);
    }

    // The start marker of the Lab13Lab island.
    private static Match Lab13IslandStart(string html) =>
        ComponentMarker.Matches(html)
            .Where(match => JsonDocument.Parse(match.Groups["json"].Value).RootElement
                .TryGetProperty("typeName", out var typeName) && typeName.GetString() == Lab13LabTypeName)
            .ToList()
            .ShouldHaveSingleItem("the page holds not exactly one Lab13Lab island marker");

    private static JsonElement Lab13IslandMarker(string html) =>
        JsonDocument.Parse(Lab13IslandStart(html).Groups["json"].Value).RootElement;

    // The island's prerendered HTML, between its start marker and the end marker of its prerender id.
    private static string Lab13IslandHtml(string html)
    {
        var start = Lab13IslandStart(html);
        var prerenderId = Lab13IslandMarker(html).GetProperty("prerenderId").GetString();
        prerenderId.ShouldNotBeNullOrEmpty();
        var end = html.IndexOf($"<!--Blazor:{{\"prerenderId\":\"{prerenderId}\"}}-->", start.Index + start.Length, StringComparison.Ordinal);
        end.ShouldBeGreaterThan(start.Index, "the island's end marker is not in the page");
        return html[(start.Index + start.Length)..end];
    }

    // The full-form wrapper of a LAB13 chart (data-chart="scatter" or "slice"): its text and its
    // plot, up to the next chart or the legend.
    private static string Lab13Chart(string island, string chart)
    {
        var start = Regex.Match(island, $"""<div\b[^>]*\bdata-chart="{chart}"[^>]*>""");
        start.Success.ShouldBeTrue($"the {chart} chart is not in the island");
        var next = island.IndexOf("data-chart=", start.Index + start.Length, StringComparison.Ordinal);
        var end = next < 0 ? island.IndexOf("<figcaption", start.Index, StringComparison.Ordinal) : next;
        end.ShouldBeGreaterThan(start.Index);
        return island[start.Index..end];
    }

    // The stage figure: both charts, the SVG stand-in and the legend.
    private static string Lab13StageFigure(string island)
    {
        var start = Regex.Match(island, """<figure\b[^>]*\bdata-lab-stage[^>]*>""");
        start.Success.ShouldBeTrue("the stage is not in the island");
        var end = island.IndexOf("</figure>", start.Index, StringComparison.Ordinal);
        end.ShouldBeGreaterThan(start.Index);
        return island[start.Index..(end + "</figure>".Length)];
    }

    // The text of a readout's large value in the table (data-readout="covariance" and so on), up to
    // the end of its cell.
    private static string Lab13Value(string island, string readout)
    {
        var value = Regex.Match(
            island,
            $"""<span\b[^>]*\bdata-readout="{readout}"[^>]*>(?<content>.*?)</span>\s*(?=</td>)""",
            RegexOptions.Singleline);
        value.Success.ShouldBeTrue($"the readout '{readout}' is not in the island");
        return PlainText(value.Groups["content"].Value);
    }

    // The Points readout, "k / n points".
    private static string Lab13Points(string island)
    {
        var points = Regex.Match(island, """<span\b[^>]*\bdata-readout="points"[^>]*>(?<content>.*?)</span>""", RegexOptions.Singleline);
        points.Success.ShouldBeTrue("the Points readout is not in the island");
        return PlainText(points.Groups["content"].Value);
    }

    // The summary sentence the charts are described by (A11Y-04).
    private static string Lab13Summary(string island)
    {
        var summary = Regex.Match(island, """<p\b[^>]*\bid="lab13-summary"[^>]*>(?<text>.*?)</p>""", RegexOptions.Singleline);
        summary.Success.ShouldBeTrue("the summary is not in the island");
        return Text(summary.Groups["text"].Value).Trim();
    }

    // The paper header's content: from its root element to the start of the notices or the stage.
    private static string Lab13Paper(string island)
    {
        var root = Regex.Match(island, """<div\b[^>]*\bdata-lab-paper\b[^>]*>""");
        root.Success.ShouldBeTrue("the paper header is not in the island");
        var end = island.IndexOf("data-lab-stage", root.Index, StringComparison.Ordinal);
        end.ShouldBeGreaterThan(root.Index);
        return island[root.Index..end];
    }

    // The model the prerender draws for a query at or below the level (the session filled it).
    private static (Lab13Session Session, Lab13Result Shown, Lab13ChartModel Model) Lab13Prerendered(string query)
    {
        var session = Lab13Session.Open(En, query);
        var shown = session.Shown.ShouldNotBeNull();
        return (session, shown, Lab13ChartModel.From(shown.Snapshot, shown.Parameters, session.Computation));
    }

    // The field of a LAB13 parameter.
    private static string Lab13Field(string island, string id) =>
        Tags(island, "input").Single(tag => tag.Contains($"id=\"lab13-{id}-field\""));

    // The range input of a LAB13 parameter.
    private static string Lab13Range(string island, string id) =>
        Tags(island, "input").Single(tag => tag.Contains($"id=\"lab13-{id}-range\""));

    // The checkbox of a LAB13 switch.
    private static string Lab13Switch(string island, string id) =>
        Tags(island, "input").Single(tag => tag.Contains($"data-lab-view=\"{id}\""));

    // The note under a disabled control (rule 5); null when absent.
    private static string? Lab13DisabledNote(string island, string id)
    {
        var note = Regex.Match(island, $"""<p\b[^>]*\bdata-disabled-note="{id}"[^>]*>(?<content>.*?)</p>""", RegexOptions.Singleline);
        return note.Success ? PlainText(note.Groups["content"].Value) : null;
    }

    private static bool IsChecked(string tag) => Regex.IsMatch(tag, @"\schecked[\s=>/]");

    [Fact]
    public async Task Get_Lab13_RendersTitlePaperExplanationAndFormulasOnTheServer()
    {
        using var client = CreateClient();

        var (response, html) = await GetJoint(client);
        using var _ = response;
        var text = Text(html);

        text.ShouldContain("<title>Joint distributions, covariance and correlation - Quant</title>");
        Regex.IsMatch(text, $"""<meta\s+name="description"\s+content="{Regex.Escape(En.Lab13.Description)}"\s*/?>""")
            .ShouldBeTrue("the meta description is not in the page");
        Regex.IsMatch(html, @"<h1\b[^>]*>Joint distributions, covariance and correlation</h1>").ShouldBeTrue("the static h1 is not in the page");

        // Caveats are static, after the island.
        var island = Lab13IslandHtml(html);
        var after = Text(html[(html.IndexOf(island, StringComparison.Ordinal) + island.Length)..]);
        after.ShouldContain("Caveats");
        foreach (var caveat in En.Lab13.Caveats)
        {
            after.ShouldContain(caveat);
        }

        // The paper section in the island's prerender (spec Q-072, DEC-596): the summary and every
        // paragraph of the essay.
        var paper = Lab13Paper(island);
        var year = Regex.Match(paper, """<summary\b[^>]*>(?<year>.*?)</summary>""", RegexOptions.Singleline);
        year.Success.ShouldBeTrue("the paper section has no summary");
        PlainText(year.Groups["year"].Value).ShouldBe("1888 · About the paper");
        foreach (var paragraph in En.Lab13.PaperParagraphs)
        {
            PlainText(paper).ShouldContain(PlainText(paragraph));
        }

        // What you see, Theory and Try this are in the island's prerender, in reading order.
        var islandText = Text(island);
        islandText.ShouldContain(En.Lab13.WhatYouSee);
        var whatYouSee = island.IndexOf("id=\"lab13-whatyousee-heading\"", StringComparison.Ordinal);
        var theory = island.IndexOf("id=\"lab13-theory-heading\"", StringComparison.Ordinal);
        var tryThis = island.IndexOf("id=\"lab13-trythis-heading\"", StringComparison.Ordinal);
        whatYouSee.ShouldBeGreaterThan(island.IndexOf("aria-label=\"Playback\"", StringComparison.Ordinal));
        theory.ShouldBeGreaterThan(whatYouSee);
        tryThis.ShouldBeGreaterThan(theory);
        foreach (var tryThisItem in Lab13.Definition.TryThis)
        {
            islandText.ShouldContain(En.Lab13.TryThisTitle(tryThisItem.Id));
        }

        // Theory (LAB13-6): the lead - linear dependence only, independence for the normal alone -
        // before the formulas as MathML, then the matrices with positive semidefiniteness.
        islandText.ShouldContain(En.Lab13.TheoryLead);
        islandText.ShouldContain(En.Lab13.TheoryMatrices);
        En.Lab13.TheoryLead.ShouldContain("linear dependence only");
        En.Lab13.TheoryLead.ShouldContain("For the bivariate normal, ρ = 0 means independence");
        En.Lab13.TheoryMatrices.ShouldContain("positive semidefinite");
        var decoded = Text(island);
        var theoryAt = decoded.IndexOf("id=\"lab13-theory-heading\"", StringComparison.Ordinal);
        var lead = decoded.IndexOf(En.Lab13.TheoryLead, theoryAt, StringComparison.Ordinal);
        lead.ShouldBeGreaterThan(theoryAt);
        var firstFormula = decoded.IndexOf("<math", theoryAt, StringComparison.Ordinal);
        lead.ShouldBeLessThan(firstFormula);
        decoded.IndexOf(En.Lab13.TheoryMatrices, theoryAt, StringComparison.Ordinal).ShouldBeGreaterThan(firstFormula);
        Regex.Matches(island, """<math xmlns="http://www.w3.org/1998/Math/MathML" display="(block|inline)">""").Count
            .ShouldBe(En.Formulas.Lab13Theory.Count, "the formulas are not MathML in the server's HTML");
        foreach (var formula in En.Formulas.Lab13Theory)
        {
            island.ShouldContain(formula.Value);
        }
    }

    [Fact]
    public async Task Get_Lab13_PaperHasCitationWithoutLanguageNote()
    {
        using var client = CreateClient();

        var (response, html) = await GetJoint(client);
        using var _ = response;
        var paper = Lab13Paper(Lab13IslandHtml(html));

        // The one citation line, plain text without a lead (spec Q-048, P2; DEC-418; spec Q-072): no
        // link and no address; the line ends with the citation, with no language after it.
        Tags(paper, "a").ShouldBeEmpty();
        paper.ShouldNotContain("href", Case.Insensitive);

        var lines = Regex.Matches(paper, """<p\b[^>]*\bdata-paper-link\b[^>]*>(?<content>.*?)</p>""", RegexOptions.Singleline);
        lines.Count.ShouldBe(1);
        foreach (Match line in lines)
        {
            PlainText(line.Groups["content"].Value).ShouldBe(PlainText(Lab13Text.PaperCitation));
        }

        Tags(paper, "script").ShouldBeEmpty();
    }

    [Fact]
    public async Task Get_Lab13_PrerendersTheIslandAsWebAssemblyComponent()
    {
        using var client = CreateClient();

        var (response, html) = await GetJoint(client);
        using var _ = response;

        var marker = Lab13IslandMarker(html);
        marker.GetProperty("type").GetString().ShouldBe("webassembly");
        marker.GetProperty("assembly").GetString().ShouldBe("Kmg.Lumini.Quant.Web");
        marker.GetProperty("prerenderId").GetString().ShouldNotBeNullOrEmpty();
        var island = Lab13IslandHtml(html);
        island.ShouldContain("<svg");
        island.ShouldContain("data-lab-stage");
        island.ShouldContain("data-lab-paper");

        // The h1 stays static, outside the island; the canvas is not rendered before the module loads.
        island.ShouldNotContain("<h1");
        island.ShouldNotContain("<canvas");
    }

    [Fact]
    public async Task Get_Lab13_PrerendersControlsDisabled()
    {
        using var client = CreateClient();

        var (response, html) = await GetJoint(client);
        using var _ = response;
        var island = Lab13IslandHtml(html);

        var controls = Tags(island, "button").Concat(Tags(island, "input")).Concat(Tags(island, "select")).ToList();
        controls.Count.ShouldBeGreaterThan(20);
        controls.Where(tag => !Regex.IsMatch(tag, @"\sdisabled[\s=>/]")).ShouldBeEmpty("a control is not disabled");

        Regex.IsMatch(island, """<button\b[^>]*\baria-label="Share link"[^>]*>""").ShouldBeTrue("Share is not in the island");

        // The family as a select with its four options, first.
        var family = Tags(island, "select").Single(tag => tag.Contains("data-lab-choice=\"family\""));
        family.ShouldContain("id=\"lab13-family\"");
        var options = Regex.Match(island, """<select\b[^>]*\bdata-lab-choice="family"[^>]*>(?<content>.*?)</select>""", RegexOptions.Singleline);
        Tags(options.Groups["content"].Value, "option").Count.ShouldBe(4);
        foreach (var value in Enum.GetValues<Lab13Family>())
        {
            Text(options.Groups["content"].Value).ShouldContain(En.Lab13.FamilyLabel(value));
        }

        // Every number a slider in definition order, with the ids the perf tooling drives; n on its ladder.
        Tags(island, "input").Where(tag => tag.Contains("type=\"range\"") && tag.Contains("data-lab-param="))
            .Select(tag => Regex.Match(tag, "data-lab-param=\"([^\"]*)\"").Groups[1].Value)
            .ShouldBe(["rho", "sx", "sy", "n", "x0"]);
        foreach (var id in new[] { "lab13-rho-range", "lab13-sx-range", "lab13-n-range", "lab13-scrubber", "lab13-z" })
        {
            Tags(island, "input").ShouldContain(tag => tag.Contains($"id=\"{id}\""), $"#{id} is not in the island");
        }

        var points = Lab13Range(island, "n");
        points.ShouldContain($"max=\"{Lab13Controls.PointsLadder.Count - 1}\"");
        Text(points).ShouldContain("aria-valuetext=\"500\"");
        var text = Text(island);
        foreach (var parameter in Lab13.Definition.Parameters)
        {
            var (name, _) = En.Lab13.ParameterLabelParts(parameter.Id);
            text.ShouldContain(name);
        }

        // The two switches as checkboxes after the sliders: the independent pair off, the ellipses on.
        Tags(island, "input").Where(tag => tag.Contains("type=\"checkbox\"") && tag.Contains("data-lab-view="))
            .Select(tag => Regex.Match(tag, "data-lab-view=\"([^\"]*)\"").Groups[1].Value)
            .ShouldBe(["z", "ellipse"]);
        IsChecked(Lab13Switch(island, "z")).ShouldBeFalse();
        IsChecked(Lab13Switch(island, "ellipse")).ShouldBeTrue();
        island.IndexOf("data-lab-view=\"z\"", StringComparison.Ordinal)
            .ShouldBeGreaterThan(island.IndexOf("data-lab-param=\"x0\"", StringComparison.Ordinal));

        // The normal family: nothing disabled for want of applying, so no note.
        foreach (var id in new[] { "rho", "z", "ellipse" })
        {
            Lab13DisabledNote(island, id).ShouldBeNull();
        }

        // The four presets.
        Tags(island, "button").Count(tag => tag.Contains("data-preset=")).ShouldBe(4);
        foreach (var preset in Lab13.Definition.Presets)
        {
            text.ShouldContain(En.Lab13.PresetLabel(preset.Id));
        }

        // The family and the playback speed.
        Tags(island, "select").Count.ShouldBe(2);
        Tags(island, "input").Count(tag => tag.Contains("aria-label=\"Progress\"")).ShouldBe(1);
    }

    [Fact]
    public async Task Get_Lab13_WithQuery_PrerendersThatState()
    {
        using var client = CreateClient();

        const string Query = "family=normal&rho=-0.4&sx=1.5&sy=0.8&n=200&x0=0.5&z=on&ellipse=off&t=150&s=00c0ffee";
        var (response, html) = await GetJoint(client, "?" + Query);
        using var _ = response;
        var island = Lab13IslandHtml(html);

        Text(Lab13Field(island, "rho")).ShouldContain($"value=\"{NumberFormat.Plain(-0.4)}\"");
        Lab13Field(island, "sx").ShouldContain("value=\"1.5\"");
        Lab13Field(island, "sy").ShouldContain("value=\"0.8\"");
        Lab13Field(island, "n").ShouldContain("value=\"200\"");
        Lab13Field(island, "x0").ShouldContain("value=\"0.5\"");
        IsChecked(Lab13Switch(island, "z")).ShouldBeTrue();
        IsChecked(Lab13Switch(island, "ellipse")).ShouldBeFalse();
        Text(island).ShouldContain("00c0ffee");

        // 150 of 200 points, and the scrubber there.
        Lab13Points(island).ShouldBe(PlainText(En.Lab13.PointsProgress(150, 200)));
        var scrubber = Tags(island, "input").Single(tag => tag.Contains("aria-label=\"Progress\""));
        scrubber.ShouldContain("max=\"200\"");
        scrubber.ShouldContain("value=\"150\"");

        // Each readout the session's own: the sample values at the prefix, the theory values;
        // covariance and r of the correlated sample, also in the independent view (rule 4).
        var (_, shown, model) = Lab13Prerendered(Query);
        var snapshot = shown.Snapshot;
        snapshot.Prefix.ShouldBe(150);
        Lab13Value(island, "covariance").TrimStart('≈').ShouldBe(Lab13ReadoutRoll.Format(Lab13Readout.Covariance, snapshot.Covariance.Value));
        Lab13Value(island, "truecovariance").ShouldBe(Lab13ReadoutRoll.Format(Lab13Readout.TrueCovariance, -0.4 * 1.5 * 0.8));
        Lab13Value(island, "correlation").TrimStart('≈').ShouldBe(Lab13ReadoutRoll.Format(Lab13Readout.Correlation, snapshot.Correlation.Value));
        Lab13Value(island, "truecorrelation").ShouldBe(Lab13ReadoutRoll.Format(Lab13Readout.TrueCorrelation, -0.4));
        Lab13Value(island, "slicecount").TrimStart('≈').ShouldBe(Lab13ReadoutRoll.Format(Lab13Readout.SliceCount, snapshot.SliceCount));

        // The independent pair is shown: the scatter's caption says so; the ellipses are off.
        model.Independent.ShouldBeTrue();
        model.HasEllipses.ShouldBeFalse();
        Text(Lab13Chart(island, "scatter")).ShouldContain(En.Lab13.IndependentCaption);
        Lab13Chart(island, "scatter").ShouldNotContain("data-ellipse");
        Lab13Summary(island).ShouldBe(Text(En.Lab13.ChartSummary(150, shown.Parameters, snapshot.Correlation, snapshot.SliceCount)));
        Lab13Summary(island).ShouldEndWith(En.Lab13.IndependentSentence(shown.Parameters));
        island.ShouldNotContain("data-notice=", Case.Sensitive, "a clean link shows a notice");
    }

    [Fact]
    public async Task Get_Lab13_InvalidQuery_PrerendersTheNotice()
    {
        using var client = CreateClient();

        var (response, html) = await GetJoint(client, "?rho=9&n=1&s=xyz");
        using var _ = response;
        var island = Lab13IslandHtml(html);

        var notice = Regex.Match(island, """<div\b[^>]*\bdata-notice="rejected"[^>]*>(?<content>.*?)</button>""", RegexOptions.Singleline);
        notice.Success.ShouldBeTrue("the rejected notice is not in the prerender");
        Text(notice.Groups["content"].Value)
            .ShouldContain("Some settings in this link were not valid, so their default values are used: Correlation ρ, Points n, Seed.");
        notice.Groups["content"].Value.ShouldContain("aria-label=\"Dismiss notice\"");

        // The defaults are used.
        Text(island).ShouldContain("3f9a01c2");
        Lab13Field(island, "rho").ShouldContain("value=\"0.6\"");
        Lab13Field(island, "n").ShouldContain("value=\"500\"");
    }

    [Fact]
    public async Task Get_Lab13_HasNoscriptNotice()
    {
        using var client = CreateClient();

        var (response, html) = await GetJoint(client);
        using var _ = response;

        var noscript = Regex.Match(html, @"<noscript\b[^>]*>(?<content>.*?)</noscript>", RegexOptions.Singleline);
        noscript.Success.ShouldBeTrue("the page has no <noscript>");
        Text(noscript.Groups["content"].Value)
            .ShouldContain("The interactive lab needs JavaScript. Without it you see this view as a still picture.");
        Lab13IslandHtml(html).ShouldNotContain("<noscript");
    }

    [Fact]
    public async Task Get_Lab13_CarriesNonceNoindexAndNoSetCookie()
    {
        using var client = CreateClient();

        var (response, html) = await GetJoint(client, "?rho=0.3&n=50&t=30");
        using var _ = response;

        BootScriptNonce(html).ShouldBe(NonceFromHeader(response));
        Regex.IsMatch(html, """<meta\s+name="robots"\s+content="noindex"\s*/?>""")
            .ShouldBeTrue("the robots noindex meta is not in the page");
        response.Headers.Contains("Set-Cookie").ShouldBeFalse();
        ShouldBePrivateAndNoCache(response);
    }

    [Fact]
    public async Task Get_Lab13_PrerendersScatterMarginalsEllipsesAndSlice()
    {
        using var client = CreateClient();

        const string Query = "n=200&t=200";
        var (response, html) = await GetJoint(client, "?" + Query);
        using var _ = response;
        var island = Lab13IslandHtml(html);
        var (_, shown, model) = Lab13Prerendered(Query);

        // The scatter as the stage, then the slice histogram under it.
        var scatterAt = island.IndexOf("data-chart=\"scatter\"", StringComparison.Ordinal);
        var sliceAt = island.IndexOf("data-chart=\"slice\"", StringComparison.Ordinal);
        scatterAt.ShouldBeGreaterThan(0);
        sliceAt.ShouldBeGreaterThan(scatterAt);

        // The scatter: its titles, the marginal bars, the band, the dots out of and in the slice,
        // and the two dashed ellipses.
        var scatter = Lab13Chart(island, "scatter");
        Text(scatter).ShouldContain($">{En.Lab13.ScatterAxisX}</span>");
        Text(scatter).ShouldContain(En.Lab13.ScatterAxisY);
        var marginals = Regex.Match(scatter, """<g\b[^>]*\bdata-marginals\b[^>]*>(?<content>.*?)</g>""", RegexOptions.Singleline);
        marginals.Success.ShouldBeTrue("the scatter has no marginal bars");
        Tags(marginals.Groups["content"].Value, "rect").Count.ShouldBe(Lab13StageSvg.MarginalBars(model).Length);
        Tags(scatter, "rect").Count(tag => tag.Contains("data-band")).ShouldBe(1);
        var (outside, inside) = Lab13StageSvg.Dots(model);
        inside.Length.ShouldBeGreaterThan(0);
        var dots = Regex.Match(scatter, """<g\b[^>]*\bdata-dots\b[^>]*>(?<content>.*?)</g>""", RegexOptions.Singleline);
        Tags(dots.Groups["content"].Value, "circle").Count.ShouldBe(outside.Length);
        var inSlice = Regex.Match(scatter, """<g\b[^>]*\bdata-dots-in-slice\b[^>]*>(?<content>.*?)</g>""", RegexOptions.Singleline);
        Tags(inSlice.Groups["content"].Value, "circle").Count.ShouldBe(inside.Length);
        Tags(scatter, "path").Count(tag => tag.Contains("data-ellipse")).ShouldBe(2);

        // The slice: its heading at the band's centre, the bars and the theory density, no note.
        var slice = Lab13Chart(island, "slice");
        Text(slice).ShouldContain(En.Lab13.SliceHeading(model.BandCentre));
        var bars = Regex.Match(slice, """<g\b[^>]*\bdata-slice-bars\b[^>]*>(?<content>.*?)</g>""", RegexOptions.Singleline);
        bars.Success.ShouldBeTrue("the slice has no bars");
        Tags(bars.Groups["content"].Value, "rect").Count.ShouldBe(Lab13StageSvg.SliceBars(model).Length);
        Tags(slice, "path").Count(tag => tag.Contains("data-slice-theory")).ShouldBe(1);
        slice.ShouldNotContain("data-slice-note");

        // The summary at the prefix; the legend after both charts, the ellipses' and the theory's
        // entries in it.
        Lab13Summary(island).ShouldBe(Text(En.Lab13.ChartSummary(200, shown.Parameters, shown.Snapshot.Correlation, shown.Snapshot.SliceCount)));
        var figure = Lab13StageFigure(island);
        figure.IndexOf("<figcaption", StringComparison.Ordinal).ShouldBeGreaterThan(figure.IndexOf("data-chart=\"slice\"", StringComparison.Ordinal));
        figure.ShouldContain("data-legend=\"ellipses\"");
        figure.ShouldContain("data-legend=\"theory\"");
    }

    [Fact]
    public async Task Get_Lab13_Parabola_PrerendersRhoDisabledWithNote()
    {
        using var client = CreateClient();

        var (response, html) = await GetJoint(client, "?family=parabola&n=50&t=50");
        using var _ = response;
        var island = Lab13IslandHtml(html);

        // Rho is disabled with its note, which describes it, and keeps its value (LAB13-4, rule 5).
        Lab13DisabledNote(island, "rho").ShouldBe(En.Lab13.CorrelationParabolaNote);
        var rho = Lab13Range(island, "rho");
        Regex.IsMatch(rho, @"\sdisabled[\s=>/]").ShouldBeTrue();
        rho.ShouldContain("lab13-rho-note");
        Lab13Field(island, "rho").ShouldContain("value=\"0.6\"");

        // The two switches only apply to the normal family: disabled, each with its note.
        foreach (var id in new[] { "z", "ellipse" })
        {
            Lab13DisabledNote(island, id).ShouldBe(En.Lab13.NormalFamilyOnlyNote);
            Lab13Switch(island, id).ShouldContain($"aria-describedby=\"lab13-{id}-note\"");
        }

        // The family's select shows the parabola.
        Regex.IsMatch(island, $"""<option\b[^>]*\bvalue="{Lab13.Parabola}"[^>]*\bselected\b""").ShouldBeTrue("the parabola is not selected");
    }

    [Fact]
    public async Task Get_Lab13_StudentT_PrerendersSliceTheoryNote()
    {
        using var client = CreateClient();

        var (response, html) = await GetJoint(client, "?family=student-t&n=200&t=200");
        using var _ = response;
        var island = Lab13IslandHtml(html);

        // No slice theory outside the normal family (LAB13-5): the note, no curve; the theory
        // cells of the slice show "—" with the same note.
        var slice = Lab13Chart(island, "slice");
        var note = Regex.Match(slice, """<span\b[^>]*\bdata-slice-note\b[^>]*>(?<content>.*?)</span>""", RegexOptions.Singleline);
        note.Success.ShouldBeTrue("the slice has no theory note");
        PlainText(note.Groups["content"].Value).ShouldBe(En.Lab13.SliceTheoryUnavailable);
        Tags(slice, "path").ShouldNotContain(tag => tag.Contains("data-slice-theory"));
        Lab13Chart(island, "scatter").ShouldNotContain("data-ellipse");

        Lab13Value(island, "trueslicemean").ShouldStartWith("—");
        Lab13Value(island, "trueslicemean").ShouldContain(En.Lab13.SliceTheoryUnavailable);

        // The legend names only what is drawn: no theory entry without the curve (review V4).
        Lab13StageFigure(island).ShouldNotContain("data-legend=\"theory\"");
    }

    [Fact]
    public async Task Get_Lab13_NoPoints_MatrixTooltipsSpanTheirGrid()
    {
        using var client = CreateClient();

        var (response, html) = await GetJoint(client, "?t=0");
        using var _ = response;
        var island = Lab13IslandHtml(html);

        // Every sample entry is "—" with its reason. Its tooltip spans the entry's 2 x 2 grid,
        // never 12rem from an entry in the right column, which would widen a phone's page (review V5).
        var tips = Regex.Matches(island, """<span\b[^>]*\bid="lab13-matrix-tip-[^"]*"[^>]*>""");
        tips.Count.ShouldBeGreaterThan(0);
        foreach (Match tip in tips)
        {
            tip.Value.ShouldContain("left-0 right-0");
            tip.Value.ShouldNotContain("w-48");
        }

        Regex.IsMatch(island, """<div\b[^>]*\bclass="relative mt-1 grid grid-cols-2\b""")
            .ShouldBeTrue("the matrix grid does not anchor its entries' tooltips");
    }

    [Fact]
    public async Task Get_Lab13_MaxPoints_SvgIsAtMost256KB()
    {
        using var client = CreateClient();

        // The largest n run to its end: the most dots the page prerenders.
        var (response, html) = await GetJoint(client, "?n=5000&t=5000");
        using var _ = response;
        var island = Lab13IslandHtml(html);
        Lab13Points(island).ShouldBe(PlainText(En.Lab13.PointsProgress(5_000, 5_000)));

        System.Text.Encoding.UTF8.GetByteCount(Lab13StageFigure(island)).ShouldBeLessThanOrEqualTo(256 * 1024);
        Tags(Lab13Chart(island, "scatter"), "circle").Count.ShouldBeGreaterThan(1_000);
    }

    [Fact]
    public async Task Get_Lab13_DefaultQuery_HasNoWorkWarning()
    {
        using var client = CreateClient();

        var (response, html) = await GetJoint(client);
        using var _ = response;
        var island = Lab13IslandHtml(html);

        island.ShouldNotContain("data-work-warning");
        Text(island).ShouldNotContain(" points</p>");
        island.ShouldNotContain("data-caption=\"above-level\"");
    }

    [Fact]
    public async Task Get_Lab13_Spanish_IsOfferedInSpanish()
    {
        // Every language is enabled and LAB13's page text has its Spanish translation (the recipe;
        // DEC-437): /es serves the page in Spanish, html lang "es", with the query.
        using var client = CreateAllLanguagesClient();

        var (status, html) = await GetAny(client, "/es" + JointDistributionsPath + "?n=20");

        status.ShouldBe(HttpStatusCode.OK);
        HtmlLang(html).ShouldBe("es");
        Spanish.Lab13.WhatYouSee.ShouldNotBe(En.Lab13.WhatYouSee);
        PlainText(html).ShouldContain(PlainText(Spanish.Lab13.WhatYouSee));
    }
}
