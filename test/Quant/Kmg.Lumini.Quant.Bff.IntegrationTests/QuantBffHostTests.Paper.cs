using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using Kmg.Lumini.Quant.Bff.Hosting;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;
using Microsoft.Extensions.DependencyInjection;

namespace Kmg.Lumini.Quant.Bff.IntegrationTests;

// The paper section of every lab (spec Q-048, P2; spec Q-049, B1; DEC-418, DEC-420; spec Q-072,
// DEC-596): the island's second root, right after Share, one closed <details> at every width; the
// citation is plain text without a lead, so the paper root holds no link, no address and no script. The shell's links elsewhere on the page are same-site, so the check is on
// the paper root, not the page (tech-lead, T3).
public partial class QuantBffHostTests
{
    // Each lab's paper section, by the lab id LabRoutes names.
    private static readonly Dictionary<string, LabPaperEntry> Papers = new()
    {
        ["lab01"] = En.Lab01.Paper,
        ["lab02"] = En.Lab02.Paper,
        ["lab03"] = En.Lab03.Paper,
        ["lab04"] = En.Lab04.Paper,
        ["lab05"] = En.Lab05.Paper,
        ["lab06"] = En.Lab06.Paper,
        ["lab07"] = En.Lab07.Paper,
        ["lab08"] = En.Lab08.Paper,
        ["lab09"] = En.Lab09.Paper,
        ["lab10"] = En.Lab10.Paper,
        ["lab11"] = En.Lab11.Paper,
        ["lab12"] = En.Lab12.Paper,
    };

    [Theory]
    [MemberData(nameof(LabRoutes))]
    public async Task Get_EveryLab_PaperHeaderHasNoLink(string lab, string route)
    {
        var html = await GetLabPage(route);

        // The paper root, its nested divs balanced (Lab08Paper works on any page), its <math>
        // elements removed: the MathML namespace URI is markup, not a link (spec Q-052, P1; DEC-425).
        var (_, root) = Lab08Paper(html);
        var paper = Regex.Replace(root, @"<math\b.*?</math>", string.Empty, RegexOptions.Singleline);
        Tags(paper, "a").ShouldBeEmpty();
        Tags(paper, "script").ShouldBeEmpty();
        foreach (var address in new[] { "href", "http", "www.", "doi" })
        {
            paper.ShouldNotContain(address, Case.Insensitive, $"{lab}'s paper section holds an address");
        }

        Regex.Matches(paper, """<p\b[^>]*\bdata-paper-link\b""").Count.ShouldBe(1, $"{lab}'s paper has not one citation line");
    }

    // Spec Q-052, P3: only LAB10 passes equations to its paper section, shown once (spec Q-072).
    [Theory]
    [MemberData(nameof(LabRoutes))]
    public async Task Get_EveryLab_PaperEquationsOnlyOnLab10(string lab, string route)
    {
        var html = await GetLabPage(route);

        Regex.Matches(html, @"\bdata-paper-equations\b").Count.ShouldBe(lab == "lab10" ? 1 : 0, $"{lab}'s paper equations");
    }

    // Spec Q-072, rule 1 (DEC-596): at every width the paper is one native <details>, closed; the
    // wide view's heading and its view markers are gone.
    [Theory]
    [MemberData(nameof(LabRoutes))]
    public async Task Get_EveryLab_PaperIsOneClosedDetails(string lab, string route)
    {
        var html = await GetLabPage(route);

        var (_, paper) = Lab08Paper(html);
        var (tag, _) = PaperDetails(paper);
        Regex.IsMatch(tag, @"\sopen[\s=>]").ShouldBeFalse($"{lab}'s paper is open");
        foreach (var gone in new[] { "data-paper-year", "data-paper-view", "quant-lab-paper-compact" })
        {
            html.ShouldNotContain(gone, Case.Sensitive, $"{lab}'s page still carries {gone}");
        }
    }

    // Spec Q-072, rule 1: inside the <details>, after its summary, the essay in order, then LAB10's
    // equations, then the citation line; nothing of the paper stands outside it.
    [Theory]
    [MemberData(nameof(LabRoutes))]
    public async Task Get_EveryLab_PaperDetailsHoldEssayThenCitation(string lab, string route)
    {
        var html = await GetLabPage(route);

        var (_, paper) = Lab08Paper(html);
        var (_, details) = PaperDetails(paper);
        Regex.IsMatch(details, @"^\s*<summary\b").ShouldBeTrue($"{lab}'s paper does not open with its summary");
        Lab08PaperNotes(details).ShouldBe(Papers[lab].Paragraphs.Select(PlainText));
        var lastNote = details.LastIndexOf("data-paper-note", StringComparison.Ordinal);
        var citation = details.IndexOf("data-paper-link", StringComparison.Ordinal);
        citation.ShouldBeGreaterThan(lastNote, $"{lab}'s citation is not after the essay");
        var equations = details.IndexOf("data-paper-equations", StringComparison.Ordinal);
        if (lab == "lab10")
        {
            equations.ShouldBeGreaterThan(lastNote, "the equations are not after the essay");
            equations.ShouldBeLessThan(citation, "the equations are not before the citation");
        }
        else
        {
            equations.ShouldBe(-1, $"{lab}'s paper holds equations");
        }

        var outside = Regex.Replace(paper, @"<details\b.*?</details>", string.Empty, RegexOptions.Singleline);
        foreach (var part in new[] { "data-paper-note", "data-paper-link", "data-paper-equations" })
        {
            outside.ShouldNotContain(part, Case.Sensitive, $"{lab}'s {part} stands outside the <details>");
        }
    }

    // Spec Q-072, rules 3 and 4: in every language the page is offered in, the citation line holds
    // the citation, with no "Paper:"/"Book:" lead or its Spanish or Ukrainian form before it.
    [Theory]
    [MemberData(nameof(LabRoutes))]
    public async Task Get_EveryLab_PaperCitationHasNoLead(string lab, string route)
    {
        using var client = CreateAllLanguagesClient();
        var page = allLanguages.Services.GetRequiredService<QuantPages>().PageOf(route);
        page.ShouldNotBeNull(route);
        var languages = QuantText.Offered(page, QuantBffAllLanguagesHostFactory.AllLanguages);
        languages.ShouldContain(QuantLanguage.En);

        foreach (var language in languages)
        {
            var path = SitePaths.For(language, route);
            using var response = await client.GetAsync(path, Cancellation);
            response.StatusCode.ShouldBe(HttpStatusCode.OK, path);
            var (_, paper) = Lab08Paper(await response.Content.ReadAsStringAsync(Cancellation));

            var line = Regex.Match(paper, """<p\b[^>]*\bdata-paper-link\b[^>]*>(?<content>.*?)</p>""", RegexOptions.Singleline);
            line.Success.ShouldBeTrue($"{path} has no citation line");
            var text = PlainText(line.Groups["content"].Value);
            text.ShouldStartWith(PlainText(Papers[lab].Citation), Case.Sensitive, $"{path}'s citation line has a lead");
            foreach (var lead in new[] { "Paper:", "Book:", "Artículo:", "Libro:", "Стаття:", "Книга:" })
            {
                text.ShouldNotContain(lead, Case.Sensitive, $"{path}'s citation line has the lead {lead}");
            }
        }
    }

    [Theory]
    [MemberData(nameof(LabRoutes))]
    public async Task Get_EveryLab_PaperHeaderFollowsShare(string lab, string route)
    {
        var html = await GetLabPage(route);

        // Share is the island's first root, the paper header its second: no other grid item lies
        // between them, and the stage follows (WCAG 1.3.2).
        var share = html.IndexOf("quant-lab-share", StringComparison.Ordinal);
        var (root, paper) = Lab08Paper(html);
        share.ShouldBeGreaterThanOrEqualTo(0, "Share is not in the page");
        root.Index.ShouldBeGreaterThan(share);
        Regex.Matches(html[share..root.Index], @"\[grid-area:").Count.ShouldBe(1, $"a grid item stands between Share and {lab}'s paper header");
        html.IndexOf("data-lab-stage", StringComparison.Ordinal).ShouldBeGreaterThan(root.Index);
        Regex.Matches(html, @"\[grid-area:paper\]").Count.ShouldBe(1);

        // The <details>' summary starts with the work's year (spec Q-072).
        var year = Regex.Match(paper, """<summary\b[^>]*>(?<year>.*?)</summary>""", RegexOptions.Singleline);
        year.Success.ShouldBeTrue($"{lab}'s paper section has no summary");
        PlainText(year.Groups["year"].Value).ShouldStartWith($"{Papers[lab].Year.ToString(CultureInfo.InvariantCulture)} · ");
    }

    // Spec Q-060, R9 (DEC-445): the whole citation is marked with the published work's language
    // whenever it differs from the page's - Latin for LAB02's Ars conjectandi, on the English page
    // too; LAB01's English citation on the English page is not marked.
    [Fact]
    public async Task Get_LawOfLargeNumbers_CitationMarkedLatin()
    {
        En.Lab02.Paper.CitationLanguage.ShouldBe("la");
        var (_, paper) = Lab08Paper(await GetLabPage("/labs/law-of-large-numbers"));

        var marked = Regex.Matches(paper, """<span lang="la">(?<citation>.*?)</span>""", RegexOptions.Singleline);
        marked.Count.ShouldBe(1, "the citation line is not marked");
        marked.ShouldAllBe(match => PlainText(match.Groups["citation"].Value) == PlainText(En.Lab02.Paper.Citation));
        Regex.Matches(paper, """<p\b[^>]*\bdata-paper-link\b[^>]*>\s*<span lang="la">""").Count.ShouldBe(1, "the citation line has a lead");

        var (_, english) = Lab08Paper(await GetLabPage("/labs/distributions"));
        english.ShouldNotContain("<span lang=");
    }

    // Spec Q-060, R9 (DEC-445): on the Ukrainian LAB01 page the essay is Ukrainian, and the citation
    // stays as published, marked English as a whole, with no lead (spec Q-072).
    [Fact]
    public async Task Get_UkDistributions_CitationMarkedEnglish()
    {
        var ukrainian = Kmg.Lumini.Quant.Web.Localisation.QuantText.For(Kmg.Lumini.Quant.Web.Localisation.QuantLanguage.Uk);
        En.Lab01.Paper.CitationLanguage.ShouldBe("en");
        using var client = CreateAllLanguagesClient();
        using var response = await client.GetAsync("/uk" + LabPath, Cancellation);
        response.StatusCode.ShouldBe(System.Net.HttpStatusCode.OK);
        var (_, paper) = Lab08Paper(await response.Content.ReadAsStringAsync(Cancellation));

        var marked = Regex.Matches(paper, """<span lang="en">(?<citation>.*?)</span>""", RegexOptions.Singleline);
        marked.Count.ShouldBe(1, "the citation line is not marked");
        marked.ShouldAllBe(match => PlainText(match.Groups["citation"].Value) == PlainText(Lab01Text.PaperCitation));
        var lines = Regex.Matches(paper, """<p\b[^>]*\bdata-paper-link\b[^>]*>(?<content>.*?)</p>""", RegexOptions.Singleline)
            .Select(match => PlainText(match.Groups["content"].Value))
            .ToList();
        lines.ShouldHaveSingleItem().ShouldBe(PlainText(Lab01Text.PaperCitation));
        foreach (var paragraph in ukrainian.Lab01.PaperParagraphs)
        {
            PlainText(paper).ShouldContain(PlainText(paragraph));
        }
    }

    // The paper section in an island's prerender (spec Q-049, B1, B2, E1; spec Q-072, DEC-596): the
    // summary "{year} · About the paper" (or "the book"), every paragraph of the essay, and the one
    // citation line "{citation}" without a lead, with the language when there is one.
    private static void ShouldRenderPaperSection(string island, LabPaperEntry entry, string? language = null, bool isBook = false)
    {
        var (_, paper) = Lab08Paper(island);
        var year = Regex.Match(paper, """<summary\b[^>]*>(?<year>.*?)</summary>""", RegexOptions.Singleline);
        year.Success.ShouldBeTrue("the paper section has no summary");
        PlainText(year.Groups["year"].Value)
            .ShouldBe($"{entry.Year.ToString(CultureInfo.InvariantCulture)} · {(isBook ? En.Lab.AboutTheBook : En.Lab.AboutThePaper)}");
        foreach (var paragraph in entry.Paragraphs)
        {
            PlainText(paper).ShouldContain(PlainText(paragraph));
        }

        var expected = PlainText(entry.Citation) + (language is null ? "" : $" ({language})");
        var lines = Regex.Matches(paper, """<p\b[^>]*\bdata-paper-link\b[^>]*>(?<content>.*?)</p>""", RegexOptions.Singleline)
            .Select(match => PlainText(match.Groups["content"].Value))
            .ToList();
        lines.ShouldHaveSingleItem("the paper has not one citation line").ShouldBe(expected);
    }
}
