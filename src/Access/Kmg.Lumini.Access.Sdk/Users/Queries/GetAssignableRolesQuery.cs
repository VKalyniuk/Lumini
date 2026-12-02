using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Queries;
using Kmg.Lumini.Access.Sdk.Roles;

namespace Kmg.Lumini.Access.Sdk.Users.Queries;

/// <summary>
/// The roles the caller may assign on a user's membership in one application: those of the
/// membership's organization, of every organization below it, and of every organization
/// above it up to the caller's own membership - leaving out roles the membership already
/// holds. Ordered from the top of the tree down, then by name.
/// </summary>
/// <remarks>
/// Decided by where each role's organization lies, not by comparing grants: exactly the set
/// <see cref="Commands.AssignRoleToUserCommand"/> accepts by organization, including roles that
/// grant more than the caller holds. A membership that does not exist or lies outside the
/// caller's reach answers not-found. Deliberately not paginated, for the reason
/// <see cref="GetUserRolesQuery"/> gives.
/// </remarks>
[RequiresPermission(EntityType.User, AccessType.Read)]
public class GetAssignableRolesQuery : IQuery<List<RoleDto>>, IScopedRequest
{
    public Guid UserId { get; set; }

    public Guid ApplicationId { get; set; }

    Guid IScopedRequest.TargetId => UserId;
}
