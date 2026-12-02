using System.Globalization;
using Kmg.Lumini.LeadGen.Web.Leads;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches;

namespace Kmg.Lumini.LeadGen.Web.Searches;

/// <summary>One labelled value of a business's inline details.</summary>
/// <param name="Label">The term the definition list shows.</param>
/// <param name="Value">The value: a link only for a safe external address, otherwise inert text.</param>
/// <param name="Supplied">Whether the source supplied a value; otherwise <see cref="SearchMessages.NotSupplied"/> is shown.</param>
/// <param name="Note">Why a supplied address is not a link, or <c>null</c>.</param>
public sealed record BusinessDetailField(string Label, SearchLink Value, bool Supplied, string? Note = null);

/// <summary>A live business's inline details as the expanded section draws them.</summary>
/// <param name="Rank">The business's original rank, its identity in the section.</param>
/// <param name="Heading">The business's name as received, or <see cref="SearchMessages.NotSupplied"/>.</param>
/// <param name="Fields">The received fields, in a fixed order; a missing one says so.</param>
/// <param name="Provider">The provider, named as such.</param>
/// <param name="RunCompletion">When the run finished, or that it is not available; never a verification time.</param>
/// <param name="Discovery">Social discovery's state; <see cref="SearchMessages.NotChecked"/> without a result.</param>
/// <param name="Credit">The section's own provider credit.</param>
/// <param name="SavePath">The New lead page for this Search ID and rank only, or <c>null</c> when saving is not offered.</param>
/// <param name="SaveLabel">The save link's accessible name.</param>
public sealed record BusinessDetailsView(
    int Rank,
    string Heading,
    IReadOnlyList<BusinessDetailField> Fields,
    SearchField Provider,
    SearchField RunCompletion,
    SearchField Discovery,
    ProviderCredit Credit,
    string? SavePath,
    string SaveLabel);

/// <summary>Stored results shown from history: references, and what may be done about the missing details.</summary>
/// <param name="Explanation">That the stored record holds a reference for each result, not company content.</param>
/// <param name="References">Each result's rank and Maps reference, a link only when safe; no details to expand.</param>
public sealed record BusinessReferenceHistoryView(string Explanation, IReadOnlyList<SearchReference> References);

/// <summary>
/// Which live business's details are open on a Search detail view, and where focus goes when they
/// close (spec LG-013, R1, R5, R8).
/// </summary>
/// <remarks>
/// <para>
/// One section is open at a time, identified by the business's original rank within the live
/// response it was opened on - never its name or its place in the drawn list. Only a business
/// whose provider details may be shown (<see cref="ProviderAttribution"/>) can be opened; a
/// reference-only result or a stored reference has nothing to expand. Opening or closing is
/// local: no navigation, no history entry, nothing sent, and the filters, the ordering and the
/// selection stay as they are.
/// </para>
/// <para>
/// Everything is held for one live response only: no response, another search, run or
/// organization, a leave, a sign-out or a revoked capability drops it. A row the filters hide
/// closes without moving focus. Closing from inside the section returns focus to the row's
/// toggle; opening moves no focus. <see cref="Closed"/> tells a later slice (LG-015) that a
/// row's transient work is no longer wanted.
/// </para>
/// </remarks>
public sealed class BusinessResultDetailsState
{
    private (Guid SearchId, Guid? OrganizationId, int Generation)? context;
    private int? focusRank;

    /// <summary>The original rank whose details are open, or <c>null</c>.</summary>
    public int? ExpandedRank { get; private set; }

    /// <summary>Raised with the rank whose section closed, for whatever reason.</summary>
    public event Action<int>? Closed;

    /// <summary>The toggle's element id for <paramref name="rank"/>.</summary>
    public static string ToggleId(int rank) => $"business-toggle-{rank}";

    /// <summary>The section's element id for <paramref name="rank"/>, which the toggle controls.</summary>
    public static string SectionId(int rank) => $"business-details-{rank}";

    /// <summary>The section heading's element id for <paramref name="rank"/>.</summary>
    public static string HeadingId(int rank) => $"business-details-heading-{rank}";

    /// <summary>Whether <paramref name="business"/> offers an expansion: only live content that may be shown.</summary>
    public static bool Offers(FoundBusinessDto? business) =>
        business is not null && ProviderAttribution.For(business).ShowsProviderContent;

    /// <summary>Whether the details of <paramref name="rank"/> are open.</summary>
    public bool IsExpanded(int rank) => ExpandedRank == rank;

    /// <summary>
    /// Opens the details of <paramref name="rank"/> in <paramref name="live"/>, closing any other;
    /// refused for a rank the response does not hold or whose details may not be shown.
    /// </summary>
    public bool Open(LiveSearchRun? live, int rank)
    {
        Track(live);

        if (live is null || !Offers(live.Run.Results.FirstOrDefault(business => business.Rank == rank)))
        {
            return false;
        }

        if (ExpandedRank == rank)
        {
            return true;
        }

        CloseExpanded(returnFocus: false);
        ExpandedRank = rank;
        return true;
    }

    /// <summary>Opens the details of <paramref name="rank"/>, or closes them when they are open.</summary>
    public bool Toggle(LiveSearchRun? live, int rank)
    {
        Track(live);

        if (ExpandedRank == rank)
        {
            CloseExpanded(returnFocus: false);
            return false;
        }

        return Open(live, rank);
    }

    /// <summary>
    /// Closes the open section; with <paramref name="focusInside"/>, focus returns to its toggle.
    /// </summary>
    public void Close(bool focusInside) => CloseExpanded(focusInside);

    /// <summary>
    /// Brings the state up to the drawn view: another live response, or none, drops everything;
    /// an open row not among <paramref name="visibleRanks"/> closes, focus untouched.
    /// </summary>
    public void Sync(LiveSearchRun? live, IReadOnlyCollection<int> visibleRanks)
    {
        ArgumentNullException.ThrowIfNull(visibleRanks);

        Track(live);

        if (ExpandedRank is { } rank && !visibleRanks.Contains(rank))
        {
            CloseExpanded(returnFocus: false);
        }
    }

    /// <summary>
    /// Whether the toggle of <paramref name="rank"/> takes focus now, after its section closed from
    /// inside; answers <c>true</c> once.
    /// </summary>
    public bool TakeFocus(int rank)
    {
        if (focusRank != rank)
        {
            return false;
        }

        focusRank = null;
        return true;
    }

    /// <summary>Drops everything held: the view was left, or its response or context is gone.</summary>
    public void Clear()
    {
        CloseExpanded(returnFocus: false);
        focusRank = null;
        context = null;
    }

    private void Track(LiveSearchRun? live)
    {
        if (live is null)
        {
            Clear();
            return;
        }

        var key = (live.SearchId, live.OrganizationId, live.Generation);
        if (context is not null && context != key)
        {
            Clear();
        }

        context = key;
    }

    private void CloseExpanded(bool returnFocus)
    {
        if (ExpandedRank is not { } rank)
        {
            return;
        }

        ExpandedRank = null;
        focusRank = returnFocus ? rank : null;
        Closed?.Invoke(rank);
    }
}

/// <summary>
/// What a live business's inline details show, decided here so the rules are tested (spec LG-013,
/// R2-R4, R6, R7).
/// </summary>
/// <remarks>
/// <para>
/// Every field is the provider's value as received: a null or blank one is Not supplied by source,
/// zero reviews is zero, a missing rating is no rating. Nothing is invented, split, verified or
/// inferred, and nothing is editable. Addresses follow <see cref="SearchLinks"/>: an unsafe one
/// stays inert text with an explanation. The section carries its own credit from
/// <see cref="ProviderAttribution"/>.
/// </para>
/// <para>
/// The stored search's FinishedAt is shown only from authorized metadata of the same search, and
/// only as the run's completion - never as when a field was checked. Without a discovery result,
/// social discovery is Not checked. Saving is the row's own entry, by Search ID and original rank
/// only, and depends on nothing about discovery or missing fields.
/// </para>
/// </remarks>
public static class BusinessResultDetailsPresentation
{
    /// <summary>
    /// The details of <paramref name="business"/> from the live response of
    /// <paramref name="searchId"/>, or <c>null</c> when they may not be shown.
    /// </summary>
    /// <param name="metadata">The stored search as the caller may read it, or <c>null</c> when it is not available.</param>
    /// <param name="saveEntry">What the page offers for saving its results as leads.</param>
    /// <param name="discovery">The discovery state's text from a later slice, or <c>null</c> without a result.</param>
    public static BusinessDetailsView? For(
        FoundBusinessDto business,
        Guid searchId,
        SearchDto? metadata,
        LeadSaveEntry saveEntry,
        string? discovery = null)
    {
        ArgumentNullException.ThrowIfNull(business);
        ArgumentNullException.ThrowIfNull(saveEntry);

        var credit = ProviderAttribution.For(business);
        if (!credit.ShowsProviderContent)
        {
            return null;
        }

        var stored = metadata is not null && metadata.Id == searchId ? metadata : null;

        return new BusinessDetailsView(
            business.Rank,
            Supplied(business.Name) ?? SearchMessages.NotSupplied,
            [
                Text(SearchMessages.BusinessNameLabel, business.Name),
                Text(SearchMessages.CategoryLabel, business.Category),
                Text(SearchMessages.AddressLabel, business.Address),
                Text(SearchMessages.PhoneLabel, business.Phone),
                Link(SearchMessages.WebsiteLabel, business.WebsiteUrl, business.WebsiteUrl?.Trim() ?? string.Empty),
                Link(SearchMessages.MapsLabel, business.MapsUrl, SearchMessages.MapsLinkLabel(business.Rank)),
                Text(SearchMessages.RatingLabel, business.Rating?.ToString("0.0", CultureInfo.InvariantCulture)),
                Text(SearchMessages.ReviewCountLabel, business.ReviewCount?.ToString(CultureInfo.InvariantCulture)),
                Text(SearchMessages.BusinessStatusLabel, Supplied(business.BusinessStatus) is { } status ? SearchMessages.BusinessStatusText(status) : null)
            ],
            new SearchField(SearchMessages.ProviderLabel, ProviderAttribution.GoogleMapsText),
            new SearchField(
                SearchMessages.RunCompletedLabel,
                stored is null
                    ? SearchMessages.RunCompletedUnavailable
                    : stored.FinishedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)),
            new SearchField(SearchMessages.SocialDiscoveryLabel, Supplied(discovery) ?? SearchMessages.NotChecked),
            credit,
            SavePath(business.Rank, stored, saveEntry),
            LeadMessages.SaveOneLabel(business.Rank));
    }

    /// <summary>
    /// A stored search's results shown from history, without a live response: their references
    /// with an explanation; <c>null</c> while a live response is held or there are no references.
    /// Nothing is fetched to fill them, and missing content is never called not found. Rerun is
    /// not here: the page's action row offers it once (LG-010).
    /// </summary>
    public static BusinessReferenceHistoryView? ForHistory(SearchDetailView detail)
    {
        ArgumentNullException.ThrowIfNull(detail);

        if (detail.HoldsLiveRun || detail.References.Count == 0)
        {
            return null;
        }

        return new BusinessReferenceHistoryView(
            SearchMessages.ReferenceHistoryNote,
            detail.References);
    }

    // The row's own save: the stored search must hold this rank, and the page must offer saving.
    private static string? SavePath(int rank, SearchDto? stored, LeadSaveEntry entry) =>
        entry.ShowsSingleSave && stored is not null && stored.Results.Any(reference => reference.Rank == rank)
            ? LeadPresentation.SaveOnePath(stored.Id, rank)
            : null;

    private static string? Supplied(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static BusinessDetailField Text(string label, string? value) => Supplied(value) is { } text
        ? new BusinessDetailField(label, new SearchLink(text, null, text), Supplied: true)
        : new BusinessDetailField(label, new SearchLink(SearchMessages.NotSupplied, null, SearchMessages.NotSupplied), Supplied: false);

    private static BusinessDetailField Link(string label, string? value, string linkText)
    {
        if (Supplied(value) is null)
        {
            return Text(label, null);
        }

        var link = SearchLinks.For(value, linkText);
        return new BusinessDetailField(label, link, Supplied: true, link.IsExternal ? null : SearchMessages.LinkUnavailable);
    }
}
