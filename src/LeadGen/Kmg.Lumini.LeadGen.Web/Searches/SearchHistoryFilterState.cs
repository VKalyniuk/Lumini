using Kmg.Lumini.LeadGenSearch.Sdk.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches.Queries;

namespace Kmg.Lumini.LeadGen.Web.Searches;

/// <summary>One choice of the history's status filter, as the page lists it.</summary>
public sealed record SearchHistoryStatusOption(SearchStatus? Value, string Text);

/// <summary>
/// The Searches list page's filters: what the person is typing, kept apart from what the list
/// was last asked for.
/// </summary>
/// <remarks>
/// Editing <see cref="Status"/> or <see cref="Text"/> changes nothing the list shows; only
/// <see cref="Apply"/> or <see cref="Clear"/> moves the applied intent, and every request the
/// list sends is built from the applied intent, so paging keeps the filters it was applied with.
/// The filters live in this object only - never in the address or the browser's storage - so a
/// page mounted again starts with none (spec LG-018, R5, R6).
/// </remarks>
public sealed class SearchHistoryFilterState
{
    /// <summary>The status choices: every status, or one terminal status of a stored run.</summary>
    public static IReadOnlyList<SearchHistoryStatusOption> StatusOptions { get; } =
    [
        new(null, SearchMessages.HistoryAllStatuses),
        new(SearchStatus.Completed, SearchMessages.Status(SearchStatus.Completed)),
        new(SearchStatus.Partial, SearchMessages.Status(SearchStatus.Partial)),
        new(SearchStatus.Failed, SearchMessages.Status(SearchStatus.Failed)),
    ];

    /// <summary>The status being edited; <c>null</c> for every status.</summary>
    public SearchStatus? Status { get; set; }

    /// <summary>The query-or-location text being edited, as typed.</summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>The status the list was last asked for.</summary>
    public SearchStatus? AppliedStatus { get; private set; }

    /// <summary>The trimmed text the list was last asked for, or <c>null</c> for none.</summary>
    public string? AppliedText { get; private set; }

    /// <summary>Whether the list was last asked for anything narrower than every search.</summary>
    public bool IsApplied => AppliedStatus is not null || AppliedText is not null;

    /// <summary>Makes the edited values the applied intent; blank text applies no text filter.</summary>
    public void Apply()
    {
        AppliedStatus = Status;
        AppliedText = string.IsNullOrWhiteSpace(Text) ? null : Text.Trim();
    }

    /// <summary>Puts both the edited values and the applied intent back to every search.</summary>
    public void Clear()
    {
        Status = null;
        Text = string.Empty;
        AppliedStatus = null;
        AppliedText = null;
    }

    /// <summary>The list request for one page under the applied intent.</summary>
    public GetSearchesQuery QueryFor(int skip, int take) => new()
    {
        Skip = skip,
        Take = take,
        Status = AppliedStatus,
        Text = AppliedText
    };
}
