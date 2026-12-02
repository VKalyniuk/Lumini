namespace Kmg.Lumini.LeadGenSearch.Sdk.Searches;

/// <summary>The answer to a run: the stored search's id, how the run ended and the live results.</summary>
public record SearchRunDto(
    Guid Id,
    SearchStatus Status,
    IncompleteReason IncompleteReason,
    IReadOnlyList<FoundBusinessDto> Results);
