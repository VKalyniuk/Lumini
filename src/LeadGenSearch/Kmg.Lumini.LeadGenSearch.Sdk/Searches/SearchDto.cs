namespace Kmg.Lumini.LeadGenSearch.Sdk.Searches;

/// <summary>
/// A stored search with its run metadata and the place ids it found. Only the place id of a
/// result is stored, never its content.
/// </summary>
public record SearchDto(
    Guid Id,
    Guid OrganizationId,
    string Query,
    string Location,
    SearchStatus Status,
    int ResultCount,
    DateTimeOffset CreatedAt,
    IncompleteReason IncompleteReason,
    int ProviderRequestCount,
    DateTimeOffset FinishedAt,
    IReadOnlyList<SearchResultRefDto> Results)
    : SearchSummaryDto(Id, OrganizationId, Query, Location, Status, ResultCount, CreatedAt);
