using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Commands;

namespace Kmg.Lumini.Access.Sdk.Users.Commands;

/// <summary>
/// Takes a role off a user's membership in an application. A membership that does not exist
/// or lies outside the caller's reach answers not-found; removing a role the membership does
/// not hold is a no-op.
/// </summary>
[RequiresPermission(EntityType.Role, AccessType.Write)]
public class RemoveRoleFromUserCommand : ICommand, IScopedRequest
{
    public Guid UserId { get; set; }

    public Guid ApplicationId { get; set; }

    public Guid RoleId { get; set; }

    Guid IScopedRequest.TargetId => RoleId;
}
