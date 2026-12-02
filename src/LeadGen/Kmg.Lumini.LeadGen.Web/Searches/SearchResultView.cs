using Kmg.Lumini.LeadGen.Web.Searches.SocialDiscovery;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches;

namespace Kmg.Lumini.LeadGen.Web.Searches;

/// <summary>What the live-results area shows.</summary>
public enum SearchResultViewState
{
    /// <summary>No live response is held: a stored search shows its references only.</summary>
    None = 0,

    /// <summary>The provider returned no businesses.</summary>
    EmptyResponse = 1,

    /// <summary>Businesses were received, but none with details passes the filters; Reset filters is offered.</summary>
    NoMatches = 2,

    Shown = 3
}

/// <summary>One drawing of the live response under the current filters and ordering.</summary>
/// <param name="State">What the live-results area shows.</param>
/// <param name="Rows">
/// The businesses listed first: with transforms, the displayable ones that pass the filters in
/// the chosen order; without, every received business in original rank order, as LG-011 shows it.
/// </param>
/// <param name="Fallback">
/// With transforms, the businesses listed by reference only, in original rank order, untouched by
/// any filter or ordering; otherwise empty, as they are among <paramref name="Rows"/>.
/// </param>
/// <param name="ReceivedCount">Every business the run received.</param>
/// <param name="DisplayableCount">Those whose provider details may be shown.</param>
/// <param name="FallbackCount">Those listed by reference only.</param>
/// <param name="VisibleCount">The displayable businesses that pass the filters.</param>
/// <param name="OffersTransforms">Whether filter and sort controls are shown.</param>
/// <param name="TransformsUnavailable">Why the controls are not shown, or <c>null</c> when they are or nothing needs explaining.</param>
/// <param name="SortOptions">The orderings offered; empty without transforms.</param>
/// <param name="Sort">The ordering applied.</param>
/// <param name="OffersRatingFilter">Whether the minimum rating may be set: some displayable business has a rating.</param>
/// <param name="Status">The counts, announced politely after each change, or <c>null</c> without transforms.</param>
/// <param name="OrderNote">Says an alternate ordering is the person's view, or <c>null</c> in original rank.</param>
public sealed record SearchResultProjection(
    SearchResultViewState State,
    IReadOnlyList<FoundBusinessDto> Rows,
    IReadOnlyList<FoundBusinessDto> Fallback,
    int ReceivedCount,
    int DisplayableCount,
    int FallbackCount,
    int VisibleCount,
    bool OffersTransforms,
    string? TransformsUnavailable,
    IReadOnlyList<SearchResultSortMode> SortOptions,
    SearchResultSortMode Sort,
    bool OffersRatingFilter,
    SearchAnnouncement? Status,
    string? OrderNote)
{
    /// <summary>
    /// The original ranks of every business listed now - filtered rows and references without
    /// details - the references "Select all visible" acts on (spec LG-012, R7).
    /// </summary>
    public IReadOnlyList<int> ShownRanks => [.. Rows.Select(business => business.Rank), .. Fallback.Select(business => business.Rank)];

    public static readonly SearchResultProjection None = new(
        SearchResultViewState.None, [], [], 0, 0, 0, 0, false, null, [], SearchResultSortMode.OriginalRank, false, null, null);
}

/// <summary>
/// The filters, ordering and expanded rows a person set on one Search detail's live response,
/// and the projection they produce (spec LG-012, R1, R5, R6, R8).
/// </summary>
/// <remarks>
/// <para>
/// A projection is a separate list over the original rows: no row, rank, count or stored metadata
/// changes, and nothing is sent - no provider call, rerun, save or export. Only businesses whose
/// provider details may be shown (<see cref="ProviderAttribution"/>) enter a filter, an ordering
/// or a control's availability; the rest stay in their own original-rank section, their
/// suppressed fields never read.
/// </para>
/// <para>
/// Transforms are offered only for a held live response while <c>CanTransformLiveResults</c>
/// holds. Losing it resets the view to original rank and clears the filters, keeping the live
/// response itself. Everything here lives in memory for the response it was set on: another
/// search, run or organization, or no live response, clears it. Opening or closing a row's
/// details is not a departure and keeps the filters, the ordering and the selection.
/// </para>
/// </remarks>
public sealed class SearchResultView
{
    private readonly HashSet<int> expanded = [];
    private (Guid SearchId, Guid? OrganizationId, int Generation)? shown;

    public SearchResultFilters Filters { get; } = new();

    /// <summary>The per-platform social status filters, read from the page's transient checks (spec LG-015, R8).</summary>
    public SocialStatusFilter Social { get; } = new();

    public SearchResultSortMode Sort { get; set; }

    /// <summary>The ranks whose inline details are open: the signal a details view keeps across a toggle.</summary>
    public IReadOnlySet<int> ExpandedRanks => expanded;

    /// <summary>Whether no filter is set and the order is the original rank.</summary>
    public bool IsDefault => Filters.IsEmpty && Social.IsEmpty && Sort == SearchResultSortMode.OriginalRank;

    /// <summary>
    /// The projection of <paramref name="live"/>, with transforms only while
    /// <paramref name="canTransform"/> holds; the social filters read what <paramref name="discovery"/>
    /// holds now, and without it every business is Not checked.
    /// </summary>
    public SearchResultProjection Project(LiveSearchRun? live, bool canTransform, SocialDiscoveryState? discovery = null)
    {
        if (live is null)
        {
            Clear();
            return SearchResultProjection.None;
        }

        var key = (live.SearchId, live.OrganizationId, live.Generation);
        // Another response than the one the view was set on starts it afresh.
        if (shown is not null && shown != key)
        {
            Clear();
        }

        shown = key;

        List<FoundBusinessDto> ordered = [.. live.Run.Results.OrderBy(business => business.Rank)];
        List<FoundBusinessDto> displayable = [.. ordered.Where(Displayable)];
        List<FoundBusinessDto> fallback = [.. ordered.Where(business => !Displayable(business))];
        var received = ordered.Count;

        if (!canTransform || displayable.Count == 0)
        {
            if (!canTransform)
            {
                Reset();
            }

            return new SearchResultProjection(
                received == 0 ? SearchResultViewState.EmptyResponse : SearchResultViewState.Shown,
                ordered, [], received, displayable.Count, fallback.Count, displayable.Count,
                false,
                !canTransform && received > 0 ? SearchMessages.TransformsUnavailable : null,
                [], SearchResultSortMode.OriginalRank, false, null, null);
        }

        var options = SearchResultSort.Available(displayable);
        if (!options.Contains(Sort))
        {
            Sort = SearchResultSortMode.OriginalRank;
        }

        var visible = SearchResultSort.Order(displayable.Where(business => Filters.Matches(business) && Social.Matches(live, business, discovery)), Sort);

        return new SearchResultProjection(
            visible.Count == 0 ? SearchResultViewState.NoMatches : SearchResultViewState.Shown,
            visible, fallback, received, displayable.Count, fallback.Count, visible.Count,
            true, null, options, Sort,
            displayable.Any(business => business.Rating is not null),
            new SearchAnnouncement(SearchMessages.VisibleCount(visible.Count, displayable.Count, received, fallback.Count), IsAlert: false),
            Sort == SearchResultSortMode.OriginalRank ? null : SearchMessages.AlternateOrderNote);
    }

    /// <summary>Clears every filter and restores the original rank; nothing is sent.</summary>
    public void Reset()
    {
        Filters.Reset();
        Social.Reset();
        Sort = SearchResultSortMode.OriginalRank;
    }

    /// <summary>Opens or closes the details of <paramref name="rank"/>; the filters and the ordering stay.</summary>
    public bool ToggleDetails(int rank) => expanded.Add(rank) || !expanded.Remove(rank);

    /// <summary>Drops everything held: the view was left, or its search or context changed.</summary>
    public void Clear()
    {
        Reset();
        expanded.Clear();
        shown = null;
    }

    private static bool Displayable(FoundBusinessDto business) => ProviderAttribution.For(business).ShowsProviderContent;
}
