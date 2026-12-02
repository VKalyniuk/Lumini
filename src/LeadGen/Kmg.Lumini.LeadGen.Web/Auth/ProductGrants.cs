using Kmg.Lumini.LeadGen.Web.Leads;
using Kmg.Lumini.LeadGen.Web.Searches;

namespace Kmg.Lumini.LeadGen.Web.Auth;

/// <summary>
/// What the caller's grants admit over LeadGen's two resources, as <c>AuthState.Can</c> answers
/// them: a Read flag is also set by the Write that covers it.
/// </summary>
/// <remarks>
/// Decides where the application opens and which sections the menu offers (spec LG-009, R1,
/// R2). A convenience, not a check: the service still decides every request.
/// </remarks>
public sealed record ProductGrants(bool SearchRead, bool SearchWrite, bool LeadRead, bool LeadWrite)
{
    /// <summary>Nothing granted: what a caller who is not able to work holds.</summary>
    public static readonly ProductGrants None = new(false, false, false, false);

    /// <summary>Whether the Searches section is offered.</summary>
    public bool ShowsSearches => SearchRead || SearchWrite;

    /// <summary>Whether the Leads section is offered.</summary>
    public bool ShowsLeads => LeadRead || LeadWrite;

    /// <summary>
    /// Where the root opens: the Searches when they are readable, otherwise the Leads, and the
    /// no-access screen with neither.
    /// </summary>
    public string Landing =>
        ShowsSearches ? SearchNavigation.List
        : ShowsLeads ? LeadNavigation.List
        : SearchNavigation.NoAccess;
}
