using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Commands;

namespace Kmg.Lumini.Access.Sdk.Users.Commands;

/// <summary>
/// Assigns a role on a user's membership in an application. The role's organization must be
/// the membership's, one below it, or one above it up to the caller's own membership; wherever
/// it was defined, it applies at the membership's organization. A membership that does not
/// exist or lies outside the caller's reach answers not-found. Assigning a role the membership
/// already holds is a no-op. The caller need not hold what the role grants.
/// </summary>
[RequiresPermission(EntityType.Role, AccessType.Write)]
public class AssignRoleToUserCommand : ICommand, IScopedRequest
{
    public Guid UserId { get; set; }

    /// <summary>The application of the membership the role is assigned on.</summary>
    public Guid ApplicationId { get; set; }

    public Guid RoleId { get; set; }

    Guid IScopedRequest.TargetId => RoleId;
}
