using System.Reflection;
using Kmg.Lumini.Quant.Bff.Components.Pages;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;
using Microsoft.AspNetCore.Components;

namespace Kmg.Lumini.Quant.Bff.UnitTests.Components;

// Every routable page names the text classes it renders (spec Q-059, R3, R21), so the languages
// it is offered in follow from its text and a page without the declaration fails here, not in
// production.
public class PageTextTests
{
    [Fact]
    public void PageText_EveryRoutablePage_IsDeclared()
    {
        // The page types the router finds: Quant.Bff's own and Quant.Web's (Routes.razor).
        var pages = new[] { typeof(Home).Assembly, typeof(Kmg.Lumini.Quant.Web._Imports).Assembly }
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => type.GetCustomAttributes<RouteAttribute>(inherit: false).Any())
            .ToList();

        pages.ShouldContain(typeof(Home));
        pages.ShouldContain(typeof(NotFound));
        pages.Count.ShouldBeGreaterThanOrEqualTo(17);
        foreach (var page in pages)
        {
            var declared = page.GetCustomAttribute<PageTextAttribute>(inherit: false);
            declared.ShouldNotBeNull($"{page.FullName} does not declare its text with [PageText]");

            // The layout's text is on every page.
            declared.TextTypes.ShouldContain(typeof(SiteText), page.FullName);
            declared.TextTypes.ShouldBeUnique(page.FullName);
            QuantText.PageLanguages(page).ShouldContain(QuantLanguage.En);
        }
    }

    // Spec Q-060, R6: every lab page and Methodology show formulas, whose words are FormulaText's,
    // so each names it; a page then has a language only when the formula words do too.
    [Fact]
    public void PageText_EveryLabPageAndMethodology_NamesFormulaText()
    {
        var labPages = typeof(Home).Assembly.GetTypes()
            .Where(type => type.Namespace == typeof(Kmg.Lumini.Quant.Bff.Components.Pages.Labs.Distributions).Namespace)
            .Where(type => type.GetCustomAttributes<RouteAttribute>(inherit: false).Any())
            .Where(type => type != typeof(Kmg.Lumini.Quant.Bff.Components.Pages.Labs.Index))
            .ToList();
        labPages.Count.ShouldBe(15);

        foreach (var page in labPages.Append(typeof(Methodology)))
        {
            var declared = page.GetCustomAttribute<PageTextAttribute>(inherit: false).ShouldNotBeNull(page.FullName);
            declared.TextTypes.ShouldContain(typeof(FormulaText), page.FullName);
        }

        // A page with formulas has no language its formula words lack.
        var withoutFormulaWords = new Dictionary<QuantLanguage, IReadOnlyList<Type>>
        {
            [QuantLanguage.Es] = [typeof(SiteTextEs), typeof(CatalogueTextEs), typeof(MethodologyTextEs)],
        };
        var withFormulaWords = new Dictionary<QuantLanguage, IReadOnlyList<Type>>
        {
            [QuantLanguage.Es] = [.. withoutFormulaWords[QuantLanguage.Es], typeof(FormulaTextEs)],
        };
        QuantText.PageLanguages(typeof(Methodology), withoutFormulaWords).ShouldBe([QuantLanguage.En]);
        QuantText.PageLanguages(typeof(Methodology), withFormulaWords).ShouldBe([QuantLanguage.En, QuantLanguage.Es]);
    }

    // Spec Q-060, R8: every class the LAB01 page names is translated, so it has all three languages.
    [Fact]
    public void PageLanguages_Distributions_IsEnglishSpanishUkrainian() =>
        QuantText.PageLanguages(typeof(Kmg.Lumini.Quant.Bff.Components.Pages.Labs.Distributions))
            .ShouldBe([QuantLanguage.En, QuantLanguage.Es, QuantLanguage.Uk]);

    private sealed class SiteTextEs : SiteText;

    private sealed class CatalogueTextEs : CatalogueText;

    private sealed class MethodologyTextEs : MethodologyText;

    private sealed class FormulaTextEs : FormulaText;
}
