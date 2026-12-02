using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Queries;

namespace Kmg.Lumini.LeadGenSearch.Sdk.Searches.Queries;

/// <summary>
/// The source-backed features available to the caller in the active organization (spec
/// LG-011, rule 2). It takes no input: a client asks again after a retry or a context reload.
/// </summary>
[RequiresPermission(EntityType.Search, AccessType.Read)]
public class GetSearchCapabilitiesQuery : IQuery<SearchCapabilitiesDto>, IOrganizationScopedRequest
{
    Guid? IOrganizationScopedRequest.TargetOrganizationId => null;
}
