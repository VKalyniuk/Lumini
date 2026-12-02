using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Bff.IntegrationTests;

// The home page and the catalogue (spec Q-007, Home and catalogue /labs): static SSR around
// prerendered LabPreview islands; and what every shell page carries.
public partial class QuantBffHostTests
{
    private const string LabPreviewTypeName = "Kmg.Lumini.Quant.Web.Labs.LabPreview";

    private const string RoadmapLine = "More labs are on the way - see the roadmap.";

    // One prerendered LabPreview island: its marker and its HTML.
    private sealed record PreviewIsland(JsonElement Marker, string Html)
    {
        public JsonElement Parameter(string name)
        {
            var definitions = Decode(Marker.GetProperty("parameterDefinitions").GetString());
            var values = Decode(Marker.GetProperty("parameterValues").GetString());
            var index = definitions.EnumerateArray()
                .Select((definition, i) => (Name: definition.GetProperty("name").GetString(), Index: i))
                .Single(definition => definition.Name == name).Index;
            return values[index];
        }

        private static JsonElement Decode(string? base64) =>
            JsonDocument.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(base64!))).RootElement;
    }

    // Every LabPreview island on the page, in document order.
    private static IReadOnlyList<PreviewIsland> PreviewIslands(string html)
    {
        var islands = new List<PreviewIsland>();
        foreach (Match start in ComponentMarker.Matches(html))
        {
            var marker = JsonDocument.Parse(start.Groups["json"].Value).RootElement;
            if (!marker.TryGetProperty("typeName", out var typeName) || typeName.GetString() != LabPreviewTypeName)
            {
                continue;
            }

            var prerenderId = marker.GetProperty("prerenderId").GetString();
            prerenderId.ShouldNotBeNullOrEmpty();
            var end = html.IndexOf($"<!--Blazor:{{\"prerenderId\":\"{prerenderId}\"}}-->", start.Index + start.Length, StringComparison.Ordinal);
            end.ShouldBeGreaterThan(start.Index, "a preview island's end marker is not in the page");
            islands.Add(new PreviewIsland(marker, html[(start.Index + start.Length)..end]));
        }

        return islands;
    }

    // The content of <main>.
    private static string Main(string html)
    {
        var main = Regex.Match(html, @"<main\b[^>]*>(?<content>.*)</main>", RegexOptions.Singleline);
        main.Success.ShouldBeTrue("the page has no <main>");
        return main.Groups["content"].Value;
    }

    // The text of some HTML: tags and comments removed, entities decoded, whitespace collapsed.
    private static string PlainText(string html) =>
        Regex.Replace(
            WebUtility.HtmlDecode(Regex.Replace(html, @"<!--.*?-->|<[^>]+>", string.Empty, RegexOptions.Singleline)),
            @"\s+",
            " ").Trim();

    // The plot SVG of a stage, on its fixed 800 x 400 viewBox: the compact form's only SVG, or the
    // full form's plot, which holds no text (spec Q-008 task 7, DEC-40).
    private static string StageSvg(string html)
    {
        var chart = Regex.Match(html, """<svg\b[^>]*\bviewBox="0 0 800 400"[^>]*>.*?</svg>""", RegexOptions.Singleline);
        chart.Success.ShouldBeTrue("the stage's SVG is not in the preview");
        return chart.Value;
    }

    // The full-form chart of a stage (spec Q-008 task 7, DEC-40): the @container wrapper - the
    // image, with its label - holding the HTML text around the plot SVG, up to the sample strip.
    private static string StageChart(string html)
    {
        var chart = Regex.Match(
            html,
            """<div\b[^>]*\brole="img"[^>]*\bclass="@container\b[^"]*"[^>]*>.*?<svg\b[^>]*\bviewBox="0 0 800 24"[^>]*>.*?</svg>""",
            RegexOptions.Singleline);
        chart.Success.ShouldBeTrue("the stage's full-form chart is not in the page");
        return chart.Value;
    }

    // The full form's text (DEC-40): no <text> in the plot, every tick label text-xs, the first and
    // last x labels never hidden, both axis titles.
    private static void ShouldBeFullFormText(string chart, string yTitle)
    {
        Tags(StageSvg(chart), "text").ShouldBeEmpty();
        var labels = Regex.Matches(chart, """<span\b[^>]*\bstyle="(?:left|top):[^"]*"[^>]*>""").Select(match => match.Value).ToList();
        labels.Count.ShouldBeGreaterThan(3);
        labels.ShouldAllBe(tag => Regex.IsMatch(tag, """\bclass="[^"]*\btext-xs\b"""));
        var xLabels = labels.Where(tag => tag.Contains("style=\"left:")).ToList();
        xLabels.Count.ShouldBeGreaterThan(1);
        xLabels[0].ShouldNotContain("hidden");
        xLabels[^1].ShouldNotContain("hidden");
        Text(chart).ShouldContain(">Value x<");
        Text(chart).ShouldContain($">{yTitle}<");
    }

    // The bars of a Completed LAB01 stage at the defaults: 40, not all empty.
    private static void ShouldBeCompletedBars(string svg)
    {
        var bars = Tags(svg, "rect");
        bars.Count.ShouldBe(40);
        bars.ShouldAllBe(tag => tag.Contains("data-bar"));
        bars.Count(tag => !tag.Contains("height=\"0\"")).ShouldBeGreaterThan(20, "the stage is not the Completed state");
    }

    [Fact]
    public async Task Get_Home_RendersHeadlinePitchActionsAndStartHereOnTheServer()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/");
        var main = Main(html);
        var text = PlainText(main);

        Regex.IsMatch(main, @"<h1\b[^>]*>See probability happen\.</h1>").ShouldBeTrue("the headline is not the h1");
        text.ShouldContain(
            "Quant is a set of interactive labs for probability, statistics and quantitative finance. Drag a parameter and "
            + "the model reshapes in front of you; press play and watch a sample build up, one random draw at a time. Every "
            + "lab is free, runs in your browser, and gives you a link that reproduces exactly what you see.");
        text.ShouldNotContain("Coming soon");

        // The two calls to action, before the hero.
        var primary = Regex.Match(main, """<a\b[^>]*\bhref="/labs/distributions"[^>]*>Start with Distributions</a>""");
        primary.Success.ShouldBeTrue("the primary action is not in the page");
        var secondary = Regex.Match(main, """<a\b[^>]*\bhref="/labs"[^>]*>Browse all labs</a>""");
        secondary.Success.ShouldBeTrue("the secondary action is not in the page");
        secondary.Index.ShouldBeGreaterThan(primary.Index);
        var hero = PreviewIslands(main).First();
        main.IndexOf(hero.Html, StringComparison.Ordinal).ShouldBeGreaterThan(secondary.Index);

        // "Start here": one card per featured lab - a link to the lab with its title as h3 -
        // then the roadmap line.
        var startHere = Regex.Match(main, """<h2\b[^>]*>Start here</h2>(?<section>.*?)</section>""", RegexOptions.Singleline);
        startHere.Success.ShouldBeTrue("'Start here' is not an h2");
        var section = startHere.Groups["section"].Value;
        var cards = Regex.Matches(section, """<a\b[^>]*\bhref="(?<href>/labs/[^"]+)"[^>]*>.*?<h3\b[^>]*>(?<title>[^<]*)</h3>.*?</a>""", RegexOptions.Singleline);
        cards.Select(card => (card.Groups["href"].Value, card.Groups["title"].Value))
            .ShouldBe(LabCatalogue.Featured.Select(entry => (entry.Path, English.Catalogue.Title(entry.Id))));
        cards.Single(card => card.Groups["href"].Value == "/labs/distributions").Value
            .ShouldContain("What does a sample from a distribution look like");
        cards.Single(card => card.Groups["href"].Value == "/labs/law-of-large-numbers").Value
            .ShouldContain("Why does the average of many draws settle down, and how fast?");
        cards.Single(card => card.Groups["href"].Value == "/labs/central-limit-theorem").Value
            .ShouldContain("Why do averages of almost anything look normal?");
        Regex.IsMatch(section, $"""<a\b[^>]*\bhref="/about#roadmap"[^>]*>{Regex.Escape(RoadmapLine)}</a>""")
            .ShouldBeTrue("the roadmap line is not after the cards");
    }

    [Fact]
    public async Task Get_Home_PrerendersHeroAsWebAssemblyComponentWithCompletedSvg()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/");
        var islands = PreviewIslands(html);

        // The hero and one card per featured lab, each its own WebAssembly island.
        islands.Count.ShouldBe(1 + LabCatalogue.Featured.Count);
        islands.ShouldAllBe(island => island.Marker.GetProperty("type").GetString() == "webassembly"
            && island.Marker.GetProperty("assembly").GetString() == "Kmg.Lumini.Quant.Web");

        var hero = islands[0];
        hero.Parameter("LabId").GetString().ShouldBe("lab01");
        hero.Parameter("Mode").GetInt32().ShouldBe((int)PreviewMode.Hero);
        islands.Skip(1).ShouldAllBe(card => card.Parameter("Mode").GetInt32() == (int)PreviewMode.Card);

        // The Completed state at the defaults as SVG, the full stage, under the text alternative.
        var chart = StageChart(hero.Html);
        ShouldBeCompletedBars(StageSvg(chart));
        ShouldBeFullFormText(chart, "Density");
        var alternative = Regex.Match(hero.Html, """<div\b[^>]*\brole="img"[^>]*\baria-label="(?<label>[^"]*)"[^>]*>\s*<div\b[^>]*\brole="img"[^>]*\bclass="@container\b""");
        alternative.Success.ShouldBeTrue("the hero's stage has no text alternative");
        Text(alternative.Groups["label"].Value).ShouldBe(
            $"Animated example: 5{Nnbsp}000 random draws from a Normal distribution fill a histogram that settles onto the bell curve.");
        hero.Html.ShouldNotContain("aria-live");

        // A display only: no panel, readouts, seed chip or scrubber.
        Tags(hero.Html, "input").ShouldBeEmpty();
        hero.Html.ShouldNotContain("3f9a01c2</");

        // The button, disabled until the stage is live; the link to the shown state, t = n.
        var button = Regex.Match(hero.Html, """<button\b(?<attributes>[^>]*)>(?<label>[^<]*)</button>""");
        button.Success.ShouldBeTrue("the hero's button is not in the prerender");
        button.Groups["attributes"].Value.ShouldContain("disabled");
        button.Groups["label"].Value.Trim().ShouldBe("Play animation");
        var link = Regex.Match(hero.Html, """<a\b[^>]*\bhref="(?<href>[^"]*)"[^>]*>\s*Open this in the lab<span aria-hidden="true">""");
        link.Success.ShouldBeTrue("the hero's link is not in the prerender");
        Text(link.Groups["href"].Value).ShouldBe("/labs/distributions?v=1&s=3f9a01c2&t=5000");
    }

    [Fact]
    public async Task Get_Labs_RendersGroupedCardsWithTitleQuestionMetaAndLink()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/labs");
        var main = Main(html);

        Regex.IsMatch(main, @"<h1\b[^>]*>Labs</h1>").ShouldBeTrue("the h1 is not in the page");
        PlainText(main).ShouldContain(
            "Each lab is one model you can play with. Change a parameter and the picture responds at once; press play and "
            + "watch the randomness build up. Every lab says what you need to know before you start.");

        // The group's h2, then its card: one link to the lab holding the decorative preview, the
        // h3 title, the question and the meta line.
        var group = Regex.Match(main, """<h2\b[^>]*>Probability &amp; Statistics</h2>(?<section>.*?)</section>""", RegexOptions.Singleline);
        group.Success.ShouldBeTrue("the group is not an h2");
        var card = Regex.Match(group.Groups["section"].Value, """<a\b[^>]*\bhref="/labs/distributions"[^>]*>(?<content>.*?)</a>""", RegexOptions.Singleline);
        card.Success.ShouldBeTrue("the card is not one link to the lab");
        card.Value.ShouldContain("focus-visible:outline");
        var content = card.Groups["content"].Value;
        Regex.IsMatch(content, """<div\b[^>]*\baria-hidden="true"[^>]*>\s*<div\b[^>]*>\s*<svg\b""").ShouldBeTrue("the preview is not decorative");
        Regex.IsMatch(content, @"<h3\b[^>]*>Distributions</h3>").ShouldBeTrue("the title is not an h3");
        PlainText(content).ShouldContain(
            "What does a sample from a distribution look like, and how does it approach the distribution's shape?");

        var meta = Regex.Match(content, @"<dl\b[^>]*>.*?</dl>", RegexOptions.Singleline);
        meta.Success.ShouldBeTrue("the meta line is not a definition list");
        PlainText(meta.Value).ShouldContain("Prerequisites: high-school algebra");
        PlainText(meta.Value).ShouldEndWith("· About 10 min");
        Regex.IsMatch(meta.Value, """<dt\b[^>]*\bclass="sr-only"[^>]*>Estimated time</dt>""")
            .ShouldBeTrue("the time's label is not visually hidden");

        // Visible, "Prerequisites: high-school algebra · About 10 min".
        var visible = Regex.Replace(meta.Value, """<dt\b[^>]*\bclass="sr-only"[^>]*>.*?</dt>""", string.Empty);
        PlainText(visible).ShouldBe("Prerequisites: high-school algebra · About 10 min");
    }

    [Fact]
    public async Task Get_Labs_HidesEmptyGroupsAndLinksTheRoadmap()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/labs");
        var main = Main(html);

        // Only the groups with a built lab, in enum order: Quantitative Finance is shown since LAB08
        // (DEC-222), and no group is empty.
        H2Texts(main).ShouldBe(["Probability & Statistics", "Quantitative Finance"]);
        foreach (var group in LabCatalogue.Groups)
        {
            LabCatalogue.InGroup(group).ShouldNotBeEmpty();
        }

        // The roadmap line after the last group.
        var roadmap = Regex.Match(main, $"""<a\b[^>]*\bhref="/about#roadmap"[^>]*>{Regex.Escape(RoadmapLine)}</a>""");
        roadmap.Success.ShouldBeTrue("the roadmap line is not in the page");
        roadmap.Index.ShouldBeGreaterThan(main.LastIndexOf("</section>", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Get_Labs_PrerendersOnePreviewPerBuiltLab()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/labs");
        var islands = PreviewIslands(html);

        islands.Select(island => island.Parameter("LabId").GetString()).ShouldBe(LabCatalogue.Built.Select(entry => entry.Id));
        foreach (var island in islands)
        {
            island.Marker.GetProperty("type").GetString().ShouldBe("webassembly");
            island.Parameter("Mode").GetInt32().ShouldBe((int)PreviewMode.Card);

            // The island renders the whole card: its root is the card's link.
            Regex.IsMatch(island.Html, """^\s*<a\b[^>]*\bhref="/labs/""").ShouldBeTrue("the island does not render the card");

            // The Compact stage of the Completed state: no tick labels, no axis titles, no strip.
            var svg = StageSvg(island.Html);
            Tags(svg, "text").ShouldBeEmpty();
            if (island.Parameter("LabId").GetString() == "lab01")
            {
                ShouldBeCompletedBars(svg);
                Regex.Matches(island.Html, @"<svg\b").Count.ShouldBe(1);
            }
        }
    }

    [Fact]
    public async Task Get_Labs_ListsLab02CardAfterLab01WithMetaLine()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/labs");
        var main = Main(html);

        // Both cards under Probability & Statistics, LAB02's after LAB01's.
        var group = Regex.Match(main, """<h2\b[^>]*>Probability &amp; Statistics</h2>(?<section>.*?)</section>""", RegexOptions.Singleline);
        group.Success.ShouldBeTrue("the group is not an h2");
        var section = group.Groups["section"].Value;
        var lab01 = section.IndexOf("href=\"/labs/distributions\"", StringComparison.Ordinal);
        var lab02 = section.IndexOf("href=\"/labs/law-of-large-numbers\"", StringComparison.Ordinal);
        lab01.ShouldBeGreaterThanOrEqualTo(0, "LAB01's card is not in the group");
        lab02.ShouldBeGreaterThan(lab01, "LAB02's card is not after LAB01's");

        var card = Regex.Match(section, """<a\b[^>]*\bhref="/labs/law-of-large-numbers"[^>]*>(?<content>.*?)</a>""", RegexOptions.Singleline);
        card.Success.ShouldBeTrue("LAB02's card is not one link to the lab");
        var content = card.Groups["content"].Value;
        Regex.IsMatch(content, """<div\b[^>]*\baria-hidden="true"[^>]*>\s*<div\b[^>]*>\s*<svg\b""").ShouldBeTrue("the preview is not decorative");
        Regex.IsMatch(content, @"<h3\b[^>]*>Law of large numbers</h3>").ShouldBeTrue("the title is not an h3");
        PlainText(content).ShouldContain("Why does the average of many draws settle down, and how fast?");

        var meta = Regex.Match(content, @"<dl\b[^>]*>.*?</dl>", RegexOptions.Singleline);
        meta.Success.ShouldBeTrue("the meta line is not a definition list");
        var visible = Regex.Replace(meta.Value, """<dt\b[^>]*\bclass="sr-only"[^>]*>.*?</dt>""", string.Empty);
        PlainText(visible).ShouldBe("Prerequisites: high-school algebra; the Distributions lab helps · About 10 min");
    }

    [Fact]
    public async Task Get_Labs_Lab02CardPreview_PrerendersCompletedPathsSvg()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/labs");
        var card = PreviewIslands(html).Single(island => island.Parameter("LabId").GetString() == "lab02");

        card.Marker.GetProperty("type").GetString().ShouldBe("webassembly");
        card.Parameter("Mode").GetInt32().ShouldBe((int)PreviewMode.Card);
        Regex.IsMatch(card.Html, """^\s*<a\b[^>]*\bhref="/labs/law-of-large-numbers"[^>]*>""").ShouldBeTrue("the island does not render the card");

        // The compact Running means plot alone: one SVG, no text, no Error chart, no caption.
        Regex.Matches(card.Html, @"<svg\b").Count.ShouldBe(1);
        var svg = StageSvg(card.Html);
        Tags(svg, "text").ShouldBeEmpty();
        card.Html.ShouldNotContain("data-error-path");
        card.Html.ShouldNotContain("data-caption");

        // The Completed state at the defaults: every sequence's running-mean path to the end,
        // sequence 1 highlighted, the theoretical line and the band.
        var paths = Tags(svg, "polyline").Where(tag => tag.Contains("data-path")).ToList();
        paths.Count.ShouldBeGreaterThan(1);
        var highlight = paths.Where(tag => tag.Contains("data-highlight")).ShouldHaveSingleItem();
        var points = Regex.Match(highlight, """\bpoints="(?<points>[^"]*)""").Groups["points"].Value
            .Split(' ', StringSplitOptions.RemoveEmptyEntries);
        points.Length.ShouldBeGreaterThan(1);
        var lastX = double.Parse(points[^1].Split(',')[0], CultureInfo.InvariantCulture);
        lastX.ShouldBe(800, 1, "the highlighted path does not reach the end: not the Completed state");
        Tags(svg, "line").Count(tag => tag.Contains("data-mean")).ShouldBe(1);
        Tags(svg, "polygon").Count(tag => tag.Contains("data-band")).ShouldBe(1);
    }

    [Fact]
    public async Task Get_Labs_ListsLab03CardAfterLab02WithMetaLine()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/labs");
        var main = Main(html);

        // The three cards under Probability & Statistics, LAB03's after LAB02's (DEC-71).
        var group = Regex.Match(main, """<h2\b[^>]*>Probability &amp; Statistics</h2>(?<section>.*?)</section>""", RegexOptions.Singleline);
        group.Success.ShouldBeTrue("the group is not an h2");
        var section = group.Groups["section"].Value;
        var lab02 = section.IndexOf("href=\"/labs/law-of-large-numbers\"", StringComparison.Ordinal);
        var lab03 = section.IndexOf("href=\"/labs/central-limit-theorem\"", StringComparison.Ordinal);
        lab02.ShouldBeGreaterThanOrEqualTo(0, "LAB02's card is not in the group");
        lab03.ShouldBeGreaterThan(lab02, "LAB03's card is not after LAB02's");

        var card = Regex.Match(section, """<a\b[^>]*\bhref="/labs/central-limit-theorem"[^>]*>(?<content>.*?)</a>""", RegexOptions.Singleline);
        card.Success.ShouldBeTrue("LAB03's card is not one link to the lab");
        var content = card.Groups["content"].Value;
        Regex.IsMatch(content, """<div\b[^>]*\baria-hidden="true"[^>]*>\s*<div\b[^>]*>\s*<svg\b""").ShouldBeTrue("the preview is not decorative");
        Regex.IsMatch(content, @"<h3\b[^>]*>Central limit theorem</h3>").ShouldBeTrue("the title is not an h3");
        PlainText(content).ShouldContain("Why do averages of almost anything look normal?");

        var meta = Regex.Match(content, @"<dl\b[^>]*>.*?</dl>", RegexOptions.Singleline);
        meta.Success.ShouldBeTrue("the meta line is not a definition list");
        var visible = Regex.Replace(meta.Value, """<dt\b[^>]*\bclass="sr-only"[^>]*>.*?</dt>""", string.Empty);
        PlainText(visible).ShouldBe("Prerequisites: high-school algebra; the Law of large numbers lab helps · About 10 min");
    }

    [Fact]
    public async Task Get_Labs_Lab03CardPreview_PrerendersCompletedHistogramSvg()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/labs");
        var card = PreviewIslands(html).Single(island => island.Parameter("LabId").GetString() == "lab03");

        card.Marker.GetProperty("type").GetString().ShouldBe("webassembly");
        card.Parameter("Mode").GetInt32().ShouldBe((int)PreviewMode.Card);
        Regex.IsMatch(card.Html, """^\s*<a\b[^>]*\bhref="/labs/central-limit-theorem"[^>]*>""").ShouldBeTrue("the island does not render the card");

        // The compact histogram of means alone: one SVG, no text, no Source chart, no caption.
        Regex.Matches(card.Html, @"<svg\b").Count.ShouldBe(1);
        var svg = StageSvg(card.Html);
        Tags(svg, "text").ShouldBeEmpty();
        card.Html.ShouldNotContain("data-source");
        card.Html.ShouldNotContain("data-caption");

        // The Completed state at the defaults (DEC-33): the bars of every replicate, and the
        // normal curve over them.
        var bars = Tags(svg, "rect").Where(tag => tag.Contains("data-bar")).ToList();
        bars.Count.ShouldBeGreaterThan(1);
        bars.Count(tag => !tag.Contains("height=\"0\"")).ShouldBeGreaterThan(10, "the stage is not the Completed state");
        Tags(svg, "polyline").Count(tag => tag.Contains("data-theory")).ShouldBe(1);
    }

    [Fact]
    public async Task Get_Labs_ListsLab04CardAfterLab03WithMetaLine()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/labs");
        var main = Main(html);

        // The four cards under Probability & Statistics, LAB04's after LAB03's (DEC-91).
        var group = Regex.Match(main, """<h2\b[^>]*>Probability &amp; Statistics</h2>(?<section>.*?)</section>""", RegexOptions.Singleline);
        group.Success.ShouldBeTrue("the group is not an h2");
        var section = group.Groups["section"].Value;
        var lab03 = section.IndexOf("href=\"/labs/central-limit-theorem\"", StringComparison.Ordinal);
        var lab04 = section.IndexOf("href=\"/labs/estimation-and-confidence-intervals\"", StringComparison.Ordinal);
        lab03.ShouldBeGreaterThanOrEqualTo(0, "LAB03's card is not in the group");
        lab04.ShouldBeGreaterThan(lab03, "LAB04's card is not after LAB03's");

        var card = Regex.Match(section, """<a\b[^>]*\bhref="/labs/estimation-and-confidence-intervals"[^>]*>(?<content>.*?)</a>""", RegexOptions.Singleline);
        card.Success.ShouldBeTrue("LAB04's card is not one link to the lab");
        var content = card.Groups["content"].Value;
        Regex.IsMatch(content, """<div\b[^>]*\baria-hidden="true"[^>]*>\s*<div\b[^>]*>\s*<svg\b""").ShouldBeTrue("the preview is not decorative");
        Regex.IsMatch(content, @"<h3\b[^>]*>Estimation and confidence intervals</h3>").ShouldBeTrue("the title is not an h3");
        PlainText(content).ShouldContain("What does \"95 % confidence\" actually promise?");

        var meta = Regex.Match(content, @"<dl\b[^>]*>.*?</dl>", RegexOptions.Singleline);
        meta.Success.ShouldBeTrue("the meta line is not a definition list");
        var visible = Regex.Replace(meta.Value, """<dt\b[^>]*\bclass="sr-only"[^>]*>.*?</dt>""", string.Empty);
        PlainText(visible).ShouldBe("Prerequisites: high-school algebra; the Central limit theorem lab helps · About 10 min");
    }

    [Fact]
    public async Task Get_Labs_Lab04CardPreview_PrerendersCompletedIntervalStackSvg()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/labs");
        var card = PreviewIslands(html).Single(island => island.Parameter("LabId").GetString() == "lab04");

        card.Marker.GetProperty("type").GetString().ShouldBe("webassembly");
        card.Parameter("Mode").GetInt32().ShouldBe((int)PreviewMode.Card);
        Regex.IsMatch(card.Html, """^\s*<a\b[^>]*\bhref="/labs/estimation-and-confidence-intervals"[^>]*>""").ShouldBeTrue("the island does not render the card");

        // The compact stack alone (DEC-92): one SVG, no text, no coverage or bias chart, no miss
        // column, caption or subset note.
        Regex.Matches(card.Html, @"<svg\b").Count.ShouldBe(1);
        var svg = StageSvg(card.Html);
        Tags(svg, "text").ShouldBeEmpty();
        card.Html.ShouldNotContain("data-miss");
        card.Html.ShouldNotContain("data-caption");
        card.Html.ShouldNotContain("data-subset-note");
        card.Html.ShouldNotContain("data-chart=");

        // The Completed state at the defaults (DEC-33): R 200, so the last 100 intervals, 1 px,
        // each coloured by its cover flag, and the dashed mu line.
        var segments = Tags(svg, "line").Where(tag => tag.Contains("data-segment")).ToList();
        segments.Count.ShouldBe(100);
        segments.ShouldAllBe(tag => tag.Contains("stroke-width=\"1\""));
        var replicates = segments
            .Select(tag => int.Parse(Regex.Match(tag, @"\bdata-replicate=""(?<r>\d+)""").Groups["r"].Value, CultureInfo.InvariantCulture))
            .ToList();
        replicates.Max().ShouldBe(replicates.Min() + 99);
        replicates.Max().ShouldBeGreaterThanOrEqualTo(199, "the stack is not the Completed state");
        segments.Count(tag => tag.Contains("data-covered=\"1\"")).ShouldBeGreaterThan(80);
        Tags(svg, "line").Count(tag => tag.Contains("data-mu")).ShouldBe(1);
    }

    [Fact]
    public async Task Get_Labs_ListsLab05CardAfterLab04WithMetaLine()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/labs");
        var main = Main(html);

        // The five cards under Probability & Statistics, LAB05's after LAB04's (DEC-122).
        var group = Regex.Match(main, """<h2\b[^>]*>Probability &amp; Statistics</h2>(?<section>.*?)</section>""", RegexOptions.Singleline);
        group.Success.ShouldBeTrue("the group is not an h2");
        var section = group.Groups["section"].Value;
        var lab04 = section.IndexOf("href=\"/labs/estimation-and-confidence-intervals\"", StringComparison.Ordinal);
        var lab05 = section.IndexOf("href=\"/labs/hypothesis-tests\"", StringComparison.Ordinal);
        lab04.ShouldBeGreaterThanOrEqualTo(0, "LAB04's card is not in the group");
        lab05.ShouldBeGreaterThan(lab04, "LAB05's card is not after LAB04's");

        var card = Regex.Match(section, """<a\b[^>]*\bhref="/labs/hypothesis-tests"[^>]*>(?<content>.*?)</a>""", RegexOptions.Singleline);
        card.Success.ShouldBeTrue("LAB05's card is not one link to the lab");
        var content = card.Groups["content"].Value;
        Regex.IsMatch(content, """<div\b[^>]*\baria-hidden="true"[^>]*>\s*<div\b[^>]*>\s*<svg\b""").ShouldBeTrue("the preview is not decorative");
        Regex.IsMatch(content, @"<h3\b[^>]*>Hypothesis tests</h3>").ShouldBeTrue("the title is not an h3");
        PlainText(content).ShouldContain("What do significance level, false rejections and power mean?");

        var meta = Regex.Match(content, @"<dl\b[^>]*>.*?</dl>", RegexOptions.Singleline);
        meta.Success.ShouldBeTrue("the meta line is not a definition list");
        var visible = Regex.Replace(meta.Value, """<dt\b[^>]*\bclass="sr-only"[^>]*>.*?</dt>""", string.Empty);
        PlainText(visible).ShouldBe("Prerequisites: high-school algebra; the Estimation and confidence intervals lab helps · About 10 min");
    }

    [Fact]
    public async Task Get_Labs_Lab05CardPreview_PrerendersCompletedTestStatisticSvg()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/labs");
        var card = PreviewIslands(html).Single(island => island.Parameter("LabId").GetString() == "lab05");

        card.Marker.GetProperty("type").GetString().ShouldBe("webassembly");
        card.Parameter("Mode").GetInt32().ShouldBe((int)PreviewMode.Card);
        Regex.IsMatch(card.Html, """^\s*<a\b[^>]*\bhref="/labs/hypothesis-tests"[^>]*>""").ShouldBeTrue("the island does not render the card");

        // The compact histogram alone (DEC-118): one SVG, no text, no power or families chart, no
        // true curve, counters, latest triangle, caption or tiles.
        Regex.Matches(card.Html, @"<svg\b").Count.ShouldBe(1);
        var svg = StageSvg(card.Html);
        Tags(svg, "text").ShouldBeEmpty();
        card.Html.ShouldNotContain("data-chart=");
        card.Html.ShouldNotContain("data-true-curve");
        card.Html.ShouldNotContain("data-counter");
        card.Html.ShouldNotContain("data-latest");
        card.Html.ShouldNotContain("data-caption");
        card.Html.ShouldNotContain("data-tile");

        // The Completed state at the defaults (DEC-33): bars with height, split at the critical
        // lines, the rejected parts the fewer; the dashed H0 curve, both regions and both lines.
        var bars = Tags(svg, "rect").Where(tag => tag.Contains("data-bar")).ToList();
        bars.ShouldNotBeEmpty();
        bars.ShouldContain(
            tag => double.Parse(Regex.Match(tag, @"\bheight=""(?<h>[^""]+)""").Groups["h"].Value, CultureInfo.InvariantCulture) > 0,
            "the histogram is not a completed run");
        var rejected = bars.Count(tag => tag.Contains("data-rejected=\"1\""));
        rejected.ShouldBeGreaterThan(0, "no bar part beyond the critical values");
        rejected.ShouldBeLessThan(bars.Count - rejected);
        Tags(svg, "polyline").Count(tag => tag.Contains("data-null-curve")).ShouldBe(1);
        Tags(svg, "polygon").Count(tag => tag.Contains("data-region")).ShouldBe(2);
        Tags(svg, "line").Count(tag => tag.Contains("data-critical")).ShouldBe(2);
    }

    [Fact]
    public async Task Get_Labs_ListsLab06CardAfterLab05WithMetaLine()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/labs");
        var main = Main(html);

        // The six cards under Probability & Statistics, LAB06's after LAB05's (DEC-147).
        var group = Regex.Match(main, """<h2\b[^>]*>Probability &amp; Statistics</h2>(?<section>.*?)</section>""", RegexOptions.Singleline);
        group.Success.ShouldBeTrue("the group is not an h2");
        var section = group.Groups["section"].Value;
        var lab05 = section.IndexOf("href=\"/labs/hypothesis-tests\"", StringComparison.Ordinal);
        var lab06 = section.IndexOf("href=\"/labs/random-walks\"", StringComparison.Ordinal);
        lab05.ShouldBeGreaterThanOrEqualTo(0, "LAB05's card is not in the group");
        lab06.ShouldBeGreaterThan(lab05, "LAB06's card is not after LAB05's");

        var card = Regex.Match(section, """<a\b[^>]*\bhref="/labs/random-walks"[^>]*>(?<content>.*?)</a>""", RegexOptions.Singleline);
        card.Success.ShouldBeTrue("LAB06's card is not one link to the lab");
        var content = card.Groups["content"].Value;
        Regex.IsMatch(content, """<div\b[^>]*\baria-hidden="true"[^>]*>\s*<div\b[^>]*>\s*<svg\b""").ShouldBeTrue("the preview is not decorative");
        Regex.IsMatch(content, @"<h3\b[^>]*>Random walks</h3>").ShouldBeTrue("the title is not an h3");
        PlainText(content).ShouldContain("How far does a random walk wander, and how predictable is the crowd of walks compared to one walk?");

        var meta = Regex.Match(content, @"<dl\b[^>]*>.*?</dl>", RegexOptions.Singleline);
        meta.Success.ShouldBeTrue("the meta line is not a definition list");
        var visible = Regex.Replace(meta.Value, """<dt\b[^>]*\bclass="sr-only"[^>]*>.*?</dt>""", string.Empty);
        PlainText(visible).ShouldBe("Prerequisites: high-school algebra; the Central limit theorem lab helps · About 10 min");
    }

    [Fact]
    public async Task Get_Labs_Lab06CardPreview_PrerendersCompletedPathsSvg()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/labs");
        var card = PreviewIslands(html).Single(island => island.Parameter("LabId").GetString() == "lab06");

        card.Marker.GetProperty("type").GetString().ShouldBe("webassembly");
        card.Parameter("Mode").GetInt32().ShouldBe((int)PreviewMode.Card);
        Regex.IsMatch(card.Html, """^\s*<a\b[^>]*\bhref="/labs/random-walks"[^>]*>""").ShouldBeTrue("the island does not render the card");

        // The compact paths plot alone (DEC-147): one SVG, no text, no position or time chart, no
        // axes, captions, counters or legend.
        Regex.Matches(card.Html, @"<svg\b").Count.ShouldBe(1);
        var svg = StageSvg(card.Html);
        Tags(svg, "text").ShouldBeEmpty();
        card.Html.ShouldNotContain("data-chart=");
        card.Html.ShouldNotContain("data-caption");
        card.Html.ShouldNotContain("data-paths-caption");
        card.Html.ShouldNotContain("data-counter");
        card.Html.ShouldNotContain("data-bar");
        card.Html.ShouldNotContain("data-time-bar");
        card.Html.ShouldNotContain("data-mass");
        card.Html.ShouldNotContain("data-arcsine");

        // The Completed state at the defaults (DEC-33; K 500, M 500): the first 200 paths, path 1
        // highlighted, every path a completed walk thinned to the card's 51 points (DEC-150: K + 1 =
        // 501 grid points, every 10th); the band and the dashed mean line.
        var paths = Tags(svg, "polyline").Where(tag => Regex.IsMatch(tag, @"\bdata-path\b")).ToList();
        paths.Count.ShouldBe(200);
        var highlight = paths.Where(tag => tag.Contains("data-highlight")).ToList();
        highlight.Count.ShouldBe(1);
        var points = Regex.Match(highlight[0], @"\bpoints=""(?<p>[^""]*)""").Groups["p"].Value
            .Split(' ', StringSplitOptions.RemoveEmptyEntries);
        points.Length.ShouldBe(Lab06ChartModel.CompactSvgMaxPoints);
        points[0].ShouldBe("0,0");
        points[^1].StartsWith("500,", StringComparison.Ordinal).ShouldBeTrue("path 1 is not a completed walk");
        Tags(svg, "polygon").Count(tag => tag.Contains("data-band")).ShouldBe(1);
        Tags(svg, "polyline").Count(tag => tag.Contains("data-band-edge")).ShouldBe(2);
        Tags(svg, "line").Count(tag => tag.Contains("data-mean")).ShouldBe(1);
    }

    [Fact]
    public async Task Get_Labs_Lab06CardPreview_SvgIsAtMost128KB()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/labs");
        var card = PreviewIslands(html).Single(island => island.Parameter("LabId").GetString() == "lab06");

        // The card's SVG stand-in at the defaults (K 500, M 500) stays within its budget (DEC-150).
        var svg = StageSvg(card.Html);
        Encoding.UTF8.GetByteCount(svg).ShouldBeLessThanOrEqualTo(128 * 1024);
        Tags(svg, "polyline").Where(tag => tag.Contains("data-path"))
            .ShouldAllBe(tag => Regex.Match(tag, @"\bpoints=""(?<p>[^""]*)""").Groups["p"].Value
                .Split(' ', StringSplitOptions.RemoveEmptyEntries).Length <= Lab06ChartModel.CompactSvgMaxPoints);
    }

    [Fact]
    public async Task Get_Labs_ListsLab07CardAfterLab06WithMetaLine()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/labs");
        var main = Main(html);

        // The seven cards under Probability & Statistics, LAB07's after LAB06's (DEC-169).
        var group = Regex.Match(main, """<h2\b[^>]*>Probability &amp; Statistics</h2>(?<section>.*?)</section>""", RegexOptions.Singleline);
        group.Success.ShouldBeTrue("the group is not an h2");
        var section = group.Groups["section"].Value;
        var lab06 = section.IndexOf("href=\"/labs/random-walks\"", StringComparison.Ordinal);
        var lab07 = section.IndexOf("href=\"/labs/monte-carlo\"", StringComparison.Ordinal);
        lab06.ShouldBeGreaterThanOrEqualTo(0, "LAB06's card is not in the group");
        lab07.ShouldBeGreaterThan(lab06, "LAB07's card is not after LAB06's");

        var card = Regex.Match(section, """<a\b[^>]*\bhref="/labs/monte-carlo"[^>]*>(?<content>.*?)</a>""", RegexOptions.Singleline);
        card.Success.ShouldBeTrue("LAB07's card is not one link to the lab");
        var content = card.Groups["content"].Value;
        Regex.IsMatch(content, """<div\b[^>]*\baria-hidden="true"[^>]*>\s*<div\b[^>]*>\s*<svg\b""").ShouldBeTrue("the preview is not decorative");
        Regex.IsMatch(content, @"<h3\b[^>]*>Monte Carlo</h3>").ShouldBeTrue("the title is not an h3");
        PlainText(content).ShouldContain("How does randomness compute a deterministic number, and how accurate is it after N draws?");

        var meta = Regex.Match(content, @"<dl\b[^>]*>.*?</dl>", RegexOptions.Singleline);
        meta.Success.ShouldBeTrue("the meta line is not a definition list");
        var visible = Regex.Replace(meta.Value, """<dt\b[^>]*\bclass="sr-only"[^>]*>.*?</dt>""", string.Empty);
        PlainText(visible).ShouldBe("Prerequisites: high-school algebra; the Law of large numbers lab helps · About 10 min");
    }

    [Fact]
    public async Task Get_Labs_Lab07CardPreview_PrerendersCompletedSquareSvg()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/labs");
        var card = PreviewIslands(html).Single(island => island.Parameter("LabId").GetString() == "lab07");

        card.Marker.GetProperty("type").GetString().ShouldBe("webassembly");
        card.Parameter("Mode").GetInt32().ShouldBe((int)PreviewMode.Card);
        Regex.IsMatch(card.Html, """^\s*<a\b[^>]*\bhref="/labs/monte-carlo"[^>]*>""").ShouldBeTrue("the island does not render the card");

        // The compact square alone (DEC-169): one SVG, no text, no convergence or spread chart, no
        // raster, axes, captions or legend.
        Regex.Matches(card.Html, @"<svg\b").Count.ShouldBe(1);
        var svg = StageSvg(card.Html);
        Tags(svg, "text").ShouldBeEmpty();
        Tags(svg, "line").ShouldBeEmpty();
        Tags(svg, "polyline").ShouldBeEmpty();
        card.Html.ShouldNotContain("data-chart=");
        card.Html.ShouldNotContain("data-raster");
        card.Html.ShouldNotContain("data-square-caption");
        card.Html.ShouldNotContain("data-trace");
        card.Html.ShouldNotContain("data-band");

        // The square's frame is as wide as tall and centred in the card's 800 x 400 box.
        var frame = Tags(svg, "rect").Single(tag => tag.Contains("data-square-frame"));
        double Attribute(string name) =>
            double.Parse(Regex.Match(frame, $"""\b{name}="(?<v>[^"]*)""").Groups["v"].Value, CultureInfo.InvariantCulture);
        var (x, y, width, height) = (Attribute("x"), Attribute("y"), Attribute("width"), Attribute("height"));
        width.ShouldBe(height);
        (x + (width / 2)).ShouldBe(400);
        (y + (height / 2)).ShouldBe(200);
        Tags(svg, "path").Count(tag => tag.Contains("data-quarter-circle")).ShouldBe(1);

        // The Completed state of the hero query (v=1&s=3f9a01c2&reps=1: the default N, hit or
        // miss, the main run only): the first 2 000 dots, coloured by hit, in whole thousandths.
        var dots = Tags(svg, "path").Where(tag => Regex.IsMatch(tag, @"\bdata-dots-(hit|miss)\b")).ToList();
        dots.Count.ShouldBe(2);
        var subpaths = dots.SelectMany(tag => Regex.Matches(Regex.Match(tag, """\bd="(?<d>[^"]*)""").Groups["d"].Value, @"M(?<x>\d+) (?<y>\d+)h0")).ToList();
        subpaths.Count.ShouldBe(Lab07ChartModel.SvgMaxDots);
        subpaths.ShouldAllBe(match => int.Parse(match.Groups["x"].Value, CultureInfo.InvariantCulture) <= 1000
            && int.Parse(match.Groups["y"].Value, CultureInfo.InvariantCulture) <= 1000);
    }

    [Fact]
    public async Task Get_Labs_Lab07CardPreview_SvgIsAtMost128KB()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/labs");
        var card = PreviewIslands(html).Single(island => island.Parameter("LabId").GetString() == "lab07");

        // The card's SVG stand-in at the hero query stays within its budget, bounded by its 2 000
        // dot subpaths (DEC-172).
        var svg = StageSvg(card.Html);
        Encoding.UTF8.GetByteCount(svg).ShouldBeLessThanOrEqualTo(128 * 1024);
        Tags(svg, "path").Where(tag => Regex.IsMatch(tag, @"\bdata-dots(-hit|-miss)?\b"))
            .Sum(tag => Regex.Matches(Regex.Match(tag, """\bd="(?<d>[^"]*)""").Groups["d"].Value, "M").Count)
            .ShouldBe(2_000);
    }

    [Fact]
    public async Task Get_Labs_ListsQuantitativeFinanceGroupWithLab08Card()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/labs");
        var main = Main(html);

        // LAB08 opens the Quantitative Finance group, after Probability & Statistics (DEC-222).
        var probability = main.IndexOf(">Probability &amp; Statistics</h2>", StringComparison.Ordinal);
        var group = Regex.Match(main, """<h2\b[^>]*>Quantitative Finance</h2>(?<section>.*?)</section>""", RegexOptions.Singleline);
        group.Success.ShouldBeTrue("the group is not an h2");
        group.Index.ShouldBeGreaterThan(probability, "Quantitative Finance is not after Probability & Statistics");
        var section = group.Groups["section"].Value;
        Regex.Matches(section, """<a\b[^>]*\bhref="/labs/""").Count.ShouldBe(6);

        var card = Regex.Match(section, """<a\b[^>]*\bhref="/labs/bachelier-and-brownian-motion"[^>]*>(?<content>.*?)</a>""", RegexOptions.Singleline);
        card.Success.ShouldBeTrue("LAB08's card is not one link to the lab");
        var content = card.Groups["content"].Value;
        Regex.IsMatch(content, """<div\b[^>]*\baria-hidden="true"[^>]*>\s*<div\b[^>]*>\s*<svg\b""").ShouldBeTrue("the preview is not decorative");
        Regex.IsMatch(content, @"<h3\b[^>]*>Bachelier and Brownian motion</h3>").ShouldBeTrue("the title is not an h3");
        PlainText(content).ShouldContain("What is Brownian motion, and what does a price model built on it look like?");

        var meta = Regex.Match(content, @"<dl\b[^>]*>.*?</dl>", RegexOptions.Singleline);
        meta.Success.ShouldBeTrue("the meta line is not a definition list");
        var visible = Regex.Replace(meta.Value, """<dt\b[^>]*\bclass="sr-only"[^>]*>.*?</dt>""", string.Empty);
        PlainText(visible).ShouldBe("Prerequisites: first-year calculus and basic probability; the Random walks lab helps · About 10 min");
    }

    [Fact]
    public async Task Get_Labs_Lab08CardPreview_PrerendersCompletedPathsSvg()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/labs");
        var card = PreviewIslands(html).Single(island => island.Parameter("LabId").GetString() == "lab08");

        card.Marker.GetProperty("type").GetString().ShouldBe("webassembly");
        card.Parameter("Mode").GetInt32().ShouldBe((int)PreviewMode.Card);
        Regex.IsMatch(card.Html, """^\s*<a\b[^>]*\bhref="/labs/bachelier-and-brownian-motion"[^>]*>""").ShouldBeTrue("the island does not render the card");

        // The compact paths chart alone: one SVG, no text, no zero line, twins, distribution,
        // increments, caption or legend.
        Regex.Matches(card.Html, @"<svg\b").Count.ShouldBe(1);
        var svg = StageSvg(card.Html);
        Tags(svg, "text").ShouldBeEmpty();
        card.Html.ShouldNotContain("data-zero-line");
        card.Html.ShouldNotContain("data-twin");
        card.Html.ShouldNotContain("data-chart=");

        // The Completed state of the hero query (v=1&s=3f9a01c2&paths=200: the default K with 200
        // paths, every one drawn): path 1 highlighted from t = 0 to the horizon, thinned to the
        // card's points; the band and the dashed mean line.
        var paths = Tags(svg, "polyline").Where(tag => Regex.IsMatch(tag, @"\bdata-path\b")).ToList();
        paths.Count.ShouldBe(200);
        var highlight = paths.Where(tag => tag.Contains("data-highlight")).ToList();
        highlight.Count.ShouldBe(1);
        var points = Regex.Match(highlight[0], @"\bpoints=""(?<p>[^""]*)""").Groups["p"].Value
            .Split(' ', StringSplitOptions.RemoveEmptyEntries);
        points.Length.ShouldBe(Lab08ChartModel.CompactSvgMaxPoints);
        points[0].StartsWith("0,", StringComparison.Ordinal).ShouldBeTrue("path 1 does not start at t = 0");
        points[^1].StartsWith("800,", StringComparison.Ordinal).ShouldBeTrue("path 1 is not a completed path");
        Tags(svg, "polygon").Count(tag => tag.Contains("data-band")).ShouldBe(1);
        Tags(svg, "polyline").Count(tag => tag.Contains("data-band-edge")).ShouldBe(2);
        Tags(svg, "line").Count(tag => tag.Contains("data-mean")).ShouldBe(1);
    }

    [Fact]
    public async Task Get_Labs_Lab08CardPreview_SvgIsAtMost128KB()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/labs");
        var card = PreviewIslands(html).Single(island => island.Parameter("LabId").GetString() == "lab08");

        // The card's SVG stand-in at the hero query stays within its budget, every path and band
        // edge thinned to the card's points (DEC-227).
        var svg = StageSvg(card.Html);
        Encoding.UTF8.GetByteCount(svg).ShouldBeLessThanOrEqualTo(128 * 1024);
        Tags(svg, "polyline")
            .ShouldAllBe(tag => Regex.Match(tag, @"\bpoints=""(?<p>[^""]*)""").Groups["p"].Value
                .Split(' ', StringSplitOptions.RemoveEmptyEntries).Length <= Lab08ChartModel.CompactSvgMaxPoints);
    }

    [Fact]
    public async Task Get_Labs_ListsLab09AfterLab08InQuantitativeFinance()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/labs");
        var main = Main(html);

        // LAB09 follows LAB08 in the Quantitative Finance group (DEC-239).
        var group = Regex.Match(main, """<h2\b[^>]*>Quantitative Finance</h2>(?<section>.*?)</section>""", RegexOptions.Singleline);
        group.Success.ShouldBeTrue("the group is not an h2");
        var section = group.Groups["section"].Value;
        Regex.Matches(section, """<a\b[^>]*\bhref="(?<href>/labs/[^"]*)"[^>]*>""").Select(match => match.Groups["href"].Value)
            .ShouldBe(["/labs/bachelier-and-brownian-motion", "/labs/sharpe-and-the-capm", "/labs/black-scholes-and-replication", "/labs/dupire-and-local-volatility", "/labs/heston-and-stochastic-volatility", "/labs/carr-madan-and-fft-pricing"]);

        var card = Regex.Match(section, """<a\b[^>]*\bhref="/labs/sharpe-and-the-capm"[^>]*>(?<content>.*?)</a>""", RegexOptions.Singleline);
        card.Success.ShouldBeTrue("LAB09's card is not one link to the lab");
        var content = card.Groups["content"].Value;
        Regex.IsMatch(content, """<div\b[^>]*\baria-hidden="true"[^>]*>\s*<div\b[^>]*>\s*<svg\b""").ShouldBeTrue("the preview is not decorative");
        Regex.IsMatch(content, @"<h3\b[^>]*>Sharpe and the CAPM</h3>").ShouldBeTrue("the title is not an h3");
        PlainText(content).ShouldContain("What part of an asset's risk is market risk, what do α and β mean, and how well can we estimate them?");

        var meta = Regex.Match(content, @"<dl\b[^>]*>.*?</dl>", RegexOptions.Singleline);
        meta.Success.ShouldBeTrue("the meta line is not a definition list");
        var visible = Regex.Replace(meta.Value, """<dt\b[^>]*\bclass="sr-only"[^>]*>.*?</dt>""", string.Empty);
        PlainText(visible).ShouldBe("Prerequisites: basic statistics (mean, variance, a straight-line fit); the Hypothesis tests lab helps · About 10 min");
    }

    [Fact]
    public async Task Get_Labs_Lab09CardPreview_PrerendersCompletedScatterSvg()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/labs");
        var card = PreviewIslands(html).Single(island => island.Parameter("LabId").GetString() == "lab09");

        card.Marker.GetProperty("type").GetString().ShouldBe("webassembly");
        card.Parameter("Mode").GetInt32().ShouldBe((int)PreviewMode.Card);
        Regex.IsMatch(card.Html, """^\s*<a\b[^>]*\bhref="/labs/sharpe-and-the-capm"[^>]*>""").ShouldBeTrue("the island does not render the card");

        // The compact scatter alone: one SVG, no text, no grid, decomposition, SML, caption or
        // legend.
        Regex.Matches(card.Html, @"<svg\b").Count.ShouldBe(1);
        var svg = StageSvg(card.Html);
        Tags(svg, "text").ShouldBeEmpty();
        card.Html.ShouldNotContain("data-chart=");
        card.Html.ShouldNotContain("data-bar");
        card.Html.ShouldNotContain("data-sml");
        card.Html.ShouldNotContain("data-scatter-caption");

        // The Completed state of the hero query (v=1&s=3f9a01c2: the defaults, 120 months): the
        // drawn points as one group of circles, the newest highlighted, and both lines.
        var session = Lab09Session.Open(En, LabCatalogue.Get("lab09").HeroQuery);
        session.Playback.RunToEnd();
        session.Refresh();
        var shown = session.Shown.ShouldNotBeNull();
        shown.Snapshot.Progress.ShouldBe(120);
        var model = Lab09ChartModel.From(shown.Snapshot, shown.Parameters, session.Computation, compact: true);
        var (dots, newest) = Lab09StageSvg.Dots(model);
        dots.Length.ShouldBeGreaterThan(0);

        Tags(svg, "g").Count(tag => Regex.IsMatch(tag, @"\bdata-dots\b")).ShouldBe(1);
        var group = Regex.Match(svg, @"<g\b[^>]*\bdata-dots\b[^>]*>(?<dots>.*?)</g>", RegexOptions.Singleline);
        Tags(group.Groups["dots"].Value, "circle").Count.ShouldBe(dots.Length);
        Tags(svg, "circle").Count(tag => tag.Contains("data-newest")).ShouldBe(newest is null ? 0 : 1);
        Tags(svg, "line").Count(tag => tag.Contains("data-true-line")).ShouldBe(1);
        Tags(svg, "line").Count(tag => tag.Contains("data-ols-line")).ShouldBe(1);
    }

    [Fact]
    public async Task Get_Labs_Lab09CardPreview_SvgIsAtMost128KB()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/labs");
        var card = PreviewIslands(html).Single(island => island.Parameter("LabId").GetString() == "lab09");

        // The card's SVG stand-in at the hero query stays within its budget.
        var svg = StageSvg(card.Html);
        Encoding.UTF8.GetByteCount(svg).ShouldBeLessThanOrEqualTo(128 * 1024);
    }

    [Fact]
    public async Task Get_Labs_ListsLab10AfterLab09InQuantitativeFinance()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/labs");
        var main = Main(html);

        // LAB10 follows LAB09 in the Quantitative Finance group (spec Q-036, DEC-239).
        var group = Regex.Match(main, """<h2\b[^>]*>Quantitative Finance</h2>(?<section>.*?)</section>""", RegexOptions.Singleline);
        group.Success.ShouldBeTrue("the group is not an h2");
        var section = group.Groups["section"].Value;
        Regex.Matches(section, """<a\b[^>]*\bhref="(?<href>/labs/[^"]*)"[^>]*>""").Select(match => match.Groups["href"].Value)
            .ShouldBe(["/labs/bachelier-and-brownian-motion", "/labs/sharpe-and-the-capm", "/labs/black-scholes-and-replication", "/labs/dupire-and-local-volatility", "/labs/heston-and-stochastic-volatility", "/labs/carr-madan-and-fft-pricing"]);

        var card = Regex.Match(section, """<a\b[^>]*\bhref="/labs/black-scholes-and-replication"[^>]*>(?<content>.*?)</a>""", RegexOptions.Singleline);
        card.Success.ShouldBeTrue("LAB10's card is not one link to the lab");
        var content = card.Groups["content"].Value;
        Regex.IsMatch(content, """<div\b[^>]*\baria-hidden="true"[^>]*>\s*<div\b[^>]*>""").ShouldBeTrue("the preview is not decorative");
        Regex.IsMatch(Text(content), @"<h3\b[^>]*>Black–Scholes and replication</h3>").ShouldBeTrue("the title is not an h3");
        PlainText(content).ShouldContain(En.Catalogue.Lab10Question);

        var meta = Regex.Match(content, @"<dl\b[^>]*>.*?</dl>", RegexOptions.Singleline);
        meta.Success.ShouldBeTrue("the meta line is not a definition list");
        var visible = Regex.Replace(meta.Value, """<dt\b[^>]*\bclass="sr-only"[^>]*>.*?</dt>""", string.Empty);
        PlainText(visible).ShouldBe(
            "Prerequisites: basic probability and the normal distribution; the Bachelier and Brownian motion lab helps · About 15 min");
    }

    [Fact]
    public async Task Get_Labs_Lab10CardPreview_PrerendersValueCurve()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/labs");
        var card = PreviewIslands(html).Single(island => island.Parameter("LabId").GetString() == "lab10");

        card.Marker.GetProperty("type").GetString().ShouldBe("webassembly");
        card.Parameter("Mode").GetInt32().ShouldBe((int)PreviewMode.Card);
        Regex.IsMatch(card.Html, """^\s*<a\b[^>]*\bhref="/labs/black-scholes-and-replication"[^>]*>""").ShouldBeTrue("the island does not render the card");

        // The Price tab in compact mode (spec Q-036): one SVG with the value curve, the payoff and
        // the marker at the hero query's defaults - no text, heading, pill, grid or caption.
        Regex.Matches(card.Html, @"<svg\b").Count.ShouldBe(1);
        var svg = StageSvg(card.Html);
        Tags(svg, "text").ShouldBeEmpty();
        card.Html.ShouldNotContain("data-heading");
        card.Html.ShouldNotContain("data-measure-pill");
        card.Html.ShouldNotContain("data-price-caption");
        card.Html.ShouldNotContain("data-strike");

        var session = Lab10Session.Open(En, LabCatalogue.Get("lab10").HeroQuery);
        session.Tab.ShouldBe(Lab10Tab.Price);
        var shown = session.Shown.ShouldNotBeNull();
        var price = Lab10ChartModel.From(shown.Snapshot, shown.Parameters, session.Computation).Price.ShouldNotBeNull();
        var (curve, payoff) = Lab10StageSvg.CurveAndPayoff(price);
        Tags(svg, "polyline").Single(tag => tag.Contains("data-value-curve")).ShouldContain($"points=\"{curve}\"");
        Tags(svg, "polyline").Single(tag => tag.Contains("data-payoff")).ShouldContain($"points=\"{payoff}\"");
        Tags(svg, "circle").ShouldHaveSingleItem().ShouldContain("data-marker");
        Encoding.UTF8.GetByteCount(svg).ShouldBeLessThanOrEqualTo(128 * 1024);
    }

    [Fact]
    public async Task Get_Labs_ListsLab11CardAfterLab10()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/labs");
        var main = Main(html);

        // LAB11 follows LAB10 in the Quantitative Finance group (spec Q-038, rule 4; DEC-239).
        var group = Regex.Match(main, """<h2\b[^>]*>Quantitative Finance</h2>(?<section>.*?)</section>""", RegexOptions.Singleline);
        group.Success.ShouldBeTrue("the group is not an h2");
        var section = group.Groups["section"].Value;
        Regex.Matches(section, """<a\b[^>]*\bhref="(?<href>/labs/[^"]*)"[^>]*>""").Select(match => match.Groups["href"].Value)
            .ShouldBe(["/labs/bachelier-and-brownian-motion", "/labs/sharpe-and-the-capm", "/labs/black-scholes-and-replication", "/labs/dupire-and-local-volatility", "/labs/heston-and-stochastic-volatility", "/labs/carr-madan-and-fft-pricing"]);

        var card = Regex.Match(section, """<a\b[^>]*\bhref="/labs/dupire-and-local-volatility"[^>]*>(?<content>.*?)</a>""", RegexOptions.Singleline);
        card.Success.ShouldBeTrue("LAB11's card is not one link to the lab");
        var content = card.Groups["content"].Value;
        Regex.IsMatch(content, """<div\b[^>]*\baria-hidden="true"[^>]*>\s*<div\b[^>]*>""").ShouldBeTrue("the preview is not decorative");
        Regex.IsMatch(Text(content), @"<h3\b[^>]*>Dupire and local volatility</h3>").ShouldBeTrue("the title is not an h3");
        PlainText(content).ShouldContain(PlainText(En.Catalogue.Lab11Question));

        var meta = Regex.Match(content, @"<dl\b[^>]*>.*?</dl>", RegexOptions.Singleline);
        meta.Success.ShouldBeTrue("the meta line is not a definition list");
        var visible = Regex.Replace(meta.Value, """<dt\b[^>]*\bclass="sr-only"[^>]*>.*?</dt>""", string.Empty);
        PlainText(visible).ShouldBe(
            "Prerequisites: partial derivatives and implied volatility; the Black–Scholes and replication lab helps · About 15 min");
    }

    [Fact]
    public async Task Get_Labs_Lab11CardPreview_SvgIsAtMost128KB()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/labs");
        var card = PreviewIslands(html).Single(island => island.Parameter("LabId").GetString() == "lab11");

        card.Marker.GetProperty("type").GetString().ShouldBe("webassembly");
        card.Parameter("Mode").GetInt32().ShouldBe((int)PreviewMode.Card);
        Regex.IsMatch(card.Html, """^\s*<a\b[^>]*\bhref="/labs/dupire-and-local-volatility"[^>]*>""").ShouldBeTrue("the island does not render the card");

        // The recovered heatmap in compact mode (spec Q-038, rule 4): one SVG with the cells and the
        // hatch under the card's own pattern id - no text, heading, scale, marker or slice - within
        // the card's budget.
        Regex.Matches(card.Html, @"<svg\b").Count.ShouldBe(1);
        var svg = StageSvg(card.Html);
        Tags(svg, "text").ShouldBeEmpty();
        Tags(svg, "pattern").ShouldHaveSingleItem().ShouldContain("id=\"lab11-card-hatch\"");
        Tags(svg, "rect").ShouldContain(tag => tag.Contains("data-hatch"));
        card.Html.ShouldNotContain("data-heading");
        card.Html.ShouldNotContain("data-scale");
        card.Html.ShouldNotContain("data-marker");
        card.Html.ShouldNotContain("data-chart=\"slice\"");
        Lab11Session.Open(En, LabCatalogue.Get("lab11").HeroQuery).Parameters.Surface.ShouldBe(Lab11Surface.Recovered);
        Encoding.UTF8.GetByteCount(svg).ShouldBeLessThanOrEqualTo(128 * 1024);
    }

    [Fact]
    public async Task Get_Labs_ListsLab12CardInQuantitativeFinance()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/labs");
        var main = Main(html);

        // LAB12 is last in the Quantitative Finance group (spec Q-040, rule 5; DEC-239), after LAB15 (DEC-449).
        var group = Regex.Match(main, """<h2\b[^>]*>Quantitative Finance</h2>(?<section>.*?)</section>""", RegexOptions.Singleline);
        group.Success.ShouldBeTrue("the group is not an h2");
        var section = group.Groups["section"].Value;
        Regex.Matches(section, """<a\b[^>]*\bhref="(?<href>/labs/[^"]*)"[^>]*>""").Select(match => match.Groups["href"].Value)
            .ShouldBe(["/labs/bachelier-and-brownian-motion", "/labs/sharpe-and-the-capm", "/labs/black-scholes-and-replication", "/labs/dupire-and-local-volatility", "/labs/heston-and-stochastic-volatility", "/labs/carr-madan-and-fft-pricing"]);

        var card = Regex.Match(section, """<a\b[^>]*\bhref="/labs/carr-madan-and-fft-pricing"[^>]*>(?<content>.*?)</a>""", RegexOptions.Singleline);
        card.Success.ShouldBeTrue("LAB12's card is not one link to the lab");
        var content = card.Groups["content"].Value;
        Regex.IsMatch(content, """<div\b[^>]*\baria-hidden="true"[^>]*>\s*<div\b[^>]*>""").ShouldBeTrue("the preview is not decorative");
        Regex.IsMatch(Text(content), @"<h3\b[^>]*>Carr–Madan and FFT pricing</h3>").ShouldBeTrue("the title is not an h3");
        PlainText(content).ShouldContain(PlainText(En.Catalogue.Lab12Question));

        var meta = Regex.Match(content, @"<dl\b[^>]*>.*?</dl>", RegexOptions.Singleline);
        meta.Success.ShouldBeTrue("the meta line is not a definition list");
        var visible = Regex.Replace(meta.Value, """<dt\b[^>]*\bclass="sr-only"[^>]*>.*?</dt>""", string.Empty);
        PlainText(visible).ShouldBe(
            "Prerequisites: first-year calculus, basic probability and complex numbers; the Black–Scholes and replication lab helps · About 15 min");
    }

    [Fact]
    public async Task Get_Labs_Lab12CardPreview_SvgIsAtMost128KB()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/labs");
        var card = PreviewIslands(html).Single(island => island.Parameter("LabId").GetString() == "lab12");

        card.Marker.GetProperty("type").GetString().ShouldBe("webassembly");
        card.Parameter("Mode").GetInt32().ShouldBe((int)PreviewMode.Card);
        Regex.IsMatch(card.Html, """^\s*<a\b[^>]*\bhref="/labs/carr-madan-and-fft-pricing"[^>]*>""").ShouldBeTrue("the island does not render the card");

        // The price chart in compact mode (spec Q-040, rule 5): one SVG with the analytic curve and
        // the FFT nodes under the card's own clip id - no text, Monte Carlo, K* marker or small
        // plots - within the card's budget.
        Regex.Matches(card.Html, @"<svg\b").Count.ShouldBe(1);
        var svg = StageSvg(card.Html);
        Tags(svg, "text").ShouldBeEmpty();
        Tags(svg, "clipPath").ShouldHaveSingleItem().ShouldContain("id=\"lab12-card-clip-price\"");
        Tags(svg, "polyline").ShouldContain(tag => tag.Contains("data-formula"));
        Tags(svg, "circle").ShouldContain(tag => tag.Contains("data-node"));
        card.Html.ShouldNotContain("data-monte-carlo");
        card.Html.ShouldNotContain("data-kstar");
        card.Html.ShouldNotContain("data-chart=\"error\"");
        card.Html.ShouldNotContain("data-chart=\"integrand\"");
        Lab12Session.Open(En, LabCatalogue.Get("lab12").HeroQuery).Parameters.Paths.ShouldBe(1_000);
        Encoding.UTF8.GetByteCount(svg).ShouldBeLessThanOrEqualTo(128 * 1024);
    }

    [Fact]
    public async Task Get_Labs_ListsLab13AfterLab05InProbabilityAndStatistics()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/labs");
        var main = Main(html);

        // The catalogue is a curriculum, not a timeline (DEC-449): LAB13 follows LAB05 in the
        // Probability & Statistics group.
        var group = Regex.Match(main, """<h2\b[^>]*>Probability &amp; Statistics</h2>(?<section>.*?)</section>""", RegexOptions.Singleline);
        group.Success.ShouldBeTrue("the group is not an h2");
        var section = group.Groups["section"].Value;
        Regex.Matches(section, """<a\b[^>]*\bhref="(?<href>/labs/[^"]*)"[^>]*>""").Select(match => match.Groups["href"].Value)
            .ShouldBe([
                "/labs/distributions", "/labs/law-of-large-numbers", "/labs/central-limit-theorem",
                "/labs/estimation-and-confidence-intervals", "/labs/hypothesis-tests",
                "/labs/joint-distributions-covariance-and-correlation", "/labs/linear-regression-and-least-squares",
                "/labs/random-walks", "/labs/monte-carlo"]);

        var card = Regex.Match(section, """<a\b[^>]*\bhref="/labs/joint-distributions-covariance-and-correlation"[^>]*>(?<content>.*?)</a>""", RegexOptions.Singleline);
        card.Success.ShouldBeTrue("LAB13's card is not one link to the lab");
        var content = card.Groups["content"].Value;
        Regex.IsMatch(content, """<div\b[^>]*\baria-hidden="true"[^>]*>\s*<div\b[^>]*>\s*<svg\b""").ShouldBeTrue("the preview is not decorative");
        Regex.IsMatch(content, @"<h3\b[^>]*>Joint distributions, covariance and correlation</h3>").ShouldBeTrue("the title is not an h3");
        PlainText(content).ShouldContain(PlainText(En.Catalogue.Lab13Question));

        var meta = Regex.Match(content, @"<dl\b[^>]*>.*?</dl>", RegexOptions.Singleline);
        meta.Success.ShouldBeTrue("the meta line is not a definition list");
        var visible = Regex.Replace(meta.Value, """<dt\b[^>]*\bclass="sr-only"[^>]*>.*?</dt>""", string.Empty);
        PlainText(visible).ShouldBe("Prerequisites: high-school algebra; the Distributions lab helps · About 10 min");
    }

    [Fact]
    public async Task Get_Labs_Lab13CardPreview_PrerendersCompletedScatterSvg()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/labs");
        var card = PreviewIslands(html).Single(island => island.Parameter("LabId").GetString() == "lab13");

        card.Marker.GetProperty("type").GetString().ShouldBe("webassembly");
        card.Parameter("Mode").GetInt32().ShouldBe((int)PreviewMode.Card);
        Regex.IsMatch(card.Html, """^\s*<a\b[^>]*\bhref="/labs/joint-distributions-covariance-and-correlation"[^>]*>""")
            .ShouldBeTrue("the island does not render the card");

        // The compact scatter alone (rule 7): one SVG, no text, no band, slice chart, caption,
        // axes or legend.
        Regex.Matches(card.Html, @"<svg\b").Count.ShouldBe(1);
        var svg = StageSvg(card.Html);
        Tags(svg, "text").ShouldBeEmpty();
        card.Html.ShouldNotContain("data-chart=");
        card.Html.ShouldNotContain("data-band");
        card.Html.ShouldNotContain("data-dots-in-slice");
        card.Html.ShouldNotContain("data-slice-");
        card.Html.ShouldNotContain("data-scatter-caption");

        // The Completed state of the hero query (v=1&s=3f9a01c2: the defaults, 500 points): the
        // drawn points in one group of circles, both marginal strips and the two ellipses.
        var session = Lab13Session.Open(En, LabCatalogue.Get("lab13").HeroQuery);
        session.Playback.RunToEnd();
        session.Refresh();
        var shown = session.Shown.ShouldNotBeNull();
        shown.Snapshot.Progress.ShouldBe(500);
        var model = Lab13ChartModel.From(shown.Snapshot, shown.Parameters, session.Computation, compact: true);
        var (outside, inside) = Lab13StageSvg.Dots(model, compact: true);
        outside.Length.ShouldBeGreaterThan(0);
        inside.ShouldBeEmpty();

        var dots = Regex.Match(svg, """<g\b[^>]*\bdata-dots\b[^>]*>(?<content>.*?)</g>""", RegexOptions.Singleline);
        dots.Success.ShouldBeTrue("the card has no dots");
        Tags(dots.Groups["content"].Value, "circle").Count.ShouldBe(outside.Length);
        var marginals = Regex.Match(svg, """<g\b[^>]*\bdata-marginals\b[^>]*>(?<content>.*?)</g>""", RegexOptions.Singleline);
        marginals.Success.ShouldBeTrue("the card has no marginal bars");
        Tags(marginals.Groups["content"].Value, "rect").Count.ShouldBe(Lab13StageSvg.MarginalBars(model).Length);
        Tags(svg, "path").Count(tag => tag.Contains("data-ellipse")).ShouldBe(2);
    }

    [Fact]
    public async Task Get_Labs_Lab13CardPreview_SvgIsAtMost128KB()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/labs");
        var card = PreviewIslands(html).Single(island => island.Parameter("LabId").GetString() == "lab13");

        // The card's SVG stand-in at the hero query stays within its budget.
        var svg = StageSvg(card.Html);
        Encoding.UTF8.GetByteCount(svg).ShouldBeLessThanOrEqualTo(128 * 1024);
    }

    [Fact]
    public async Task Get_Labs_Spanish_ShowsLab13CardInSpanish() =>
        await ShouldShowLab13CardIn("/es/labs", Spanish);

    [Fact]
    public async Task Get_Labs_Ukrainian_ShowsLab13CardInUkrainian() =>
        await ShouldShowLab13CardIn("/uk/labs", Ukrainian);

    // LAB13's card on a translated catalogue (rule 7, DEC-455): its title, question and
    // prerequisites in the page's language, after LAB05's card, its link going to the page in the
    // catalogue's language (LAB13 is offered in en, es and uk), with no hreflang.
    private async Task ShouldShowLab13CardIn(string path, QuantText text)
    {
        using var client = CreateAllLanguagesClient();

        var (status, html) = await GetAny(client, path);
        var main = Main(html);

        status.ShouldBe(HttpStatusCode.OK);
        text.Catalogue.Lab13Title.ShouldNotBe(En.Catalogue.Lab13Title);
        var titles = Regex.Matches(Text(main), """<h3\b[^>]*>(?<title>[^<]*)</h3>""").Select(match => match.Groups["title"].Value).ToList();
        titles.ShouldContain(text.Catalogue.Lab13Title);
        titles.IndexOf(text.Catalogue.Lab13Title).ShouldBe(titles.IndexOf(text.Catalogue.Lab05Title) + 1);

        var prefix = path[..path.IndexOf("/labs", StringComparison.Ordinal)];
        var card = Regex.Match(main, $$"""<a\b(?<attributes>[^>]*\bhref="{{prefix}}/labs/joint-distributions-covariance-and-correlation"[^>]*)>(?<content>.*?)</a>""", RegexOptions.Singleline);
        card.Success.ShouldBeTrue("LAB13's card does not link the page in the catalogue's language");
        card.Groups["attributes"].Value.ShouldNotContain("hreflang=");
        var content = card.Groups["content"].Value;
        PlainText(content).ShouldContain(PlainText(text.Catalogue.Lab13Question));
        PlainText(content).ShouldNotContain(PlainText(En.Catalogue.Lab13Question));
        var meta = Regex.Match(content, @"<dl\b[^>]*>.*?</dl>", RegexOptions.Singleline);
        meta.Success.ShouldBeTrue("the meta line is not a definition list");
        PlainText(meta.Value).ShouldContain(PlainText(text.Catalogue.Lab13Prerequisites));
    }

    [Fact]
    public async Task Get_Home_FeaturesThreeLabsWithoutLab12AndHeroStaysLab01()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/");
        var islands = PreviewIslands(html);

        // The hero is LAB01's, and the primary action goes to LAB01 (DEC-71).
        islands[0].Parameter("LabId").GetString().ShouldBe("lab01");
        islands[0].Parameter("Mode").GetInt32().ShouldBe((int)PreviewMode.Hero);
        Regex.IsMatch(Main(html), """<a\b[^>]*\bhref="/labs/distributions"[^>]*>Start with Distributions</a>""")
            .ShouldBeTrue("the primary action is not LAB01's");

        // "Start here": the first three built labs, in lab order; LAB04 to LAB12 are not featured
        // (DEC-91, DEC-122, DEC-147, DEC-169, DEC-222, DEC-239).
        var cards = islands.Skip(1).ToList();
        cards.ShouldAllBe(card => card.Parameter("Mode").GetInt32() == (int)PreviewMode.Card);
        cards.Select(card => card.Parameter("LabId").GetString()).ShouldBe(["lab01", "lab02", "lab03"]);
        Main(html).ShouldNotContain("href=\"/labs/estimation-and-confidence-intervals\"");
        Main(html).ShouldNotContain("href=\"/labs/hypothesis-tests\"");
        Main(html).ShouldNotContain("href=\"/labs/random-walks\"");
        Main(html).ShouldNotContain("href=\"/labs/monte-carlo\"");
        Main(html).ShouldNotContain("href=\"/labs/bachelier-and-brownian-motion\"");
        Main(html).ShouldNotContain("href=\"/labs/sharpe-and-the-capm\"");
        Main(html).ShouldNotContain("href=\"/labs/black-scholes-and-replication\"");
        Main(html).ShouldNotContain("href=\"/labs/dupire-and-local-volatility\"");
        Main(html).ShouldNotContain("href=\"/labs/carr-madan-and-fft-pricing\"");
        Regex.IsMatch(cards[1].Html, """^\s*<a\b[^>]*\bhref="/labs/law-of-large-numbers"[^>]*>""").ShouldBeTrue("LAB02's card does not link the lab");
        Regex.IsMatch(cards[2].Html, """^\s*<a\b[^>]*\bhref="/labs/central-limit-theorem"[^>]*>""").ShouldBeTrue("LAB03's card does not link the lab");
    }

    [Theory]
    [InlineData(
        "/",
        "Quant - interactive labs for probability, statistics and quant finance",
        "Interactive labs for probability, statistics and quantitative finance. Change a parameter, watch the model respond, and share any state with a link.")]
    [InlineData(
        "/labs",
        "Labs - Quant",
        "All Quant labs: interactive models of probability, statistics and quantitative finance, each with its prerequisites and estimated time.")]
    [InlineData(
        "/methodology",
        "Methodology - Quant",
        "How Quant generates random numbers, keeps every result reproducible from a link, computes statistics and histograms, and how accurate the numbers are.")]
    [InlineData(
        "/about",
        "About - Quant",
        "What Quant is, what is available now, what comes next, and the papers and sources behind it.")]
    public async Task Get_ShellPages_CarryTitleDescriptionNoindexNonceAndPrivateNoCache(string path, string title, string description)
    {
        using var client = CreateClient();

        using var response = await client.GetAsync(path, Cancellation);
        var html = await response.Content.ReadAsStringAsync(Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        html.ShouldContain("<html lang=\"en\">");
        Regex.Matches(html, @"<title>(?<title>[^<]*)</title>").Select(match => Text(match.Groups["title"].Value))
            .ShouldBe([title]);
        Regex.Matches(html, """<meta\s+name="description"\s+content="(?<content>[^"]*)"\s*/?>""")
            .Select(match => Text(match.Groups["content"].Value))
            .ShouldBe([description]);
        Regex.IsMatch(html, """<meta\s+name="robots"\s+content="noindex"\s*/?>""")
            .ShouldBeTrue("the robots noindex meta is not in the page");

        var nonce = NonceFromHeader(response);
        BootScriptNonce(html).ShouldBe(nonce);
        ImportMapNonce(html)?.ShouldBe(nonce);
        ShouldBePrivateAndNoCache(response);
        response.Headers.Contains("Set-Cookie").ShouldBeFalse();
    }
}
