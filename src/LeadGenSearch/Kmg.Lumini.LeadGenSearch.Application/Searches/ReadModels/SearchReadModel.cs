using Kmg.Lumini.LeadGenSearch.Domain.Searches;

namespace Kmg.Lumini.LeadGenSearch.Application.Searches.ReadModels;

/// <summary>Read-side projection of a search row.</summary>
public sealed class SearchReadModel
{
    public Guid Id { get; init; }

    public Guid OrganizationId { get; init; }

    public string Query { get; init; } = string.Empty;

    public string Location { get; init; } = string.Empty;

    public SearchStatus Status { get; init; }

    public SearchIncompleteReason IncompleteReason { get; init; }

    public int ResultCount { get; init; }

    public int ProviderRequestCount { get; init; }

    public DateTimeOffset StartedAt { get; init; }

    /// <summary>Always set on a stored row: a search is stored only once it has ended.</summary>
    public DateTimeOffset FinishedAt { get; init; }
}
