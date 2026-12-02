using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Commands;

namespace Kmg.Lumini.Access.Sdk.Users.Commands;

/// <summary>
/// Moves a user's membership in an application to another organization - how a user changes
/// where they are, since a user is a member of at most one organization per application.
/// Moving to the organization already held is a no-op.
/// </summary>
/// <remarks>
/// <para>
/// The membership and the target must both lie within the caller's reach, and the target at
/// or below the application's own organization. A membership that does not exist or lies
/// outside reach, and a target outside reach, answer not-found.
/// </para>
/// <para>
/// Roles on the membership whose organization lies on the target's line stay, and apply at
/// the new organization; the others are removed. Because a move that keeps roles changes where
/// they apply, it needs <c>Role</c> <c>Write</c> over the target as well; and a move that is
/// not downward is refused while it would keep a role from above the caller, which the caller
/// could neither assign nor create.
/// </para>
/// </remarks>
[RequiresPermission(EntityType.User, AccessType.Write)]
public class MoveUserMembershipCommand : ICommand, IScopedRequest
{
    public Guid UserId { get; set; }

    public Guid ApplicationId { get; set; }

    /// <summary>The organization the membership moves to.</summary>
    public Guid OrganizationId { get; set; }

    Guid IScopedRequest.TargetId => UserId;
}
