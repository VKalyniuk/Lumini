using System.Globalization;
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

// The LAB05 page (spec Q-020, task 8): static SSR around a prerendered WebAssembly island, the
// test-statistic histogram over the power curve and the families of tests as inline SVG. The route
// is also covered by Get_EveryComponentRoute_SetsOnlyAllowListedCookies (QuantBffHostTests.cs).
// Sizes stay small (n <= 20, R <= 300) or the defaults; the above-level cases compute nothing.
public partial class QuantBffHostTests
{
    private const string HypothesisTestsPath = "/labs/hypothesis-tests";

    private const string Lab05LabTypeName = "Kmg.Lumini.Quant.Web.Labs.Lab05Lab";

    private async Task<(HttpResponseMessage Response, string Html)> GetHypothesisTests(HttpClient client, string query = "")
    {
        var response = await client.GetAsync(HypothesisTestsPath + query, Cancellation);
        var html = await response.Content.ReadAsStringAsync(Cancellation);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (response, html);
    }

    // The start marker of the Lab05Lab island.
    private static Match Lab05IslandStart(string html) =>
        ComponentMarker.Matches(html)
            .Where(match => JsonDocument.Parse(match.Groups["json"].Value).RootElement
                .TryGetProperty("typeName", out var typeName) && typeName.GetString() == Lab05LabTypeName)
            .ToList()
            .ShouldHaveSingleItem("the page holds not exactly one Lab05Lab island marker");

    private static JsonElement Lab05IslandMarker(string html) =>
        JsonDocument.Parse(Lab05IslandStart(html).Groups["json"].Value).RootElement;

    // The island's prerendered HTML, between its start marker and the end marker of its prerender id.
    private static string Lab05IslandHtml(string html)
    {
        var start = Lab05IslandStart(html);
        var prerenderId = Lab05IslandMarker(html).GetProperty("prerenderId").GetString();
        prerenderId.ShouldNotBeNullOrEmpty();
        var end = html.IndexOf($"<!--Blazor:{{\"prerenderId\":\"{prerenderId}\"}}-->", start.Index + start.Length, StringComparison.Ordinal);
        end.ShouldBeGreaterThan(start.Index, "the island's end marker is not in the page");
        return html[(start.Index + start.Length)..end];
    }

    // The full-form wrapper of a LAB05 chart (data-chart="tests", "power" or "families"): its text
    // and its plot, up to the next chart or the legend.
    private static string Lab05Chart(string island, string chart)
    {
        var start = Regex.Match(island, $"""<div\b[^>]*\bdata-chart="{chart}"[^>]*>""");
        start.Success.ShouldBeTrue($"the {chart} chart is not in the island");
        var next = island.IndexOf("data-chart=", start.Index + start.Length, StringComparison.Ordinal);
        var end = next < 0 ? island.IndexOf("<figcaption", start.Index, StringComparison.Ordinal) : next;
        end.ShouldBeGreaterThan(start.Index);
        return island[start.Index..end];
    }

    // The plot SVG of a LAB05 chart: the chart's 800 x 400 viewBox.
    private static string Lab05Plot(string island, string chart)
    {
        var plot = Regex.Match(Lab05Chart(island, chart), """<svg\b[^>]*\bviewBox="0 0 800 400"[^>]*>.*?</svg>""", RegexOptions.Singleline);
        plot.Success.ShouldBeTrue($"the {chart} chart's plot is not in the island");
        return plot.Value;
    }

    // The text of a readout's large value in the table (data-readout="rejectionrate" and so on),
    // up to the end of its cell or its second line.
    private static string Lab05Readout(string island, string readout)
    {
        var value = Regex.Match(
            island,
            $"""<span\b[^>]*\bdata-readout="{readout}"[^>]*>(?<content>.*?)</span>\s*(?=</td>|<span\b[^>]*\bdata-readout-(counts|decision))""",
            RegexOptions.Singleline);
        value.Success.ShouldBeTrue($"the readout '{readout}' is not in the island");
        return PlainText(value.Groups["content"].Value);
    }

    // The text of the Replicates readout, "r / R replicates".
    private static string Lab05Replicates(string island)
    {
        var value = Regex.Match(island, """<span\b[^>]*\bdata-readout="replicates"[^>]*>(?<content>.*?)</span>""", RegexOptions.Singleline);
        value.Success.ShouldBeTrue("the Replicates readout is not in the island");
        return PlainText(value.Groups["content"].Value);
    }

    // The summary sentence the charts are described by (A11Y-05).
    private static string Lab05Summary(string island)
    {
        var summary = Regex.Match(island, """<p\b[^>]*\bid="lab05-summary"[^>]*>(?<text>.*?)</p>""", RegexOptions.Singleline);
        summary.Success.ShouldBeTrue("the summary is not in the island");
        return Text(summary.Groups["text"].Value).Trim();
    }

    // The text of a span marked with a data attribute (data-family-caption, data-beyond-caption ...).
    private static string? Lab05Marked(string html, string attribute)
    {
        var match = Regex.Match(html, $"""<span\b[^>]*\b{attribute}(?=[\s>])[^>]*>(?<content>.*?)</span>""", RegexOptions.Singleline);
        return match.Success ? PlainText(match.Groups["content"].Value) : null;
    }

    // A numeric attribute of an opening tag.
    private static double Lab05Attribute(string tag, string attribute) =>
        double.Parse(Regex.Match(tag, $"\\b{attribute}=\"([^\"]*)\"").Groups[1].Value, CultureInfo.InvariantCulture);

    // A viewBox coordinate as the SVG writes it: two decimals at most, invariant.
    private static string Lab05F(double value) => Math.Round(value, 2).ToString("0.##", CultureInfo.InvariantCulture);

    [Fact]
    public async Task Get_HypothesisTests_RendersTitlePaperExplanationAndFormulasOnTheServer()
    {
        using var client = CreateClient();

        var (response, html) = await GetHypothesisTests(client);
        using var _ = response;
        var text = Text(html);

        text.ShouldContain("<title>Hypothesis tests - Quant</title>");
        Regex.IsMatch(text, """<meta\s+name="description"\s+content="Test a hypothesis about a mean on sample after sample, count how often a true hypothesis is rejected anyway, and see what the significance level, power and families of tests mean\."\s*/?>""")
            .ShouldBeTrue("the meta description is not in the page");
        Regex.IsMatch(html, @"<h1\b[^>]*>Hypothesis tests</h1>").ShouldBeTrue("the static h1 is not in the page");

        // Caveats are static, after the island.
        var island = Lab05IslandHtml(html);
        var after = Text(html[(html.IndexOf(island, StringComparison.Ordinal) + island.Length)..]);
        after.ShouldContain("Caveats");
        after.ShouldContain("Rates are long-run shares.");
        after.ShouldContain("Not rejecting H₀ does not show that it is true.");
        after.ShouldContain("Only complete families count.");
        after.ShouldContain("In practice you see the result of one test and do not know which kind it is.");

        // The paper section in the island's prerender (spec Q-049, B1, E1): the heading, every
        // paragraph of the essay, the citation line.
        ShouldRenderPaperSection(island, En.Lab05.Paper);

        // What you see, Theory and Try this are in the island's prerender, in reading order.
        var islandText = Text(island);
        islandText.ShouldContain("Each replicate draws n new observations from a normal population N(μ, σ²) and tests the hypothesis H₀: μ = μ₀");
        var whatYouSee = island.IndexOf("id=\"lab05-whatyousee-heading\"", StringComparison.Ordinal);
        var theory = island.IndexOf("id=\"lab05-theory-heading\"", StringComparison.Ordinal);
        var tryThis = island.IndexOf("id=\"lab05-trythis-heading\"", StringComparison.Ordinal);
        whatYouSee.ShouldBeGreaterThan(island.IndexOf("aria-label=\"Playback\"", StringComparison.Ordinal));
        theory.ShouldBeGreaterThan(whatYouSee);
        tryThis.ShouldBeGreaterThan(theory);
        islandText.ShouldContain("No effect, some rejections");
        islandText.ShouldContain("A stricter α costs power");

        // Theory: the lead, the formulas as MathML, then the paragraphs (power, LAB05-3, p-value, LAB05-2).
        islandText.ShouldContain("The two-sided test at level α rejects H₀ when |Z| > z₁₋α/₂, the critical value");
        islandText.ShouldContain("Cohen's benchmarks call an effect d = (μ − μ₀)/σ of 0.2 small");
        islandText.ShouldContain("One test and many tests.");
        islandText.ShouldContain("A p-value is not the probability that H₀ is true.");
        islandText.ShouldContain("Testing one growing sample again and again until it rejects - peeking - is a different procedure");
        Regex.Matches(island, """<math xmlns="http://www.w3.org/1998/Math/MathML" display="(block|inline)">""").Count
            .ShouldBe(En.Formulas.Lab05Theory.Count, "the formulas are not MathML in the server's HTML");
        En.Formulas.Lab05Theory.Count.ShouldBe(8);
        island.ShouldContain(En.Formulas.Lab05FamilyRateNull.Value);
        island.ShouldContain(En.Formulas.Lab05FamilyRateAtMu.Value);
    }

    [Fact]
    public async Task Get_HypothesisTests_PrerendersTheIslandAsWebAssemblyComponent()
    {
        using var client = CreateClient();

        var (response, html) = await GetHypothesisTests(client);
        using var _ = response;

        var marker = Lab05IslandMarker(html);
        marker.GetProperty("type").GetString().ShouldBe("webassembly");
        marker.GetProperty("assembly").GetString().ShouldBe("Kmg.Lumini.Quant.Web");
        marker.GetProperty("prerenderId").GetString().ShouldNotBeNullOrEmpty();
        var island = Lab05IslandHtml(html);
        island.ShouldContain("<svg");
        island.ShouldContain("data-lab-stage");

        // The h1 stays static, outside the island; the canvas is not rendered before the module loads.
        island.ShouldNotContain("<h1");
        island.ShouldNotContain("<canvas");
    }

    [Fact]
    public async Task Get_HypothesisTests_PrerendersControlsDisabled()
    {
        using var client = CreateClient();

        var (response, html) = await GetHypothesisTests(client);
        using var _ = response;
        var island = Lab05IslandHtml(html);

        var controls = Tags(island, "button").Concat(Tags(island, "input")).Concat(Tags(island, "select")).ToList();
        controls.Count.ShouldBeGreaterThan(20);
        controls.Where(tag => !Regex.IsMatch(tag, @"\sdisabled[\s=>/]")).ShouldBeEmpty("a control is not disabled");

        Regex.IsMatch(island, """<button\b[^>]*\baria-label="Share link"[^>]*>""").ShouldBeTrue("Share is not in the island");

        // Every parameter a slider with its static range, in definition order; n, α and R on their
        // ladders; no segmented control.
        Tags(island, "input").Where(tag => tag.Contains("type=\"range\"") && tag.Contains("data-lab-param="))
            .Select(tag => Regex.Match(tag, "data-lab-param=\"([^\"]*)\"").Groups[1].Value)
            .ShouldBe(["mu0", "mu", "sigma", "n", "alpha", "reps", "family"]);
        var mu0 = Tags(island, "input").Single(tag => tag.Contains("data-lab-param=\"mu0\""));
        mu0.ShouldContain("min=\"-5\"");
        mu0.ShouldContain("max=\"5\"");
        var observations = Tags(island, "input").Single(tag => tag.Contains("data-lab-param=\"n\""));
        observations.ShouldContain("min=\"0\"");
        observations.ShouldContain($"max=\"{Lab05Controls.ObservationsLadder.Count - 1}\"");
        Text(observations).ShouldContain("aria-valuetext=\"25\"");
        var alpha = Tags(island, "input").Single(tag => tag.Contains("data-lab-param=\"alpha\""));
        alpha.ShouldContain($"max=\"{Lab05Controls.AlphaLadder.Count - 1}\"");
        var replicates = Tags(island, "input").Single(tag => tag.Contains("data-lab-param=\"reps\""));
        replicates.ShouldContain($"max=\"{Lab05Controls.ReplicatesLadder.Count - 1}\"");
        Text(replicates).ShouldContain($"aria-valuetext=\"1{Nnbsp}000\"");
        var family = Tags(island, "input").Single(tag => tag.Contains("data-lab-param=\"family\""));
        family.ShouldContain("min=\"1\"");
        family.ShouldContain("max=\"100\"");
        Text(island).ShouldContain("Hypothesised mean");
        Text(island).ShouldContain("Family size");
        Tags(island, "button").Count(tag => tag.Contains("role=\"radio\"")).ShouldBe(0);

        // The α helper line under Significance level α, before Replicates.
        var helper = Regex.Match(island, """<p\b[^>]*\bdata-alpha-helper[^>]*>(?<text>[^<]*)</p>""");
        helper.Success.ShouldBeTrue("the α helper line is not in the island");
        Text(helper.Groups["text"].Value).ShouldBe("Reject H₀ when |Z| > 1.960");
        helper.Value.ShouldContain("text-text-muted");
        helper.Index.ShouldBeGreaterThan(island.IndexOf("data-lab-param=\"alpha\"", StringComparison.Ordinal));
        helper.Index.ShouldBeLessThan(island.IndexOf("data-lab-param=\"reps\"", StringComparison.Ordinal));

        // The four presets.
        Tags(island, "button").Count(tag => tag.Contains("data-preset=")).ShouldBe(4);
        Text(island).ShouldContain("Medium effect (d = 0.5)");

        Tags(island, "select").ShouldHaveSingleItem();
        Tags(island, "input").Count(tag => tag.Contains("aria-label=\"Progress\"")).ShouldBe(1);
    }

    [Fact]
    public async Task Get_HypothesisTests_WithQuery_PrerendersThatState()
    {
        using var client = CreateClient();

        const string Query = "mu0=0&mu=0.5&sigma=1&n=10&alpha=0.01&reps=100&t=50&family=10&s=00c0ffee";
        var (response, html) = await GetHypothesisTests(client, "?" + Query);
        using var _ = response;
        var island = Lab05IslandHtml(html);
        var text = Text(island);

        Tags(island, "input").Single(tag => tag.Contains("id=\"lab05-mu-field\"")).ShouldContain("value=\"0.5\"");
        Tags(island, "input").Single(tag => tag.Contains("id=\"lab05-alpha-field\"")).ShouldContain("value=\"0.01\"");
        text.ShouldContain("00c0ffee");

        // 50 of 100 replicates, and the scrubber there.
        Lab05Replicates(island).ShouldBe("50 / 100 replicates");
        var scrubber = Tags(island, "input").Single(tag => tag.Contains("aria-label=\"Progress\""));
        scrubber.ShouldContain("max=\"100\"");
        scrubber.ShouldContain("value=\"50\"");

        // μ ≠ μ₀: the names off H₀, each value the session's own; the α helper at α = 0.01.
        var session = Lab05Session.Open(En, Query);
        var shown = session.Shown.ShouldNotBeNull();
        var snapshot = shown.Snapshot;
        var theory = snapshot.Theory;
        text.ShouldContain("Empirical power");
        text.ShouldContain("Families with at least one rejection");
        text.ShouldContain("1 − (1 − power)ᵐ");
        text.ShouldNotContain("False rejection rate", Case.Sensitive);
        Lab05Readout(island, "expectedrejectionrate").ShouldBe(NumberFormat.Real(theory.Power));
        Lab05Readout(island, "expectedfamilyrate").ShouldBe(NumberFormat.Real(theory.ExpectedFamilyRate));
        Lab05Readout(island, "rejectionrate").ShouldEndWith(NumberFormat.Real(snapshot.RejectionRate.Value));
        Lab05Readout(island, "familyrate").ShouldEndWith(NumberFormat.Real(snapshot.FamilyRate.Value));
        Text(Regex.Match(island, """<p\b[^>]*\bdata-alpha-helper[^>]*>(?<text>[^<]*)</p>""").Groups["text"].Value)
            .ShouldBe(En.Lab05.AlphaHelper(theory.CriticalValue));

        // The true curve is drawn with its label; the summary names Δ.
        Tags(Lab05Plot(island, "tests"), "polyline").ShouldContain(tag => tag.Contains("data-true-curve"));
        Lab05Marked(Lab05Chart(island, "tests"), "data-curve-label=\"true\"").ShouldBe("true μ");
        Lab05Summary(island).ShouldBe(Text(En.Lab05.ChartSummary(
            50, shown.Parameters, theory, snapshot.Rejections, snapshot.CompleteBlocks, snapshot.FamilyRejections)));
        island.ShouldNotContain("data-notice=", Case.Sensitive, "a clean link shows a notice");
        Regex.IsMatch(island, """<div\b[^>]*\brole="status"[^>]*\baria-atomic="false"[^>]*\[grid-area:notices\][^>]*\bmt-0\b[^>]*>\s*</div>""")
            .ShouldBeTrue("the empty notices live region is not rendered");
    }

    [Fact]
    public async Task Get_HypothesisTests_InvalidQuery_PrerendersTheNotice()
    {
        using var client = CreateClient();

        var (response, html) = await GetHypothesisTests(client, "?alpha=2&family=0&s=xyz");
        using var _ = response;
        var island = Lab05IslandHtml(html);

        var notice = Regex.Match(island, """<div\b[^>]*\bdata-notice="rejected"[^>]*>(?<content>.*?)</button>""", RegexOptions.Singleline);
        notice.Success.ShouldBeTrue("the rejected notice is not in the prerender");
        Text(notice.Groups["content"].Value)
            .ShouldContain("Some settings in this link were not valid, so their default values are used: Significance level α, Family size m, Seed.");
        notice.Groups["content"].Value.ShouldContain("aria-label=\"Dismiss notice\"");

        // The defaults are used.
        Text(island).ShouldContain("3f9a01c2");
        Tags(island, "input").Single(tag => tag.Contains("id=\"lab05-alpha-field\"")).ShouldContain("value=\"0.05\"");
        Tags(island, "input").Single(tag => tag.Contains("id=\"lab05-family-field\"")).ShouldContain("value=\"20\"");
    }

    [Fact]
    public async Task Get_HypothesisTests_OverTheProductLimit_PrerendersRepsNotice()
    {
        using var client = CreateClient();

        // n × R = 500 × 10 000 = 5 M, over the product limit: R is rejected and its default kept
        // (DEC-59, R5). 500 × 1 000 is above the work level, so nothing is computed.
        var (response, html) = await GetHypothesisTests(client, "?n=500&reps=10000");
        using var _ = response;
        var island = Lab05IslandHtml(html);

        var notice = Regex.Match(island, """<div\b[^>]*\bdata-notice="rejected"[^>]*>(?<content>.*?)</button>""", RegexOptions.Singleline);
        notice.Success.ShouldBeTrue("the rejected notice is not in the prerender");
        Text(notice.Groups["content"].Value)
            .ShouldContain("Some settings in this link were not valid, so their default values are used: Replicates R.");

        Text(Tags(island, "input").Single(tag => tag.Contains("data-lab-param=\"n\""))).ShouldContain("aria-valuetext=\"500\"");
        Text(Tags(island, "input").Single(tag => tag.Contains("data-lab-param=\"reps\""))).ShouldContain($"aria-valuetext=\"1{Nnbsp}000\"");
    }

    [Fact]
    public async Task Get_HypothesisTests_HasNoscriptNotice()
    {
        using var client = CreateClient();

        var (response, html) = await GetHypothesisTests(client);
        using var _ = response;

        var noscript = Regex.Match(html, @"<noscript\b[^>]*>(?<content>.*?)</noscript>", RegexOptions.Singleline);
        noscript.Success.ShouldBeTrue("the page has no <noscript>");
        Text(noscript.Groups["content"].Value)
            .ShouldContain("The interactive lab needs JavaScript. Without it you see this view as a still picture.");
        Lab05IslandHtml(html).ShouldNotContain("<noscript");
    }

    [Fact]
    public async Task Get_HypothesisTests_PrerendersHistogramPowerAndFamilies()
    {
        using var client = CreateClient();

        // H₀ true (the defaults' μ = μ₀), 200 tests of n = 10 in 10 complete families of 20.
        const string Query = "n=10&reps=200&t=200";
        var (response, html) = await GetHypothesisTests(client, "?" + Query);
        using var _ = response;
        var island = Lab05IslandHtml(html);
        var text = Text(island);

        // The three charts in reading order, the small pair under the histogram, side by side from md:.
        island.ShouldContain("flex flex-col gap-6 md:grid md:grid-cols-2");
        island.IndexOf("data-chart=\"tests\"", StringComparison.Ordinal)
            .ShouldBeLessThan(island.IndexOf("data-chart=\"power\"", StringComparison.Ordinal));
        island.IndexOf("data-chart=\"power\"", StringComparison.Ordinal)
            .ShouldBeLessThan(island.IndexOf("data-chart=\"families\"", StringComparison.Ordinal));
        Regex.IsMatch(html, @"<style\b").ShouldBeFalse("the page holds a <style> element");

        // The histogram: bars, the dashed H₀ curve labelled "H₀ (true)", no true curve under H₀; no
        // text in a plot (DEC-40); the latest-test triangle under it.
        var tests = Lab05Plot(island, "tests");
        Tags(tests, "rect").Count(tag => tag.Contains("data-bar")).ShouldBeGreaterThan(0);
        Tags(tests, "polyline").Single(tag => tag.Contains("data-null-curve")).ShouldContain("stroke-dasharray=\"8 5\"");
        Tags(tests, "polyline").ShouldNotContain(tag => tag.Contains("data-true-curve"));
        Tags(tests, "text").ShouldBeEmpty();
        var testsChart = Lab05Chart(island, "tests");
        Lab05Marked(testsChart, "data-curve-label=\"null\"").ShouldBe("H₀ (true)");
        testsChart.ShouldNotContain("data-curve-label=\"true\"");
        var session = Lab05Session.Open(En, Query);
        var shown = session.Shown.ShouldNotBeNull();
        var snapshot = shown.Snapshot;
        var latest = session.Computation.Test(snapshot.Prefix - 1);
        Tags(testsChart, "svg").Single(tag => tag.Contains("data-latest")).ShouldContain($"data-rejected=\"{(latest.Rejected ? 1 : 0)}\"");
        Lab05Marked(testsChart, "data-counter=\"below\"").ShouldNotBeNull().ShouldStartWith("◂ ");
        Lab05Marked(testsChart, "data-counter=\"above\"").ShouldNotBeNull().ShouldEndWith(" ▸");
        island.ShouldNotContain("data-caption=");

        // Each chart's titles and headings are HTML around its plot, with its accessible name.
        var testsText = Text(testsChart);
        testsText.ShouldContain(">Test statistic Z<");
        testsText.ShouldContain(">Density<");
        testsText.ShouldContain("aria-label=\"Histogram of the test statistics Z with the null and true distributions and the rejection regions\"");
        testsChart.ShouldContain("aria-describedby=\"lab05-summary\"");

        // The power curve: the dashed curve, the α line labelled "α", the ring and the empirical dot.
        var power = Lab05Plot(island, "power");
        Tags(power, "polyline").Single(tag => tag.Contains("data-power-curve")).ShouldContain("stroke-dasharray=\"8 5\"");
        Tags(power, "line").ShouldContain(tag => tag.Contains("data-alpha"));
        var powerChart = Lab05Chart(island, "power");
        Tags(powerChart, "svg").ShouldContain(tag => tag.Contains("data-ring"));
        Tags(powerChart, "svg").ShouldContain(tag => tag.Contains("data-dot"));
        Lab05Marked(powerChart, "data-end-label=\"alpha\"").ShouldBe("α");
        var powerText = Text(powerChart);
        powerText.ShouldContain(">Power curve<");
        powerText.ShouldContain(">True mean μ<");
        powerText.ShouldContain(">P(reject)<");

        // Families: 10 complete tiles, no dashed one, "10 families"; the share bar.
        var families = Lab05Plot(island, "families");
        Tags(families, "rect").Count(tag => tag.Contains("data-tile ")).ShouldBe(10);
        families.ShouldNotContain("data-tile-trailing");
        Lab05Marked(Lab05Chart(island, "families"), "data-family-caption").ShouldBe("10 families");
        Text(Lab05Chart(island, "families")).ShouldContain(">Families of tests<");
        Text(Lab05Chart(island, "families")).ShouldContain(">Share of families<");

        // The legend after all three charts, in three groups.
        island.IndexOf("<figcaption", StringComparison.Ordinal)
            .ShouldBeGreaterThan(island.IndexOf("data-chart=\"families\"", StringComparison.Ordinal));
        Regex.Matches(island, """data-legend-group="(?<group>[^"]*)""").Select(match => match.Groups["group"].Value)
            .ShouldBe(["tests", "power", "families"]);
        text.ShouldContain("Part of a bar beyond a critical value (rose)");
        text.ShouldContain("Empirical rejection rate at the current μ (filled dot)");
        text.ShouldContain("Incomplete family, not counted (dashed outline)");

        // The readouts under H₀: the false rejection rate against α, the families against
        // 1 − (1 − α)ᵐ, each with its second line; the latest p-value with its decision (R3).
        text.ShouldContain("False rejection rate");
        text.ShouldContain("Families with a false rejection");
        Lab05Readout(island, "expectedrejectionrate").ShouldBe("0.05000");
        Lab05Readout(island, "rejectionrate").ShouldEndWith(NumberFormat.Real(snapshot.RejectionRate.Value));
        Lab05Readout(island, "latestpvalue").ShouldEndWith(En.Lab05.PValue(snapshot.LatestPValue.Value));
        PlainText(Regex.Match(island, """<span\b[^>]*\bdata-readout-counts="rejections"[^>]*>(?<content>.*?)</span>\s*</td>""", RegexOptions.Singleline).Groups["content"].Value)
            .ShouldEndWith($"{snapshot.Rejections} / 200 rejected");
        PlainText(Regex.Match(island, """<span\b[^>]*\bdata-readout-counts="families"[^>]*>(?<content>.*?)</span>\s*</td>""", RegexOptions.Singleline).Groups["content"].Value)
            .ShouldEndWith($"{snapshot.FamilyRejections} / 10 families");
        PlainText(Regex.Match(island, """<span\b[^>]*\bdata-readout-decision[^>]*>(?<content>.*?)</span>\s*</td>""", RegexOptions.Singleline).Groups["content"].Value)
            .ShouldEndWith(latest.Rejected ? "Rejected" : "Not rejected");
        Lab05Summary(island).ShouldBe(Text(En.Lab05.ChartSummary(
            200, shown.Parameters, snapshot.Theory, snapshot.Rejections, snapshot.CompleteBlocks, snapshot.FamilyRejections)));

        // The phone strip: Replicates, then the rate pair and the families pair.
        text.ShouldContain("False rejections | α");
        text.IndexOf("False rejections | α", StringComparison.Ordinal).ShouldBeLessThan(text.IndexOf("Families | theory", StringComparison.Ordinal));

        // The canvas the island renders once the module is loaded carries every word the module
        // draws (Canvas words): rendered here with a canvas id, as the live island does.
        var canvas = Regex.Match(await RenderLab05StageWithCanvas(), """<canvas\b[^>]*>""");
        canvas.Success.ShouldBeTrue("the stage renders no canvas with a canvas id");
        var attributes = Regex.Matches(Text(canvas.Value), """\b(?<name>data-[a-z-]+)="(?<value>[^"]*)""")
            .ToDictionary(match => match.Groups["name"].Value, match => match.Groups["value"].Value, StringComparer.Ordinal);
        attributes.ShouldBe(new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["data-axis-x"] = "Test statistic Z",
            ["data-axis-y"] = "Density",
            ["data-power-axis-x"] = "True mean μ",
            ["data-power-axis-y"] = "P(reject)",
            ["data-share-label"] = "Share of families",
            ["data-power-heading"] = "Power curve",
            ["data-families-heading"] = "Families of tests",
            ["data-label-null"] = "H₀",
            ["data-label-null-true"] = "H₀ (true)",
            ["data-label-true"] = "true μ",
            ["data-label-true-beyond"] = "true: Δ = {0}",
            ["data-label-reject"] = "Reject H₀",
            ["data-label-alpha"] = "α",
            ["data-label-power"] = "power",
            ["data-beyond"] = "{0} tests beyond the axis",
            ["data-beyond-one"] = "1 test beyond the axis",
            ["data-counter-below"] = "◂ {0} below",
            ["data-counter-above"] = "above {0} ▸",
            ["data-families-last"] = "Last {0} of {1} families",
            ["data-families-all"] = "{0} families",
            ["data-families-none-possible"] = "No complete family: R = {0} replicates are fewer than the family size m = {1}.",
            ["data-families-none-yet"] = "No complete family yet: the first completes at replicate {0}.",
            ["data-caption"] = AboveLevelCaption,
            ["data-tag-preview-wide"] = En.Lab05.PreviewTagWide,
            ["data-tag-preview-narrow"] = En.Lab.PreviewTagNarrow,
            ["data-tag-updating"] = En.Lab.UpdatingTag,
        }, ignoreOrder: true);
        canvas.Value.ShouldContain("aria-label=\"Test statistics, the power curve and families of tests\"");
        canvas.Value.ShouldContain("aria-describedby=\"lab05-summary\"");
    }

    [Fact]
    public async Task Get_HypothesisTests_PrerendersRejectionRegionsAndCriticalLines()
    {
        using var client = CreateClient();

        var (response, html) = await GetHypothesisTests(client);
        using var _ = response;
        var island = Lab05IslandHtml(html);
        var tests = Lab05Plot(island, "tests");

        // At the defaults the axis is [-4, 4] and c = z(0.975) ≈ 1.960: the critical lines at ±c, 1px
        // negative, and the two shaded regions under the H₀ density beyond them.
        var defaults = Lab05Parameters.From(Lab05.Definition.Defaults());
        var axes = Lab05ChartModel.AxesFor(defaults);
        axes.ZMin.ShouldBe(-4);
        axes.ZMax.ShouldBe(4);
        var c = Lab05Theory.For(defaults).CriticalValue;
        double ViewX(double z) => (z - axes.ZMin) / (axes.ZMax - axes.ZMin) * 800;
        var lower = Tags(tests, "line").Single(tag => tag.Contains("data-critical=\"lower\""));
        var upper = Tags(tests, "line").Single(tag => tag.Contains("data-critical=\"upper\""));
        lower.ShouldContain($"x1=\"{Lab05F(ViewX(-c))}\"");
        upper.ShouldContain($"x1=\"{Lab05F(ViewX(c))}\"");
        lower.ShouldContain("stroke-negative");
        lower.ShouldContain("stroke-width=\"1\"");

        var regions = Tags(tests, "polygon").Where(tag => tag.Contains("data-region")).ToList();
        regions.Count.ShouldBe(2);
        regions.ShouldAllBe(tag => tag.Contains("fill-negative"));
        var lowerRegion = Regex.Match(regions.Single(tag => tag.Contains("data-region=\"lower\"")), "points=\"([^\"]*)\"").Groups[1].Value
            .Split(' ').Select(point => double.Parse(point.Split(',')[0], CultureInfo.InvariantCulture)).ToList();
        lowerRegion.Min().ShouldBe(0);
        lowerRegion.Max().ShouldBe(Math.Round(ViewX(-c), 2));
        var upperRegion = Regex.Match(regions.Single(tag => tag.Contains("data-region=\"upper\"")), "points=\"([^\"]*)\"").Groups[1].Value
            .Split(' ').Select(point => double.Parse(point.Split(',')[0], CultureInfo.InvariantCulture)).ToList();
        upperRegion.Min().ShouldBe(Math.Round(ViewX(c), 2));
        upperRegion.Max().ShouldBe(800);

        // "Reject H₀" above each region in the caption row; no tests, so no beyond caption.
        var captions = Regex.Match(Lab05Chart(island, "tests"), """<div\b[^>]*\bdata-tests-captions[^>]*>.*?</div>""", RegexOptions.Singleline).Value;
        Regex.Matches(captions, """data-reject-label="(?<side>[^"]*)""").Select(match => match.Groups["side"].Value).ShouldBe(["lower", "upper"]);
        Lab05Marked(captions, "data-reject-label=\"lower\"").ShouldBe("Reject H₀");
        captions.ShouldNotContain("data-beyond-caption");
    }

    [Fact]
    public async Task Get_HypothesisTests_PrerendersRejectedBarPartsBeyondTheCriticalValue()
    {
        using var client = CreateClient();

        // α = 0.5: c ≈ 0.674 lies inside the W bin [0.6, 0.8] (Δ = 0 under H₀), so that bar is split.
        const string Query = "n=10&alpha=0.5&reps=300&t=300";
        var (response, html) = await GetHypothesisTests(client, "?" + Query);
        using var _ = response;
        var island = Lab05IslandHtml(html);

        var c = Lab05Session.Open(En, Query).Theory.CriticalValue;
        var lowerX = Math.Round((-c + 4) / 8 * 800, 2);
        var upperX = Math.Round((c + 4) / 8 * 800, 2);
        var parts = Tags(Lab05Plot(island, "tests"), "rect").Where(tag => tag.Contains("data-bar")).ToList();
        var rejected = parts.Where(tag => tag.Contains("data-rejected=\"1\"")).ToList();
        var kept = parts.Where(tag => tag.Contains("data-rejected=\"0\"")).ToList();
        rejected.ShouldNotBeEmpty();
        kept.ShouldNotBeEmpty();
        rejected.ShouldAllBe(tag => tag.Contains("fill-negative"));
        kept.ShouldAllBe(tag => tag.Contains("fill-empirical"));

        // Every rejected part lies beyond a critical line, every kept part between them (drawing
        // only; the counts come from each test's decision).
        foreach (var tag in rejected)
        {
            var x = Lab05Attribute(tag, "x");
            var right = x + Lab05Attribute(tag, "width");
            (right <= lowerX + 0.02 || x >= upperX - 0.02).ShouldBeTrue($"a rejected part [{x}, {right}] lies between the critical lines");
        }

        foreach (var tag in kept)
        {
            var x = Lab05Attribute(tag, "x");
            var right = x + Lab05Attribute(tag, "width");
            (x >= lowerX - 0.02 && right <= upperX + 0.02).ShouldBeTrue($"a kept part [{x}, {right}] lies beyond a critical line");
        }

        // The bar across +c is split at the line: a kept part ends there and a rejected one starts there.
        kept.ShouldContain(tag => Math.Abs(Lab05Attribute(tag, "x") + Lab05Attribute(tag, "width") - upperX) <= 0.02);
        rejected.ShouldContain(tag => Math.Abs(Lab05Attribute(tag, "x") - upperX) <= 0.02);
    }

    [Fact]
    public async Task Get_HypothesisTests_PrerendersBeyondAxisCaption()
    {
        using var client = CreateClient();

        // Δ = √25 · (5 − 0)/1 = 25 > 8: the axis is [-4, 12] and every test lies beyond it, above.
        var (response, html) = await GetHypothesisTests(client, "?mu=5&n=25&reps=100&t=100");
        using var _ = response;
        var island = Lab05IslandHtml(html);
        var chart = Lab05Chart(island, "tests");

        Lab05Marked(chart, "data-beyond-caption").ShouldBe("100 tests beyond the axis");
        Lab05Marked(chart, "data-counter=\"above\"").ShouldBe("above 100 ▸");
        Lab05Marked(chart, "data-counter=\"below\"").ShouldBe("◂ 0 below");
        Tags(Lab05Plot(island, "tests"), "rect").ShouldNotContain(tag => tag.Contains("data-bar"), "a bar wholly outside the axis is drawn");

        // The region labels give way to the caption on a narrow container; the true label sits at
        // the right edge with an outward chevron and names Δ (spec Q-045, L5a(b)); the latest
        // test's triangle at the edge too.
        Tags(chart, "span").Where(tag => tag.Contains("data-reject-label")).ShouldAllBe(tag => tag.Contains("hidden @min-[32rem]:inline"));
        var trueLabel = Regex.Match(chart, """<span\b[^>]*\bdata-curve-label="true"[^>]*>(?<content>.*?)</span>""", RegexOptions.Singleline);
        trueLabel.Success.ShouldBeTrue("the true μ label is not drawn");
        trueLabel.Value.ShouldContain("right:0.25rem");
        trueLabel.Groups["content"].Value.ShouldContain("data-chevron");
        PlainText(trueLabel.Groups["content"].Value).ShouldBe("true: Δ = 25.00");
        Lab05Summary(island).ShouldContain("the true distribution lies beyond the axis at Δ = 25.00");
        var latest = Tags(chart, "svg").Single(tag => tag.Contains("data-latest"));
        latest.ShouldContain("left:100%");
        chart.ShouldContain("data-latest-chevron");

        // The rejection rate counts every test, the ones beyond the axis included.
        var snapshot = Lab05Session.Open(En, "mu=5&n=25&reps=100&t=100").Shown.ShouldNotBeNull().Snapshot;
        snapshot.Rejections.ShouldBe(100);
        Lab05Readout(island, "rejectionrate").ShouldEndWith("1.000");
    }

    [Fact]
    public async Task Get_HypothesisTests_PrerendersTileGridAndShareBar()
    {
        using var client = CreateClient();

        // m = 2 and 250 tests: 125 complete families, none in progress - the last 100 shown.
        const string Query = "n=5&reps=300&t=250&family=2";
        var (response, html) = await GetHypothesisTests(client, "?" + Query);
        using var _ = response;
        var island = Lab05IslandHtml(html);

        var session = Lab05Session.Open(En, Query);
        var snapshot = session.Shown.ShouldNotBeNull().Snapshot;
        snapshot.CompleteBlocks.ShouldBe(125);
        var families = Lab05Plot(island, "families");
        var tiles = Tags(families, "rect").Where(tag => tag.Contains("data-tile ")).ToList();
        tiles.Select(tag => tag.Contains("data-rejected=\"1\""))
            .ShouldBe(Enumerable.Range(25, 100).Select(session.Computation.FamilyHasRejection), "the tiles are not the last 100 families, oldest first");
        tiles.Where(tag => tag.Contains("data-rejected=\"1\"")).ShouldAllBe(tag => tag.Contains("fill-negative"));
        tiles.Where(tag => tag.Contains("data-rejected=\"0\"")).ShouldAllBe(tag => tag.Contains("stroke-control-boundary"));
        families.ShouldNotContain("data-tile-trailing");
        Lab05Marked(Lab05Chart(island, "families"), "data-family-caption").ShouldBe("Last 100 of 125 families");

        // Reading order: ten tiles to a row, the first at the top left.
        Lab05Attribute(tiles[0], "x").ShouldBe(Lab05Attribute(tiles[10], "x"));
        Lab05Attribute(tiles[1], "x").ShouldBeGreaterThan(Lab05Attribute(tiles[0], "x"));
        Lab05Attribute(tiles[10], "y").ShouldBeGreaterThan(Lab05Attribute(tiles[9], "y"));

        // The share bar: the fill to the family share, the dashed theory tick at 1 − (1 − α)ᵐ and the
        // thin rate tick at α, labelled "α".
        var theory = snapshot.Theory;
        Tags(families, "rect").Single(tag => tag.Contains("data-share-fill")).ShouldContain($"width=\"{Lab05F(snapshot.FamilyRate.Value * 800)}\"");
        var theoryTick = Tags(families, "line").Single(tag => tag.Contains("data-share-theory"));
        theoryTick.ShouldContain($"x1=\"{Lab05F(theory.ExpectedFamilyRate * 800)}\"");
        theoryTick.ShouldContain("stroke-dasharray=");
        Tags(families, "line").Single(tag => tag.Contains("data-share-rate")).ShouldContain($"x1=\"{Lab05F(theory.ExpectedRejectionRate * 800)}\"");
        Lab05Marked(Lab05Chart(island, "families"), "data-rate-label").ShouldBe("α");

        // One more test opens a family: the dashed tile takes the last slot after the newest 99.
        var (trailingResponse, trailingHtml) = await GetHypothesisTests(client, "?n=5&reps=300&t=251&family=2");
        using var __ = trailingResponse;
        var trailingIsland = Lab05IslandHtml(trailingHtml);
        var trailingFamilies = Lab05Plot(trailingIsland, "families");
        Tags(trailingFamilies, "rect").Count(tag => tag.Contains("data-tile ")).ShouldBe(99);
        Tags(trailingFamilies, "rect").Single(tag => tag.Contains("data-tile-trailing")).ShouldContain("stroke-dasharray=");
        Lab05Marked(Lab05Chart(trailingIsland, "families"), "data-family-caption").ShouldBe("Last 99 of 125 families");
    }

    [Fact]
    public async Task Get_HypothesisTests_RepsBelowFamilySize_PrerendersNoFamilyCaption()
    {
        using var client = CreateClient();

        // R = 10 < m = 20: no family can complete; 5 tests form the dashed family in progress.
        var (response, html) = await GetHypothesisTests(client, "?reps=10&t=5");
        using var _ = response;
        var island = Lab05IslandHtml(html);

        Lab05Marked(Lab05Chart(island, "families"), "data-family-caption")
            .ShouldBe("No complete family: R = 10 replicates are fewer than the family size m = 20.");
        var families = Lab05Plot(island, "families");
        families.ShouldNotContain("data-tile ");
        families.ShouldContain("data-tile-trailing");
        families.ShouldNotContain("data-share-fill");
        families.ShouldContain("data-share-theory");

        var value = Lab05Readout(island, "familyrate");
        value.ShouldContain("—");
        value.ShouldContain("Needs at least 20 replicates for one family.");
        island.ShouldNotContain("data-readout-counts=\"families\"");
    }

    // A LAB05 caption row (data-families-captions or data-power-captions): its opening tag and its content.
    private static (string Tag, string Content) Lab05CaptionRow(string chart, string attribute)
    {
        var row = Regex.Match(chart, $"""(?<tag><div\b[^>]*\b{attribute}(?=[\s>])[^>]*>)(?<content>.*?)</div>""", RegexOptions.Singleline);
        row.Success.ShouldBeTrue($"the {attribute} row is not in the chart");
        return (row.Groups["tag"].Value, row.Groups["content"].Value);
    }

    // The sizer spans of a caption row: each opening tag and its text.
    private static IReadOnlyList<(string Tag, string Text)> Lab05Sizers(string content) =>
        Regex.Matches(content, """(?<tag><span\b[^>]*\bdata-family-sizer(?=[\s>])[^>]*>)(?<text>.*?)</span>""", RegexOptions.Singleline)
            .Select(match => (match.Groups["tag"].Value, PlainText(match.Groups["text"].Value)))
            .ToList();

    [Fact]
    public async Task Get_HypothesisTests_FamiliesCaptionWrapsWithSizers()
    {
        using var client = CreateClient();

        // R = 300, m = 2: K = 150 complete families at the end, 100 tiles - the three reachable
        // notes at those final values, whatever the current progress.
        var (response, html) = await GetHypothesisTests(client, "?n=5&reps=300&t=10&family=2");
        using var _ = response;
        var island = Lab05IslandHtml(html);
        string[] reachable =
        [
            PlainText(En.Lab05.NoFamilyYet(2)),
            PlainText(En.Lab05.AllFamilies(150)),
            PlainText(En.Lab05.LastFamilies(100, 150)),
        ];

        // The families row: one grid cell, no fixed height, the caption in flow (it wraps) over
        // the invisible, aria-hidden sizers in the same cell.
        var (familiesTag, familiesContent) = Lab05CaptionRow(Lab05Chart(island, "families"), "data-families-captions");
        familiesTag.ShouldContain("grid");
        Regex.IsMatch(familiesTag, """[\s"]h-5[\s"]""").ShouldBeFalse("the families row still has a fixed height");
        familiesTag.ShouldNotContain("relative");
        var caption = Regex.Match(familiesContent, """<span\b[^>]*\bdata-family-caption(?=[\s>])[^>]*>""").Value;
        caption.ShouldContain("col-start-1 row-start-1");
        caption.ShouldNotContain("absolute");
        caption.ShouldNotContain("whitespace-nowrap");
        Lab05Marked(familiesContent, "data-family-caption").ShouldBe(PlainText(En.Lab05.AllFamilies(5)));
        var familiesSizers = Lab05Sizers(familiesContent);
        familiesSizers.Select(sizer => sizer.Text).ShouldBe(reachable);
        familiesSizers.ShouldAllBe(sizer => sizer.Tag.Contains("invisible") && sizer.Tag.Contains("aria-hidden=\"true\"")
            && sizer.Tag.Contains("col-start-1 row-start-1") && !sizer.Tag.Contains("whitespace-nowrap"));

        // The power row carries the same sizers, shown (invisibly) only from 768 px, at the families
        // plot's width: the whole row less one title line and two column gaps.
        var (powerTag, powerContent) = Lab05CaptionRow(Lab05Chart(island, "power"), "data-power-captions");
        powerTag.ShouldContain("aria-hidden=\"true\"");
        powerTag.ShouldContain("md:col-span-3 md:col-start-1 md:pl-(--quant-sizer-inset)");
        powerTag.ShouldContain("style=\"--quant-sizer-inset:2.225rem\"");
        Regex.IsMatch(powerTag, """[\s"]h-5[\s"]""").ShouldBeFalse("the power row still has a fixed height");
        var powerSizers = Lab05Sizers(powerContent);
        powerSizers.Select(sizer => sizer.Text).ShouldBe(reachable);
        powerSizers.ShouldAllBe(sizer => sizer.Tag.Contains("invisible") && sizer.Tag.Contains("hidden md:block"));

        // R < m: "none possible" is the only reachable note.
        var (fewResponse, fewHtml) = await GetHypothesisTests(client, "?reps=10&t=5");
        using var __ = fewResponse;
        var fewIsland = Lab05IslandHtml(fewHtml);
        Lab05Sizers(Lab05CaptionRow(Lab05Chart(fewIsland, "families"), "data-families-captions").Content)
            .Select(sizer => sizer.Text)
            .ShouldBe([PlainText(En.Lab05.NoFamilyPossible(10, 20))]);
        Lab05Sizers(Lab05CaptionRow(Lab05Chart(fewIsland, "power"), "data-power-captions").Content)
            .Select(sizer => sizer.Text)
            .ShouldBe([PlainText(En.Lab05.NoFamilyPossible(10, 20))]);
    }

    [Fact]
    public async Task Get_HypothesisTests_ShareTrackUsesControlBoundary()
    {
        using var client = CreateClient();

        var (response, html) = await GetHypothesisTests(client, "?n=5&reps=300&t=250&family=2");
        using var _ = response;
        var island = Lab05IslandHtml(html);
        var families = Lab05Plot(island, "families");

        // The [0, 1] track: a 1px control-boundary outline, not the decorative border (DEC-189).
        var track = Tags(families, "rect").Single(tag => tag.Contains("data-share-track"));
        track.ShouldContain("stroke-control-boundary");
        track.ShouldNotContain("stroke-border");
        track.ShouldContain("stroke-width=\"1\"");

        // The fill: the empirical role at 0.55 with a 1px full empirical edge.
        var fill = Tags(families, "rect").Single(tag => tag.Contains("data-share-fill"));
        fill.ShouldContain("fill-empirical/55");
        fill.ShouldContain("stroke-empirical");
        fill.ShouldContain("stroke-width=\"1\"");
        fill.ShouldNotContain("stroke=\"none\"");

        // The legend swatch matches: a control-boundary track holding an edged empirical fill.
        var swatch = Regex.Match(island, """<span\b[^>]*\bdata-legend="share-bar"[^>]*>.*?</span>\s*<span class="normal-case">""", RegexOptions.Singleline);
        swatch.Success.ShouldBeTrue("the share bar's legend entry is not in the island");
        var spans = Tags(swatch.Value, "span");
        spans.ShouldContain(tag => tag.Contains("border-control-boundary"));
        spans.ShouldContain(tag => tag.Contains("border-empirical") && tag.Contains("bg-empirical/55"));
        spans.ShouldNotContain(tag => tag.Contains("border-border"));
    }

    [Fact]
    public async Task Get_HypothesisTests_DefaultQuery_HasNoWorkWarning()
    {
        using var client = CreateClient();

        var (response, html) = await GetHypothesisTests(client);
        using var _ = response;
        var island = Lab05IslandHtml(html);

        island.ShouldNotContain("data-work-warning");
        Text(island).ShouldNotContain("n × R =");
        island.ShouldNotContain("data-caption");
    }

    // n = 100 with R just above Lab05.WorkWarningLevel, built from the level, never a literal (spec
    // Q-020, Domain): nothing is computed in advance (DEC-54).
    private const int Lab05AboveLevelObservations = 100;

    private static int Lab05AboveLevelReplicates => (Lab05.WorkWarningLevel / Lab05AboveLevelObservations) + 1;

    private static string Lab05AboveLevelQuery => $"?n={Lab05AboveLevelObservations}&reps={Lab05AboveLevelReplicates}";

    [Fact]
    public async Task Get_HypothesisTests_AboveWarningLevel_PrerendersWorkWarning()
    {
        using var client = CreateClient();

        var (response, html) = await GetHypothesisTests(client, Lab05AboveLevelQuery);
        using var _ = response;
        var island = Lab05IslandHtml(html);

        // Under the Replicates control, muted, not announced (DEC-49).
        var total = (long)Lab05AboveLevelObservations * Lab05AboveLevelReplicates;
        total.ShouldBeGreaterThan(Lab05.WorkWarningLevel);
        var warning = Regex.Match(island, """<p\b[^>]*\bdata-work-warning[^>]*>(?<text>[^<]*)</p>""");
        warning.Success.ShouldBeTrue("the work-warning line is not in the prerender");
        Text(warning.Groups["text"].Value).ShouldBe($"n × R = {NumberFormat.Prose.WorkTotal(total)} draws");
        warning.Value.ShouldContain("text-text-muted");
        warning.Value.ShouldNotContain("aria-live");
        warning.Index.ShouldBeGreaterThan(island.IndexOf("data-lab-param=\"reps\"", StringComparison.Ordinal));
        warning.Index.ShouldBeLessThan(island.IndexOf("data-lab-param=\"family\"", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Get_HypothesisTests_AboveWarningLevel_PrerendersNoDataWithCaptionAndTheoryReadouts()
    {
        using var client = CreateClient();

        var (response, html) = await GetHypothesisTests(client, Lab05AboveLevelQuery + "&t=100");
        using var _ = response;
        var island = Lab05IslandHtml(html);

        // The histogram: the regions, the critical lines and the H₀ curve, no bars, and the caption
        // in it only (DEC-54, rule 3); NoData: no counters, no beyond caption, no latest triangle.
        var tests = Lab05Plot(island, "tests");
        Tags(tests, "rect").ShouldNotContain(tag => tag.Contains("data-bar"));
        Tags(tests, "polygon").Count(tag => tag.Contains("data-region")).ShouldBe(2);
        Tags(tests, "line").Count(tag => tag.Contains("data-critical")).ShouldBe(2);
        Tags(tests, "polyline").ShouldContain(tag => tag.Contains("data-null-curve"));
        var chart = Lab05Chart(island, "tests");
        var caption = Regex.Match(chart, """<p\b[^>]*\bdata-caption[^>]*>(?<text>[^<]*)</p>""");
        caption.Success.ShouldBeTrue("the histogram has no caption");
        Text(caption.Groups["text"].Value).ShouldBe(AboveLevelCaption);
        Regex.Matches(island, @"\bdata-caption\b").Count.ShouldBe(1);
        chart.ShouldNotContain("data-counter");
        chart.ShouldNotContain("data-beyond-caption");
        chart.ShouldNotContain("data-latest");

        // The power curve with its ring and no dot; the families' theory ticks, no tiles, no fill,
        // no dashed tile and no caption.
        var power = Lab05Chart(island, "power");
        Tags(Lab05Plot(island, "power"), "polyline").ShouldContain(tag => tag.Contains("data-power-curve"));
        Tags(power, "svg").ShouldContain(tag => tag.Contains("data-ring"));
        Tags(power, "svg").ShouldNotContain(tag => tag.Contains("data-dot"));
        var families = Lab05Plot(island, "families");
        families.ShouldNotContain("data-tile");
        families.ShouldNotContain("data-share-fill");
        families.ShouldContain("data-share-theory");
        families.ShouldContain("data-share-rate");
        Lab05Chart(island, "families").ShouldNotContain("data-family-caption");

        // Replicates r / R and both theory values shown; the empirical readouts "—" with the reason.
        var parameters = Lab05Parameters.From(Lab05.Definition.Defaults()) with
        {
            Observations = Lab05AboveLevelObservations,
            Replicates = Lab05AboveLevelReplicates,
        };
        var theory = Lab05Theory.For(parameters);
        Lab05Replicates(island).ShouldBe(PlainText($"100 / {NumberFormat.Integer(Lab05AboveLevelReplicates)} replicates"));
        Lab05Readout(island, "expectedrejectionrate").ShouldBe("0.05000");
        Lab05Readout(island, "expectedfamilyrate").ShouldBe(NumberFormat.Real(theory.ExpectedFamilyRate));
        foreach (var readout in new[] { "rejectionrate", "familyrate", "latestpvalue" })
        {
            var value = Lab05Readout(island, readout);
            value.ShouldContain("—");
            value.ShouldContain(En.Lab.AboveLevelReason);
        }

        island.ShouldNotContain("data-readout-counts");
        island.ShouldNotContain("data-readout-decision");

        // The summary is the above-level sentence with the progress the readout shows.
        Lab05Summary(island).ShouldBe(Text(En.Lab05.AboveLevelSummary(100, parameters, theory)));
    }

    [Fact]
    public async Task Get_HypothesisTests_CarriesNonceNoindexAndNoSetCookie()
    {
        using var client = CreateClient();

        var (response, html) = await GetHypothesisTests(client, "?n=5&alpha=0.01&t=10");
        using var _ = response;

        BootScriptNonce(html).ShouldBe(NonceFromHeader(response));
        Regex.IsMatch(html, """<meta\s+name="robots"\s+content="noindex"\s*/?>""")
            .ShouldBeTrue("the robots noindex meta is not in the page");
        response.Headers.Contains("Set-Cookie").ShouldBeFalse();
        ShouldBePrivateAndNoCache(response);
    }

    // Lab05Stage rendered as the live island renders it once the stage module is loaded: with a
    // canvas id, so the canvas and its data attributes are in the HTML.
    private static async Task<string> RenderLab05StageWithCanvas()
    {
        var services = new ServiceCollection().AddLogging().BuildServiceProvider();
        await using var _ = services;
        await using var renderer = new HtmlRenderer(services, services.GetRequiredService<ILoggerFactory>());
        var model = Lab05ChartModel.NotComputed(Lab05Parameters.From(Lab05.Definition.Defaults()), 0, caption: false);
        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var output = await RenderInIsland<Lab05Stage>(renderer, new Dictionary<string, object?>
            {
                [nameof(Lab05Stage.Model)] = model,
                [nameof(Lab05Stage.CanvasId)] = "lab05-stage-canvas",
            });
            return output.ToHtmlString();
        });
    }

    // The tick labels of LAB05 thin in ChartTickBands.StageBands (spec Q-045, A5): at 150 of 150
    // tests a state whose labels flip above 48rem carries a class from 49rem up.
    private const string Lab05StageBandsQuery = "?reps=150&t=150";

    [Fact]
    public async Task Get_Lab05_AxisLabelsCarryStageBands()
    {
        using var client = CreateClient();

        var (response, html) = await GetHypothesisTests(client, Lab05StageBandsQuery);
        using var _ = response;

        StageOnlyBandClass.IsMatch(Lab05IslandHtml(html)).ShouldBeTrue("no LAB05 tick label thins above 48rem");
    }
}
