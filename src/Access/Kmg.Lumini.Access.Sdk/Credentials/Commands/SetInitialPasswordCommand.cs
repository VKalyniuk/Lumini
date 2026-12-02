using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Commands;

namespace Kmg.Lumini.Access.Sdk.Credentials.Commands;

/// <summary>
/// Sets somebody else's password: how a new user gets a first one, and the only recovery
/// path there is while nothing verifies an email address. The owner must replace it before
/// doing anything else.
/// </summary>
/// <remarks>
/// An operation on the whole account, so every membership the target holds, in every
/// application, must lie within the caller's reach; otherwise it answers not-found. The cost
/// is accepted with its name said out loud: a user administrator can take over any account
/// that lies wholly within their reach, and the person finds out because their password
/// stopped working. <c>PasswordChangedDomainEvent</c> is what makes the act auditable.
/// </remarks>
[RequiresPermission(EntityType.User, AccessType.Write)]
public class SetInitialPasswordCommand : ICommand, IScopedRequest
{
    public Guid UserId { get; set; }

    public string Password { get; set; } = string.Empty;

    Guid IScopedRequest.TargetId => UserId;
}
