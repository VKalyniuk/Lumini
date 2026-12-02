using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Commands;

namespace Kmg.Lumini.Access.Sdk.Users.Commands;

/// <summary>
/// Ends a user's membership in an application. A user with no membership there, or one the
/// caller cannot act on, answers not-found either way. A session in that application is
/// refused from its next request.
/// </summary>
[RequiresPermission(EntityType.User, AccessType.Write)]
public class RemoveUserMembershipCommand : ICommand, IScopedRequest
{
    public Guid UserId { get; set; }

    public Guid ApplicationId { get; set; }

    Guid IScopedRequest.TargetId => UserId;
}
