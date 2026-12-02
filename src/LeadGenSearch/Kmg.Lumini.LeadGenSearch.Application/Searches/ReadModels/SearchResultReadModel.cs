namespace Kmg.Lumini.LeadGenSearch.Application.Searches.ReadModels;

/// <summary>Read-side projection of a search result row: a place id, never its content.</summary>
public sealed class SearchResultReadModel
{
    public Guid SearchId { get; init; }

    public int Rank { get; init; }

    public string Source { get; init; } = string.Empty;

    public string SourcePlaceId { get; init; } = string.Empty;
}
