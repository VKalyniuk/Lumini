using Kmg.Lumini.LeadGen.Web.Auth;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches;

namespace Kmg.Lumini.LeadGen.Web.Leads;

/// <summary>Why a selection may not be saved as leads now.</summary>
public enum LeadSelectionRefusal
{
    /// <summary>Nothing stands in the way: the batch may start.</summary>
    None = 0,

    /// <summary>No reference is selected; nothing is sent.</summary>
    Empty = 1,

    /// <summary>A batch is already running; a repeated activation starts no second one.</summary>
    Busy = 2,

    /// <summary>The caller cannot read the search or cannot write leads.</summary>
    NoPermission = 3,

    /// <summary>The search belongs to another organization than the one the caller stands in.</summary>
    OtherOrganization = 4
}

/// <summary>How the "Select all visible" checkbox stands over the references a person sees now.</summary>
public enum LeadVisibleSelection
{
    /// <summary>No reference is visible: the checkbox is disabled.</summary>
    NoneVisible = 0,

    /// <summary>No visible reference is selected.</summary>
    Unchecked = 1,

    /// <summary>Some visible references are selected, not all.</summary>
    Mixed = 2,

    /// <summary>Every visible reference is selected.</summary>
    Checked = 3
}

/// <summary>
/// A confirmed batch: the stored search the references come from, the organization the leads
/// are saved in, and the selected ranks in rank order, each once.
/// </summary>
public sealed record LeadBatchRequest(Guid SourceSearchId, Guid OrganizationId, IReadOnlyList<int> Ranks);

/// <summary>
/// Which stored references of one loaded search are selected to be saved as leads, and whether
/// they may be saved now (spec LG-009, R10, R13).
/// </summary>
/// <remarks>
/// <para>
/// A reference is its rank in the stored search, nothing of the business: a rank the loaded
/// search does not hold cannot be selected, and a rank selected twice is selected once.
/// </para>
/// <para>
/// The selection lives in memory with the page that loaded the search, and a page drops it on
/// a switch or a sign-out; the organization check here still refuses a selection whose search
/// is not the active organization's. A convenience, not a check: the service still proves the
/// source and decides every save.
/// </para>
/// <para>
/// Filters and orderings of the live response only change which references are visible: a
/// selected reference they hide stays selected and is still saved, and a batch keeps the
/// original rank order whatever order the rows are shown in (spec LG-012, R7). Visible means
/// the listed businesses that pass the filters and the references listed without details.
/// </para>
/// </remarks>
public sealed class LeadSelection
{
    private readonly HashSet<int> available;
    private readonly SortedSet<int> selected = [];

    /// <summary>A selection, empty, over the stored references of <paramref name="search"/>.</summary>
    public LeadSelection(SearchDto search)
    {
        ArgumentNullException.ThrowIfNull(search);

        SearchId = search.Id;
        OrganizationId = search.OrganizationId;
        available = search.Results.Select(reference => reference.Rank).ToHashSet();
    }

    /// <summary>The stored search the references come from.</summary>
    public Guid SearchId { get; }

    /// <summary>The organization the search belongs to.</summary>
    public Guid OrganizationId { get; }

    /// <summary>The selected ranks, in rank order whatever order they were selected in.</summary>
    public IReadOnlyList<int> Selected => [.. selected];

    /// <summary>How many references are selected.</summary>
    public int Count => selected.Count;

    /// <summary>Whether the reference at <paramref name="rank"/> is selected.</summary>
    public bool IsSelected(int rank) => selected.Contains(rank);

    /// <summary>Selects or deselects the reference at <paramref name="rank"/>.</summary>
    /// <returns>Whether it is selected now; never for a rank the loaded search does not hold.</returns>
    public bool Toggle(int rank)
    {
        if (selected.Remove(rank))
        {
            return false;
        }

        return available.Contains(rank) && selected.Add(rank);
    }

    /// <summary>Deselects every reference.</summary>
    public void Clear() => selected.Clear();

    /// <summary>How the "Select all visible" checkbox stands over <paramref name="visibleRanks"/>.</summary>
    public LeadVisibleSelection VisibleState(IEnumerable<int> visibleRanks)
    {
        var visible = Visible(visibleRanks);
        if (visible.Count == 0)
        {
            return LeadVisibleSelection.NoneVisible;
        }

        var chosen = visible.Count(selected.Contains);
        return chosen == 0 ? LeadVisibleSelection.Unchecked
            : chosen == visible.Count ? LeadVisibleSelection.Checked
            : LeadVisibleSelection.Mixed;
    }

    /// <summary>Selects every visible reference; hidden selections stay as they are.</summary>
    public void SelectVisible(IEnumerable<int> visibleRanks) => selected.UnionWith(Visible(visibleRanks));

    /// <summary>Deselects only the visible references; hidden selections stay selected.</summary>
    public void ClearVisible(IEnumerable<int> visibleRanks) => selected.ExceptWith(Visible(visibleRanks));

    /// <summary>
    /// The "Select all visible" checkbox: every visible reference selected clears them, otherwise
    /// selects them all.
    /// </summary>
    /// <returns>Whether every visible reference is selected now.</returns>
    public bool ToggleVisible(IEnumerable<int> visibleRanks)
    {
        var visible = Visible(visibleRanks);
        if (visible.Count > 0 && visible.All(selected.Contains))
        {
            selected.ExceptWith(visible);
            return false;
        }

        selected.UnionWith(visible);
        return visible.Count > 0;
    }

    /// <summary>How many selected references are not among <paramref name="visibleRanks"/>.</summary>
    public int HiddenCount(IEnumerable<int> visibleRanks)
    {
        var visible = Visible(visibleRanks);
        return selected.Count(rank => !visible.Contains(rank));
    }

    // Only ranks the loaded search holds count as visible references.
    private HashSet<int> Visible(IEnumerable<int> visibleRanks)
    {
        ArgumentNullException.ThrowIfNull(visibleRanks);
        return [.. visibleRanks.Where(available.Contains)];
    }

    /// <summary>
    /// Why the selection may not be saved now, for a caller holding <paramref name="grants"/> and
    /// standing in <paramref name="activeOrganizationId"/>.
    /// </summary>
    /// <param name="busy">Whether a batch is already running.</param>
    public LeadSelectionRefusal Check(ProductGrants grants, Guid? activeOrganizationId, bool busy)
    {
        ArgumentNullException.ThrowIfNull(grants);

        if (busy)
        {
            return LeadSelectionRefusal.Busy;
        }

        if (!grants.SearchRead || !grants.LeadWrite)
        {
            return LeadSelectionRefusal.NoPermission;
        }

        if (OrganizationId != activeOrganizationId)
        {
            return LeadSelectionRefusal.OtherOrganization;
        }

        return selected.Count == 0 ? LeadSelectionRefusal.Empty : LeadSelectionRefusal.None;
    }

    /// <summary>The batch to start, or <c>null</c> when <see cref="Check"/> refuses it.</summary>
    public LeadBatchRequest? Confirm(ProductGrants grants, Guid? activeOrganizationId, bool busy) =>
        Check(grants, activeOrganizationId, busy) == LeadSelectionRefusal.None
            ? new LeadBatchRequest(SearchId, OrganizationId, Selected)
            : null;
}
