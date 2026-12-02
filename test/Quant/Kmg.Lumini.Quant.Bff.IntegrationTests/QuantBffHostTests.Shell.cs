using System.Net;
using System.Text.RegularExpressions;

namespace Kmg.Lumini.Quant.Bff.IntegrationTests;

// The shell every page shares (spec Q-007, top bar and footer, DEC-35): the Labs menu fed by
// LabCatalogue, the Methodology link by breakpoint, aria-current on the current page's links,
// and the footer.
public partial class QuantBffHostTests
{
    private static readonly Regex Link = new(
        """<a\b(?<attributes>[^>]*)>(?<text>[^<]*)</a>""", RegexOptions.Compiled);

    private static string TopBar(string html)
    {
        var header = Regex.Match(html, @"<header\b.*?</header>", RegexOptions.Singleline);
        header.Success.ShouldBeTrue("the top bar is not in the page");
        return header.Value;
    }

    private static string Attribute(string attributes, string name)
    {
        var match = Regex.Match(attributes, $"\\b{Regex.Escape(name)}=\"(?<value>[^\"]*)\"");
        return match.Success ? Text(match.Groups["value"].Value) : string.Empty;
    }

    // Every link in the fragment as (href, text, aria-current, class), decoded.
    private static IReadOnlyList<(string Href, string Text, string Current, string Class)> Links(string html) =>
        Link.Matches(html)
            .Select(link => (
                Attribute(link.Groups["attributes"].Value, "href"),
                Text(link.Groups["text"].Value).Trim(),
                Attribute(link.Groups["attributes"].Value, "aria-current"),
                Attribute(link.Groups["attributes"].Value, "class")))
            .ToList();

    [Fact]
    public async Task Get_Page_TopBarHasAllLabsMethodologyAndCatalogueLabs()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/");
        var bar = TopBar(html);

        // The Labs menu: a native popover opened by its button.
        Regex.IsMatch(bar, """<button\b[^>]*\bpopovertarget="quant-labs-menu"[^>]*>\s*Labs\s*</button>""")
            .ShouldBeTrue("the Labs button is not in the top bar");
        var menu = Regex.Match(bar, """<nav\b[^>]*\bid="quant-labs-menu"[^>]*>(?<items>.*?)</nav>""", RegexOptions.Singleline);
        menu.Success.ShouldBeTrue("the Labs menu is not in the top bar");
        Regex.IsMatch(menu.Value, """^<nav\b[^>]*\spopover[\s=>]""").ShouldBeTrue("the Labs menu is not a popover");
        var items = menu.Groups["items"].Value;

        // "All labs" first, then a divider, then the built labs under their group labels, then the
        // Methodology item shown only below 400 px; the menu ends at LAB10 under Quantitative
        // Finance (DEC-222, DEC-239).
        var menuLinks = Links(items);
        menuLinks.Select(link => (link.Href, link.Text))
            .ShouldBe([
                ("/labs", "All labs"),
                ("/labs/distributions", "Distributions"),
                ("/labs/law-of-large-numbers", "Law of large numbers"),
                ("/labs/central-limit-theorem", "Central limit theorem"),
                ("/labs/estimation-and-confidence-intervals", "Estimation and confidence intervals"),
                ("/labs/hypothesis-tests", "Hypothesis tests"),
                ("/labs/joint-distributions-covariance-and-correlation", "Joint distributions, covariance and correlation"),
                ("/labs/linear-regression-and-least-squares", "Linear regression and least squares"),
                ("/labs/random-walks", "Random walks"),
                ("/labs/monte-carlo", "Monte Carlo"),
                ("/labs/bachelier-and-brownian-motion", "Bachelier and Brownian motion"),
                ("/labs/sharpe-and-the-capm", "Sharpe and the CAPM"),
                ("/labs/black-scholes-and-replication", "Black–Scholes and replication"),
                ("/labs/dupire-and-local-volatility", "Dupire and local volatility"),
                ("/labs/heston-and-stochastic-volatility", "Heston and stochastic volatility"),
                ("/labs/carr-madan-and-fft-pricing", "Carr–Madan and FFT pricing"),
                ("/methodology", "Methodology"),
            ]);
        var divider = Regex.Match(items, """<li\b[^>]*\brole="separator"[^>]*>""");
        divider.Success.ShouldBeTrue("the Labs menu has no divider");
        divider.Index.ShouldBeGreaterThan(items.IndexOf("All labs", StringComparison.Ordinal));
        var groupLabel = items.IndexOf("Probability &amp; Statistics", StringComparison.Ordinal);
        groupLabel.ShouldBeGreaterThan(divider.Index, "the group label is not after the divider");
        groupLabel.ShouldBeLessThan(items.IndexOf("/labs/distributions", StringComparison.Ordinal));
        var financeLabel = items.IndexOf("Quantitative Finance", StringComparison.Ordinal);
        financeLabel.ShouldBeGreaterThan(items.IndexOf("/labs/monte-carlo", StringComparison.Ordinal), "Quantitative Finance is not after LAB07");
        financeLabel.ShouldBeLessThan(items.IndexOf("/labs/bachelier-and-brownian-motion", StringComparison.Ordinal));
        var menuMethodology = Regex.Match(items, """<li\b[^>]*\bclass="(?<class>[^"]*)"[^>]*>\s*<a\b[^>]*\bhref="/methodology"[^>]*>""");
        menuMethodology.Success.ShouldBeTrue("the menu's Methodology item is not a list item with a class");
        menuMethodology.Groups["class"].Value.Split(' ').ShouldContain("sm:hidden");

        // The Methodology link in the bar, outside the menu, shown from 640 px.
        var barLinks = Links(bar.Replace(menu.Value, string.Empty, StringComparison.Ordinal));
        var barMethodology = barLinks.Where(link => link.Href == "/methodology").ShouldHaveSingleItem();
        barMethodology.Text.ShouldBe("Methodology");
        barMethodology.Class.Split(' ').ShouldContain("hidden");
        barMethodology.Class.Split(' ').ShouldContain("sm:inline");

        // The order in the bar: logo, Labs, Methodology, then the Display button.
        var logo = bar.IndexOf("href=\"/\"", StringComparison.Ordinal);
        var labs = bar.IndexOf("popovertarget=\"quant-labs-menu\"", StringComparison.Ordinal);
        var afterMenu = bar.IndexOf(menu.Value, StringComparison.Ordinal) + menu.Value.Length;
        var methodology = bar.IndexOf("href=\"/methodology\"", afterMenu, StringComparison.Ordinal);
        var display = bar.IndexOf("id=\"quant-display\"", StringComparison.Ordinal);
        logo.ShouldBeInRange(0, labs);
        labs.ShouldBeLessThan(afterMenu);
        methodology.ShouldBeGreaterThan(afterMenu);
        methodology.ShouldBeLessThan(display);
    }

    private static readonly Regex DisplayButtonPattern = new(
        """<button\b(?<attributes>[^>]*\bpopovertarget="quant-display"[^>]*)>\s*Display\s*</button>""", RegexOptions.Compiled);

    // The Display popover's opening tag and its inner HTML (it holds only divs, spans, buttons and svg).
    private static (string Tag, string Inner) DisplayPopover(string html)
    {
        var bar = TopBar(html);
        var open = Regex.Match(bar, """<div\b[^>]*\bid="quant-display"[^>]*>""");
        open.Success.ShouldBeTrue("the Display popover is not in the top bar");
        var depth = 0;
        foreach (Match tag in Regex.Matches(bar[open.Index..], """<div\b[^>]*>|</div>"""))
        {
            depth += tag.Value.StartsWith("</", StringComparison.Ordinal) ? -1 : 1;
            if (depth == 0)
            {
                var start = open.Index + open.Length;
                return (open.Value, bar[start..(open.Index + tag.Index)]);
            }
        }

        throw new InvalidOperationException("the Display popover is not closed");
    }

    private static MatchCollection DisplayItems(string inner) =>
        Regex.Matches(inner, """<button\b(?<attributes>[^>]*)>(?<content>.*?)</button>""", RegexOptions.Singleline);

    [Fact]
    public async Task Get_Page_DisplayButtonShownAtEveryWidth()
    {
        using var client = CreateClient();

        var bar = TopBar(await GetPage(client, "/"));

        var button = DisplayButtonPattern.Match(bar);
        button.Success.ShouldBeTrue("the Display button is not in the top bar");
        var classes = Attribute(button.Groups["attributes"].Value, "class").Split(' ');
        classes.ShouldNotContain("md:hidden");
        classes.ShouldNotContain("hidden");
        button.Value.ShouldNotContain("<svg");
    }

    [Fact]
    public async Task Get_Page_DisplayPopoverHasNoInlineLayoutClasses()
    {
        using var client = CreateClient();

        var (tag, _) = DisplayPopover(await GetPage(client, "/"));

        tag.ShouldMatch("""\spopover[\s=>]""");
        var classes = Attribute(tag, "class").Split(' ');
        classes.ShouldContain("quant-popover");
        classes.ShouldContain("quant-popover-end");
        classes.ShouldContain("flex-col");
        classes.Where(token => token.StartsWith("md:", StringComparison.Ordinal)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Get_Page_ThemeAndMotionChoicesOnlyInsideDisplayPopover()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/");
        var bar = TopBar(html);
        var (_, inner) = DisplayPopover(html);

        var outside = bar.Replace(inner, string.Empty, StringComparison.Ordinal);
        outside.ShouldNotContain("data-theme-choice");
        outside.ShouldNotContain("data-motion-choice");
        Regex.Matches(inner, "data-theme-choice=").Count.ShouldBe(3);
        Regex.Matches(inner, "data-motion-choice=").Count.ShouldBe(3);
    }

    [Fact]
    public async Task Get_Page_DisplayPopoverHasThemeThenMotionSectionsDividedOnce()
    {
        using var client = CreateClient();

        var (_, inner) = DisplayPopover(await GetPage(client, "/"));

        var separators = Regex.Matches(inner, """<div\b[^>]*\brole="separator"[^>]*>""");
        separators.Count.ShouldBe(1);
        var classes = Attribute(separators[0].Value, "class").Split(' ');
        classes.ShouldContain("my-1");
        classes.ShouldContain("border-t");
        classes.ShouldContain("border-border");
        var theme = inner.IndexOf("id=\"quant-theme-label\"", StringComparison.Ordinal);
        var motion = inner.IndexOf("id=\"quant-motion-label\"", StringComparison.Ordinal);
        theme.ShouldBeGreaterThan(-1);
        theme.ShouldBeLessThan(separators[0].Index);
        separators[0].Index.ShouldBeLessThan(motion);
        inner.TrimStart().ShouldStartWith("<div");
        inner.TrimEnd().ShouldEndWith("</div>");
    }

    [Fact]
    public async Task Get_Page_DisplaySectionsAreGroupsNamedByTheirHeadings()
    {
        using var client = CreateClient();

        var (_, inner) = DisplayPopover(await GetPage(client, "/"));

        foreach (var (id, text) in new[] { ("quant-theme-label", "Theme"), ("quant-motion-label", "Motion") })
        {
            var heading = Regex.Match(inner, $"""<span\b(?<attributes>[^>]*\bid="{id}"[^>]*)>\s*(?<text>[^<]*?)\s*</span>""");
            heading.Success.ShouldBeTrue($"the {text} heading is not in the popover");
            heading.Groups["text"].Value.ShouldBe(text);
            Attribute(heading.Groups["attributes"].Value, "class").Split(' ').ShouldBe(
                ["block", "px-3", "pb-1", "pt-2", "text-caption", "tracking-label", "case-label", "text-text-muted"], ignoreOrder: true);
            Regex.IsMatch(inner, $"""<div\b[^>]*\brole="group"[^>]*\baria-labelledby="{id}"[^>]*>""")
                .ShouldBeTrue($"the {text} items are not a group named by the heading");
        }
    }

    [Fact]
    public async Task Get_Page_DisplayItemsAreButtonsInOrderWithSystemPressed()
    {
        using var client = CreateClient();

        var (_, inner) = DisplayPopover(await GetPage(client, "/"));

        var items = DisplayItems(inner)
            .Select(item => (
                Type: Attribute(item.Groups["attributes"].Value, "type"),
                Theme: Attribute(item.Groups["attributes"].Value, "data-theme-choice"),
                Motion: Attribute(item.Groups["attributes"].Value, "data-motion-choice"),
                Pressed: Attribute(item.Groups["attributes"].Value, "aria-pressed"),
                Text: Regex.Replace(item.Groups["content"].Value, "<svg.*?</svg>", string.Empty, RegexOptions.Singleline).Trim()))
            .ToList();
        items.ShouldAllBe(item => item.Type == "button");
        items.Select(item => (item.Theme + item.Motion, item.Text, item.Pressed)).ShouldBe([
            ("system", "System", "true"), ("light", "Light", "false"), ("dark", "Dark", "false"),
            ("system", "System", "true"), ("reduce", "Reduced", "false"), ("full", "Full", "false"),
        ]);
        items.Take(3).ShouldAllBe(item => item.Theme.Length > 0);
        items.Skip(3).ShouldAllBe(item => item.Motion.Length > 0);
        inner.ShouldNotContain("role=\"menu");
        inner.ShouldNotContain("menuitemradio");
    }

    [Fact]
    public async Task Get_Page_DisplayItemsHaveHiddenCheckShownByAriaPressed()
    {
        using var client = CreateClient();

        var (_, inner) = DisplayPopover(await GetPage(client, "/"));

        var items = DisplayItems(inner);
        items.Count.ShouldBe(6);
        foreach (Match item in items)
        {
            var content = item.Groups["content"].Value.TrimStart();
            content.ShouldStartWith("<svg", Case.Sensitive, "the check is not the item's first child");
            var svg = Regex.Match(content, """<svg\b(?<attributes>[^>]*)>""");
            Attribute(svg.Groups["attributes"].Value, "aria-hidden").ShouldBe("true");
            var classes = Attribute(svg.Groups["attributes"].Value, "class").Split(' ');
            classes.ShouldContain("invisible");
            classes.ShouldContain("group-aria-pressed:visible");
            classes.ShouldContain("size-4");
            Attribute(item.Groups["attributes"].Value, "class").Split(' ').ShouldContain("group");
        }
    }

    [Fact]
    public async Task Get_Page_DisplayItemsUseMenuItemLookWithStrongChosenLabel()
    {
        using var client = CreateClient();

        var (_, inner) = DisplayPopover(await GetPage(client, "/"));

        foreach (Match item in DisplayItems(inner))
        {
            var classes = Attribute(item.Groups["attributes"].Value, "class").Split(' ');
            foreach (var token in new[] { "block", "w-full", "rounded-small", "px-3", "py-2", "text-left", "text-text", "hover:bg-bg", "aria-pressed:font-strong" })
            {
                classes.ShouldContain(token);
            }
        }
    }

    // Every page the shell renders, a 404 included (spec Q-027, rule 11).
    public static TheoryData<string> AllPages() =>
    [
        "/",
        "/labs",
        "/labs/distributions",
        "/labs/law-of-large-numbers",
        "/labs/central-limit-theorem",
        "/labs/estimation-and-confidence-intervals",
        "/labs/hypothesis-tests",
        "/labs/random-walks",
        "/labs/monte-carlo",
        "/labs/bachelier-and-brownian-motion",
        "/labs/sharpe-and-the-capm",
        "/methodology",
        "/about",
        "/no-such-page",
    ];

    [Theory]
    [InlineData("/labs/distributions", "lab01")]
    [InlineData("/labs/law-of-large-numbers", "lab02")]
    [InlineData("/labs/central-limit-theorem", "lab03")]
    [InlineData("/labs/estimation-and-confidence-intervals", "lab04")]
    [InlineData("/labs/hypothesis-tests", "lab05")]
    [InlineData("/labs/random-walks", "lab06")]
    [InlineData("/labs/monte-carlo", "lab07")]
    [InlineData("/labs/bachelier-and-brownian-motion", "lab08")]
    [InlineData("/labs/sharpe-and-the-capm", "lab09")]
    public async Task Get_LabPages_ExplanationLeftColumnIsOneWrapper(string path, string prefix)
    {
        using var client = CreateClient();

        var html = await GetAnyPage(client, path);

        // From 1200 px the explanation is two stacked columns (spec Q-027, rule 11, Review UI-1):
        // What you see over Theory in one wrapper in the explain area, Try this over Caveats.
        ExplanationColumnsShouldBeLaidOut(html, prefix);
    }

    // What you see and Theory stand, in that order, in one <div class="quant-lab-explain
    // [grid-area:explain]"> and carry no grid area of their own; Try this and Caveats follow it in
    // their own grid areas; all four carry .quant-lab-prose and not max-w-prose.
    private static void ExplanationColumnsShouldBeLaidOut(string html, string prefix)
    {
        int SectionAt(string block, out string[] classes)
        {
            var section = Regex.Match(html, $"""<section\b(?<attributes>[^>]*\baria-labelledby="{prefix}-{block}-heading"[^>]*)>""");
            section.Success.ShouldBeTrue($"the {block} section is not in the page");
            classes = ClassTokens(section.Groups["attributes"].Value);
            classes.ShouldContain("quant-lab-prose", $"the {block} section does not carry quant-lab-prose");
            classes.ShouldNotContain("max-w-prose", $"the {block} section still carries max-w-prose");
            return section.Index;
        }

        var wrapper = Regex.Match(html, """<div\b(?<attributes>[^>]*\bquant-lab-explain\b[^>]*)>""");
        wrapper.Success.ShouldBeTrue("the explanation wrapper is not in the page");
        var wrapperClasses = ClassTokens(wrapper.Groups["attributes"].Value);
        wrapperClasses.ShouldContain("quant-lab-explain");
        wrapperClasses.ShouldContain("[grid-area:explain]", "the explanation wrapper is not in the explain area");
        Regex.Matches(html, """<div\b[^>]*\bquant-lab-explain\b""").Count.ShouldBe(1, "the page has more than one explanation wrapper");

        // The wrapper's closing tag: the </div> that brings the nesting depth back to zero.
        var depth = 0;
        var wrapperEnd = -1;
        foreach (Match tag in Regex.Matches(html[wrapper.Index..], """<div\b[^>]*>|</div>"""))
        {
            depth += tag.Value.StartsWith("</", StringComparison.Ordinal) ? -1 : 1;
            if (depth == 0)
            {
                wrapperEnd = wrapper.Index + tag.Index;
                break;
            }
        }
        wrapperEnd.ShouldBeGreaterThan(wrapper.Index, "the explanation wrapper is not closed");

        var whatYouSee = SectionAt("whatyousee", out var whatYouSeeClasses);
        var theory = SectionAt("theory", out var theoryClasses);
        var tryThis = SectionAt("trythis", out var tryThisClasses);
        var caveats = SectionAt("caveats", out var caveatsClasses);

        whatYouSee.ShouldBeGreaterThan(wrapper.Index, "What you see is not inside the explanation wrapper");
        theory.ShouldBeGreaterThan(whatYouSee, "Theory does not follow What you see");
        theory.ShouldBeLessThan(wrapperEnd, "Theory is not inside the explanation wrapper");
        tryThis.ShouldBeGreaterThan(wrapperEnd, "Try this is not after the explanation wrapper");
        caveats.ShouldBeGreaterThan(tryThis, "Caveats does not follow Try this");

        whatYouSeeClasses.ShouldNotContain(token => token.StartsWith("[grid-area:", StringComparison.Ordinal), "What you see carries a grid area of its own");
        theoryClasses.ShouldNotContain(token => token.StartsWith("[grid-area:", StringComparison.Ordinal), "Theory carries a grid area of its own");
        tryThisClasses.ShouldContain("[grid-area:trythis]", "Try this is not in its grid area");
        caveatsClasses.ShouldContain("[grid-area:caveats]", "Caveats is not in its grid area");
    }

    // The page's markup whatever its status: a 404 renders the not-found page in the shell.
    private async Task<string> GetAnyPage(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path, Cancellation);
        response.StatusCode.ShouldBeOneOf(HttpStatusCode.OK, HttpStatusCode.NotFound);
        return await response.Content.ReadAsStringAsync(Cancellation);
    }

    private static string[] ClassTokens(string attributes) =>
        Attribute(attributes, "class").Split(' ', StringSplitOptions.RemoveEmptyEntries);

    // The content of <main>, between its opening and closing tags.
    private static string MainContent(string html)
    {
        var main = Regex.Match(html, @"<main\b[^>]*>(?<content>.*)</main>", RegexOptions.Singleline);
        main.Success.ShouldBeTrue("<main> is not in the page");
        return main.Groups["content"].Value;
    }

    [Theory]
    [MemberData(nameof(AllPages))]
    public async Task Get_AnyPage_HeaderMainAndFooterUseOneFrame(string path)
    {
        using var client = CreateClient();

        var html = await GetAnyPage(client, path);

        // The header's and the footer's inner div and <main> itself carry the one frame, and none
        // of them sets a centred width or a side padding of its own.
        var header = Regex.Match(html, """<header\b[^>]*>\s*<div\b(?<attributes>[^>]*)>""");
        header.Success.ShouldBeTrue("the header has no inner div");
        var main = Regex.Match(html, """<main\b(?<attributes>[^>]*)>""");
        main.Success.ShouldBeTrue("<main> is not in the page");
        var footer = Regex.Match(html, """<footer\b[^>]*>\s*<div\b(?<attributes>[^>]*)>""");
        footer.Success.ShouldBeTrue("the footer has no inner div");

        foreach (var (name, element) in new[] { ("header", header), ("main", main), ("footer", footer) })
        {
            var classes = ClassTokens(element.Groups["attributes"].Value);
            classes.ShouldContain("quant-frame", customMessage: $"the {name} does not use the page frame");
            classes.ShouldNotContain(token => token == "mx-auto" || token.StartsWith("max-w-", StringComparison.Ordinal) || token.StartsWith("px-", StringComparison.Ordinal),
                customMessage: $"the {name} sets its own width or side padding");
        }
    }

    [Theory]
    [MemberData(nameof(AllPages))]
    public async Task Get_AnyPage_NoPageWrapperSetsItsOwnCentredWidth(string path)
    {
        using var client = CreateClient();

        var html = await GetAnyPage(client, path);

        // Nothing inside <main> centres itself or caps a page-wide width (max-w-5xl, max-w-6xl,
        // max-w-[1440px], ...): a block keeps the frame's left edge, and only a prose measure
        // (max-w-prose) narrows it. A popup's viewport cap (max-w-[calc(...)]) is no page width.
        var classes = Regex.Matches(MainContent(html), """\bclass="(?<class>[^"]*)""")
            .SelectMany(match => match.Groups["class"].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            .ToList();
        classes.ShouldNotContain("mx-auto", "a page wrapper centres itself");
        classes.ShouldNotContain(token => Regex.IsMatch(token, @"^max-w-(\d*xl|\[\d+(px|rem)\])$"),
            "a page wrapper sets its own width");
    }

    [Theory]
    [InlineData("/labs", "/labs", 1)]
    [InlineData("/labs/distributions", "/labs/distributions", 1)]
    [InlineData("/labs/distributions?v=1&s=3f9a01c2", "/labs/distributions", 1)]
    [InlineData("/methodology", "/methodology", 2)]
    [InlineData("/about", null, 0)]
    public async Task Get_LabsPage_MarksAllLabsAriaCurrent(string path, string? currentHref, int currentLinks)
    {
        using var client = CreateClient();

        var html = await GetPage(client, path);
        var links = Links(TopBar(html));

        // Exactly the top bar's links to the page shown carry aria-current="page" - the menu's item
        // and, for Methodology, the bar's link too - compared on the path, ignoring the query.
        links.Where(link => link.Current.Length > 0).ShouldAllBe(link => link.Current == "page");
        links.Where(link => link.Current == "page").Select(link => link.Href)
            .ShouldBe(Enumerable.Repeat(currentHref ?? string.Empty, currentLinks));
        links.Where(link => link.Href == currentHref).ShouldAllBe(link => link.Current == "page");
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/labs")]
    [InlineData("/labs/distributions")]
    [InlineData("/methodology")]
    [InlineData("/about")]
    public async Task Get_Page_HasFooterWithLabsMethodologyAbout(string path)
    {
        using var client = CreateClient();

        var html = await GetPage(client, path);

        var footer = Regex.Match(html, @"<footer\b.*?</footer>", RegexOptions.Singleline);
        footer.Success.ShouldBeTrue("the footer is not in the page");
        html.IndexOf("</main>", StringComparison.Ordinal).ShouldBeLessThan(footer.Index, "the footer is not after <main>");

        // A nav "Labs · Methodology · About" and the muted line; no owner or copyright line (O-11).
        var nav = Regex.Match(footer.Value, """<nav\b[^>]*\baria-label="(?<label>[^"]+)"[^>]*>(?<content>.*?)</nav>""", RegexOptions.Singleline);
        nav.Success.ShouldBeTrue("the footer has no labelled nav");
        Links(nav.Groups["content"].Value).Select(link => (link.Href, link.Text))
            .ShouldBe([("/labs", "Labs"), ("/methodology", "Methodology"), ("/about", "About")]);
        Regex.Replace(Text(Regex.Replace(nav.Groups["content"].Value, "<[^>]*>", " ")), @"\s+", " ").Trim()
            .ShouldBe("Labs · Methodology · About");

        var line = Regex.Match(footer.Value, """<p\b[^>]*\bclass="(?<class>[^"]*)"[^>]*>(?<text>[^<]*)</p>""");
        line.Success.ShouldBeTrue("the footer has no line");
        Text(line.Groups["text"].Value).ShouldBe("Every lab runs in your browser. Same link, same numbers.");
        line.Groups["class"].Value.Split(' ').ShouldContain("text-text-muted");
        Text(footer.Value).ShouldNotContain("©");
        Text(footer.Value).ShouldNotContain("copyright", Case.Insensitive);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/labs")]
    [InlineData("/labs/distributions")]
    [InlineData("/labs/law-of-large-numbers")]
    [InlineData("/labs/central-limit-theorem")]
    [InlineData("/labs/estimation-and-confidence-intervals")]
    [InlineData("/labs/hypothesis-tests")]
    [InlineData("/labs/random-walks")]
    [InlineData("/labs/monte-carlo")]
    [InlineData("/labs/bachelier-and-brownian-motion")]
    [InlineData("/labs/sharpe-and-the-capm")]
    [InlineData("/labs/black-scholes-and-replication")]
    [InlineData("/labs/dupire-and-local-volatility")]
    [InlineData("/labs/carr-madan-and-fft-pricing")]
    [InlineData("/about")]
    public async Task Get_AnyPage_LabsMenuListsLab12UnderQuantitativeFinance(string path)
    {
        using var client = CreateClient();

        var html = await GetPage(client, path);
        var menu = Regex.Match(TopBar(html), """<nav\b[^>]*\bid="quant-labs-menu"[^>]*>(?<items>.*?)</nav>""", RegexOptions.Singleline);
        menu.Success.ShouldBeTrue("the Labs menu is not in the top bar");

        // LAB01 to LAB05, LAB13, LAB14, LAB06 and LAB07 under Probability & Statistics, then LAB08 to LAB11,
        // LAB15 and LAB12 under Quantitative Finance (DEC-169, DEC-222, DEC-239, DEC-449; spec Q-038,
        // rule 4; spec Q-040, rule 5; spec Q-070).
        var labs = Links(menu.Groups["items"].Value).Where(link => link.Href.StartsWith("/labs/", StringComparison.Ordinal))
            .Select(link => (link.Href, link.Text))
            .ToList();
        labs.ShouldBe([
            ("/labs/distributions", "Distributions"),
            ("/labs/law-of-large-numbers", "Law of large numbers"),
            ("/labs/central-limit-theorem", "Central limit theorem"),
            ("/labs/estimation-and-confidence-intervals", "Estimation and confidence intervals"),
            ("/labs/hypothesis-tests", "Hypothesis tests"),
            ("/labs/joint-distributions-covariance-and-correlation", "Joint distributions, covariance and correlation"),
            ("/labs/linear-regression-and-least-squares", "Linear regression and least squares"),
            ("/labs/random-walks", "Random walks"),
            ("/labs/monte-carlo", "Monte Carlo"),
            ("/labs/bachelier-and-brownian-motion", "Bachelier and Brownian motion"),
            ("/labs/sharpe-and-the-capm", "Sharpe and the CAPM"),
            ("/labs/black-scholes-and-replication", "Black–Scholes and replication"),
            ("/labs/dupire-and-local-volatility", "Dupire and local volatility"),
            ("/labs/heston-and-stochastic-volatility", "Heston and stochastic volatility"),
            ("/labs/carr-madan-and-fft-pricing", "Carr–Madan and FFT pricing"),
        ]);
        var items = menu.Groups["items"].Value;
        items.IndexOf("/labs/monte-carlo", StringComparison.Ordinal)
            .ShouldBeGreaterThan(items.IndexOf("/labs/random-walks", StringComparison.Ordinal));
        items.IndexOf("/labs/monte-carlo", StringComparison.Ordinal)
            .ShouldBeGreaterThan(items.IndexOf("Probability &amp; Statistics", StringComparison.Ordinal));
        var finance = Regex.Match(items, """<span\b[^>]*>Quantitative Finance</span>""");
        finance.Success.ShouldBeTrue("the Quantitative Finance group label is not in the menu");
        finance.Index.ShouldBeGreaterThan(items.IndexOf("/labs/monte-carlo", StringComparison.Ordinal));
        items.IndexOf("/labs/bachelier-and-brownian-motion", StringComparison.Ordinal).ShouldBeGreaterThan(finance.Index);
        items.IndexOf("/labs/sharpe-and-the-capm", StringComparison.Ordinal)
            .ShouldBeGreaterThan(items.IndexOf("/labs/bachelier-and-brownian-motion", StringComparison.Ordinal));
        items.IndexOf("/labs/black-scholes-and-replication", StringComparison.Ordinal)
            .ShouldBeGreaterThan(items.IndexOf("/labs/sharpe-and-the-capm", StringComparison.Ordinal));
        items.IndexOf("/labs/dupire-and-local-volatility", StringComparison.Ordinal)
            .ShouldBeGreaterThan(items.IndexOf("/labs/black-scholes-and-replication", StringComparison.Ordinal));
        items.IndexOf("/labs/carr-madan-and-fft-pricing", StringComparison.Ordinal)
            .ShouldBeGreaterThan(items.IndexOf("/labs/dupire-and-local-volatility", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/labs")]
    [InlineData("/labs/hypothesis-tests")]
    [InlineData("/labs/joint-distributions-covariance-and-correlation")]
    [InlineData("/methodology")]
    [InlineData("/about")]
    public async Task Get_AnyPage_LabsMenuListsLab13AfterLab05(string path)
    {
        using var client = CreateClient();

        var html = await GetPage(client, path);
        var menu = Regex.Match(TopBar(html), """<nav\b[^>]*\bid="quant-labs-menu"[^>]*>(?<items>.*?)</nav>""", RegexOptions.Singleline);
        menu.Success.ShouldBeTrue("the Labs menu is not in the top bar");

        // LAB13 directly after LAB05 and before LAB14, under Probability & Statistics (DEC-449).
        var labs = Links(menu.Groups["items"].Value).Where(link => link.Href.StartsWith("/labs/", StringComparison.Ordinal))
            .Select(link => (link.Href, link.Text))
            .ToList();
        var lab13 = labs.IndexOf(("/labs/joint-distributions-covariance-and-correlation", "Joint distributions, covariance and correlation"));
        lab13.ShouldBeGreaterThan(0, "LAB13 is not in the Labs menu");
        labs[lab13 - 1].Href.ShouldBe("/labs/hypothesis-tests");
        labs[lab13 + 1].Href.ShouldBe("/labs/linear-regression-and-least-squares");
        var items = menu.Groups["items"].Value;
        var at = items.IndexOf("/labs/joint-distributions-covariance-and-correlation", StringComparison.Ordinal);
        at.ShouldBeGreaterThan(items.IndexOf("Probability &amp; Statistics", StringComparison.Ordinal));
        at.ShouldBeLessThan(items.IndexOf("Quantitative Finance", StringComparison.Ordinal));
    }
}
