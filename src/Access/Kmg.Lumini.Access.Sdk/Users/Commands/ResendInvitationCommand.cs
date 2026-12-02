using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Commands;

namespace Kmg.Lumini.Access.Sdk.Users.Commands;

/// <summary>
/// Sends a user a new invitation link, which replaces any earlier one: the old link stops
/// working. Issues the first one for a user who never had any.
/// </summary>
/// <remarks>
/// Refused (409) once the address is verified - the person has a password of their own and has
/// proven the address - and for a user who signs in only through an external provider, because
/// attaching a local sign-in to them is a linking flow nobody has decided on. An operation on the
/// whole account, like setting a password: every membership the user holds must lie within the
/// caller's reach, otherwise it answers not-found.
/// </remarks>
[RequiresPermission(EntityType.User, AccessType.Write)]
public class ResendInvitationCommand : ICommand, IScopedRequest
{
    public Guid UserId { get; set; }

    Guid IScopedRequest.TargetId => UserId;
}
