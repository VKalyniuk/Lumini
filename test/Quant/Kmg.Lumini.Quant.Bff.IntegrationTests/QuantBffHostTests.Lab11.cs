using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Parameters;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Bff.IntegrationTests;

// The LAB11 page (spec Q-038, task 5): static SSR around a prerendered WebAssembly island whose
// second root is the paper header (Dupire 1994, English) and whose third is the surface selector;
// the stage draws the selected surface's heatmap and the slice at T* as inline SVG, the readouts
// end with the no-arbitrage checks, and there is no playback bar. The run is the default grid
// (2 850 items); queries are built from Lab11.Definition. The listing is in the HomeLabs, Shell and
// MethodologyAbout parts.
public partial class QuantBffHostTests
{
    private const string DupirePath = "/labs/" + Lab11.Slug;

    private const string Lab11LabTypeName = "Kmg.Lumini.Quant.Web.Labs.Lab11Lab";

    private async Task<(HttpResponseMessage Response, string Html)> GetDupire(HttpClient client, string query = "")
    {
        var response = await client.GetAsync(DupirePath + query, Cancellation);
        var html = await response.Content.ReadAsStringAsync(Cancellation);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (response, html);
    }

    // A query of LAB11 values by parameter id, each under its link key from the definition.
    private static string Lab11Query(params (string Id, string Value)[] values) =>
        string.Join('&', values.Select(value => $"{Lab11.Definition.Parameter(value.Id).Key}={value.Value}"));

    // The link key of a surface option.
    private static string Lab11SurfaceKey(Lab11Surface surface) =>
        Lab11.Definition.Parameter(Lab11.SurfaceId).Choices[(int)surface];

    // The start marker of the Lab11Lab island.
    private static Match Lab11IslandStart(string html) =>
        ComponentMarker.Matches(html)
            .Where(match => JsonDocument.Parse(match.Groups["json"].Value).RootElement
                .TryGetProperty("typeName", out var typeName) && typeName.GetString() == Lab11LabTypeName)
            .ToList()
            .ShouldHaveSingleItem("the page holds not exactly one Lab11Lab island marker");

    private static JsonElement Lab11IslandMarker(string html) =>
        JsonDocument.Parse(Lab11IslandStart(html).Groups["json"].Value).RootElement;

    // The island's prerendered HTML, between its start marker and the end marker of its prerender id.
    private static string Lab11IslandHtml(string html)
    {
        var start = Lab11IslandStart(html);
        var prerenderId = Lab11IslandMarker(html).GetProperty("prerenderId").GetString();
        prerenderId.ShouldNotBeNullOrEmpty();
        var end = html.IndexOf($"<!--Blazor:{{\"prerenderId\":\"{prerenderId}\"}}-->", start.Index + start.Length, StringComparison.Ordinal);
        end.ShouldBeGreaterThan(start.Index, "the island's end marker is not in the page");
        return html[(start.Index + start.Length)..end];
    }

    // The stage figure: from its opening tag to its end.
    private static string Lab11StageFigure(string island)
    {
        var start = Regex.Match(island, """<figure\b[^>]*\bdata-lab-stage\b[^>]*>""");
        start.Success.ShouldBeTrue("the stage is not in the island");
        var end = island.IndexOf("</figure>", start.Index, StringComparison.Ordinal);
        end.ShouldBeGreaterThan(start.Index);
        return island[start.Index..(end + "</figure>".Length)];
    }

    // The wrapper of a LAB11 chart (data-chart="heatmap" or "slice"): up to the next chart or the legend.
    private static string Lab11Chart(string island, string chart)
    {
        var start = Regex.Match(island, $"""<div\b[^>]*\bdata-chart="{chart}"[^>]*>""");
        start.Success.ShouldBeTrue($"the {chart} chart is not in the island");
        var next = island.IndexOf("data-chart=", start.Index + start.Length, StringComparison.Ordinal);
        var end = next < 0 ? island.IndexOf("<figcaption", start.Index, StringComparison.Ordinal) : next;
        end.ShouldBeGreaterThan(start.Index);
        return island[start.Index..end];
    }

    // The paper header's content: from its root element to the surface selector.
    private static string Lab11Paper(string island)
    {
        var root = Regex.Match(island, """<div\b[^>]*\bdata-lab-paper\b[^>]*>""");
        root.Success.ShouldBeTrue("the paper header is not in the island");
        var end = island.IndexOf("data-surface-selector", root.Index, StringComparison.Ordinal);
        end.ShouldBeGreaterThan(root.Index);
        return island[root.Index..end];
    }

    // The summary sentence the charts are described by (A11Y-04).
    private static string Lab11Summary(string island)
    {
        var summary = Regex.Match(island, """<p\b[^>]*\bid="lab11-summary"[^>]*>(?<text>.*?)</p>""", RegexOptions.Singleline);
        summary.Success.ShouldBeTrue("the summary is not in the island");
        return Text(summary.Groups["text"].Value).Trim();
    }

    // The checks section, from its root to its end.
    private static string Lab11Checks(string island)
    {
        var checks = Regex.Match(island, """<section\b[^>]*\bdata-checks\b[^>]*>.*?</section>""", RegexOptions.Singleline);
        checks.Success.ShouldBeTrue("the checks are not in the island");
        return checks.Value;
    }

    // The field of a LAB11 parameter.
    private static string Lab11Field(string island, string id) =>
        Tags(island, "input").Single(tag => tag.Contains($"id=\"lab11-{id}-field\""));

    // The surface selector's radios, in document order.
    private static IReadOnlyList<string> Lab11SurfaceRadios(string island) =>
        Tags(island, "button").Where(tag => tag.Contains("role=\"radio\"") && tag.Contains($"data-lab-param=\"{Lab11.SurfaceId}\"")).ToList();

    // The session the prerender opens for a query, its shown result and its chart model.
    private static (Lab11Session Session, Lab11Result Shown, Lab11ChartModel Model) Lab11Prerendered(string? query)
    {
        var session = Lab11Session.Open(En, query);
        var shown = session.Shown.ShouldNotBeNull();
        return (session, shown, Lab11ChartModel.From(shown.Snapshot, shown.Parameters));
    }

    [Fact]
    public async Task Get_Lab11_RendersTitlePaperExplanationAndFormulasOnTheServer()
    {
        using var client = CreateClient();

        var (response, html) = await GetDupire(client);
        using var _ = response;
        var text = Text(html);

        text.ShouldContain($"<title>{En.Catalogue.Lab11Title} - Quant</title>");
        Regex.IsMatch(text, $"""<meta\s+name="description"\s+content="{Regex.Escape(En.Lab11.Description)}"\s*/?>""")
            .ShouldBeTrue("the meta description is not in the page");
        Regex.IsMatch(text, $@"<h1\b[^>]*>{Regex.Escape(En.Catalogue.Lab11Title)}</h1>").ShouldBeTrue("the static h1 is not in the page");

        // Caveats are static, after the island.
        var island = Lab11IslandHtml(html);
        var after = Text(html[(html.IndexOf(island, StringComparison.Ordinal) + island.Length)..]);
        after.ShouldContain("Caveats");
        foreach (var caveat in En.Lab11.Caveats)
        {
            after.ShouldContain(caveat);
        }

        // The paper section (Dupire 1994; spec Q-048, P1, P2; spec Q-072): the summary, every paragraph of
        // the essay, no link, the citation as plain text with no language after it.
        var paper = Lab11Paper(island);
        var year = Regex.Match(paper, """<summary\b[^>]*>(?<year>.*?)</summary>""", RegexOptions.Singleline);
        year.Success.ShouldBeTrue("the paper section has no summary");
        PlainText(year.Groups["year"].Value).ShouldBe("1994 · About the paper");
        foreach (var paragraph in En.Lab11.PaperParagraphs)
        {
            PlainText(paper).ShouldContain(PlainText(paragraph));
        }

        Tags(paper, "a").ShouldBeEmpty();
        foreach (Match line in Regex.Matches(paper, """<p\b[^>]*\bdata-paper-link\b[^>]*>(?<content>.*?)</p>""", RegexOptions.Singleline))
        {
            PlainText(line.Groups["content"].Value).ShouldBe(PlainText(AboutText.References[3]));
        }

        // What you see, Theory and Try this are in the island's prerender, in reading order, after
        // the readouts.
        var islandText = Text(island);
        islandText.ShouldContain(En.Lab11.WhatYouSee);
        var whatYouSee = island.IndexOf("id=\"lab11-whatyousee-heading\"", StringComparison.Ordinal);
        var theory = island.IndexOf("id=\"lab11-theory-heading\"", StringComparison.Ordinal);
        var tryThis = island.IndexOf("id=\"lab11-trythis-heading\"", StringComparison.Ordinal);
        whatYouSee.ShouldBeGreaterThan(island.IndexOf("id=\"lab11-readouts-heading\"", StringComparison.Ordinal));
        theory.ShouldBeGreaterThan(whatYouSee);
        tryThis.ShouldBeGreaterThan(theory);
        foreach (var item in Lab11.Definition.TryThis)
        {
            islandText.ShouldContain(En.Lab11.TryThisTitle(item.Id));
        }

        // Theory: the lead, the formulas as MathML, then the paragraphs.
        islandText.ShouldContain(En.Lab11.TheoryLead);
        foreach (var paragraph in En.Lab11.Theory)
        {
            islandText.ShouldContain(paragraph);
        }

        Regex.Matches(island, """<math xmlns="http://www.w3.org/1998/Math/MathML" display="(block|inline)">""").Count
            .ShouldBe(En.Formulas.Lab11Theory.Count, "the formulas are not MathML in the server's HTML");
        foreach (var formula in En.Formulas.Lab11Theory)
        {
            island.ShouldContain(formula.Value);
        }
    }

    [Fact]
    public async Task Get_Lab11_PrerendersTheIslandAsWebAssemblyComponent()
    {
        using var client = CreateClient();

        var (response, html) = await GetDupire(client);
        using var _ = response;

        var marker = Lab11IslandMarker(html);
        marker.GetProperty("type").GetString().ShouldBe("webassembly");
        marker.GetProperty("assembly").GetString().ShouldBe("Kmg.Lumini.Quant.Web");
        marker.GetProperty("prerenderId").GetString().ShouldNotBeNullOrEmpty();
        var island = Lab11IslandHtml(html);
        island.ShouldContain("<svg");
        island.ShouldContain("data-lab-stage");
        island.ShouldContain("data-lab-paper");
        island.ShouldContain("data-surface-selector");

        // The h1 stays static, outside the island; the canvas is not rendered before the module loads.
        island.ShouldNotContain("<h1");
        island.ShouldNotContain("<canvas");
    }

    [Fact]
    public async Task Get_Lab11_PrerendersControlsDisabled()
    {
        using var client = CreateClient();

        var (response, html) = await GetDupire(client);
        using var _ = response;
        var island = Lab11IslandHtml(html);

        var controls = Tags(island, "button").Concat(Tags(island, "input")).Concat(Tags(island, "select")).ToList();
        controls.Count.ShouldBeGreaterThan(20);
        controls.Where(tag => !Regex.IsMatch(tag, @"\sdisabled[\s=>/]")).ShouldBeEmpty("a control is not disabled");

        Regex.IsMatch(island, """<button\b[^>]*\baria-label="Share link"[^>]*>""").ShouldBeTrue("Share is not in the island");

        // The seven sliders in definition order, with the ids the perf tooling drives.
        var sliders = Lab11.Definition.Parameters.Where(p => p.Kind != ParameterKind.Choice).Select(p => p.Id).ToList();
        Tags(island, "input").Where(tag => tag.Contains("type=\"range\"") && tag.Contains("data-lab-param="))
            .Select(tag => Regex.Match(tag, "data-lab-param=\"([^\"]*)\"").Groups[1].Value)
            .ShouldBe(sliders);
        foreach (var id in sliders)
        {
            Tags(island, "input").ShouldContain(tag => tag.Contains($"id=\"lab11-{id}-range\""), $"#lab11-{id}-range is not in the island");
        }

        // T*'s stops are the quote maturities: 0.02 to 1.98 by 0.04.
        var sliceMaturity = Tags(island, "input").Single(tag => tag.Contains($"id=\"lab11-{Lab11.SliceMaturityId}-range\""));
        sliceMaturity.ShouldContain("min=\"0.02\"");
        sliceMaturity.ShouldContain("max=\"1.98\"");
        sliceMaturity.ShouldContain("step=\"0.04\"");

        // The labels, the surface's five options and the four presets.
        var text = Text(island);
        foreach (var id in sliders)
        {
            text.ShouldContain(En.Lab11.ParameterLabelParts(id).Name);
        }

        Lab11SurfaceRadios(island).Count.ShouldBe(5);
        Tags(island, "button").Count(tag => tag.Contains("data-preset=")).ShouldBe(4);
        foreach (var preset in Lab11.Definition.Presets)
        {
            text.ShouldContain(En.Lab11.PresetLabel(preset.Id));
        }

        // No work warning (LAB11 never exceeds its level).
        island.ShouldNotContain("data-work-warning");
    }

    [Fact]
    public async Task Get_Lab11_PrerendersSurfaceSelectorInKeyOrder()
    {
        using var client = CreateClient();

        var (response, html) = await GetDupire(client, "?" + Lab11Query((Lab11.SurfaceId, Lab11SurfaceKey(Lab11Surface.Error))));
        using var _ = response;
        var island = Lab11IslandHtml(html);

        // One radio group with its visible label "Surface", after the paper header and above the
        // stage, its options in Lab11Surface order - the order of the link keys.
        var group = Tags(island, "div").Single(tag => tag.Contains($"data-lab-choice=\"{Lab11.SurfaceId}\""));
        group.ShouldContain("role=\"radiogroup\"");
        group.ShouldContain("aria-labelledby=\"lab11-surface-label\"");
        Regex.Match(island, """<span\b[^>]*\bid="lab11-surface-label"[^>]*>(?<text>[^<]*)</span>""").Groups["text"].Value
            .ShouldBe(En.Lab11.SurfaceGroupLabel);
        var selector = island.IndexOf("data-surface-selector", StringComparison.Ordinal);
        selector.ShouldBeGreaterThan(island.IndexOf("data-lab-paper", StringComparison.Ordinal));
        selector.ShouldBeLessThan(island.IndexOf("data-lab-stage", StringComparison.Ordinal));

        var radios = Lab11SurfaceRadios(island);
        radios.Select(tag => Regex.Match(tag, "data-choice=\"([^\"]*)\"").Groups[1].Value)
            .ShouldBe(Enum.GetValues<Lab11Surface>().Select(surface => ((int)surface).ToString(System.Globalization.CultureInfo.InvariantCulture)));
        Regex.Matches(island, $"""<button\b[^>]*\bdata-lab-param="{Lab11.SurfaceId}"[^>]*>\s*(?<name>[^<]*?)\s*</button>""")
            .Select(match => Text(match.Groups["name"].Value))
            .ShouldBe(["Local", "Prices", "Implied", "Recovered", "Error"]);
        Enum.GetValues<Lab11Surface>().Select(Lab11SurfaceKey).ShouldBe(["local", "price", "implied", "recovered", "error"]);

        // The linked surface is checked, and the stage draws it.
        radios.Single(tag => tag.Contains("aria-checked=\"true\"")).ShouldContain($"data-choice=\"{(int)Lab11Surface.Error}\"");
        Tags(Lab11Chart(island, "heatmap"), "div").First().ShouldContain($"data-surface=\"{(int)Lab11Surface.Error}\"");
    }

    [Fact]
    public async Task Get_Lab11_HasNoPlaybackBarAndNoPlaybackShortcuts()
    {
        using var client = CreateClient();

        var (response, html) = await GetDupire(client);
        using var _ = response;
        var island = Lab11IslandHtml(html);

        // No progress (spec Q-032): no playback bar, scrubber, speed, seed controls or shortcut hint.
        island.ShouldNotContain($"aria-label=\"{En.Lab.Playback}\"");
        island.ShouldNotContain($"aria-label=\"{En.Lab.Progress}\"");
        island.ShouldNotContain("id=\"lab11-scrubber\"");
        island.ShouldNotContain($"aria-label=\"{En.Lab.NewSeed}\"");
        Text(island).ShouldNotContain(En.Lab.KeyboardShortcuts);
        Tags(island, "select").ShouldBeEmpty();
        island.ShouldNotContain("popovertarget=");
    }

    [Fact]
    public async Task Get_Lab11_WithQuery_PrerendersThatState()
    {
        using var client = CreateClient();

        var query = Lab11Query(
            (Lab11.BaseVolatilityId, "0.3"),
            (Lab11.SkewId, "0.2"),
            (Lab11.CurvatureId, "0.2"),
            (Lab11.TermSlopeId, "0.1"),
            (Lab11.NoiseId, "0.01"),
            (Lab11.SmoothingId, "2"),
            (Lab11.SliceMaturityId, "1.02"),
            (Lab11.SurfaceId, Lab11SurfaceKey(Lab11Surface.Implied))) + "&s=00c0ffee";
        var (response, html) = await GetDupire(client, "?" + query);
        using var _ = response;
        var island = Lab11IslandHtml(html);

        // The fields: sigma0 in percent (Q-044), the rest plain.
        Lab11Field(island, Lab11.BaseVolatilityId).ShouldContain("value=\"30\"");
        Lab11Field(island, Lab11.SkewId).ShouldContain("value=\"0.2\"");
        Lab11Field(island, Lab11.CurvatureId).ShouldContain("value=\"0.2\"");
        Lab11Field(island, Lab11.TermSlopeId).ShouldContain("value=\"0.1\"");
        Lab11Field(island, Lab11.NoiseId).ShouldContain("value=\"0.01\"");
        Lab11Field(island, Lab11.SmoothingId).ShouldContain("value=\"2\"");
        Lab11Field(island, Lab11.SliceMaturityId).ShouldContain("value=\"1.02\"");
        Lab11SurfaceRadios(island).Single(tag => tag.Contains("aria-checked=\"true\""))
            .ShouldContain($"data-choice=\"{(int)Lab11Surface.Implied}\"");

        // The stage, the summary and the readouts are the session's own.
        var (_, shown, model) = Lab11Prerendered(query);
        Lab11Summary(island).ShouldBe(Text(Lab11StageFrame.Summary(shown.Snapshot, shown.Parameters, En.Lab11)));
        var heatmap = Lab11Chart(island, "heatmap");
        PlainText(heatmap).ShouldContain(En.Lab11.SurfaceHeading(Lab11Surface.Implied));
        PlainText(heatmap).ShouldContain(PlainText(model.Caption(En.Lab11).ShouldNotBeNull()));
        Text(island).ShouldContain(En.Lab11.AtTheMoneyGroup(1.02));
        Text(Lab11Checks(island)).ShouldContain(En.Lab11.SmoothingCaption);
        island.ShouldNotContain("data-notice=", Case.Sensitive, "a clean link shows a notice");
    }

    [Fact]
    public async Task Get_Lab11_LinkedSliceMaturity_PrerendersSnappedValue()
    {
        using var client = CreateClient();

        // 0.53 lies between the stops 0.50 and 0.54: it opens at 0.54, silently (R4, DEC-334).
        var (response, html) = await GetDupire(client, "?" + Lab11Query((Lab11.SliceMaturityId, "0.53")));
        using var _ = response;
        var island = Lab11IslandHtml(html);

        Lab11Field(island, Lab11.SliceMaturityId).ShouldContain("value=\"0.54\"");
        Tags(island, "input").Single(tag => tag.Contains($"id=\"lab11-{Lab11.SliceMaturityId}-range\""))
            .ShouldContain("value=\"0.54\"");
        var text = Text(island);
        text.ShouldContain(En.Lab11.Marker(0.54));
        text.ShouldContain(En.Lab11.SliceHeading(0.54));
        text.ShouldContain(En.Lab11.AtTheMoneyGroup(0.54));
        text.ShouldNotContain("0.53");
        island.ShouldNotContain("data-notice=", Case.Sensitive, "a snapped T* shows a notice");
    }

    [Fact]
    public async Task Get_Lab11_InvalidQuery_PrerendersTheNotice()
    {
        using var client = CreateClient();

        var skew = Lab11.Definition.Parameter(Lab11.SkewId);
        var (response, html) = await GetDupire(client, $"?{skew.Key}=9&s=xyz");
        using var _ = response;
        var island = Lab11IslandHtml(html);

        var notice = Regex.Match(island, """<div\b[^>]*\bdata-notice="rejected"[^>]*>(?<content>.*?)</button>""", RegexOptions.Singleline);
        notice.Success.ShouldBeTrue("the rejected notice is not in the prerender");
        var content = Text(notice.Groups["content"].Value);
        content.ShouldContain("Some settings in this link were not valid, so their default values are used:");
        content.ShouldContain(En.Lab11.RejectedKeyLabel(skew.Key, skew.Id));
        content.ShouldContain("Seed");
        notice.Groups["content"].Value.ShouldContain("aria-label=\"Dismiss notice\"");

        // The default is used.
        skew.Default.ShouldBe(-0.3);
        Text(Lab11Field(island, Lab11.SkewId)).ShouldContain($"value=\"{Kmg.Lumini.Quant.Web.Formatting.NumberFormat.Plain(-0.3)}\"");
    }

    [Fact]
    public async Task Get_Lab11_HasNoscriptNotice()
    {
        using var client = CreateClient();

        var (response, html) = await GetDupire(client);
        using var _ = response;

        var noscript = Regex.Match(html, @"<noscript\b[^>]*>(?<content>.*?)</noscript>", RegexOptions.Singleline);
        noscript.Success.ShouldBeTrue("the page has no <noscript>");
        Text(noscript.Groups["content"].Value)
            .ShouldContain("The interactive lab needs JavaScript. Without it you see this view as a still picture.");
        Lab11IslandHtml(html).ShouldNotContain("<noscript");
    }

    [Fact]
    public async Task Get_Lab11_PrerendersHeatmapHatchAndSlice()
    {
        using var client = CreateClient();

        var (response, html) = await GetDupire(client);
        using var _ = response;
        var island = Lab11IslandHtml(html);
        var (_, shown, model) = Lab11Prerendered(null);

        // The heatmap of the default (Recovered) surface: one hatch pattern with the island's id,
        // the invalid cells hatched (R3) and counted in the caption row, the T* marker labelled.
        var heatmap = Lab11Chart(island, "heatmap");
        PlainText(heatmap).ShouldContain(En.Lab11.SurfaceHeading(Lab11Surface.Recovered));
        Tags(heatmap, "pattern").ShouldHaveSingleItem().ShouldContain("id=\"lab11-hatch\"");
        shown.Snapshot.InvalidCount.ShouldBeGreaterThan(0);
        var hatched = Tags(heatmap, "rect").Where(tag => tag.Contains("data-hatch")).ToList();
        hatched.ShouldNotBeEmpty();
        hatched.ShouldAllBe(tag => tag.Contains("fill=\"url(#lab11-hatch)\""));
        Tags(heatmap, "rect").ShouldContain(tag => tag.Contains("fill-heat-"));
        PlainText(heatmap).ShouldContain(PlainText(En.Lab11.Caption(Lab11Surface.Recovered, shown.Snapshot.InvalidCount)!));
        Tags(heatmap, "line").ShouldContain(tag => tag.Contains("data-marker"));
        PlainText(heatmap).ShouldContain(En.Lab11.Marker(shown.Parameters.SliceMaturity));
        PlainText(heatmap).ShouldContain(En.Lab11.ScaleTitle(Lab11Surface.Recovered));

        // The slice: the true local volatility over 241 points, the implied line, a dot per valid
        // recovered value and a tick per invalid one, the three end labels.
        var slice = Lab11Chart(island, "slice");
        PlainText(slice).ShouldContain(En.Lab11.SliceHeading(shown.Parameters.SliceMaturity));
        var curve = Tags(slice, "polyline").Single(tag => tag.Contains("data-true-local"));
        Regex.Match(curve, @"\bpoints=""(?<p>[^""]*)""").Groups["p"].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length
            .ShouldBe(Lab11ChartModel.SliceCurvePointCount);
        Tags(slice, "polyline").ShouldContain(tag => tag.Contains("data-implied"));
        var valid = model.SliceRecovered.Count(value => !double.IsNaN(value));
        Tags(slice, "circle").Count(tag => tag.Contains("data-recovered")).ShouldBe(valid);
        Tags(slice, "line").Count(tag => tag.Contains("data-invalid-tick")).ShouldBe(model.SliceRecovered.Count - valid);
        var labels = PlainText(slice);
        labels.ShouldContain(En.Lab11.SliceTrueLocalLabel);
        labels.ShouldContain(En.Lab11.SliceImpliedLabel);
        labels.ShouldContain(En.Lab11.SliceRecoveredLabel);

        // The charts are named and described by the summary; the legend names every mark.
        Text(heatmap).ShouldContain($"aria-label=\"{En.Lab11.StageChartLabel}\"");
        Text(slice).ShouldContain($"aria-label=\"{En.Lab11.SliceChartLabel}\"");
        heatmap.ShouldContain("aria-describedby=\"lab11-summary\"");
        Lab11Summary(island).ShouldBe(Text(Lab11StageFrame.Summary(shown.Snapshot, shown.Parameters, En.Lab11)));
        var legend = PlainText(Lab11StageFigure(island)[Lab11StageFigure(island).IndexOf("<figcaption", StringComparison.Ordinal)..]);
        foreach (var entry in new[]
        {
            En.Lab11.LegendColourScale, En.Lab11.LegendInvalid, En.Lab11.LegendMarker,
            En.Lab11.LegendTrueLocal, En.Lab11.LegendRecovered, En.Lab11.LegendImplied,
        })
        {
            legend.ShouldContain(entry);
        }
    }

    [Fact]
    public async Task Get_Lab11_PrerendersNoArbitrageChecks()
    {
        using var client = CreateClient();

        var (response, html) = await GetDupire(client);
        using var _ = response;
        var island = Lab11IslandHtml(html);
        var (_, shown, _) = Lab11Prerendered(null);

        // Under the readouts: the heading with the Q badge, then the four rows in the copy's order,
        // each "pass" or its violation count, its name carrying the formula as a tooltip.
        var checks = Lab11Checks(island);
        island.IndexOf("data-checks", StringComparison.Ordinal)
            .ShouldBeGreaterThan(island.IndexOf("id=\"lab11-readouts-heading\"", StringComparison.Ordinal));
        PlainText(checks).ShouldStartWith(En.Lab11.ChecksHeading);
        checks.ShouldContain($"aria-label=\"{En.Lab.MeasureQ}\"");
        var rows = Regex.Matches(checks, """<div\b[^>]*\bdata-check="(?<key>[^"]*)"[^>]*>(?<row>.*?)</dd>""", RegexOptions.Singleline);
        rows.Count.ShouldBe(4);
        var expected = Lab11ReadoutRoll.CheckRows(En.Lab11).ToList();
        for (var i = 0; i < expected.Count; i++)
        {
            var row = rows[i].Groups["row"].Value;
            var count = (long)Lab11ReadoutRoll.TargetOf(expected[i].Readout, shown.Snapshot, shown.Parameters.SliceMaturity)!.Value;
            PlainText(row).ShouldContain(expected[i].Label);
            PlainText(row).ShouldContain(PlainText(expected[i].Formula));
            PlainText(row).ShouldEndWith(En.Lab11.Violations(count));
        }

        // No smoothing line at h = 0 (DEC-340).
        Text(checks).ShouldNotContain(En.Lab11.SmoothingCaption);
        checks.ShouldNotContain("data-checks-caption");
    }

    [Fact]
    public async Task Get_Lab11_PriceAndImpliedCarryTheQBadge()
    {
        using var client = CreateClient();

        // The heatmap's heading carries the Q pill on Prices and Implied only (FIN-03).
        foreach (var surface in Enum.GetValues<Lab11Surface>())
        {
            var (response, html) = await GetDupire(client, "?" + Lab11Query((Lab11.SurfaceId, Lab11SurfaceKey(surface))));
            using var _ = response;
            var island = Lab11IslandHtml(html);
            var heading = Regex.Match(Lab11Chart(island, "heatmap"), """<span\b[^>]*\bdata-heading\b[^>]*>.*?</span>\s*(<svg\b.*?</svg>\s*)?</span>""", RegexOptions.Singleline);
            heading.Success.ShouldBeTrue($"the {surface} heading is not in the heatmap");
            heading.Value.Contains("data-measure-pill", StringComparison.Ordinal)
                .ShouldBe(surface is Lab11Surface.Price or Lab11Surface.Implied, surface.ToString());

            // The readouts: the implied value and the repricing difference carry the Q badge.
            foreach (var readout in new[] { Lab11Readout.TrueLocal, Lab11Readout.Implied, Lab11Readout.Recovered, Lab11Readout.RepricingDifference })
            {
                var key = readout.ToString().ToLowerInvariant();
                var name = Regex.Match(island, $"""<span\b[^>]*\bdata-readout-name="{key}"[^>]*>.*?(?=<span\b[^>]*\bdata-readout="{key}")""", RegexOptions.Singleline);
                name.Success.ShouldBeTrue($"the readout '{key}' has no name");
                name.Value.Contains($"aria-label=\"{En.Lab.MeasureQ}\"", StringComparison.Ordinal)
                    .ShouldBe(readout is Lab11Readout.Implied or Lab11Readout.RepricingDifference, key);
            }
        }
    }

    [Fact]
    public async Task Get_Lab11_Defaults_StageSvgIsAtMost512KB()
    {
        using var client = CreateClient();

        // The defaults, and the noisiest error map - the most runs the heatmap draws.
        foreach (var query in new[] { string.Empty, "?" + Lab11Query((Lab11.NoiseId, "0.05"), (Lab11.SurfaceId, Lab11SurfaceKey(Lab11Surface.Error))) })
        {
            var (response, html) = await GetDupire(client, query);
            using var _ = response;
            Encoding.UTF8.GetByteCount(Lab11StageFigure(Lab11IslandHtml(html))).ShouldBeLessThanOrEqualTo(512 * 1024, query);
        }
    }

    [Fact]
    public async Task Get_Lab11_CarriesNonceNoindexAndNoSetCookie()
    {
        using var client = CreateClient();

        var (response, html) = await GetDupire(client);
        using var _ = response;

        BootScriptNonce(html).ShouldBe(NonceFromHeader(response));
        Regex.IsMatch(html, """<meta\s+name="robots"\s+content="noindex"\s*/?>""")
            .ShouldBeTrue("the robots noindex meta is not in the page");
        response.Headers.Contains("Set-Cookie").ShouldBeFalse();
        ShouldBePrivateAndNoCache(response);
    }
}
