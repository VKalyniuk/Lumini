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

// The LAB04 page (spec Q-017, task 7): static SSR around a prerendered WebAssembly island, the
// interval stack over Running coverage and Estimator bias as inline SVG. The route is also
// covered by Get_EveryComponentRoute_SetsOnlyAllowListedCookies (QuantBffHostTests.cs). Sizes stay
// small (n <= 20, R <= 300) except where a rule names one.
public partial class QuantBffHostTests
{
    private const string EstimationAndConfidenceIntervalsPath = "/labs/estimation-and-confidence-intervals";

    private const string Lab04LabTypeName = "Kmg.Lumini.Quant.Web.Labs.Lab04Lab";

    private async Task<(HttpResponseMessage Response, string Html)> GetEstimationAndConfidenceIntervals(HttpClient client, string query = "")
    {
        var response = await client.GetAsync(EstimationAndConfidenceIntervalsPath + query, Cancellation);
        var html = await response.Content.ReadAsStringAsync(Cancellation);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (response, html);
    }

    // The start marker of the Lab04Lab island.
    private static Match Lab04IslandStart(string html) =>
        ComponentMarker.Matches(html)
            .Where(match => JsonDocument.Parse(match.Groups["json"].Value).RootElement
                .TryGetProperty("typeName", out var typeName) && typeName.GetString() == Lab04LabTypeName)
            .ToList()
            .ShouldHaveSingleItem("the page holds not exactly one Lab04Lab island marker");

    private static JsonElement Lab04IslandMarker(string html) =>
        JsonDocument.Parse(Lab04IslandStart(html).Groups["json"].Value).RootElement;

    // The island's prerendered HTML, between its start marker and the end marker of its prerender id.
    private static string Lab04IslandHtml(string html)
    {
        var start = Lab04IslandStart(html);
        var prerenderId = Lab04IslandMarker(html).GetProperty("prerenderId").GetString();
        prerenderId.ShouldNotBeNullOrEmpty();
        var end = html.IndexOf($"<!--Blazor:{{\"prerenderId\":\"{prerenderId}\"}}-->", start.Index + start.Length, StringComparison.Ordinal);
        end.ShouldBeGreaterThan(start.Index, "the island's end marker is not in the page");
        return html[(start.Index + start.Length)..end];
    }

    // The full-form wrapper of a LAB04 chart (data-chart="stack", "coverage" or "bias"): its text
    // and its plot, up to the next chart or the legend.
    private static string Lab04Chart(string island, string chart)
    {
        var start = Regex.Match(island, $"""<div\b[^>]*\bdata-chart="{chart}"[^>]*>""");
        start.Success.ShouldBeTrue($"the {chart} chart is not in the island");
        var next = island.IndexOf("data-chart=", start.Index + start.Length, StringComparison.Ordinal);
        var end = next < 0 ? island.IndexOf("<figcaption", start.Index, StringComparison.Ordinal) : next;
        end.ShouldBeGreaterThan(start.Index);
        return island[start.Index..end];
    }

    // The plot SVG of a LAB04 chart: the chart's 800 x 400 viewBox.
    private static string Lab04Plot(string island, string chart)
    {
        var plot = Regex.Match(Lab04Chart(island, chart), """<svg\b[^>]*\bviewBox="0 0 800 400"[^>]*>.*?</svg>""", RegexOptions.Singleline);
        plot.Success.ShouldBeTrue($"the {chart} chart's plot is not in the island");
        return plot.Value;
    }

    // The miss column's SVG of the stack.
    private static string Lab04MissColumn(string island)
    {
        var column = Regex.Match(Lab04Chart(island, "stack"), """<svg\b[^>]*\bviewBox="0 0 8 400"[^>]*>.*?</svg>""", RegexOptions.Singleline);
        column.Success.ShouldBeTrue("the stack's miss column is not in the island");
        return column.Value;
    }

    // The text of a readout's large value in the table (data-readout="theoreticalcoverage" and so
    // on), up to the end of its cell or the coverage's counts line.
    private static string Lab04Readout(string island, string readout)
    {
        var value = Regex.Match(
            island,
            $"""<span\b[^>]*\bdata-readout="{readout}"[^>]*>(?<content>.*?)</span>\s*(?=</td>|<span\b[^>]*\bdata-readout-counts)""",
            RegexOptions.Singleline);
        value.Success.ShouldBeTrue($"the readout '{readout}' is not in the island");
        return PlainText(value.Groups["content"].Value);
    }

    // The text of the Replicates readout, "r / R replicates".
    private static string Lab04Replicates(string island)
    {
        var value = Regex.Match(island, """<span\b[^>]*\bdata-readout="replicates"[^>]*>(?<content>.*?)</span>""", RegexOptions.Singleline);
        value.Success.ShouldBeTrue("the Replicates readout is not in the island");
        return PlainText(value.Groups["content"].Value);
    }

    // The summary sentence the charts are described by (A11Y-05).
    private static string Lab04Summary(string island)
    {
        var summary = Regex.Match(island, """<p\b[^>]*\bid="lab04-summary"[^>]*>(?<text>.*?)</p>""", RegexOptions.Singleline);
        summary.Success.ShouldBeTrue("the summary is not in the island");
        return Text(summary.Groups["text"].Value).Trim();
    }

    // The stack's interval lines: (replicate, covered) per data-segment line.
    private static List<(int Replicate, bool Covered)> Lab04Segments(string island) =>
        Tags(Lab04Plot(island, "stack"), "line")
            .Where(tag => tag.Contains("data-segment"))
            .Select(tag => (
                int.Parse(Regex.Match(tag, "data-replicate=\"(\\d+)\"").Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture),
                Regex.Match(tag, "data-covered=\"([01])\"").Groups[1].Value == "1"))
            .ToList();

    [Fact]
    public async Task Get_EstimationAndConfidenceIntervals_RendersTitlePaperExplanationAndFormulasOnTheServer()
    {
        using var client = CreateClient();

        var (response, html) = await GetEstimationAndConfidenceIntervals(client);
        using var _ = response;
        var text = Text(html);

        text.ShouldContain("<title>Estimation and confidence intervals - Quant</title>");
        Regex.IsMatch(text, """<meta\s+name="description"\s+content="Draw sample after sample from a normal population, build a confidence interval from each, and count how often the intervals catch the true mean - and see why the sample variance divides by n − 1\."\s*/?>""")
            .ShouldBeTrue("the meta description is not in the page");
        Regex.IsMatch(html, @"<h1\b[^>]*>Estimation and confidence intervals</h1>").ShouldBeTrue("the static h1 is not in the page");

        // Caveats are static, after the island.
        var island = Lab04IslandHtml(html);
        var after = Text(html[(html.IndexOf(island, StringComparison.Ordinal) + island.Length)..]);
        after.ShouldContain("Caveats");
        after.ShouldContain("Coverage is a long-run share.");
        after.ShouldContain("The stack shows the last 100 intervals. The coverage and every readout count all completed intervals.");
        after.ShouldContain("one interval from one sample is all you get.");

        // The paper section in the island's prerender (spec Q-049, B1, E1): the heading, every
        // paragraph of the essay, the citation line.
        ShouldRenderPaperSection(island, En.Lab04.Paper);

        // What you see, Theory and Try this are in the island's prerender, in reading order.
        var islandText = Text(island);
        islandText.ShouldContain("Each replicate draws n observations from a normal population N(μ, σ²)");
        var whatYouSee = island.IndexOf("id=\"lab04-whatyousee-heading\"", StringComparison.Ordinal);
        var theory = island.IndexOf("id=\"lab04-theory-heading\"", StringComparison.Ordinal);
        var tryThis = island.IndexOf("id=\"lab04-trythis-heading\"", StringComparison.Ordinal);
        whatYouSee.ShouldBeGreaterThan(island.IndexOf("aria-label=\"Playback\"", StringComparison.Ordinal));
        theory.ShouldBeGreaterThan(whatYouSee);
        tryThis.ShouldBeGreaterThan(theory);
        islandText.ShouldContain("Drag the confidence");
        islandText.ShouldContain("Why divide by n − 1");

        // Theory: the lead, both methods' formulas as MathML, then the paragraphs (LAB04-3, LAB04-4).
        islandText.ShouldContain("the procedure covers μ with probability exactly 1 − α, whatever n, μ and σ are.");
        islandText.ShouldContain("a completed interval either contains μ or it does not");
        islandText.ShouldContain("Why t and not z.");
        islandText.ShouldContain("the lab builds no confidence interval for σ²");
        Regex.Matches(island, """<math xmlns="http://www.w3.org/1998/Math/MathML" display="(block|inline)">""").Count
            .ShouldBe(En.Formulas.Lab04Theory.Count, "the formulas are not MathML in the server's HTML");
    }

    [Fact]
    public async Task Get_EstimationAndConfidenceIntervals_PrerendersTheIslandAsWebAssemblyComponent()
    {
        using var client = CreateClient();

        var (response, html) = await GetEstimationAndConfidenceIntervals(client);
        using var _ = response;

        var marker = Lab04IslandMarker(html);
        marker.GetProperty("type").GetString().ShouldBe("webassembly");
        marker.GetProperty("assembly").GetString().ShouldBe("Kmg.Lumini.Quant.Web");
        marker.GetProperty("prerenderId").GetString().ShouldNotBeNullOrEmpty();
        var island = Lab04IslandHtml(html);
        island.ShouldContain("<svg");
        island.ShouldContain("data-lab-stage");

        // The h1 stays static, outside the island; the canvas is not rendered before the module loads.
        island.ShouldNotContain("<h1");
        island.ShouldNotContain("<canvas");
    }

    [Fact]
    public async Task Get_EstimationAndConfidenceIntervals_PrerendersControlsDisabled()
    {
        using var client = CreateClient();

        var (response, html) = await GetEstimationAndConfidenceIntervals(client);
        using var _ = response;
        var island = Lab04IslandHtml(html);

        var controls = Tags(island, "button").Concat(Tags(island, "input")).Concat(Tags(island, "select")).ToList();
        controls.Count.ShouldBeGreaterThan(20);
        controls.Where(tag => !Regex.IsMatch(tag, @"\sdisabled[\s=>/]")).ShouldBeEmpty("a control is not disabled");

        Regex.IsMatch(island, """<button\b[^>]*\baria-label="Share link"[^>]*>""").ShouldBeTrue("Share is not in the island");

        // Every number a slider with its static range, in definition order; n, the confidence and R
        // on their ladders (41, 68 and 11 rungs).
        Tags(island, "input").Where(tag => tag.Contains("type=\"range\"") && tag.Contains("data-lab-param="))
            .Select(tag => Regex.Match(tag, "data-lab-param=\"([^\"]*)\"").Groups[1].Value)
            .ShouldBe(["mu", "sigma", "n", "conf", "reps"]);
        var mu = Tags(island, "input").Single(tag => tag.Contains("data-lab-param=\"mu\""));
        mu.ShouldContain("min=\"-10\"");
        mu.ShouldContain("max=\"10\"");
        var observations = Tags(island, "input").Single(tag => tag.Contains("data-lab-param=\"n\""));
        observations.ShouldContain("min=\"0\"");
        observations.ShouldContain($"max=\"{Lab04Controls.ObservationsLadder.Count - 1}\"");
        Text(observations).ShouldContain("aria-valuetext=\"10\"");
        var confidence = Tags(island, "input").Single(tag => tag.Contains("data-lab-param=\"conf\""));
        confidence.ShouldContain($"max=\"{Lab04Controls.ConfidenceLadder.Count - 1}\"");
        var replicates = Tags(island, "input").Single(tag => tag.Contains("data-lab-param=\"reps\""));
        replicates.ShouldContain("min=\"0\"");
        replicates.ShouldContain($"max=\"{Lab04Controls.ReplicatesLadder.Count - 1}\"");
        Text(replicates).ShouldContain("aria-valuetext=\"200\"");
        Text(island).ShouldContain("Observations per replicate");
        Text(island).ShouldContain("Replicates");

        // Method's two options; the three presets.
        Tags(island, "button").Count(tag => tag.Contains("role=\"radio\"")).ShouldBe(2);
        Tags(island, "button").Count(tag => tag.Contains("data-preset=")).ShouldBe(3);
        Text(island).ShouldContain("99 % confidence");

        Tags(island, "select").ShouldHaveSingleItem();
        Tags(island, "input").Count(tag => tag.Contains("aria-label=\"Progress\"")).ShouldBe(1);
    }

    [Fact]
    public async Task Get_EstimationAndConfidenceIntervals_WithQuery_PrerendersThatState()
    {
        using var client = CreateClient();

        var (response, html) = await GetEstimationAndConfidenceIntervals(client, "?mu=1&sigma=2&n=5&conf=0.9&method=z&reps=100&t=50&s=00c0ffee");
        using var _ = response;
        var island = Lab04IslandHtml(html);
        var text = Text(island);

        Regex.IsMatch(island, """<button\b[^>]*\brole="radio"[^>]*\baria-checked="true"[^>]*>\s*Naive z\s*</button>""")
            .ShouldBeTrue("Naive z is not the checked method");
        Tags(island, "input").Single(tag => tag.Contains("id=\"lab04-mu-field\"")).ShouldContain("value=\"1\"");
        Tags(island, "input").Single(tag => tag.Contains("id=\"lab04-conf-field\"")).ShouldContain("value=\"0.9\"");
        text.ShouldContain("00c0ffee");

        // 50 of 100 replicates: 50 intervals in the stack, and the scrubber there.
        Lab04Replicates(island).ShouldBe("50 / 100 replicates");
        var scrubber = Tags(island, "input").Single(tag => tag.Contains("aria-label=\"Progress\""));
        scrubber.ShouldContain("max=\"100\"");
        scrubber.ShouldContain("value=\"50\"");
        Lab04Segments(island).Count.ShouldBe(50);

        // σ = 2, n = 5: σ² = 4 and (n − 1)σ²/n = 3.2; the theory of naive z at n = 5 and 0.9.
        var theory = Lab04Theory.For(new Lab04Parameters(1, 2, 5, 0.9, Lab04Method.NaiveZ, 100));
        Lab04Readout(island, "variance").ShouldBe("4.000");
        Lab04Readout(island, "expectedbiasedvariance").ShouldBe("3.200");
        Lab04Readout(island, "theoreticalcoverage").ShouldBe(NumberFormat.Real(theory.Coverage));
        Lab04Readout(island, "expectedwidth").ShouldBe(NumberFormat.Real(theory.ExpectedWidth));
        Lab04Readout(island, "coverage").ShouldNotContain("—");
        Lab04Readout(island, "meanwidth").ShouldNotContain("—");

        // Under naive z the coverage plot draws the nominal 1 − α and the legend names it.
        Tags(Lab04Plot(island, "coverage"), "line").ShouldContain(tag => tag.Contains("data-nominal"));
        text.ShouldContain("Nominal 1 − α (thin line)");
        Lab04Summary(island).ShouldStartWith(
            "The last 50 of 50 / 100 confidence intervals, each from 5 draws at confidence 0.9000 with the naive z quantile");
        island.ShouldNotContain("data-notice=", Case.Sensitive, "a clean link shows a notice");
        Regex.IsMatch(island, """<div\b[^>]*\brole="status"[^>]*\baria-atomic="false"[^>]*\[grid-area:notices\][^>]*\bmt-0\b[^>]*>\s*</div>""")
            .ShouldBeTrue("the empty notices live region is not rendered");
    }

    [Fact]
    public async Task Get_EstimationAndConfidenceIntervals_InvalidQuery_PrerendersTheNotice()
    {
        using var client = CreateClient();

        var (response, html) = await GetEstimationAndConfidenceIntervals(client, "?conf=2&method=q&s=xyz");
        using var _ = response;
        var island = Lab04IslandHtml(html);

        var notice = Regex.Match(island, """<div\b[^>]*\bdata-notice="rejected"[^>]*>(?<content>.*?)</button>""", RegexOptions.Singleline);
        notice.Success.ShouldBeTrue("the rejected notice is not in the prerender");
        Text(notice.Groups["content"].Value)
            .ShouldContain("Some settings in this link were not valid, so their default values are used: Confidence 1 − α, Method, Seed.");
        notice.Groups["content"].Value.ShouldContain("aria-label=\"Dismiss notice\"");

        // The defaults are used.
        Text(island).ShouldContain("3f9a01c2");
        Tags(island, "input").Single(tag => tag.Contains("id=\"lab04-conf-field\"")).ShouldContain("value=\"0.95\"");
        Regex.IsMatch(island, """<button\b[^>]*\brole="radio"[^>]*\baria-checked="true"[^>]*>\s*Student t\s*</button>""")
            .ShouldBeTrue("Student t is not the checked method");
    }

    [Fact]
    public async Task Get_EstimationAndConfidenceIntervals_HasNoscriptNotice()
    {
        using var client = CreateClient();

        var (response, html) = await GetEstimationAndConfidenceIntervals(client);
        using var _ = response;

        var noscript = Regex.Match(html, @"<noscript\b[^>]*>(?<content>.*?)</noscript>", RegexOptions.Singleline);
        noscript.Success.ShouldBeTrue("the page has no <noscript>");
        Text(noscript.Groups["content"].Value)
            .ShouldContain("The interactive lab needs JavaScript. Without it you see this view as a still picture.");
        Lab04IslandHtml(html).ShouldNotContain("<noscript");
    }

    [Fact]
    public async Task Get_EstimationAndConfidenceIntervals_PrerendersStackCoverageBiasAndReadouts()
    {
        using var client = CreateClient();

        var (response, html) = await GetEstimationAndConfidenceIntervals(client);
        using var _ = response;
        var island = Lab04IslandHtml(html);
        var text = Text(island);

        // The stack at progress 0: no intervals, the dashed μ line, stretched to its plot with
        // strokes that do not scale, its miss column empty; no text in a plot (DEC-40).
        var stack = Lab04Plot(island, "stack");
        stack.ShouldContain("preserveAspectRatio=\"none\"");
        stack.ShouldContain("min-h-[250px]");
        Tags(stack, "line").ShouldNotContain(tag => tag.Contains("data-segment"));
        Tags(stack, "line").Single(tag => tag.Contains("data-mu")).ShouldContain("stroke-dasharray=");
        stack.ShouldContain("vector-effect=\"non-scaling-stroke\"");
        Tags(stack, "text").ShouldBeEmpty();
        Tags(Lab04MissColumn(island), "line").ShouldNotContain(tag => tag.Contains("data-miss"));
        island.ShouldNotContain("data-caption=");
        island.ShouldNotContain("data-subset-note");
        Regex.IsMatch(html, @"<style\b").ShouldBeFalse("the page holds a <style> element");

        // Running coverage: the band and the dashed theory line, no running line yet, no nominal under t.
        var coverage = Lab04Plot(island, "coverage");
        Tags(coverage, "polygon").ShouldContain(tag => tag.Contains("data-band"));
        Tags(coverage, "polyline").Count(tag => tag.Contains("data-band-edge")).ShouldBe(2);
        Tags(coverage, "line").Single(tag => tag.Contains("data-theory")).ShouldContain("stroke-dasharray=");
        Tags(coverage, "polyline").ShouldNotContain(tag => tag.Contains("data-coverage"));
        Tags(coverage, "line").ShouldNotContain(tag => tag.Contains("data-nominal"));
        Tags(coverage, "text").ShouldBeEmpty();

        // Estimator bias: σ² dashed, (n − 1)σ²/n dotted, no running means yet; their end labels.
        var bias = Lab04Plot(island, "bias");
        Tags(bias, "line").Single(tag => tag.Contains("data-variance")).ShouldContain("stroke-dasharray=\"8 5\"");
        Tags(bias, "line").Single(tag => tag.Contains("data-biased-target")).ShouldContain("stroke-dasharray=\"0 5\"");
        Tags(bias, "polyline").ShouldBeEmpty();
        Tags(bias, "text").ShouldBeEmpty();
        var biasChart = Lab04Chart(island, "bias");
        Regex.Matches(biasChart, """data-end-label="(?<name>[^"]*)""").Select(match => match.Groups["name"].Value)
            .ShouldBe(["variance", "biased-target"]);

        // The side-by-side switch is the viewport (md:), the small plots under the stack.
        island.ShouldContain("flex flex-col gap-6 md:grid md:grid-cols-2");
        island.IndexOf("data-chart=\"stack\"", StringComparison.Ordinal)
            .ShouldBeLessThan(island.IndexOf("data-chart=\"coverage\"", StringComparison.Ordinal));
        island.IndexOf("data-chart=\"coverage\"", StringComparison.Ordinal)
            .ShouldBeLessThan(island.IndexOf("data-chart=\"bias\"", StringComparison.Ordinal));

        // Each chart's titles and heading are HTML around its plot, and its accessible name.
        var stackChart = Text(Lab04Chart(island, "stack"));
        stackChart.ShouldContain(">Value x<");
        stackChart.ShouldContain(">Replicates, newest on top<");
        stackChart.ShouldContain(">miss<");
        stackChart.ShouldContain(">μ<");
        stackChart.ShouldContain("aria-label=\"Confidence intervals of the latest replicates around the true mean μ\"");
        Lab04Chart(island, "stack").ShouldContain("aria-describedby=\"lab04-summary\"");
        var coverageChart = Text(Lab04Chart(island, "coverage"));
        coverageChart.ShouldContain(">Running coverage<");
        coverageChart.ShouldContain(">Replicates r<");
        coverageChart.ShouldContain(">Coverage<");
        coverageChart.ShouldContain("aria-label=\"Running coverage of the intervals against the theoretical coverage\"");
        var biasText = Text(biasChart);
        biasText.ShouldContain(">Estimator bias<");
        biasText.ShouldContain(">Variance<");
        biasText.ShouldContain("aria-label=\"Running means of the two variance estimates against σ² and (n − 1)σ²/n\"");

        // The legend after all three charts, in three groups; no nominal entry under t.
        var legend = island.IndexOf("<figcaption", StringComparison.Ordinal);
        legend.ShouldBeGreaterThan(island.IndexOf("data-chart=\"bias\"", StringComparison.Ordinal));
        Regex.Matches(island, """data-legend-group="(?<group>[^"]*)""").Select(match => match.Groups["group"].Value)
            .ShouldBe(["stack", "coverage", "bias"]);
        text.ShouldContain("Interval that covers μ");
        text.ShouldContain("Interval that misses μ (marked in the miss column)");
        text.ShouldContain("Interval past the edge of the chart (arrow)");
        text.ShouldContain("≈ 95 % band (normal approximation)");
        text.ShouldContain("(n − 1)σ²/n (dotted)");
        text.ShouldNotContain("Nominal 1 − α (thin line)");

        // The summary sentence (A11Y-05) with no interval yet.
        Lab04Summary(island).ShouldBe(
            "No intervals yet: 0 / 200 replicates, each from 10 draws at confidence 0.9500 with the Student t quantile. "
            + "Below, the theoretical coverage 0.9500 with its band, and the variance lines σ² and (n − 1)σ²/n.");

        // The readouts at progress 0 of 200: the theory shown, the empirical values "—" with their
        // reason, no counts line.
        var defaults = Lab04Parameters.From(Lab04.Definition.Defaults());
        Lab04Replicates(island).ShouldBe("0 / 200 replicates");
        Lab04Readout(island, "theoreticalcoverage").ShouldBe("0.9500");
        Lab04Readout(island, "expectedwidth").ShouldBe(NumberFormat.Real(Lab04Theory.For(defaults).ExpectedWidth));
        Lab04Readout(island, "variance").ShouldBe("1.000");
        Lab04Readout(island, "expectedbiasedvariance").ShouldBe("0.9000");
        foreach (var readout in new[] { "coverage", "meanwidth", "meanunbiasedvariance", "meanbiasedvariance" })
        {
            var value = Lab04Readout(island, readout);
            value.ShouldContain("—");
            value.ShouldContain("Needs at least 1 replicate.");
        }

        island.ShouldNotContain("data-readout-counts");
        text.ShouldContain("Mean s²ₙ₋₁");
        text.ShouldContain("(n − 1)σ²/n");

        // The phone strip: Replicates, then the coverage pair and the width pair.
        text.ShouldContain("Coverage | theory");
        text.ShouldContain("Width | E[width]");
        text.IndexOf("Coverage | theory", StringComparison.Ordinal).ShouldBeLessThan(text.IndexOf("Width | E[width]", StringComparison.Ordinal));

        // The canvas the island renders once the module is loaded carries every word the module
        // draws (Canvas words): rendered here with a canvas id, as the live island does.
        var canvas = Regex.Match(await RenderLab04StageWithCanvas(), """<canvas\b[^>]*>""");
        canvas.Success.ShouldBeTrue("the stage renders no canvas with a canvas id");
        var attributes = Regex.Matches(Text(canvas.Value), """\b(?<name>data-[a-z-]+)="(?<value>[^"]*)""")
            .ToDictionary(match => match.Groups["name"].Value, match => match.Groups["value"].Value, StringComparer.Ordinal);
        attributes.ShouldBe(new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["data-axis-x"] = "Value x",
            ["data-axis-y"] = "Replicates, newest on top",
            ["data-coverage-axis-x"] = "Replicates r",
            ["data-coverage-axis-y"] = "Coverage",
            ["data-bias-axis-x"] = "Replicates r",
            ["data-bias-axis-y"] = "Variance",
            ["data-coverage-heading"] = "Running coverage",
            ["data-bias-heading"] = "Estimator bias",
            ["data-label-miss"] = "miss",
            ["data-label-mu"] = "μ",
            ["data-label-nominal"] = "1 − α",
            ["data-label-unbiased"] = "s²ₙ₋₁",
            ["data-label-biased"] = "s²ₙ",
            ["data-label-sigma-squared"] = "σ²",
            ["data-label-biased-target"] = "(n − 1)σ²/n",
            ["data-subset-note"] = "Last 100 of {0} intervals",
            ["data-caption"] = AboveLevelCaption,
            ["data-tag-preview-wide"] = En.Lab04.PreviewTagWide,
            ["data-tag-preview-narrow"] = En.Lab.PreviewTagNarrow,
            ["data-tag-updating"] = En.Lab.UpdatingTag,
        }, ignoreOrder: true);
        canvas.Value.ShouldContain("aria-label=\"Confidence intervals, their running coverage and the variance estimates\"");
        canvas.Value.ShouldContain("aria-describedby=\"lab04-summary\"");
    }

    [Fact]
    public async Task Get_EstimationAndConfidenceIntervals_PrerendersCoverFlagsFromTheEngine()
    {
        using var client = CreateClient();

        // R 200 completed: the stack holds the last 100 intervals, the newest at the top.
        var (response, html) = await GetEstimationAndConfidenceIntervals(client, "?t=200");
        using var _ = response;
        var island = Lab04IslandHtml(html);

        var session = Lab04Session.Open(En, "t=200");
        var snapshot = session.Shown.ShouldNotBeNull().Snapshot;
        var expected = snapshot.RecentIntervals.Select(interval => (interval.Replicate, interval.Covered)).ToList();
        expected.Count.ShouldBe(100);

        // Each interval's colour and its miss mark come from Lab04Interval.Covered only (R4).
        var segments = Lab04Segments(island);
        segments.ShouldBe(expected);
        var misses = Tags(Lab04MissColumn(island), "line").Count(tag => tag.Contains("data-miss"));
        misses.ShouldBe(segments.Count(segment => !segment.Covered));
        Tags(Lab04Plot(island, "stack"), "line")
            .Where(tag => tag.Contains("data-segment"))
            .ShouldAllBe(tag => tag.Contains("data-covered=\"1\"") ? tag.Contains("stroke-positive") : tag.Contains("stroke-negative"));

        // Above 100 completed: the caption row's note (DS-14).
        var note = Regex.Match(Lab04Chart(island, "stack"), """<span\b[^>]*\bdata-subset-note[^>]*>(?<text>[^<]*)</span>""");
        note.Success.ShouldBeTrue("the subset note is not in the caption row");
        Text(note.Groups["text"].Value).ShouldBe("Last 100 of 200 intervals");

        // The running coverage and both running means drawn; the coverage's counts line.
        Tags(Lab04Plot(island, "coverage"), "polyline").ShouldContain(tag => tag.Contains("data-coverage"));
        Tags(Lab04Plot(island, "bias"), "polyline").ShouldContain(tag => tag.Contains("data-unbiased"));
        Tags(Lab04Plot(island, "bias"), "polyline").ShouldContain(tag => tag.Contains("data-biased"));
        Regex.Matches(Lab04Chart(island, "bias"), """data-end-label="(?<name>[^"]*)""").Select(match => match.Groups["name"].Value)
            .ShouldBe(["unbiased", "biased", "variance", "biased-target"]);
        var counts = Regex.Match(island, """<span\b[^>]*\bdata-readout-counts[^>]*>(?<content>.*?)</span>\s*</td>""", RegexOptions.Singleline);
        counts.Success.ShouldBeTrue("the coverage's counts line is not in the readouts");
        PlainText(counts.Groups["content"].Value).ShouldEndWith($"{snapshot.Covered} / 200 cover μ");
        Lab04Readout(island, "coverage").ShouldEndWith(NumberFormat.Real(snapshot.Coverage.Value));
    }

    [Fact]
    public async Task Get_Lab04_CoverageBand_ClippedToExactPlot()
    {
        using var client = CreateClient();

        // The default (c 0.95, R 200): c + h > 1 up to k = 72.
        var (response, html) = await GetEstimationAndConfidenceIntervals(client);
        using var _ = response;
        var coverage = Lab04Plot(Lab04IslandHtml(html), "coverage");

        // The band has its own clip, the exact plot (spec Q-045, L4c): its fill ends at 1 with no
        // edge stroke along it; the series keep the inflated clip.
        Regex.IsMatch(coverage, """<clipPath id="lab04-clip-coverage-band">\s*<rect x="0" y="0" width="800" height="400"\s*/?>""")
            .ShouldBeTrue("the band's clip is not the exact plot");
        var band = Regex.Match(coverage, """<g clip-path="url\(#lab04-clip-coverage-band\)">(?<content>.*?)</g>""", RegexOptions.Singleline);
        band.Success.ShouldBeTrue("the band is not inside its own clip");
        Tags(band.Groups["content"].Value, "polygon").ShouldHaveSingleItem().ShouldContain("data-band");
        var edges = Tags(band.Groups["content"].Value, "polyline").Where(tag => tag.Contains("data-band-edge")).ToList();
        edges.Count.ShouldBe(2);
        var data = Regex.Match(coverage, """<g clip-path="url\(#lab04-clip-coverage\)">(?<content>.*?)</g>""", RegexOptions.Singleline);
        data.Success.ShouldBeTrue("the data have no inflated clip");
        data.Groups["content"].Value.ShouldContain("data-theory");
        data.Groups["content"].Value.ShouldNotContain("data-band");

        // Unclamped: where c + h > 1 the upper edge runs above the plot, never along y = 1 (viewBox
        // 0); c - h stays above 0, so no edge point lies on y = 0 (viewBox 400). A point within
        // rounding of y = 1 (c + h <= 1.0001) is not asserted.
        var model = Lab04ChartModel.NotComputed(Lab04Parameters.From(Lab04.Definition.Defaults()), 0);
        var c = model.TheoreticalCoverage;
        var ys = edges
            .Select(tag => Regex.Match(tag, "\\bpoints=\"([^\"]*)\"").Groups[1].Value)
            .Select(points => points.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Select(point => double.Parse(point.Split(',')[1], System.Globalization.CultureInfo.InvariantCulture))
                .ToList())
            .ToList();
        ys[0].Count.ShouldBe(model.BandHalfWidths.Count);
        var above = Enumerable.Range(0, model.BandHalfWidths.Count).Where(i => c + model.BandHalfWidths[i] > 1.0001).ToList();
        above.ShouldNotBeEmpty();
        above.ShouldAllBe(i => ys[0][i] < 0);
        ys[1].ShouldAllBe(y => y < 400);
    }

    [Fact]
    public async Task Get_EstimationAndConfidenceIntervals_WideIntervals_PrerendersChevrons()
    {
        using var client = CreateClient();

        // At n = 2 and 0.999 the t quantile is 636.6: most intervals run off the ±4σ axis.
        var (response, html) = await GetEstimationAndConfidenceIntervals(client, "?n=2&conf=0.999&reps=20&t=20");
        using var _ = response;
        var island = Lab04IslandHtml(html);

        var stack = Lab04Plot(island, "stack");
        Lab04Segments(island).Count.ShouldBe(20, "an interval beyond the axis is clamped, not dropped");
        var chevrons = Tags(stack, "polyline").Where(tag => tag.Contains("data-chevron")).ToList();
        chevrons.Count.ShouldBeGreaterThan(0);
        chevrons.ShouldAllBe(tag => tag.Contains("stroke-positive") || tag.Contains("stroke-negative"));

        // Every drawn end stays on the axis: x within the 800-unit viewBox.
        foreach (var tag in Tags(stack, "line").Where(tag => tag.Contains("data-segment")))
        {
            foreach (var attribute in new[] { "x1", "x2" })
            {
                var x = double.Parse(Regex.Match(tag, $"\\b{attribute}=\"([^\"]*)\"").Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
                x.ShouldBeInRange(0, 800);
            }
        }
    }

    [Fact]
    public async Task Get_EstimationAndConfidenceIntervals_PrerendersMethodControl()
    {
        using var client = CreateClient();

        var (response, html) = await GetEstimationAndConfidenceIntervals(client);
        using var _ = response;
        var island = Lab04IslandHtml(html);

        // The only segmented control is Method, Student t checked by default, with its helper line.
        Regex.Matches(island, """<div\b[^>]*\brole="radiogroup"[^>]*\bdata-lab-choice="(?<id>[^"]*)"[^>]*>""")
            .Select(match => match.Groups["id"].Value)
            .ShouldBe(["method"]);
        var method = Regex.Match(island, """<div\b[^>]*\bdata-lab-choice="method"[^>]*>(?<content>.*?)</div>""", RegexOptions.Singleline);
        method.Success.ShouldBeTrue("the method control is not in the island");
        Regex.IsMatch(method.Groups["content"].Value, """<button\b[^>]*\baria-checked="true"[^>]*>\s*Student t\s*</button>""")
            .ShouldBeTrue("Student t is not the checked method by default");
        Regex.IsMatch(method.Groups["content"].Value, """<button\b[^>]*\baria-checked="false"[^>]*>\s*Naive z\s*</button>""")
            .ShouldBeTrue("Naive z is not the other option");
        var helper = Regex.Match(island, """<p\b[^>]*\bdata-method-helper[^>]*>(?<text>[^<]*)</p>""");
        helper.Success.ShouldBeTrue("the method helper line is not in the island");
        Text(helper.Groups["text"].Value).ShouldBe("q = t₁₋α/₂, n−1 - allows for σ being estimated by s.");
        helper.Value.ShouldContain("text-text-muted");
        helper.Index.ShouldBeGreaterThan(method.Index);
        helper.Index.ShouldBeLessThan(island.IndexOf("data-lab-param=\"reps\"", StringComparison.Ordinal));

        // The confidence field shows the link's fraction without trailing zeros.
        Tags(island, "input").Single(tag => tag.Contains("id=\"lab04-conf-field\"")).ShouldContain("value=\"0.95\"");

        // Under naive z the helper line follows the choice.
        var (zResponse, zHtml) = await GetEstimationAndConfidenceIntervals(client, "?method=z");
        using var __ = zResponse;
        var zHelper = Regex.Match(Lab04IslandHtml(zHtml), """<p\b[^>]*\bdata-method-helper[^>]*>(?<text>[^<]*)</p>""");
        Text(zHelper.Groups["text"].Value).ShouldBe("q = z₁₋α/₂ - treats s as if it were σ.");
    }

    [Fact]
    public async Task Get_EstimationAndConfidenceIntervals_MethodGroupDescribedByHelper()
    {
        using var client = CreateClient();

        var (response, html) = await GetEstimationAndConfidenceIntervals(client);
        using var _ = response;
        var island = Lab04IslandHtml(html);

        // The method radio group is described by its helper line, so a screen reader reads what t and z do (F18).
        var group = Tags(island, "div").Single(tag => tag.Contains("role=\"radiogroup\""));
        group.ShouldContain("aria-labelledby=\"lab04-method-label\"");
        group.ShouldContain("aria-describedby=\"lab04-method-helper\"");
        var helper = Tags(island, "p").Single(tag => tag.Contains("data-method-helper"));
        helper.ShouldContain("id=\"lab04-method-helper\"");
        Regex.Matches(html, "\\bid=\"lab04-method-helper\"").Count.ShouldBe(1);
    }

    [Fact]
    public async Task Get_EstimationAndConfidenceIntervals_DefaultQuery_HasNoWorkWarning()
    {
        using var client = CreateClient();

        var (response, html) = await GetEstimationAndConfidenceIntervals(client);
        using var _ = response;
        var island = Lab04IslandHtml(html);

        island.ShouldNotContain("data-work-warning");
        Text(island).ShouldNotContain("n × R =");
        island.ShouldNotContain("data-caption");
    }

    // n = 100 with R just above Lab04.WorkWarningLevel, built from the level, never a literal (spec
    // Q-017, Domain): nothing is computed in advance (DEC-54).
    private const int Lab04AboveLevelObservations = 100;

    private static int Lab04AboveLevelReplicates => (Lab04.WorkWarningLevel / Lab04AboveLevelObservations) + 1;

    private static string Lab04AboveLevelQuery => $"?n={Lab04AboveLevelObservations}&reps={Lab04AboveLevelReplicates}";

    [Fact]
    public async Task Get_EstimationAndConfidenceIntervals_AboveWarningLevel_PrerendersWorkWarning()
    {
        using var client = CreateClient();

        var (response, html) = await GetEstimationAndConfidenceIntervals(client, Lab04AboveLevelQuery);
        using var _ = response;
        var island = Lab04IslandHtml(html);

        // Under the Replicates control, muted, not announced (DEC-49).
        var total = (long)Lab04AboveLevelObservations * Lab04AboveLevelReplicates;
        total.ShouldBeGreaterThan(Lab04.WorkWarningLevel);
        var warning = Regex.Match(island, """<p\b[^>]*\bdata-work-warning[^>]*>(?<text>[^<]*)</p>""");
        warning.Success.ShouldBeTrue("the work-warning line is not in the prerender");
        Text(warning.Groups["text"].Value).ShouldBe($"n × R = {NumberFormat.Prose.WorkTotal(total)} draws");
        warning.Value.ShouldContain("text-text-muted");
        warning.Value.ShouldNotContain("aria-live");
        warning.Index.ShouldBeGreaterThan(island.IndexOf("data-lab-param=\"reps\"", StringComparison.Ordinal));
        warning.Index.ShouldBeLessThan(island.IndexOf(En.Lab.PresetsHeading, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Get_EstimationAndConfidenceIntervals_AboveWarningLevel_PrerendersNoDataWithCaptionAndTheoryReadouts()
    {
        using var client = CreateClient();

        var (response, html) = await GetEstimationAndConfidenceIntervals(client, Lab04AboveLevelQuery + "&t=100");
        using var _ = response;
        var island = Lab04IslandHtml(html);

        // The stack: the μ line, no intervals or miss marks, and the caption in it only (DEC-54,
        // rule 3); no subset note.
        var stack = Lab04Plot(island, "stack");
        Tags(stack, "line").ShouldNotContain(tag => tag.Contains("data-segment"));
        Tags(stack, "line").ShouldContain(tag => tag.Contains("data-mu"));
        Tags(Lab04MissColumn(island), "line").ShouldNotContain(tag => tag.Contains("data-miss"));
        var caption = Regex.Match(Lab04Chart(island, "stack"), """<p\b[^>]*\bdata-caption[^>]*>(?<text>[^<]*)</p>""");
        caption.Success.ShouldBeTrue("the stack has no caption");
        Text(caption.Groups["text"].Value).ShouldBe(AboveLevelCaption);
        Regex.Matches(island, @"\bdata-caption\b").Count.ShouldBe(1);
        island.ShouldNotContain("data-subset-note");

        // Running coverage: the band and the theory line, no series; Estimator bias: the two
        // target lines, no series - theory only.
        var coverage = Lab04Plot(island, "coverage");
        Tags(coverage, "polygon").ShouldContain(tag => tag.Contains("data-band"));
        Tags(coverage, "line").ShouldContain(tag => tag.Contains("data-theory"));
        Tags(coverage, "polyline").ShouldNotContain(tag => tag.Contains("data-coverage"));
        var bias = Lab04Plot(island, "bias");
        Tags(bias, "line").ShouldContain(tag => tag.Contains("data-variance"));
        Tags(bias, "line").ShouldContain(tag => tag.Contains("data-biased-target"));
        Tags(bias, "polyline").ShouldBeEmpty();

        // Replicates r / R and every theory value shown; the empirical readouts "—" with the reason.
        var parameters = Lab04Parameters.From(Lab04.Definition.Defaults()) with
        {
            Observations = Lab04AboveLevelObservations,
            Replicates = Lab04AboveLevelReplicates,
        };
        var theory = Lab04Theory.For(parameters);
        Lab04Replicates(island).ShouldBe(PlainText($"100 / {NumberFormat.Integer(Lab04AboveLevelReplicates)} replicates"));
        Lab04Readout(island, "theoreticalcoverage").ShouldBe("0.9500");
        Lab04Readout(island, "expectedwidth").ShouldBe(NumberFormat.Real(theory.ExpectedWidth));
        Lab04Readout(island, "variance").ShouldBe("1.000");
        Lab04Readout(island, "expectedbiasedvariance").ShouldBe("0.9900");
        foreach (var readout in new[] { "coverage", "meanwidth", "meanunbiasedvariance", "meanbiasedvariance" })
        {
            var value = Lab04Readout(island, readout);
            value.ShouldContain("—");
            value.ShouldContain(En.Lab.AboveLevelReason);
        }

        island.ShouldNotContain("data-readout-counts");

        // The summary is the above-level sentence (DEC-94) with the progress the readout shows.
        Lab04Summary(island).ShouldBe(Text(En.Lab04.AboveLevelSummary(
            100, Lab04AboveLevelReplicates, Lab04AboveLevelObservations, 0.95, Lab04Method.StudentT, theory.Coverage)));
        Lab04Summary(island).ShouldNotContain("cover μ");
    }

    [Fact]
    public async Task Get_EstimationAndConfidenceIntervals_CarriesNonceNoindexAndNoSetCookie()
    {
        using var client = CreateClient();

        var (response, html) = await GetEstimationAndConfidenceIntervals(client, "?n=5&conf=0.99&t=10");
        using var _ = response;

        BootScriptNonce(html).ShouldBe(NonceFromHeader(response));
        Regex.IsMatch(html, """<meta\s+name="robots"\s+content="noindex"\s*/?>""")
            .ShouldBeTrue("the robots noindex meta is not in the page");
        response.Headers.Contains("Set-Cookie").ShouldBeFalse();
        ShouldBePrivateAndNoCache(response);
    }

    // LAB04 at sigma 0.85: the stack's x axis [-3.4, 3.4] adds both ends beside its outer ticks,
    // which clear the added ends only above 48rem (spec Q-045, A5).
    private const string Lab04StageBandsQuery = "?sigma=0.85";

    [Fact]
    public async Task Get_Lab04_AxisLabelsCarryStageBands()
    {
        using var client = CreateClient();

        var (response, html) = await GetEstimationAndConfidenceIntervals(client, Lab04StageBandsQuery);
        using var _ = response;

        StageOnlyBandClass.IsMatch(Lab04IslandHtml(html)).ShouldBeTrue("no LAB04 tick label thins above 48rem");
    }

    // Lab04Stage rendered as the live island renders it once the stage module is loaded: with a
    // canvas id, so the canvas and its data attributes are in the HTML.
    private static async Task<string> RenderLab04StageWithCanvas()
    {
        var services = new ServiceCollection().AddLogging().BuildServiceProvider();
        await using var _ = services;
        await using var renderer = new HtmlRenderer(services, services.GetRequiredService<ILoggerFactory>());
        var model = Lab04ChartModel.NotComputed(Lab04Parameters.From(Lab04.Definition.Defaults()), 0, caption: false);
        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var output = await RenderInIsland<Lab04Stage>(renderer, new Dictionary<string, object?>
            {
                [nameof(Lab04Stage.Model)] = model,
                [nameof(Lab04Stage.CanvasId)] = "lab04-stage-canvas",
            });
            return output.ToHtmlString();
        });
    }
}
