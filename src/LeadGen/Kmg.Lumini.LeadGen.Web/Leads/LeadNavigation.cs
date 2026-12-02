using Kmg.Lumini.LeadGen.Web.Auth;
using Kmg.Lumini.LeadGen.Web.Searches;

namespace Kmg.Lumini.LeadGen.Web.Leads;

/// <summary>What the caller's grants show on the Lead pages.</summary>
/// <param name="ShowsLeads">Whether the Leads list and the detail pages are offered (Lead Read).</param>
/// <param name="ShowsNew">
/// Whether "New" is offered: Lead Write, and Search Read, because a lead is created only from a
/// stored search result the caller can read.
/// </param>
/// <param name="ShowsEdit">Whether "Edit" is offered on a detail page (Lead Write).</param>
/// <param name="ShowsDelete">Whether "Delete" is offered on a detail page (Lead Write).</param>
/// <param name="ShowsSourceSearch">Whether a lead's source search is linked (Search Read).</param>
public sealed record LeadControls(bool ShowsLeads, bool ShowsNew, bool ShowsEdit, bool ShowsDelete, bool ShowsSourceSearch);

/// <summary>
/// The addresses of the Lead pages and which of them the caller's grants admit, decided here so
/// the rule is tested; the pages and the menu only draw it.
/// </summary>
/// <remarks>
/// Platform's entity-route guards, applied to Lead: a list page, and one detail page that is
/// also the create page and the edit page. Lead Read is enough for the list and an existing
/// lead's detail, without Search Read. A caller who may not create is sent from New to the list,
/// one who may not edit from Edit to the lead's detail, and one who may not even read to their
/// landing. Hiding is a convenience: the service still decides every request (spec LG-009, R2,
/// R6). Paths are relative to the base, as <c>NavigationManager.ToBaseRelativePath</c> gives them.
/// </remarks>
public static class LeadNavigation
{
    public const string List = "leads";

    public const string New = List + "/new";

    private const string EditSegment = "edit";

    public static string Detail(Guid id) => $"{List}/{id}";

    public static string Edit(Guid id) => $"{Detail(id)}/{EditSegment}";

    /// <summary>The controls offered to a caller with these grants.</summary>
    public static LeadControls ControlsFor(ProductGrants grants)
    {
        ArgumentNullException.ThrowIfNull(grants);

        return new LeadControls(
            ShowsLeads: grants.ShowsLeads,
            ShowsNew: grants.LeadWrite && grants.ShowsSearches,
            ShowsEdit: grants.LeadWrite,
            ShowsDelete: grants.LeadWrite,
            ShowsSourceSearch: grants.ShowsSearches);
    }

    /// <summary>
    /// Where a caller with these grants who opened <paramref name="relativePath"/> is sent, or
    /// <c>null</c> to leave them there. Only the Lead pages are decided here.
    /// </summary>
    public static string? RedirectFor(string relativePath, ProductGrants grants)
    {
        ArgumentNullException.ThrowIfNull(grants);

        var path = SearchNavigation.PathOf(relativePath);
        var segments = path.Split('/');

        if (!string.Equals(segments[0], List, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var controls = ControlsFor(grants);

        if (!controls.ShowsLeads)
        {
            return grants.Landing;
        }

        if (segments.Length == 2 && string.Equals(segments[1], "new", StringComparison.OrdinalIgnoreCase))
        {
            return controls.ShowsNew ? null : List;
        }

        if (segments.Length == 3 && string.Equals(segments[2], EditSegment, StringComparison.OrdinalIgnoreCase))
        {
            return controls.ShowsEdit ? null : $"{List}/{segments[1]}";
        }

        return null;
    }
}
