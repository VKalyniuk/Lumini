using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Queries;

namespace Kmg.Lumini.Access.Sdk.Roles.Queries;

/// <summary>
/// The Roles list page: the roles of the caller's active organization itself, not of the
/// organizations below it.
/// </summary>
[RequiresPermission(EntityType.Role, AccessType.Read)]
public class GetRolesQuery : IPaginatedQuery<RoleDto>
{
    public int Skip { get; set; }

    public int Take { get; set; } = 50;
}
