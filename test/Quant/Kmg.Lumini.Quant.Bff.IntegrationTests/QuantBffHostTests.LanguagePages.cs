using System.Net;
using System.Reflection;
using System.Text.RegularExpressions;
using Kmg.Lumini.Quant.Bff.Hosting;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;
using Microsoft.AspNetCore.Components.Endpoints;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Kmg.Lumini.Quant.Bff.IntegrationTests;

// The pages in the request's language as the running host renders them (spec Q-059, R8-R18,
// R21): <html lang>, the head, the shell's links and the switcher, the not-found page, the
// islands' language and the es/uk copy.
public partial class QuantBffHostTests
{
    private static readonly QuantText Spanish = QuantText.For(QuantLanguage.Es);

    private static readonly QuantText Ukrainian = QuantText.For(QuantLanguage.Uk);

    // Void elements: an opening tag that never has a closing one.
    private static readonly HashSet<string> VoidElements = new(StringComparer.OrdinalIgnoreCase)
    {
        "area", "base", "br", "col", "embed", "hr", "img", "input", "link", "meta", "source", "track", "wbr",
    };

    private static readonly Regex AnyTag = new(
        """<(?<close>/)?(?<name>[a-zA-Z][a-zA-Z0-9-]*)\b(?<attributes>[^>]*?)(?<self>/)?>""", RegexOptions.Compiled);

    private static readonly Regex LinkWithContent = new(
        """<a\b(?<attributes>[^>]*)>(?<content>.*?)</a>""", RegexOptions.Compiled | RegexOptions.Singleline);

    private async Task<(HttpStatusCode Status, string Html)> GetAny(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path, Cancellation);
        return (response.StatusCode, await response.Content.ReadAsStringAsync(Cancellation));
    }

    // The <html> element's lang.
    private static string HtmlLang(string html)
    {
        var tag = Regex.Match(html, """<html\b[^>]*>""");
        tag.Success.ShouldBeTrue("the page has no <html>");
        return Attribute(tag.Value, "lang");
    }

    // Every link in the fragment as (attributes, content); the content may hold elements.
    private static IReadOnlyList<(string Attributes, string Content)> LinksWithContent(string html) =>
        LinkWithContent.Matches(html).Select(link => (link.Groups["attributes"].Value, link.Groups["content"].Value)).ToList();

    // The footer.
    private static string Footer(string html)
    {
        var footer = Regex.Match(html, @"<footer\b.*?</footer>", RegexOptions.Singleline);
        footer.Success.ShouldBeTrue("the footer is not in the page");
        return footer.Value;
    }

    // The fragment from an opening tag to its closing tag, counting nested elements of any name.
    private static string Element(string html, int start)
    {
        var depth = 0;
        foreach (Match tag in AnyTag.Matches(html, start))
        {
            if (tag.Groups["self"].Success || (!tag.Groups["close"].Success && VoidElements.Contains(tag.Groups["name"].Value)))
            {
                if (depth == 0)
                {
                    return tag.Value;
                }

                continue;
            }

            depth += tag.Groups["close"].Success ? -1 : 1;
            if (depth == 0)
            {
                return html[start..(tag.Index + tag.Length)];
            }
        }

        throw new InvalidOperationException("the element is not closed");
    }

    // The HTML without every element marked lang="en", its content included (R18).
    private static string WithoutEnglish(string html)
    {
        while (true)
        {
            var marked = Regex.Match(html, """<(?!html\b)[a-zA-Z][a-zA-Z0-9-]*\b[^>]*\blang="en"[^>]*>""");
            if (!marked.Success)
            {
                return html;
            }

            var element = Element(html, marked.Index);
            html = html.Remove(marked.Index, element.Length);
        }
    }

    // The language switcher's popover: its opening tag and its links.
    private static (string Button, IReadOnlyList<(string Attributes, string Content)> Items) Switcher(string html)
    {
        var bar = TopBar(html);
        var button = Regex.Match(bar, """<button\b[^>]*\bpopovertarget="quant-language"[^>]*>.*?</button>""", RegexOptions.Singleline);
        button.Success.ShouldBeTrue("the language switcher is not in the top bar");
        var popover = Regex.Match(bar, """<nav\b[^>]*\bid="quant-language"[^>]*>.*?</nav>""", RegexOptions.Singleline);
        popover.Success.ShouldBeTrue("the switcher's popover is not in the top bar");
        Regex.IsMatch(popover.Value, """^<nav\b[^>]*\spopover[\s=>]""").ShouldBeTrue("the switcher's menu is not a popover");
        return (button.Value, LinksWithContent(popover.Value));
    }

    // A link to a page offered in English only (R17): the English URL, hreflang="en", no
    // enhanced navigation, and the tag after the translated label.
    private static void ShouldBeEnglishWithTag(string attributes, string content, string label, QuantText text)
    {
        Attribute(attributes, "hreflang").ShouldBe("en");
        Attribute(attributes, "data-enhance-nav").ShouldBe("false");
        // The label, whitespace, then the tag: a tag glued to the label reads as one word (review UX-1).
        var plain = PlainText(content);
        plain.ShouldStartWith(label + " " + text.Site.EnglishTag);
    }

    [Fact]
    public async Task Get_UkPage_LanguageNotOffered_Redirects302ToEnglish()
    {
        // English only is enabled: About has a Ukrainian translation, but is not offered in it.
        using var client = CreateClient();

        using var response = await client.GetAsync("/uk/about?from=menu", Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Found);
        response.Headers.Location?.OriginalString.ShouldBe("/about?from=menu");
    }

    [Fact]
    public async Task Get_UkHome_RendersUkrainianWithLangAttribute()
    {
        using var client = CreateAllLanguagesClient();

        var (status, html) = await GetAny(client, "/uk");

        status.ShouldBe(HttpStatusCode.OK);
        HtmlLang(html).ShouldBe("uk");
        Text(html).ShouldContain($"<title>{Ukrainian.Home.Title}</title>");
        Regex.IsMatch(Text(Main(html)), $"""<h1\b[^>]*>{Regex.Escape(Ukrainian.Home.Headline)}</h1>""")
            .ShouldBeTrue("the Ukrainian headline is not the h1");
        Text(html).ShouldContain(Ukrainian.Home.Pitch);
        Text(html).ShouldContain(Ukrainian.Site.FooterLine);
    }

    [Fact]
    public async Task Get_EsHomeTrailingSlash_RendersHome()
    {
        using var client = CreateAllLanguagesClient();

        var (status, html) = await GetAny(client, "/es/");

        status.ShouldBe(HttpStatusCode.OK);
        HtmlLang(html).ShouldBe("es");
        Regex.IsMatch(Text(Main(html)), $"""<h1\b[^>]*>{Regex.Escape(Spanish.Home.Headline)}</h1>""")
            .ShouldBeTrue("/es/ does not render the home page");
    }

    [Fact]
    public async Task Get_EsCatalogue_RendersSpanishGlossaryTitles()
    {
        using var client = CreateAllLanguagesClient();

        var (status, html) = await GetAny(client, "/es/labs");
        var main = Text(Main(html));

        status.ShouldBe(HttpStatusCode.OK);
        Regex.IsMatch(main, """<h1\b[^>]*>Laboratorios</h1>""").ShouldBeTrue("the Spanish heading is not the h1");
        Regex.Matches(main, """<h2\b[^>]*>(?<label>[^<]*)</h2>""").Select(match => match.Groups["label"].Value)
            .ShouldBe(LabCatalogue.Groups.Select(Spanish.Catalogue.GroupLabel));
        main.ShouldContain(">Finanzas cuantitativas</h2>");
        var titles = Regex.Matches(main, """<h3\b[^>]*>(?<title>[^<]*)</h3>""").Select(match => match.Groups["title"].Value).ToList();
        titles.ShouldBe(LabCatalogue.Built.Select(entry => Spanish.Catalogue.Title(entry.Id)));
        titles.ShouldContain("Distribuciones");
        titles.ShouldContain("Paseos aleatorios");
        titles.ShouldContain("Sharpe y el CAPM");
    }

    [Fact]
    public async Task Get_UkAbout_MarksCitedTitlesLangEn()
    {
        using var client = CreateAllLanguagesClient();

        var (status, html) = await GetAny(client, "/uk/about");
        var main = Main(html);

        status.ShouldBe(HttpStatusCode.OK);
        HtmlLang(html).ShouldBe("uk");
        var video = LinksWithContent(main).Single(link => Attribute(link.Attributes, "href") == AboutText.VideoUrl);
        Attribute(video.Attributes, "lang").ShouldBe("en");
        Text(video.Content).ShouldBe(AboutText.VideoTitle);
        var references = Regex.Match(main, """<ul\b[^>]*\blang="en"[^>]*>(?<items>.*?)</ul>""", RegexOptions.Singleline);
        references.Success.ShouldBeTrue("the references are not marked English");
        Regex.Matches(references.Groups["items"].Value, """<li\b[^>]*>(?<item>.*?)</li>""", RegexOptions.Singleline)
            .Select(item => Text(item.Groups["item"].Value))
            .ShouldBe(AboutText.References);

        // The page's own copy is not marked: only the cited titles are.
        Text(WithoutEnglish(main)).ShouldContain(Ukrainian.About.Heading);
        Text(WithoutEnglish(main)).ShouldNotContain(AboutText.VideoTitle);
    }

    [Fact]
    public async Task Get_UkUnknownPath_RendersUkrainianNotFoundWith404()
    {
        using var client = CreateAllLanguagesClient();

        var (status, html) = await GetAny(client, "/uk/no-such-page");

        status.ShouldBe(HttpStatusCode.NotFound);
        HtmlLang(html).ShouldBe("uk");
        Text(Main(html)).ShouldContain(Ukrainian.NotFound.Heading);
        var home = Links(Main(html)).ShouldHaveSingleItem();
        home.Href.ShouldBe("/uk");
        home.Text.ShouldBe(Ukrainian.NotFound.HomeLink);
    }

    [Fact]
    public async Task Get_UkUnknownPath_UkNotOffered_RendersEnglishNotFoundWith404()
    {
        // English only is enabled: the not-found page is not offered in Ukrainian.
        using var client = CreateClient();

        var (status, html) = await GetAny(client, "/uk/no-such-page");

        status.ShouldBe(HttpStatusCode.NotFound);
        HtmlLang(html).ShouldBe("en");
        Text(Main(html)).ShouldContain("Page not found");
        var home = Links(Main(html)).ShouldHaveSingleItem();
        home.Href.ShouldBe("/");
        home.Text.ShouldBe("Go to the home page");
        Links(Footer(html)).Select(link => link.Href).ShouldBe(["/labs", "/methodology", "/about"]);
    }

    [Fact]
    public async Task Get_EsPage_LinksCarryPrefixAndAriaCurrent()
    {
        using var client = CreateAllLanguagesClient();

        var (status, html) = await GetAny(client, "/es/labs");
        var bar = TopBar(html);

        status.ShouldBe(HttpStatusCode.OK);
        var logo = Links(bar).First();
        (logo.Href, logo.Text).ShouldBe(("/es", "Quant"));
        var allLabs = Links(bar).Single(link => link.Text == Spanish.Site.AllLabs);
        (allLabs.Href, allLabs.Current).ShouldBe(("/es/labs", "page"));

        var footer = LinksWithContent(Footer(html))
            .Select(link => (Href: Attribute(link.Attributes, "href"), Text: PlainText(link.Content), Current: Attribute(link.Attributes, "aria-current")))
            .ToList();
        footer[0].ShouldBe(("/es/labs", Spanish.Site.Labs, "page"));
        footer[2].ShouldBe(("/es/about", Spanish.Site.About, string.Empty));

        // The roadmap line keeps its fragment under the prefix.
        Links(Main(html)).Single(link => link.Text == Spanish.Site.RoadmapLine).Href.ShouldBe("/es/about#roadmap");

        // On About, the footer's About link is the current page.
        var (_, about) = await GetAny(client, "/es/about");
        Links(Footer(about)).Single(link => link.Href == "/es/about").Current.ShouldBe("page");
    }

    [Fact]
    public async Task Get_UkPage_HasHreflangAlternatesAndXDefault()
    {
        using var client = CreateAllLanguagesClient();

        var (_, html) = await GetAny(client, "/uk/labs?from=menu");
        var alternates = Tags(html, "link")
            .Where(tag => Attribute(tag, "rel") == "alternate")
            .Select(tag => (Attribute(tag, "hreflang"), Attribute(tag, "href")))
            .ToList();

        alternates.ShouldBe([("en", "/labs"), ("es", "/es/labs"), ("uk", "/uk/labs"), ("x-default", "/labs")]);

        // Offered in English only: its one language and the x-default.
        using var englishOnly = CreateClient();
        var (_, english) = await GetAny(englishOnly, "/labs");
        Tags(english, "link")
            .Where(tag => Attribute(tag, "rel") == "alternate")
            .Select(tag => (Attribute(tag, "hreflang"), Attribute(tag, "href")))
            .ShouldBe([("en", "/labs"), ("x-default", "/labs")]);
    }

    [Fact]
    public async Task Get_UkPage_KeepsNoindex()
    {
        using var client = CreateAllLanguagesClient();

        foreach (var path in new[] { "/uk", "/uk/labs", "/uk/about", "/uk/no-such-page" })
        {
            var (_, html) = await GetAny(client, path);
            Tags(html, "meta").Count(tag => Attribute(tag, "name") == "robots" && Attribute(tag, "content") == "noindex")
                .ShouldBe(1, path);
        }
    }

    [Fact]
    public async Task Get_UkCatalogue_LabLinksFollowPageLanguages()
    {
        using var client = CreateAllLanguagesClient();

        var (_, html) = await GetAny(client, "/uk/labs");
        var cards = PreviewIslands(Main(html));

        // Each card links to its lab in Ukrainian when the lab's page has Ukrainian, else to the
        // English URL with the tag (spec Q-060, R12); its title is Ukrainian either way.
        cards.Count.ShouldBe(LabCatalogue.Built.Count);
        foreach (var (card, entry) in cards.Zip(LabCatalogue.Built))
        {
            var link = LinksWithContent(card.Html).First();
            var meta = PlainText(Regex.Match(link.Content, @"<dl\b[^>]*>.*?</dl>", RegexOptions.Singleline).Value);
            if (HasLanguage(entry.Path, QuantLanguage.Uk))
            {
                Attribute(link.Attributes, "href").ShouldBe(SitePaths.For(QuantLanguage.Uk, entry.Path));
                Attribute(link.Attributes, "hreflang").ShouldBeEmpty();
                meta.ShouldNotEndWith(Ukrainian.Site.EnglishTag);
            }
            else
            {
                Attribute(link.Attributes, "href").ShouldBe(entry.Path);
                Attribute(link.Attributes, "hreflang").ShouldBe("en");
                Attribute(link.Attributes, "data-enhance-nav").ShouldBe("false");
                meta.ShouldEndWith(Ukrainian.Site.EnglishTag);
            }

            Regex.IsMatch(Text(link.Content), $"""<h3\b[^>]*>{Regex.Escape(Ukrainian.Catalogue.Title(entry.Id))}</h3>""")
                .ShouldBeTrue(entry.Id);

            // The decorative preview is English, and marked so (DEC-442).
            Regex.IsMatch(link.Content, """<div\b[^>]*\baria-hidden="true"[^>]*\bdata-lab-stage\b[^>]*\blang="en"[^>]*>""")
                .ShouldBeTrue($"{entry.Id}'s preview is not marked English");
        }

        // LAB01 is translated (spec Q-060, R8): its card stays in Ukrainian.
        HasLanguage(LabCatalogue.Hero.Path, QuantLanguage.Uk).ShouldBeTrue();

        // The Labs menu: the same, its links in the top bar.
        var menu = Regex.Match(TopBar(html), """<nav\b[^>]*\bid="quant-labs-menu"[^>]*>.*?</nav>""", RegexOptions.Singleline).Value;
        foreach (var entry in LabCatalogue.Built)
        {
            if (HasLanguage(entry.Path, QuantLanguage.Uk))
            {
                var item = LinksWithContent(menu)
                    .Single(link => Attribute(link.Attributes, "href") == SitePaths.For(QuantLanguage.Uk, entry.Path));
                Attribute(item.Attributes, "hreflang").ShouldBeEmpty();
                PlainText(item.Content).ShouldBe(Ukrainian.Catalogue.Title(entry.Id));
            }
            else
            {
                var item = LinksWithContent(menu).Single(link => Attribute(link.Attributes, "href") == entry.Path);
                ShouldBeEnglishWithTag(item.Attributes, item.Content, Ukrainian.Catalogue.Title(entry.Id), Ukrainian);
            }
        }

        // The catalogue itself is offered in Ukrainian: "All labs" stays in Ukrainian, no tag.
        var allLabs = LinksWithContent(menu).Single(link => Attribute(link.Attributes, "href") == "/uk/labs");
        Attribute(allLabs.Attributes, "hreflang").ShouldBeEmpty();
        PlainText(allLabs.Content).ShouldBe(Ukrainian.Site.AllLabs);
    }

    [Fact]
    public async Task Get_EsPage_MethodologyLinkFollowsPageLanguages()
    {
        using var client = CreateAllLanguagesClient();

        var (_, html) = await GetAny(client, "/es");

        // The bar's link, the menu's item below 640 px and the footer's link go to Methodology in
        // Spanish when its page has Spanish, else to the English URL with the tag (spec Q-060, R12).
        var spanish = HasLanguage(SitePaths.MethodologyPath, QuantLanguage.Es);
        var href = spanish ? SitePaths.For(QuantLanguage.Es, SitePaths.MethodologyPath) : SitePaths.MethodologyPath;
        var methodology = LinksWithContent(TopBar(html)).Concat(LinksWithContent(Footer(html)))
            .Where(link => Attribute(link.Attributes, "href") == href)
            .ToList();

        methodology.Count.ShouldBe(3);
        foreach (var (attributes, content) in methodology)
        {
            if (spanish)
            {
                Attribute(attributes, "hreflang").ShouldBeEmpty();
                PlainText(content).ShouldNotContain(Spanish.Site.EnglishTag);
            }
            else
            {
                ShouldBeEnglishWithTag(attributes, content, Spanish.Site.Methodology, Spanish);
            }
        }

        var other = spanish ? SitePaths.MethodologyPath : SitePaths.For(QuantLanguage.Es, SitePaths.MethodologyPath);
        LinksWithContent(html).ShouldNotContain(link => Attribute(link.Attributes, "href") == other);
    }

    [Fact]
    public async Task Get_Page_OneLanguageOffered_RendersNoSwitcher()
    {
        // A translations table with no translation: Home and LAB01's page have English only under
        // it, and a host enabling just those languages offers each in one (spec Q-060, R12).
        var pages = allLanguages.Services.GetRequiredService<QuantPages>();
        var none = new Dictionary<QuantLanguage, IReadOnlyList<Type>>();
        var languages = QuantText.PageLanguages(pages.PageOf(LabPath)!, none);
        languages.ShouldBe([QuantLanguage.En]);
        QuantText.PageLanguages(pages.PageOf(SitePaths.HomePath)!, none).ShouldBe(languages);
        await using var host = HostOffering(languages);
        using var client = host.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = false });

        foreach (var path in new[] { SitePaths.HomePath, LabPath })
        {
            var (status, html) = await GetAny(client, path);
            status.ShouldBe(HttpStatusCode.OK, path);
            TopBar(html).ShouldNotContain("quant-language", Case.Sensitive, path);
        }

        // Every language enabled: the translated LAB01 page has the switcher.
        using var allLanguagesClient = CreateAllLanguagesClient();
        var (_, lab) = await GetAny(allLanguagesClient, LabPath);
        TopBar(lab).ShouldContain("quant-language");
    }

    [Fact]
    public async Task Get_EsPage_SwitcherListsOfferedEndonymsWithCurrentMarked()
    {
        using var client = CreateAllLanguagesClient();

        var (_, html) = await GetAny(client, "/es/labs?from=menu");
        var (button, items) = Switcher(html);

        // The button: after Display, named "Idioma: <endonym>", the endonym shown from 640 px.
        var bar = TopBar(html);
        bar.IndexOf("popovertarget=\"quant-language\"", StringComparison.Ordinal)
            .ShouldBeGreaterThan(bar.IndexOf("popovertarget=\"quant-display\"", StringComparison.Ordinal));
        Attribute(button, "aria-label").ShouldBe(Spanish.Site.Language + ": " + QuantLanguage.Es.Endonym);
        Attribute(button, "class").Split(' ').ShouldContain("quant-anchor-language");
        Regex.IsMatch(button, """<svg\b[^>]*\baria-hidden="true"[^>]*>""").ShouldBeTrue("the globe is not hidden");
        var endonym = Regex.Match(button, """<span\b[^>]*\bclass="(?<class>[^"]*)"[^>]*>(?<text>[^<]*)</span>""");
        Text(endonym.Groups["text"].Value).ShouldBe(QuantLanguage.Es.Endonym);
        endonym.Groups["class"].Value.Split(' ').ShouldBe(["hidden", "sm:inline"], ignoreOrder: true);
        Regex.Match(bar, """<nav\b[^>]*\bid="quant-language"[^>]*>""").Value.ShouldContain("quant-popover-language");

        // One item per offered language, to the same path and query, labelled with its endonym in
        // its own language; Spanish is current.
        items.Select(item => (
                Attribute(item.Attributes, "href"),
                PlainText(item.Content),
                Attribute(item.Attributes, "lang"),
                Attribute(item.Attributes, "hreflang"),
                Attribute(item.Attributes, "aria-current")))
            .ShouldBe([
                ("/labs?from=menu", QuantLanguage.En.Endonym, "en", "en", string.Empty),
                ("/es/labs?from=menu", QuantLanguage.Es.Endonym, "es", "es", "true"),
                ("/uk/labs?from=menu", QuantLanguage.Uk.Endonym, "uk", "uk", string.Empty),
            ]);
        items.ShouldAllBe(item => Attribute(item.Attributes, "data-enhance-nav") == "false");
        items.ShouldAllBe(item => Regex.IsMatch(item.Content, """<svg\b[^>]*\baria-hidden="true"[^>]*>"""));
    }

    [Fact]
    public async Task Get_UkPage_IslandParametersCarryLanguage()
    {
        using var client = CreateAllLanguagesClient();

        foreach (var path in new[] { "/uk", "/uk/labs" })
        {
            var (_, html) = await GetAny(client, path);
            var islands = PreviewIslands(html);
            islands.ShouldNotBeEmpty();
            islands.ShouldAllBe(island => island.Parameter("Language").GetString() == "uk", path);

            // Each island's link goes to its lab in Ukrainian when the lab's page has it, else to
            // English (spec Q-060, R12).
            foreach (var island in islands)
            {
                var entry = LabCatalogue.Built.Single(built => built.Id == island.Parameter("LabId").GetString());
                island.Parameter("LinkLanguage").GetString()
                    .ShouldBe(HasLanguage(entry.Path, QuantLanguage.Uk) ? "uk" : "en", $"{path} {entry.Id}");
            }
        }

        // An English page passes English; a lab page passes its own language to its lab island.
        var (_, english) = await GetAny(client, "/");
        PreviewIslands(english).ShouldAllBe(island => island.Parameter("Language").GetString() == "en"
            && island.Parameter("LinkLanguage").GetString() == "en");
        var (_, lab) = await GetAny(client, LabPath);
        Lab01IslandParameter(lab, "Language").ShouldBe("en");
        var (_, ukrainianLab) = await GetAny(client, "/uk" + LabPath);
        Lab01IslandParameter(ukrainianLab, "Language").ShouldBe("uk");
    }

    [Fact]
    public async Task Get_EsHome_HeroAxisTitlesInSpanish()
    {
        using var client = CreateAllLanguagesClient();

        var (_, html) = await GetAny(client, "/es");
        var hero = PreviewIslands(html)[0];
        var chart = Text(StageChart(hero.Html));

        chart.ShouldContain(Spanish.Lab01Chart.AxisX);
        chart.ShouldContain(Spanish.Lab01Chart.AxisYDensity);
        chart.ShouldNotContain(QuantText.For(QuantLanguage.En).Lab01Chart.AxisX);
        Text(hero.Html).ShouldContain(Spanish.Home.HeroAlternative);
    }

    [Fact]
    public async Task Get_EsHome_HeroLinkFollowsPageLanguages()
    {
        using var client = CreateAllLanguagesClient();

        var (_, html) = await GetAny(client, "/es");
        var hero = PreviewIslands(html)[0];

        // "Open this in the lab" and the primary call to action go to the hero lab in Spanish when
        // its page has Spanish, else to English with the tag (spec Q-060, R12).
        var open = LinksWithContent(hero.Html).ShouldHaveSingleItem();
        var primary = LinksWithContent(Main(html))
            .Single(link => PlainText(link.Content).StartsWith(Spanish.Home.PrimaryAction, StringComparison.Ordinal));
        if (HasLanguage(LabCatalogue.Hero.Path, QuantLanguage.Es))
        {
            Attribute(open.Attributes, "href").ShouldStartWith(SitePaths.For(QuantLanguage.Es, LabCatalogue.Hero.Path) + "?");
            Attribute(open.Attributes, "hreflang").ShouldBeEmpty();
            PlainText(open.Content).ShouldNotContain(Spanish.Site.EnglishTag);
            Attribute(primary.Attributes, "href").ShouldBe(SitePaths.For(QuantLanguage.Es, LabCatalogue.Hero.Path));
            Attribute(primary.Attributes, "hreflang").ShouldBeEmpty();
            PlainText(primary.Content).ShouldNotContain(Spanish.Site.EnglishTag);
        }
        else
        {
            Attribute(open.Attributes, "href").ShouldStartWith(LabCatalogue.Hero.Path + "?");
            ShouldBeEnglishWithTag(open.Attributes, open.Content, Spanish.Home.OpenInLab, Spanish);
            Attribute(primary.Attributes, "href").ShouldBe(LabCatalogue.Hero.Path);
            ShouldBeEnglishWithTag(primary.Attributes, primary.Content, Spanish.Home.PrimaryAction, Spanish);
        }

        // On an English page the same link has neither the tag nor hreflang.
        var (_, english) = await GetAny(client, "/");
        var englishOpen = LinksWithContent(PreviewIslands(english)[0].Html).ShouldHaveSingleItem();
        Attribute(englishOpen.Attributes, "hreflang").ShouldBeEmpty();
        PlainText(englishOpen.Content).ShouldNotContain("English");
    }

    [Fact]
    public async Task Get_UkCatalogue_CardTextFromCatalogueTextById()
    {
        using var client = CreateAllLanguagesClient();

        var (_, html) = await GetAny(client, "/uk/labs");
        var cards = PreviewIslands(Main(html));

        foreach (var (card, entry) in cards.Zip(LabCatalogue.Built))
        {
            card.Parameter("LabId").GetString().ShouldBe(entry.Id);
            var text = PlainText(card.Html);
            text.ShouldContain(Ukrainian.Catalogue.Title(entry.Id));
            text.ShouldContain(Ukrainian.Catalogue.Question(entry.Id));
            text.ShouldContain(Ukrainian.Catalogue.PrerequisitesLabel + ": " + Ukrainian.Catalogue.Prerequisites(entry.Id));
            text.ShouldContain(Ukrainian.Catalogue.Time(entry.Minutes));
        }
    }

    [Fact]
    public async Task Get_EsOfferedPage_ContainsNoEnglishLeak()
    {
        using var client = CreateAllLanguagesClient();
        var pages = allLanguages.Services.GetRequiredService<QuantPages>();
        var routes = allLanguages.Services.GetRequiredService<EndpointDataSource>()
            .Endpoints.OfType<RouteEndpoint>()
            .Where(IsComponentEndpoint)
            .Select(endpoint => "/" + (endpoint.RoutePattern.RawText ?? string.Empty).TrimStart('/'))
            .ToList();
        var checkedPages = new HashSet<(QuantLanguage, Type)>();

        foreach (var language in new[] { QuantLanguage.Es, QuantLanguage.Uk })
        {
            foreach (var route in routes.Where(route => pages.Offered(route, QuantBffAllLanguagesHostFactory.AllLanguages).Contains(language)))
            {
                // The English values of the classes this page names, where the translation differs
                // (spec Q-060, R12).
                var page = pages.PageOf(route)!;
                var leaks = EnglishValuesThatDiffer(page, language);
                leaks.ShouldNotBeEmpty(route);
                var (_, html) = await GetAny(client, SitePaths.For(language, route));
                var shown = Shown(html);
                foreach (var (member, english) in leaks)
                {
                    Regex.IsMatch(shown, $@"(?<![\p{{L}}\p{{N}}]){Regex.Escape(english)}(?![\p{{L}}\p{{N}}])")
                        .ShouldBeFalse($"{SitePaths.For(language, route)} shows {member}'s English value \"{english}\" outside lang=\"en\"");
                }

                checkedPages.Add((language, page));
            }
        }

        // At least Home, the catalogue, About, the not-found page and LAB01, in each language.
        foreach (var language in new[] { QuantLanguage.Es, QuantLanguage.Uk })
        {
            foreach (var route in new[] { SitePaths.HomePath, SitePaths.LabsPath, SitePaths.AboutPath, "/not-found", LabPath })
            {
                checkedPages.ShouldContain((language, pages.PageOf(route)!), $"{language.Code} {route}");
            }
        }
    }

    // What a page shows in its language: its text and the text of its labelling attributes, with
    // every element marked lang="en", every keycap, script and comment, and the viewport meta (its
    // content is a directive, "width=device-width", not text) removed.
    private static string Shown(string html)
    {
        var page = Regex.Replace(
            WithoutEnglish(html),
            @"<script\b.*?</script>|<kbd\b.*?</kbd>|<!--.*?-->|<meta\b[^>]*\bname=""viewport""[^>]*>",
            string.Empty,
            RegexOptions.Singleline);
        var attributes = Regex.Matches(page, @"\b(?:aria-label|title|alt|content)=""(?<value>[^""]*)""")
            .Select(match => Text(match.Groups["value"].Value));
        return string.Join("\n", attributes.Prepend(PlainText(page)));
    }

    // The English value of every virtual string or string-list member of the classes the page's
    // [PageText] names whose translation into the language differs, by member name; a list item
    // by item.
    private static IReadOnlyList<(string Member, string English)> EnglishValuesThatDiffer(Type page, QuantLanguage language)
    {
        var english = QuantText.For(QuantLanguage.En);
        var translated = QuantText.For(language);
        var values = new List<(string Member, string English)>();
        foreach (var type in page.GetCustomAttribute<PageTextAttribute>(inherit: false)!.TextTypes)
        {
            var englishText = TextOf(english, type);
            var translatedText = TextOf(translated, type);
            var properties = type
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(property => property.GetMethod is { IsVirtual: true }
                    && (property.PropertyType == typeof(string) || property.PropertyType == typeof(IReadOnlyList<string>)));
            foreach (var property in properties)
            {
                IReadOnlyList<string> englishItems = property.GetValue(englishText) is IReadOnlyList<string> list ? list : [(string)property.GetValue(englishText)!];
                IReadOnlyList<string> translatedItems = property.GetValue(translatedText) is IReadOnlyList<string> other ? other : [(string)property.GetValue(translatedText)!];
                for (var i = 0; i < englishItems.Count; i++)
                {
                    if (i >= translatedItems.Count || englishItems[i] != translatedItems[i])
                    {
                        values.Add((type.Name + "." + property.Name, englishItems[i]));
                    }
                }
            }
        }

        if (english.Catalogue != translated.Catalogue)
        {
            foreach (var minutes in LabCatalogue.Built.Select(entry => entry.Minutes).Distinct())
            {
                if (english.Catalogue.Time(minutes) != translated.Catalogue.Time(minutes))
                {
                    values.Add(($"CatalogueText.Time({minutes})", english.Catalogue.Time(minutes)));
                }
            }
        }

        return values;
    }

    // The bundle's instance of text class type.
    private static object TextOf(QuantText bundle, Type type) =>
        typeof(QuantText).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Single(property => property.PropertyType == type)
            .GetValue(bundle)!;

    // Whether the page at path has the language, by the real translations table (every language
    // is enabled in the all-languages host, so it is offered there too).
    private bool HasLanguage(string path, QuantLanguage language) =>
        QuantText.PageLanguages(allLanguages.Services.GetRequiredService<QuantPages>().PageOf(path)!).Contains(language);

    // The host with exactly these languages enabled: a page is offered in those of them its text
    // has. A test derives them from a fake translations table (QuantText.PageLanguages(page,
    // translations)), so its subject page keeps that language set whatever the real table holds.
    private WebApplicationFactory<Program> HostOffering(IReadOnlyList<QuantLanguage> languages) =>
        allLanguages.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.Replace(ServiceDescriptor.Singleton<IOfferedLanguages>(new FixedLanguages(languages)))));

    private sealed class FixedLanguages(IReadOnlyList<QuantLanguage> languages) : IOfferedLanguages
    {
        public IReadOnlyList<QuantLanguage> Offered => languages;
    }

    // A parameter of the page's Lab01Lab island, as a string.
    private static string? Lab01IslandParameter(string html, string name)
    {
        var marker = IslandMarker(html);
        var island = new PreviewIsland(marker, string.Empty);
        return island.Parameter(name).GetString();
    }
}
