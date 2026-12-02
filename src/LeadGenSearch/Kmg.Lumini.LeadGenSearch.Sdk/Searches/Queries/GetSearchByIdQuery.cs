using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Queries;

namespace Kmg.Lumini.LeadGenSearch.Sdk.Searches.Queries;

/// <summary>Fetches a single stored search by id, or null when it does not exist.</summary>
[RequiresPermission(EntityType.Search, AccessType.Read)]
public class GetSearchByIdQuery : IQuery<SearchDto?>, IScopedRequest
{
    public Guid Id { get; set; }

    Guid IScopedRequest.TargetId => Id;
}
