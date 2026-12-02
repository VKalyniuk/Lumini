using Kmg.Lumini.LeadGen.Web.Auth;

namespace Kmg.Lumini.LeadGen.Web.Searches;

/// <summary>What the caller's Search grants show: the menu entry, and the New search button.</summary>
/// <param name="ShowsSearches">Whether the history list and the detail pages are offered (Read).</param>
/// <param name="ShowsNew">Whether "New search" is offered (Write).</param>
public sealed record SearchControls(bool ShowsSearches, bool ShowsNew);

/// <summary>
/// The addresses of the Search pages and which of them the caller's grants admit, decided here so
/// the rule is tested; the pages and the menu only draw it.
/// </summary>
/// <remarks>
/// Platform's entity-route guards, applied to Search: a list page, a create page and a read-only
/// detail page per search - a search is immutable, so there is no edit page. A caller who may
/// not write is sent from New to the list; one who may not even read goes to their landing,
/// the Leads or the no-access screen. Hiding is a convenience: the service still decides every
/// request (spec LG-007, R1; LG-009, R1). Paths are relative to the base, as <c>NavigationManager.ToBaseRelativePath</c> gives them.
/// </remarks>
public static class SearchNavigation
{
    public const string List = "searches";

    public const string New = List + "/new";

    public const string NoAccess = "no-access";

    /// <summary>The New page's query parameter naming a stored search to reuse: a lookup, never a run.</summary>
    public const string RerunParameter = "fromSearch";

    public static string Detail(Guid id) => $"{List}/{id}";

    /// <summary>The New page prefilled from the stored search <paramref name="sourceId"/> (spec LG-010, R1).</summary>
    public static string Rerun(Guid sourceId) => $"{New}?{RerunParameter}={sourceId}";

    /// <summary>The controls offered to a caller with these grants. Write covers Read.</summary>
    public static SearchControls ControlsFor(bool canRead, bool canWrite) =>
        new(ShowsSearches: canRead || canWrite, ShowsNew: canWrite);

    /// <summary>
    /// Where a caller with these grants who opened <paramref name="relativePath"/> is sent, or
    /// <c>null</c> to leave them there. Only the root and the Search pages are decided here.
    /// </summary>
    /// <remarks>
    /// The root, and a Search page opened without Search Read, go to the caller's landing: the
    /// Leads for a member granted only Leads, the no-access screen with neither (spec LG-009, R1).
    /// </remarks>
    public static string? RedirectFor(string relativePath, ProductGrants grants)
    {
        ArgumentNullException.ThrowIfNull(grants);

        var path = PathOf(relativePath);

        if (path.Length == 0)
        {
            return grants.Landing;
        }

        if (!IsSearchPage(path))
        {
            return null;
        }

        var controls = ControlsFor(grants.SearchRead, grants.SearchWrite);

        if (!controls.ShowsSearches)
        {
            return grants.Landing;
        }

        return string.Equals(path, New, StringComparison.OrdinalIgnoreCase) && !controls.ShowsNew
            ? List
            : null;
    }

    private static bool IsSearchPage(string path) =>
        string.Equals(path, List, StringComparison.OrdinalIgnoreCase)
        || path.StartsWith(List + "/", StringComparison.OrdinalIgnoreCase);

    // Drops the query string, the fragment and the slashes around the path.
    internal static string PathOf(string relativePath)
    {
        var path = relativePath;
        var end = path.IndexOfAny(['?', '#']);
        if (end >= 0)
        {
            path = path[..end];
        }

        return path.Trim('/');
    }
}
