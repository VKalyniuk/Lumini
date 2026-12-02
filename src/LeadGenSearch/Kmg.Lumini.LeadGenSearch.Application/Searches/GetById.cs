using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.LeadGenSearch.Application.Database;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches.Queries;

namespace Kmg.Lumini.LeadGenSearch.Application.Searches;

/// <summary>
/// Fetches a stored search by id, with its run metadata and its results as place ids and Maps
/// links, or null when it is gone.
/// </summary>
/// <remarks>
/// Not a list page: the gate has already checked this search's organization against the caller's
/// reach, and refused an unknown id, so null covers only a search deleted between the gate and
/// this read. The Maps link is built here, never stored (spec LG-005, rule 12).
/// </remarks>
internal sealed class GetById(IReadDb db) : IQueryHandler<GetSearchByIdQuery, SearchDto?>
{
    private const string MapsSearchUrl = "https://www.google.com/maps/search/?api=1";

    public async Task<SearchDto?> Handle(GetSearchByIdQuery request, CancellationToken cancellationToken)
    {
        // The paginated helper keeps this provider-agnostic across a real EF context and an
        // in-memory IQueryable in unit tests.
        var found = await db.Searches
            .Where(search => search.Id == request.Id)
            .ToPaginatedListAsync(skip: 0, take: 1, cancellationToken);

        if (found.Items.Count == 0)
        {
            return null;
        }

        var search = found.Items[0];
        var results = await db.SearchResults
            .Where(result => result.SearchId == search.Id)
            .OrderBy(result => result.Rank)
            .ToPaginatedListAsync(skip: 0, take: int.MaxValue, cancellationToken);

        var mapsQuery = Uri.EscapeDataString($"{search.Query} in {search.Location}");

        return new SearchDto(
            search.Id,
            search.OrganizationId,
            search.Query,
            search.Location,
            SearchContract.ToContract(search.Status),
            search.ResultCount,
            search.StartedAt,
            SearchContract.ToContract(search.IncompleteReason),
            search.ProviderRequestCount,
            search.FinishedAt,
            results.Items
                .Select(result => new SearchResultRefDto(
                    result.Rank,
                    result.SourcePlaceId,
                    $"{MapsSearchUrl}&query={mapsQuery}&query_place_id={Uri.EscapeDataString(result.SourcePlaceId)}"))
                .ToList());
    }
}
