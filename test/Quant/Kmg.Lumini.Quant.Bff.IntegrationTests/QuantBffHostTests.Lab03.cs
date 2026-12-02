using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Bff.IntegrationTests;

// The LAB03 page (spec Q-014, task 9): static SSR around a prerendered WebAssembly island, the
// histogram of means over the Source chart as inline SVG, the DEC-54 state above
// Lab03.WorkWarningLevel. The route is also covered by
// Get_EveryComponentRoute_SetsOnlyAllowListedCookies (QuantBffHostTests.cs).
public partial class QuantBffHostTests
{
    private const string CentralLimitTheoremPath = "/labs/central-limit-theorem";

    private const string Lab03LabTypeName = "Kmg.Lumini.Quant.Web.Labs.Lab03Lab";

    // n at its maximum, so the R that puts n × R just above the level is the smallest possible.
    private const int AboveLevelObservations = 500;

    // R with n × R just above Lab03.WorkWarningLevel at n = 500, built from the level, never a
    // literal (spec Q-014, Domain): nothing is computed in advance (DEC-54).
    private static int AboveLevelReplicates => (Lab03.WorkWarningLevel / AboveLevelObservations) + 1;

    private static string Lab03AboveLevelQuery => $"?n={AboveLevelObservations}&reps={AboveLevelReplicates}";

    private async Task<(HttpResponseMessage Response, string Html)> GetCentralLimitTheorem(HttpClient client, string query = "")
    {
        var response = await client.GetAsync(CentralLimitTheoremPath + query, Cancellation);
        var html = await response.Content.ReadAsStringAsync(Cancellation);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (response, html);
    }

    // The start marker of the Lab03Lab island.
    private static Match Lab03IslandStart(string html) =>
        ComponentMarker.Matches(html)
            .Where(match => JsonDocument.Parse(match.Groups["json"].Value).RootElement
                .TryGetProperty("typeName", out var typeName) && typeName.GetString() == Lab03LabTypeName)
            .ToList()
            .ShouldHaveSingleItem("the page holds not exactly one Lab03Lab island marker");

    private static JsonElement Lab03IslandMarker(string html) =>
        JsonDocument.Parse(Lab03IslandStart(html).Groups["json"].Value).RootElement;

    // The island's prerendered HTML, between its start marker and the end marker of its prerender id.
    private static string Lab03IslandHtml(string html)
    {
        var start = Lab03IslandStart(html);
        var prerenderId = Lab03IslandMarker(html).GetProperty("prerenderId").GetString();
        prerenderId.ShouldNotBeNullOrEmpty();
        var end = html.IndexOf($"<!--Blazor:{{\"prerenderId\":\"{prerenderId}\"}}-->", start.Index + start.Length, StringComparison.Ordinal);
        end.ShouldBeGreaterThan(start.Index, "the island's end marker is not in the page");
        return html[(start.Index + start.Length)..end];
    }

    // The plot SVG of a LAB03 chart by its viewBox height: 400 the histogram, 200 the Source chart.
    private static string Lab03Plot(string island, int height)
    {
        var plot = Regex.Match(island, $"""<svg\b[^>]*\bviewBox="0 0 800 {height}"[^>]*>.*?</svg>""", RegexOptions.Singleline);
        plot.Success.ShouldBeTrue($"the chart on the 800 x {height} viewBox is not in the island");
        return plot.Value;
    }

    // The full-form wrapper of a LAB03 chart (data-chart="histogram" or "source"): its text and its plot.
    private static string Lab03Chart(string island, string chart)
    {
        var start = Regex.Match(island, $"""<div\b[^>]*\bdata-chart="{chart}"[^>]*>""");
        start.Success.ShouldBeTrue($"the {chart} chart is not in the island");
        var next = island.IndexOf("data-chart=", start.Index + start.Length, StringComparison.Ordinal);
        var end = next < 0 ? island.IndexOf("<figcaption", start.Index, StringComparison.Ordinal) : next;
        end.ShouldBeGreaterThan(start.Index);
        return island[start.Index..end];
    }

    // The text of a readout's large value in the table (data-readout="meantheory" and so on).
    private static string Lab03Readout(string island, string readout)
    {
        var value = Regex.Match(island, $"""<span\b[^>]*\bdata-readout="{readout}"[^>]*>(?<content>.*?)</span>\s*</td>""", RegexOptions.Singleline);
        value.Success.ShouldBeTrue($"the readout '{readout}' is not in the island");
        return PlainText(value.Groups["content"].Value);
    }

    // The text of the Replicates readout, "r / R replicates".
    private static string Lab03Replicates(string island)
    {
        var value = Regex.Match(island, """<span\b[^>]*\bdata-readout="replicates"[^>]*>(?<content>.*?)</span>""", RegexOptions.Singleline);
        value.Success.ShouldBeTrue("the Replicates readout is not in the island");
        return PlainText(value.Groups["content"].Value);
    }

    // The summary sentence the charts are described by (A11Y-05).
    private static string Lab03Summary(string island)
    {
        var summary = Regex.Match(island, """<p\b[^>]*\bid="lab03-summary"[^>]*>(?<text>.*?)</p>""", RegexOptions.Singleline);
        summary.Success.ShouldBeTrue("the summary is not in the island");
        return Text(summary.Groups["text"].Value).Trim();
    }

    [Fact]
    public async Task Get_Lab03_AxisLabelsCarryStageBands()
    {
        // Binomial raw means: tick labels that flip above 48rem, so the prerender carries a class
        // only ChartTickBands.StageBands has (spec Q-045, A5).
        using var client = CreateClient();

        var (response, html) = await GetCentralLimitTheorem(client, "?dist=binom&show=mean");
        using var _ = response;

        StageOnlyBandClass.IsMatch(Lab03IslandHtml(html)).ShouldBeTrue("no LAB03 tick label thins above 48rem");
    }

    [Fact]
    public async Task Get_CentralLimitTheorem_RendersTitlePaperExplanationAndFormulasOnTheServer()
    {
        using var client = CreateClient();

        var (response, html) = await GetCentralLimitTheorem(client);
        using var _ = response;
        var text = Text(html);

        text.ShouldContain("<title>Central limit theorem - Quant</title>");
        Regex.IsMatch(text, """<meta\s+name="description"\s+content="Average a few draws from almost any distribution, again and again, and watch the averages pile up into a bell curve - faster for some sources than for others\."\s*/?>""")
            .ShouldBeTrue("the meta description is not in the page");
        Regex.IsMatch(html, @"<h1\b[^>]*>Central limit theorem</h1>").ShouldBeTrue("the static h1 is not in the page");

        // Caveats are static, after the island.
        var island = Lab03IslandHtml(html);
        var after = Text(html[(html.IndexOf(island, StringComparison.Ordinal) + island.Length)..]);
        after.ShouldContain("Caveats");
        after.ShouldContain("the wobble shrinks only like 1/√R.");
        after.ShouldContain("Z and Raw means show the same replicates. The switch changes the scale, not the data.");

        // The paper section in the island's prerender (spec Q-049, B1, E1): the heading, every
        // paragraph of the essay, the citation line.
        ShouldRenderPaperSection(island, En.Lab03.Paper, En.Lab03.PaperLanguage);

        // What you see, Theory and Try this are in the island's prerender, in reading order.
        var islandText = Text(island);
        islandText.ShouldContain("Each replicate draws n observations from the source you choose and averages them.");
        var whatYouSee = island.IndexOf("id=\"lab03-whatyousee-heading\"", StringComparison.Ordinal);
        var theory = island.IndexOf("id=\"lab03-theory-heading\"", StringComparison.Ordinal);
        var tryThis = island.IndexOf("id=\"lab03-trythis-heading\"", StringComparison.Ordinal);
        whatYouSee.ShouldBeGreaterThan(island.IndexOf("aria-label=\"Playback\"", StringComparison.Ordinal));
        theory.ShouldBeGreaterThan(whatYouSee);
        tryThis.ShouldBeGreaterThan(theory);
        islandText.ShouldContain("From skewed to bell");

        // Theory: the lead, then Z's formulas and the default Exponential's μ, σ, γ₁ and γ₂ as
        // MathML, then the paragraphs.
        islandText.ShouldContain("as n grows, the distribution of Z approaches the standard normal N(0, 1).");
        islandText.ShouldContain("The theorem describes a limit.");
        Regex.Matches(island, """<math xmlns="http://www.w3.org/1998/Math/MathML" display="(block|inline)">""").Count
            .ShouldBe(
                En.Formulas.Lab03Theory(Lab03Distribution.Exponential).Count,
                "Z's formulas and the source's are not MathML in the server's HTML");
    }

    [Fact]
    public async Task Get_CentralLimitTheorem_PrerendersTheIslandAsWebAssemblyComponent()
    {
        using var client = CreateClient();

        var (response, html) = await GetCentralLimitTheorem(client);
        using var _ = response;

        var marker = Lab03IslandMarker(html);
        marker.GetProperty("type").GetString().ShouldBe("webassembly");
        marker.GetProperty("assembly").GetString().ShouldBe("Kmg.Lumini.Quant.Web");
        marker.GetProperty("prerenderId").GetString().ShouldNotBeNullOrEmpty();
        var island = Lab03IslandHtml(html);
        island.ShouldContain("<svg");
        island.ShouldContain("data-lab-stage");

        // The h1 stays static, outside the island.
        island.ShouldNotContain("<h1");
    }

    [Fact]
    public async Task Get_CentralLimitTheorem_PrerendersControlsDisabled()
    {
        using var client = CreateClient();

        var (response, html) = await GetCentralLimitTheorem(client);
        using var _ = response;
        var island = Lab03IslandHtml(html);

        var controls = Tags(island, "button").Concat(Tags(island, "input")).Concat(Tags(island, "select")).ToList();
        controls.Count.ShouldBeGreaterThan(20);
        controls.Where(tag => !Regex.IsMatch(tag, @"\sdisabled[\s=>/]")).ShouldBeEmpty("a control is not disabled");

        Regex.IsMatch(island, """<button\b[^>]*\baria-label="Share link"[^>]*>""").ShouldBeTrue("Share is not in the island");
        Regex.IsMatch(island, """<div\b[^>]*\brole="radiogroup"[^>]*\bdata-lab-choice="dist"[^>]*>""")
            .ShouldBeTrue("the distribution control is not a radio group");

        // Five distributions and the histogram's Z / Raw means.
        Tags(island, "button").Count(tag => tag.Contains("role=\"radio\"")).ShouldBe(7);

        // The default Exponential's rate, then n and R, both ladders with static ranges.
        Tags(island, "input").Where(tag => tag.Contains("type=\"range\"") && tag.Contains("data-lab-param="))
            .Select(tag => Regex.Match(tag, "data-lab-param=\"([^\"]*)\"").Groups[1].Value)
            .ShouldBe(["exp-rate", "n", "reps"]);
        var observations = Tags(island, "input").Single(tag => tag.Contains("data-lab-param=\"n\""));
        observations.ShouldContain("min=\"0\"");
        observations.ShouldContain("max=\"61\"");
        Text(observations).ShouldContain("aria-valuetext=\"1\"");
        var replicates = Tags(island, "input").Single(tag => tag.Contains("data-lab-param=\"reps\""));
        replicates.ShouldContain("min=\"0\"");
        replicates.ShouldContain("max=\"14\"");
        Text(replicates).ShouldContain($"aria-valuetext=\"4{Nnbsp}000\"");
        Text(island).ShouldContain("Observations per replicate");
        Text(island).ShouldContain("Replicates");

        // The presets and Try this.
        Tags(island, "button").Count(tag => tag.Contains("data-preset=")).ShouldBe(5);
        Text(island).ShouldContain("Rare events");

        Tags(island, "select").ShouldHaveSingleItem();
        Tags(island, "input").Count(tag => tag.Contains("aria-label=\"Progress\"")).ShouldBe(1);
    }

    [Fact]
    public async Task Get_CentralLimitTheorem_WithQuery_PrerendersThatState()
    {
        using var client = CreateClient();

        var (response, html) = await GetCentralLimitTheorem(client, "?dist=normal&mu=1&sigma=2&n=5&reps=300&show=mean&t=200&s=00c0ffee");
        using var _ = response;
        var island = Lab03IslandHtml(html);
        var text = Text(island);

        Regex.IsMatch(island, """<button\b[^>]*\brole="radio"[^>]*\baria-checked="true"[^>]*>\s*Normal\s*</button>""")
            .ShouldBeTrue("the Normal is not the checked distribution");
        Regex.IsMatch(island, """<button\b[^>]*\brole="radio"[^>]*\baria-checked="true"[^>]*>\s*Raw means\s*</button>""")
            .ShouldBeTrue("Raw means is not the checked view");
        Tags(island, "input").Single(tag => tag.Contains("data-lab-param=\"mu\"")).ShouldContain("value=\"1\"");
        text.ShouldContain("00c0ffee");

        // 200 of 300 replicates, drawn as bars under the raw means' titles.
        Lab03Replicates(island).ShouldBe($"200 / 300 replicates");
        var scrubber = Tags(island, "input").Single(tag => tag.Contains("aria-label=\"Progress\""));
        scrubber.ShouldContain("max=\"300\"");
        scrubber.ShouldContain("value=\"200\"");
        Tags(Lab03Plot(island, 400), "rect").Count(tag => tag.Contains("data-bar")).ShouldBeGreaterThan(0);
        Text(Lab03Chart(island, "histogram")).ShouldContain(">Replicate mean x̄<");
        Text(Lab03Chart(island, "histogram")).ShouldContain("aria-label=\"Histogram of the replicate means x̄ with the normal curve\"");

        // Raw mode: the moments of x̄ against μ = 1 and σ/√n = 2/√5; the skewness theory is 0.
        text.ShouldContain("Mean of x̄");
        Lab03Readout(island, "meantheory").ShouldBe("1.000");
        Lab03Readout(island, "standarddeviationtheory").ShouldBe("0.8944");
        Lab03Readout(island, "mean").ShouldNotContain("—");
        Lab03Summary(island).ShouldStartWith(
            "Histogram of 200 / 300 replicates, each the average of 5 draws from the Normal distribution: the replicate means x̄");
        island.ShouldNotContain("data-notice=", Case.Sensitive, "a clean link shows a notice");
        Regex.IsMatch(island, """<div\b[^>]*\brole="status"[^>]*\baria-atomic="false"[^>]*\[grid-area:notices\][^>]*\bmt-0\b[^>]*>\s*</div>""")
            .ShouldBeTrue("the empty notices live region is not rendered");
    }

    [Fact]
    public async Task Get_CentralLimitTheorem_InvalidQuery_PrerendersTheNotice()
    {
        using var client = CreateClient();

        var (response, html) = await GetCentralLimitTheorem(client, "?reps=abc&s=xyz");
        using var _ = response;
        var island = Lab03IslandHtml(html);

        var notice = Regex.Match(island, """<div\b[^>]*\bdata-notice="rejected"[^>]*>(?<content>.*?)</button>""", RegexOptions.Singleline);
        notice.Success.ShouldBeTrue("the rejected notice is not in the prerender");
        Text(notice.Groups["content"].Value)
            .ShouldContain("Some settings in this link were not valid, so their default values are used: Replicates R, Seed.");
        notice.Groups["content"].Value.ShouldContain("aria-label=\"Dismiss notice\"");

        // The defaults are used.
        Text(island).ShouldContain("3f9a01c2");
        Text(Tags(island, "input").Single(tag => tag.Contains("data-lab-param=\"reps\""))).ShouldContain($"aria-valuetext=\"4{Nnbsp}000\"");
    }

    [Fact]
    public async Task Get_CentralLimitTheorem_OverTheProductLimit_PrerendersRepsNotice()
    {
        using var client = CreateClient();

        // n × R = 500 × 20 000 = 10 M, over the product limit: R is rejected and its default kept (DEC-59).
        var (response, html) = await GetCentralLimitTheorem(client, "?n=500&reps=20000");
        using var _ = response;
        var island = Lab03IslandHtml(html);

        var notice = Regex.Match(island, """<div\b[^>]*\bdata-notice="rejected"[^>]*>(?<content>.*?)</button>""", RegexOptions.Singleline);
        notice.Success.ShouldBeTrue("the rejected notice is not in the prerender");
        Text(notice.Groups["content"].Value)
            .ShouldContain("Some settings in this link were not valid, so their default values are used: Replicates R.");

        Text(Tags(island, "input").Single(tag => tag.Contains("data-lab-param=\"n\""))).ShouldContain("aria-valuetext=\"500\"");
        Text(Tags(island, "input").Single(tag => tag.Contains("data-lab-param=\"reps\""))).ShouldContain($"aria-valuetext=\"4{Nnbsp}000\"");
    }

    [Fact]
    public async Task Get_CentralLimitTheorem_HasNoscriptNotice()
    {
        using var client = CreateClient();

        var (response, html) = await GetCentralLimitTheorem(client);
        using var _ = response;

        var noscript = Regex.Match(html, @"<noscript\b[^>]*>(?<content>.*?)</noscript>", RegexOptions.Singleline);
        noscript.Success.ShouldBeTrue("the page has no <noscript>");
        Text(noscript.Groups["content"].Value)
            .ShouldContain("The interactive lab needs JavaScript. Without it you see this view as a still picture.");
        Lab03IslandHtml(html).ShouldNotContain("<noscript");
    }

    [Fact]
    public async Task Get_CentralLimitTheorem_PrerendersHistogramOverlaySourceAndReadouts()
    {
        using var client = CreateClient();

        var (response, html) = await GetCentralLimitTheorem(client);
        using var _ = response;
        var island = Lab03IslandHtml(html);
        var text = Text(island);

        // The histogram on 800 x 400: the dashed normal curve, no bars at progress 0; strokes that do
        // not scale; no text in the plot (DEC-40).
        var histogram = Lab03Plot(island, 400);
        Tags(histogram, "polyline").Single(tag => tag.Contains("data-theory")).ShouldContain("stroke-dasharray=");
        Tags(histogram, "rect").ShouldNotContain(tag => tag.Contains("data-bar"));
        histogram.ShouldContain("vector-effect=\"non-scaling-stroke\"");
        Tags(histogram, "text").ShouldBeEmpty();

        // The Source chart on 800 x 200, theory only: the Exponential's dashed pdf with μ marked (DEC-72).
        var source = Lab03Plot(island, 200);
        Tags(source, "polyline").Single(tag => tag.Contains("data-source")).ShouldContain("stroke-dasharray=");
        Tags(source, "line").ShouldContain(tag => tag.Contains("data-source-mean"));
        Tags(source, "rect").ShouldNotContain(tag => tag.Contains("data-bar"));
        Tags(source, "text").ShouldBeEmpty();
        island.ShouldNotContain("data-caption");
        Regex.IsMatch(html, @"<style\b").ShouldBeFalse("the page holds a <style> element");

        // Each chart's titles are HTML around its plot, and its accessible name.
        var histogramChart = Lab03Chart(island, "histogram");
        Text(histogramChart).ShouldContain(">Standardised mean Z<");
        Text(histogramChart).ShouldContain(">Density<");
        Text(histogramChart).ShouldContain("aria-label=\"Histogram of the standardised means Z with the normal curve\"");
        histogramChart.ShouldContain("aria-describedby=\"lab03-summary\"");
        var sourceChart = Lab03Chart(island, "source");
        Text(sourceChart).ShouldContain(">Value x<");
        sourceChart.ShouldContain("aria-label=\"Density of the source distribution\"");

        // The legend.
        text.ShouldContain("Standardised means Z (filled bars)");
        text.ShouldContain("Normal curve φ(z) (dashed)");
        text.ShouldContain("Source density (dashed)");

        // The summary sentence (A11Y-05), at n = 1 a single draw.
        Lab03Summary(island).ShouldBe(
            $"Histogram of 0 / 4{Nbsp}000 replicates, each a single draw from the Exponential distribution: the "
            + "standardised means Z as filled bars, the standard normal density φ(z) as a dashed curve; below, the "
            + "source's density as a dashed curve.");

        // The readouts at progress 0 of 4 000: the theory shown - the Exponential's γ₁ = 2 at
        // n = 1 -, the moments "—" with their reasons, the range counts 0.
        Text(island).ShouldContain($"0 / 4{Nnbsp}000 replicates");
        Lab03Readout(island, "standarddeviationtheory").ShouldBe("1.000");
        Lab03Readout(island, "skewnesstheory").ShouldBe("2.000");
        Lab03Readout(island, "excesskurtosistheory").ShouldBe("6.000");
        Lab03Readout(island, "mean").ShouldContain("—");
        Lab03Readout(island, "standarddeviation").ShouldContain("—");
        Lab03Readout(island, "skewness").ShouldContain("—");
        Lab03Readout(island, "excesskurtosis").ShouldContain("—");
        Lab03Readout(island, "belowrange").ShouldBe("≈0", "a count keeps its hidden ≈ in place (DEC-45)");
        Lab03Readout(island, "aboverange").ShouldBe("≈0", "a count keeps its hidden ≈ in place (DEC-45)");
        text.ShouldContain("Needs at least 1 replicate.");
        text.ShouldContain("Mean of Z");
        text.ShouldContain("γ₁/√n");

        // The phone strip: Replicates, then the SD pair and the skewness pair.
        text.ShouldContain("SD Z | 1");
        text.ShouldContain("Skew Z | γ₁/√n");
        text.IndexOf("SD Z | 1", StringComparison.Ordinal).ShouldBeLessThan(text.IndexOf("Skew Z | γ₁/√n", StringComparison.Ordinal));

        // A discrete source: the Source chart's outlined markers and its own name, and bars once
        // replicates are computed.
        var (discreteResponse, discreteHtml) = await GetCentralLimitTheorem(client, "?dist=pois&n=5&t=100");
        using var __ = discreteResponse;
        var discrete = Lab03IslandHtml(discreteHtml);
        Tags(Lab03Plot(discrete, 200), "circle").Count(tag => tag.Contains("data-source")).ShouldBeGreaterThan(1);
        Lab03Chart(discrete, "source").ShouldContain("aria-label=\"Probabilities of the source distribution\"");
        Text(discrete).ShouldContain("Source probability (outlined markers)");
        Tags(Lab03Plot(discrete, 400), "rect").Count(tag => tag.Contains("data-bar")).ShouldBeGreaterThan(0);
    }

    [Fact]
    public async Task Get_CentralLimitTheorem_PrerendersShowControl()
    {
        using var client = CreateClient();

        var (response, html) = await GetCentralLimitTheorem(client);
        using var _ = response;
        var island = Lab03IslandHtml(html);

        // The segmented controls are the distribution and what the histogram shows; both charts
        // are always shown, with no view key (DEC-70).
        Regex.Matches(island, """<div\b[^>]*\brole="radiogroup"[^>]*\bdata-lab-choice="(?<id>[^"]*)"[^>]*>""")
            .Select(match => match.Groups["id"].Value)
            .ShouldBe(["dist", "show"]);
        Text(island).ShouldContain("Histogram shows");
        var show = Regex.Match(island, """<div\b[^>]*\bdata-lab-choice="show"[^>]*>(?<content>.*?)</div>""", RegexOptions.Singleline);
        show.Success.ShouldBeTrue("the show control is not in the island");
        var options = Tags(show.Groups["content"].Value, "button").Where(tag => tag.Contains("role=\"radio\"")).ToList();
        options.Count.ShouldBe(2);
        Regex.IsMatch(show.Groups["content"].Value, """<button\b[^>]*\baria-checked="true"[^>]*>\s*Z\s*</button>""")
            .ShouldBeTrue("Z is not the checked view by default");
        Regex.IsMatch(show.Groups["content"].Value, """<button\b[^>]*\baria-checked="false"[^>]*>\s*Raw means\s*</button>""")
            .ShouldBeTrue("Raw means is not the other option");
        Lab03Plot(island, 400).ShouldNotBeNullOrEmpty();
        Lab03Plot(island, 200).ShouldNotBeNullOrEmpty();
    }

    [Fact]
    public async Task Get_CentralLimitTheorem_AboveWarningLevel_PrerendersWorkWarning()
    {
        using var client = CreateClient();

        var (response, html) = await GetCentralLimitTheorem(client, Lab03AboveLevelQuery);
        using var _ = response;
        var island = Lab03IslandHtml(html);

        // Under the Replicates control, muted, not announced (DEC-49).
        var total = (long)AboveLevelObservations * AboveLevelReplicates;
        total.ShouldBeGreaterThan(Lab03.WorkWarningLevel);
        var warning = Regex.Match(island, """<p\b[^>]*\bdata-work-warning[^>]*>(?<text>[^<]*)</p>""");
        warning.Success.ShouldBeTrue("the work-warning line is not in the prerender");
        Text(warning.Groups["text"].Value).ShouldBe($"n × R = {NumberFormat.Prose.WorkTotal(total)} draws");
        warning.Value.ShouldContain("text-text-muted");
        warning.Value.ShouldNotContain("aria-live");
        warning.Index.ShouldBeGreaterThan(island.IndexOf("data-lab-param=\"reps\"", StringComparison.Ordinal));
        warning.Index.ShouldBeLessThan(island.IndexOf("data-lab-choice=\"show\"", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Get_CentralLimitTheorem_AboveWarningLevel_PrerendersNoBarsWithCaptionAndTheoryReadouts()
    {
        using var client = CreateClient();

        var (response, html) = await GetCentralLimitTheorem(client, Lab03AboveLevelQuery + "&t=100");
        using var _ = response;
        var island = Lab03IslandHtml(html);
        var text = Text(island);

        // The histogram: axes and the normal curve, no bars, and the caption in it only; the
        // Source chart drawn - it is theory (DEC-54, rule 3).
        island.ShouldNotContain("data-bar");
        Tags(Lab03Plot(island, 400), "polyline").ShouldContain(tag => tag.Contains("data-theory"));
        Tags(Lab03Plot(island, 200), "polyline").ShouldContain(tag => tag.Contains("data-source"));
        var caption = Regex.Match(Lab03Chart(island, "histogram"), """<p\b[^>]*\bdata-caption[^>]*>(?<text>[^<]*)</p>""");
        caption.Success.ShouldBeTrue("the histogram has no caption");
        Text(caption.Groups["text"].Value).ShouldBe(AboveLevelCaption);
        Lab03Chart(island, "source").ShouldNotContain("data-caption");
        Regex.Matches(island, @"\bdata-caption\b").Count.ShouldBe(1);

        // Replicates r / R and every theory value have their values - the Exponential at n = 500:
        // γ₁/√n = 2/√500 -; the empirical readouts "—" with the reason.
        Text(island).ShouldContain($"100 / {NumberFormat.Integer(AboveLevelReplicates)} replicates");
        Lab03Readout(island, "standarddeviationtheory").ShouldBe("1.000");
        Lab03Readout(island, "skewnesstheory").ShouldBe("0.08944");
        Lab03Readout(island, "excesskurtosistheory").ShouldBe("0.01200");
        foreach (var readout in new[] { "mean", "standarddeviation", "skewness", "excesskurtosis", "belowrange", "aboverange" })
        {
            var value = Lab03Readout(island, readout);
            value.ShouldContain("—");
            value.ShouldContain("Too many draws to compute in advance.");
        }

        text.ShouldContain("Source density (dashed)");
    }

    [Fact]
    public async Task Get_CentralLimitTheorem_DefaultQuery_HasNoWorkWarning()
    {
        using var client = CreateClient();

        var (response, html) = await GetCentralLimitTheorem(client);
        using var _ = response;
        var island = Lab03IslandHtml(html);

        island.ShouldNotContain("data-work-warning");
        Text(island).ShouldNotContain("n × R =");
        island.ShouldNotContain("data-caption");
    }

    [Fact]
    public async Task Get_CentralLimitTheorem_CarriesNonceNoindexAndNoSetCookie()
    {
        using var client = CreateClient();

        var (response, html) = await GetCentralLimitTheorem(client, "?dist=binom&m=30&p=0.4&t=10");
        using var _ = response;

        BootScriptNonce(html).ShouldBe(NonceFromHeader(response));
        Regex.IsMatch(html, """<meta\s+name="robots"\s+content="noindex"\s*/?>""")
            .ShouldBeTrue("the robots noindex meta is not in the page");
        response.Headers.Contains("Set-Cookie").ShouldBeFalse();
        ShouldBePrivateAndNoCache(response);
    }
}
