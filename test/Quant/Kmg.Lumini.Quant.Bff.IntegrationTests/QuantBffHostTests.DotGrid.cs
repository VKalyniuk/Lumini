using System.Text.RegularExpressions;

namespace Kmg.Lumini.Quant.Bff.IntegrationTests;

// The SVG stand-in's dot grid (spec Q-056, rules 1, 2, 4, 5, 7): a gridded plot's relative wrapper
// opens with one ChartDotGrid overlay and then its positioned plot <svg>; LAB11, LAB05's families
// plot, the catalogue cards and every compact stage draw none; no plot keeps a tick hairline; a
// plot whose canvas fades the grid under bars draws one fade path, one subpath per bar.
public partial class QuantBffHostTests
{
    // A gridded plot (rules 2, 4): its relative wrapper, the overlay first with its inset, then the
    // plot's svg, positioned.
    private static readonly Regex GriddedPlot = new(
        """<div\b[^>]*\bclass="relative\b[^"]*"[^>]*>\s*"""
        + """<div aria-hidden="true" data-dot-grid class="quant-dot-grid pointer-events-none absolute" style="top:-0.75px; right:-0.75px; bottom:0.75px; left:0.75px"></div>\s*"""
        + """<svg\b[^>]*\bclass="relative\b""",
        RegexOptions.Compiled);

    private static readonly Regex DotGrid = new("""\bdata-dot-grid\b""", RegexOptions.Compiled);

    // A tick hairline: an SVG line in the border colour.
    private static readonly Regex Hairline = new("""<line\b[^>]*\bclass="[^"]*\bstroke-border\b""", RegexOptions.Compiled);

    // A bar a canvas fades the grid under: LAB01-LAB10's data-bar, LAB06's data-time-bar and LAB08's
    // data-increment-bar, drawn (a height above 0).
    private static readonly Regex Bar = new(
        """<rect\b[^>]*\sdata-(?:bar|time-bar|increment-bar)(?=[\s=/>])[^>]*>""", RegexOptions.Compiled);

    private static readonly Regex GridFade = new("""<path data-grid-fade d="(?<d>[^"]*)"[^>]*>""", RegexOptions.Compiled);

    // LAB01's sample strip: an <svg> under the plot on the strip's viewBox, whose baseline is no
    // tick hairline (rule 5).
    private const string StripViewBox = "viewBox=\"0 0 800 24\"";

    // Every lab at its default state, LAB10 also on its other tabs, with its number of gridded plots
    // (rule 1): LAB11 has none, LAB05's families plot none.
    private static readonly (string Route, int Plots)[] Stages =
    [
        ("/labs/distributions", 1),
        ("/labs/law-of-large-numbers", 2),
        ("/labs/central-limit-theorem", 2),
        ("/labs/estimation-and-confidence-intervals", 3),
        ("/labs/hypothesis-tests", 2),
        ("/labs/random-walks", 3),
        ("/labs/monte-carlo", 3),
        ("/labs/bachelier-and-brownian-motion", 2),
        ("/labs/bachelier-and-brownian-motion?incr=on", 4),
        ("/labs/sharpe-and-the-capm", 3),
        ("/labs/black-scholes-and-replication", 1),
        ("/labs/black-scholes-and-replication?tab=price", 1),
        ("/labs/black-scholes-and-replication?tab=monte-carlo", 2),
        ("/labs/black-scholes-and-replication?tab=hedging", 5),
        ("/labs/dupire-and-local-volatility", 0),
        ("/labs/carr-madan-and-fft-pricing", 3),
    ];

    public static TheoryData<string, int> GriddedStages => new(Stages);

    public static TheoryData<string> StageRoutes => new(Stages.Select(stage => stage.Route));

    // The bar labs at a state with bars: the defaults where they have bars, else a query of the
    // lab's own tests (LAB05's from QuantBffHostTests.Lab05, LAB10's from .Lab10).
    public static TheoryData<string> BarStages => new()
    {
        "/labs/distributions?dist=exp&lambda=2&n=200&t=150&s=00c0ffee",
        "/labs/distributions?dist=binom&m=30&p=0.4&t=10",
        "/labs/central-limit-theorem?dist=normal&mu=1&sigma=2&n=5&reps=300&show=mean&t=200&s=00c0ffee",
        "/labs/hypothesis-tests" + Lab05StageBandsQuery,
        "/labs/random-walks",
        "/labs/monte-carlo?n=2000&reps=20&t=2000",
        "/labs/bachelier-and-brownian-motion?incr=on",
        "/labs/black-scholes-and-replication?" + Lab10SmallMonteCarlo,
        "/labs/black-scholes-and-replication?tab=hedging",
    };

    [Theory]
    [MemberData(nameof(GriddedStages))]
    public async Task Get_LabStage_GriddedPlotsHaveOneDotGrid(string route, int plots)
    {
        var html = await GetLabPage(route);

        DotGrid.Matches(html).Count.ShouldBe(plots, $"{route}: not one dot grid per gridded plot");
        GriddedPlot.Matches(html).Count.ShouldBe(plots, $"{route}: a dot grid is not its wrapper's first child before a positioned plot svg");
    }

    [Fact]
    public async Task Get_LabStage_UngriddedPlotsHaveNone()
    {
        var lab11 = await GetLabPage("/labs/dupire-and-local-volatility");
        DotGrid.IsMatch(lab11).ShouldBeFalse("LAB11 draws a dot grid");

        using var client = CreateClient();
        var (response, html) = await GetHypothesisTests(client);
        using var _ = response;
        var island = Lab05IslandHtml(html);
        DotGrid.IsMatch(Lab05Chart(island, "families")).ShouldBeFalse("LAB05's families plot draws a dot grid");
        DotGrid.Matches(Lab05Chart(island, "tests")).Count.ShouldBe(1);
        DotGrid.Matches(Lab05Chart(island, "power")).Count.ShouldBe(1);
    }

    [Theory]
    [MemberData(nameof(StageRoutes))]
    public async Task Get_LabStage_NoTickHairlines(string route)
    {
        var html = await GetLabPage(route);

        foreach (var svg in OuterSvgs(html).Where(svg => !OpeningTag(svg).Contains(StripViewBox, StringComparison.Ordinal)))
        {
            Hairline.IsMatch(svg).ShouldBeFalse($"{route}: a plot keeps a tick hairline: {OpeningTag(svg)}");
        }
    }

    [Theory]
    [MemberData(nameof(BarStages))]
    public async Task Get_LabStage_BarPlotsHaveOneFadeSubpathPerBar(string route)
    {
        var html = await GetLabPage(route);

        var total = 0;
        foreach (var svg in OuterSvgs(html))
        {
            var bars = DrawnBars(svg);
            total += bars;
            ShouldFadeUnderBars(svg, bars, route);
        }

        total.ShouldBeGreaterThan(0, $"{route}: the state draws no bars");
    }

    [Fact]
    public async Task Get_Home_HeroHasDotGridAndFade()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/");

        GriddedPlot.Matches(html).Count.ShouldBe(1, "the hero is not the one gridded plot on the home page");
        DotGrid.Matches(html).Count.ShouldBe(1);
        var hero = OuterSvgs(html).Where(svg => GridFade.IsMatch(svg)).ShouldHaveSingleItem("the hero's plot draws no fade");
        var bars = DrawnBars(hero);
        bars.ShouldBeGreaterThan(0);
        ShouldFadeUnderBars(hero, bars, "/");
    }

    [Fact]
    public async Task Get_Labs_CardsHaveNoGrid()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/labs");
        var cards = PreviewIslands(html);

        cards.Count.ShouldBe(15);
        foreach (var card in cards)
        {
            DotGrid.IsMatch(card.Html).ShouldBeFalse("a card draws a dot grid");
            GridFade.IsMatch(card.Html).ShouldBeFalse("a card draws a grid fade");
            Hairline.IsMatch(card.Html).ShouldBeFalse("a card keeps a tick hairline");
        }
    }

    // The drawn bars of a plot svg: those of a height above 0.
    private static int DrawnBars(string svg) =>
        Bar.Matches(svg).Count(bar => !bar.Value.Contains("height=\"0\"", StringComparison.Ordinal));

    // Rule 7: a plot with bars draws one fade path with one closed subpath per bar, as the first
    // data fill; a plot with none draws no fade.
    private static void ShouldFadeUnderBars(string svg, int bars, string route)
    {
        var fades = GridFade.Matches(svg);
        if (bars == 0)
        {
            fades.ShouldBeEmpty($"{route}: a plot with no bars draws a fade");
            return;
        }

        var fade = fades.ShouldHaveSingleItem($"{route}: a plot with bars has not exactly one fade");
        var d = fade.Groups["d"].Value;
        Regex.Matches(d, "M").Count.ShouldBe(bars, $"{route}: not one fade subpath per bar");
        Regex.Matches(d, "Z").Count.ShouldBe(bars, $"{route}: a fade subpath is not closed");
        fade.Value.ShouldContain("class=\"fill-surface ");
        var first = Bar.Match(svg).Index;
        fade.Index.ShouldBeLessThan(first, $"{route}: the fade is not drawn before the bars");
    }

    // Every outermost <svg> element of some HTML, nested ones inside it; a self-closed one is whole.
    private static List<string> OuterSvgs(string html)
    {
        var svgs = new List<string>();
        var depth = 0;
        var start = 0;
        foreach (Match tag in Regex.Matches(html, """<svg\b[^>]*>|</svg>"""))
        {
            if (tag.Value == "</svg>")
            {
                depth--;
                if (depth == 0)
                {
                    svgs.Add(html[start..(tag.Index + tag.Length)]);
                }
            }
            else if (tag.Value.EndsWith("/>", StringComparison.Ordinal))
            {
                if (depth == 0)
                {
                    svgs.Add(tag.Value);
                }
            }
            else
            {
                if (depth == 0)
                {
                    start = tag.Index;
                }

                depth++;
            }
        }

        return svgs;
    }

    private static string OpeningTag(string svg) => svg[..(svg.IndexOf('>', StringComparison.Ordinal) + 1)];
}
