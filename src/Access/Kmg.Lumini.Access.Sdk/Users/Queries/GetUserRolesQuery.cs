using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Queries;
using Kmg.Lumini.Access.Sdk.Roles;

namespace Kmg.Lumini.Access.Sdk.Users.Queries;

/// <summary>
/// Fetches the roles assigned on a user's membership in one application, with their access
/// grants - all of them, including roles of organizations above the caller's reach. A
/// membership that does not exist or lies outside the caller's reach answers not-found.
/// </summary>
/// <remarks>
/// Deliberately not paginated, unlike <c>GetRolesQuery</c>: a user's roles are a small
/// bounded set that a caller always wants whole.
/// </remarks>
[RequiresPermission(EntityType.User, AccessType.Read)]
public class GetUserRolesQuery : IQuery<List<RoleDto>>, IScopedRequest
{
    public Guid UserId { get; set; }

    public Guid ApplicationId { get; set; }

    Guid IScopedRequest.TargetId => UserId;
}
