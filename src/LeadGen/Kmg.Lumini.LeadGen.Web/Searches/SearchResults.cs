using System.Globalization;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches;

namespace Kmg.Lumini.LeadGen.Web.Searches;

/// <summary>One stored result: its rank and its Maps link, nothing of the business itself.</summary>
public sealed record SearchReference(int Rank, SearchLink Maps);

/// <summary>Whether the stored results can be listed.</summary>
public enum SearchReferencesState
{
    /// <summary>The stored search is still being loaded.</summary>
    Loading = 0,

    /// <summary>Loaded: the references, possibly none, are listed.</summary>
    Shown = 1,

    /// <summary>
    /// The stored search could not be loaded; no reference is listed, and none is pieced
    /// together from a run's live response.
    /// </summary>
    Unavailable = 2
}

/// <summary>How a run ended, with the number of businesses it actually received.</summary>
public sealed record SearchOutcome(SearchStatus Status, int ReceivedCount, string Text, string? Reason);

/// <summary>What the detail page shows of a search.</summary>
/// <param name="Fields">The stored search's metadata; empty until it is loaded, so nothing is disclosed before.</param>
/// <param name="Outcome">How the run ended: the live response's while it is held, else the stored one's.</param>
/// <param name="ReferencesState">Whether <paramref name="References"/> can be listed.</param>
/// <param name="References">The stored results in rank order, each with only its rank and Maps link.</param>
/// <param name="OwnerNote">
/// Set when the search belongs to another organization than the one the caller stands in: it
/// names the owner by id, and nothing is switched.
/// </param>
/// <param name="HoldsLiveRun">Whether a live response is held, which leaving or switching discards.</param>
/// <param name="ShowsProviderFields">Whether provider business fields are shown; never, before LG-011.</param>
public sealed record SearchDetailView(
    IReadOnlyList<SearchField> Fields,
    SearchOutcome? Outcome,
    SearchReferencesState ReferencesState,
    IReadOnlyList<SearchReference> References,
    string? OwnerNote,
    bool HoldsLiveRun,
    bool ShowsProviderFields);

/// <summary>
/// What the detail page shows of a search and its results, decided here so it is tested (spec
/// LG-007, R7, R8, R10).
/// </summary>
/// <remarks>
/// <para>
/// The reference-only baseline: until LG-011 adds the provider's attribution and enables its
/// display, no business name, address, contact, rating or other provider field is shown, even
/// while a run's live response is held. A missing attribution is not an empty one, so nothing
/// here enables that display. What is shown is the stored search the caller is authorized to
/// read: its metadata and its ranked Maps links.
/// </para>
/// <para>
/// The live response still says how the run ended - its status, why it stopped and how many
/// businesses it actually received - and that stays shown when the stored search fails to load.
/// The reference list then stays empty: it is never rebuilt from the live response's fields.
/// </para>
/// </remarks>
public static class SearchResults
{
    /// <summary>Whether provider business fields may be shown: not before LG-011's capability.</summary>
    public const bool ProviderFieldsEnabled = false;

    /// <summary>The detail view of what <paramref name="run"/> holds, for a caller standing in <paramref name="activeOrganizationId"/>.</summary>
    public static SearchDetailView Detail(SearchRunState run, Guid? activeOrganizationId)
    {
        ArgumentNullException.ThrowIfNull(run);

        var stored = run.MetadataState == SearchMetadataState.Loaded ? run.Metadata : null;

        return new SearchDetailView(
            stored is null ? [] : Fields(stored),
            OutcomeOf(run.Live, stored),
            ReferencesStateOf(run.MetadataState, stored),
            stored is null ? [] : References(stored),
            stored is not null && stored.OrganizationId != activeOrganizationId
                ? SearchMessages.OwnedElsewhere(stored.OrganizationId)
                : null,
            run.Live is not null,
            ProviderFieldsEnabled);
    }

    /// <summary>The stored references in rank order, as Maps links or inert text.</summary>
    public static IReadOnlyList<SearchReference> References(SearchDto search)
    {
        ArgumentNullException.ThrowIfNull(search);

        return search.Results
            .OrderBy(reference => reference.Rank)
            .Select(reference => new SearchReference(
                reference.Rank,
                SearchLinks.For(reference.MapsUrl, SearchMessages.MapsLinkLabel(reference.Rank))))
            .ToList();
    }

    private static IReadOnlyList<SearchField> Fields(SearchDto search) =>
    [
        new(SearchMessages.QueryLabel, search.Query),
        SearchMessages.EnteredLocation(search),
        new(SearchMessages.CreatedLabel, search.CreatedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)),
        new(SearchMessages.StatusLabel, SearchMessages.Status(search.Status)),
        new(SearchMessages.ResultCountLabel, SearchMessages.ResultCount(search.ResultCount))
    ];

    private static SearchOutcome? OutcomeOf(LiveSearchRun? live, SearchDto? stored)
    {
        if (live is not null)
        {
            return Outcome(live.Run.Status, live.ReceivedCount, live.Run.IncompleteReason);
        }

        return stored is null ? null : Outcome(stored.Status, stored.ResultCount, stored.IncompleteReason);
    }

    private static SearchOutcome Outcome(SearchStatus status, int count, IncompleteReason reason) =>
        new(status, count, SearchMessages.RunOutcome(status, count), SearchMessages.IncompleteReasonText(reason));

    private static SearchReferencesState ReferencesStateOf(SearchMetadataState state, SearchDto? stored) => state switch
    {
        SearchMetadataState.Loaded when stored is not null => SearchReferencesState.Shown,
        SearchMetadataState.None or SearchMetadataState.Loading => SearchReferencesState.Loading,
        _ => SearchReferencesState.Unavailable
    };
}
