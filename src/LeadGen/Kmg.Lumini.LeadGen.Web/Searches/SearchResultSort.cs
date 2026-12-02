using Kmg.Lumini.LeadGenSearch.Sdk.Searches;

namespace Kmg.Lumini.LeadGen.Web.Searches;

/// <summary>An ordering of live results.</summary>
public enum SearchResultSortMode
{
    /// <summary>The provider's original rank, ascending: the default.</summary>
    OriginalRank = 0,

    NameAscending = 1,

    NameDescending = 2,

    RatingDescending = 3,

    ReviewCountDescending = 4
}

/// <summary>
/// The orderings a person may choose for live results, and how each orders them (spec LG-012,
/// R5).
/// </summary>
/// <remarks>
/// Names compare ordinally ignoring case, the same in every browser culture. A missing value
/// sorts after every present one, in descending order too; zero reviews is a value, not missing.
/// Every tie keeps the original rank ascending. Rating and Review count are offered only when
/// some row of the unfiltered response has that field.
/// </remarks>
public static class SearchResultSort
{
    /// <summary>The orderings offered for <paramref name="rows"/>, the unfiltered displayable rows.</summary>
    public static IReadOnlyList<SearchResultSortMode> Available(IReadOnlyCollection<FoundBusinessDto> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);

        List<SearchResultSortMode> modes =
            [SearchResultSortMode.OriginalRank, SearchResultSortMode.NameAscending, SearchResultSortMode.NameDescending];

        if (rows.Any(row => row.Rating is not null))
        {
            modes.Add(SearchResultSortMode.RatingDescending);
        }

        if (rows.Any(row => row.ReviewCount is not null))
        {
            modes.Add(SearchResultSortMode.ReviewCountDescending);
        }

        return modes;
    }

    /// <summary><paramref name="rows"/> in the order <paramref name="mode"/> defines; the rows themselves are untouched.</summary>
    public static IReadOnlyList<FoundBusinessDto> Order(IEnumerable<FoundBusinessDto> rows, SearchResultSortMode mode)
    {
        ArgumentNullException.ThrowIfNull(rows);

        return mode switch
        {
            SearchResultSortMode.NameAscending => [.. rows
                .OrderBy(row => string.IsNullOrWhiteSpace(row.Name))
                .ThenBy(row => row.Name ?? string.Empty, StringComparer.OrdinalIgnoreCase)
                .ThenBy(row => row.Rank)],
            SearchResultSortMode.NameDescending => [.. rows
                .OrderBy(row => string.IsNullOrWhiteSpace(row.Name))
                .ThenByDescending(row => row.Name ?? string.Empty, StringComparer.OrdinalIgnoreCase)
                .ThenBy(row => row.Rank)],
            SearchResultSortMode.RatingDescending => [.. rows
                .OrderBy(row => row.Rating is null)
                .ThenByDescending(row => row.Rating ?? 0)
                .ThenBy(row => row.Rank)],
            SearchResultSortMode.ReviewCountDescending => [.. rows
                .OrderBy(row => row.ReviewCount is null)
                .ThenByDescending(row => row.ReviewCount ?? 0)
                .ThenBy(row => row.Rank)],
            _ => [.. rows.OrderBy(row => row.Rank)]
        };
    }

    /// <summary>The words for <paramref name="mode"/>; an alternate order is the person's view, never the provider's ranking.</summary>
    public static string Label(SearchResultSortMode mode) => mode switch
    {
        SearchResultSortMode.NameAscending => "Name, A to Z",
        SearchResultSortMode.NameDescending => "Name, Z to A",
        SearchResultSortMode.RatingDescending => "Highest rating first",
        SearchResultSortMode.ReviewCountDescending => "Most reviews first",
        _ => "Original rank"
    };
}
