namespace Kmg.Lumini.LeadGenSearch.Domain.Searches;

/// <summary>
/// One business a <see cref="Search"/> found, kept as its place id only: its details are shown
/// live and never stored. The pair (<see cref="SearchId"/>, <see cref="Rank"/>) is unique.
/// </summary>
public sealed class SearchResult
{
    public SearchId SearchId { get; private set; }

    /// <summary>The 1-based position in the search's stored list, contiguous.</summary>
    public int Rank { get; private set; }

    /// <summary>The source the place id belongs to.</summary>
    public string Source { get; private set; }

    /// <summary>The source's id of the place.</summary>
    public string SourcePlaceId { get; private set; }

    private SearchResult(SearchId searchId, int rank, string source, string sourcePlaceId)
    {
        SearchId = searchId;
        Rank = rank;
        Source = source;
        SourcePlaceId = sourcePlaceId;
    }

    // Required by EF Core to materialize the row before setting its state.
    private SearchResult()
    {
        Source = null!;
        SourcePlaceId = null!;
    }

    internal static SearchResult Create(SearchId searchId, int rank, string source, string sourcePlaceId) =>
        new(searchId, rank, source, sourcePlaceId);
}
