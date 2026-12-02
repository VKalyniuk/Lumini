using Kmg.Lumini.Quant.Bff.Hosting;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;
using Microsoft.AspNetCore.Components.Endpoints;
using Microsoft.AspNetCore.Diagnostics;

namespace Kmg.Lumini.Quant.Bff.Components;

/// <summary>
/// The language of the page one request renders (spec Q-059, R8, R9, R12, R15, R17): the
/// language from <see cref="IQuantLanguageFeature.Language"/>, its text, the languages the page
/// is offered in, and the language each internal link goes to. <c>App.razor</c> makes it once per
/// request and cascades it to the layout and the pages; an island receives only its code.
/// </summary>
public sealed class PageLanguage
{
    private readonly QuantPages pages;
    private readonly IOfferedLanguages enabled;

    private PageLanguage(
        QuantLanguage language,
        IReadOnlyList<QuantLanguage> offered,
        string path,
        string query,
        QuantPages pages,
        IOfferedLanguages enabled)
    {
        Language = language;
        Text = QuantText.For(language);
        Offered = offered;
        Path = path;
        Query = query;
        this.pages = pages;
        this.enabled = enabled;
    }

    /// <summary>The language the page renders in.</summary>
    public QuantLanguage Language { get; }

    /// <summary>The page's text, in <see cref="Language"/>.</summary>
    public QuantText Text { get; }

    /// <summary>
    /// The languages the page is offered in, in the enabled list's order: one for the head's
    /// alternates and one switcher item each.
    /// </summary>
    public IReadOnlyList<QuantLanguage> Offered { get; }

    /// <summary>The page's path without the language prefix, as <see cref="SitePaths"/> holds paths.</summary>
    public string Path { get; }

    /// <summary>The page's query string with its <c>?</c>, or empty.</summary>
    public string Query { get; }

    /// <summary>
    /// The request's page language: <see cref="IQuantLanguageFeature.Language"/> (English when
    /// there is no feature), and the languages of the endpoint's page read now from the enabled
    /// ones. A re-executed request - the not-found page - keeps the path and query it was asked
    /// for, so the switcher and the alternates name the address the visitor typed (R10).
    /// </summary>
    public static PageLanguage For(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var language = context.Features.Get<IQuantLanguageFeature>()?.Language ?? QuantLanguage.En;
        var pages = context.RequestServices.GetRequiredService<QuantPages>();
        var enabled = context.RequestServices.GetRequiredService<IOfferedLanguages>();
        var reExecuted = context.Features.Get<IStatusCodeReExecuteFeature>();
        var path = reExecuted is null ? context.Request.Path.Value : reExecuted.OriginalPath;
        var query = reExecuted is null ? context.Request.QueryString.Value : reExecuted.OriginalQueryString;
        var page = context.GetEndpoint()?.Metadata.GetMetadata<ComponentTypeMetadata>()?.Type;
        IReadOnlyList<QuantLanguage> offered = page is null ? [language] : QuantText.Offered(page, enabled);
        return new PageLanguage(
            language,
            offered.Contains(language) ? offered : [language],
            string.IsNullOrEmpty(path) ? SitePaths.HomePath : path,
            query ?? string.Empty,
            pages,
            enabled);
    }

    /// <summary>This page's URL in <paramref name="language"/>, query kept: a switcher item's target.</summary>
    public string UrlIn(QuantLanguage language) => SitePaths.For(language, Path + Query);

    /// <summary>
    /// The language a link to <paramref name="path"/> goes to: the page's own when the target is
    /// offered in it, else English (R17).
    /// </summary>
    public QuantLanguage LinkLanguage(string path) =>
        Language == QuantLanguage.En || pages.Offered(path, enabled).Contains(Language) ? Language : QuantLanguage.En;

    /// <summary>
    /// A link to <paramref name="path"/> leaves the page's language: its target is offered in
    /// English only, so the link points at the English URL and carries the English tag (R17).
    /// </summary>
    public bool IsEnglishOnly(string path) => LinkLanguage(path) != Language;
}
