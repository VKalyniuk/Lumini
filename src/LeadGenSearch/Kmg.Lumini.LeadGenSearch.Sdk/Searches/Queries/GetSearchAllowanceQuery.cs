using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Queries;

namespace Kmg.Lumini.LeadGenSearch.Sdk.Searches.Queries;

/// <summary>
/// A read-only snapshot of the search allowance of the caller's active organization itself
/// (spec LG-016, rules 1 to 6). It takes no input: no organization or source can be named, so
/// it never reads another organization's usage.
/// </summary>
[RequiresPermission(EntityType.Search, AccessType.Read)]
public class GetSearchAllowanceQuery : IQuery<SearchAllowanceDto>, IOrganizationScopedRequest
{
    Guid? IOrganizationScopedRequest.TargetOrganizationId => null;
}
