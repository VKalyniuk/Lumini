namespace Kmg.Lumini.LeadGenSearch.Sdk.Searches;

/// <summary>A stored search, as one row of the history list.</summary>
public record SearchSummaryDto(
    Guid Id,
    Guid OrganizationId,
    string Query,
    string Location,
    SearchStatus Status,
    int ResultCount,
    DateTimeOffset CreatedAt);
