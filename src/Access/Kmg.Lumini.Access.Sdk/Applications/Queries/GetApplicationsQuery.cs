using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Queries;

namespace Kmg.Lumini.Access.Sdk.Applications.Queries;

/// <summary>
/// The Applications list page: the applications of the caller's active organization itself,
/// not of the organizations below it.
/// </summary>
[RequiresPermission(EntityType.Application, AccessType.Read)]
public class GetApplicationsQuery : IPaginatedQuery<ApplicationDto>
{
    public int Skip { get; set; }

    public int Take { get; set; } = 50;
}
