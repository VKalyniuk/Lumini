namespace Kmg.Lumini.LeadGenSearch.Sdk.Searches;

/// <summary>One stored result of a search: its 1-based rank, the place id and a Maps link.</summary>
public record SearchResultRefDto(int Rank, string SourcePlaceId, string MapsUrl);
