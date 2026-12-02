using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Commands;

namespace Kmg.Lumini.Access.Sdk.Users.Commands;

/// <summary>
/// Makes a user a member of an organization in an application. A user is a member of at most
/// one organization per application, so an application they already belong to answers a
/// business-rule failure that names no organization.
/// </summary>
/// <remarks>
/// The application need only exist - it need not be visible to the caller. The organization
/// must be one the caller can see, so nobody hands a user reach into a branch they cannot see
/// themselves, and at or below the application's own organization.
/// </remarks>
[RequiresPermission(EntityType.User, AccessType.Write)]
public class AddUserMembershipCommand : ICommand, IScopedRequest
{
    public Guid UserId { get; set; }

    public Guid ApplicationId { get; set; }

    public Guid OrganizationId { get; set; }

    Guid IScopedRequest.TargetId => UserId;
}
