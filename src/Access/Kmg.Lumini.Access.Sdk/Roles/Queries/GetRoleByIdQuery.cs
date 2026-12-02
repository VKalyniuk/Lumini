using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Queries;

namespace Kmg.Lumini.Access.Sdk.Roles.Queries;

/// <summary>Fetches a single role by id, or null when it does not exist.</summary>
[RequiresPermission(EntityType.Role, AccessType.Read)]
public class GetRoleByIdQuery : IQuery<RoleDto?>, IScopedRequest
{
    public Guid Id { get; set; }

    Guid IScopedRequest.TargetId => Id;
}
