using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Commands;

namespace Kmg.Lumini.Access.Sdk.Users.Commands;

/// <summary>
/// Registers a user who will sign in with a password of their own, and sends them an
/// invitation link to choose it. Returns the new user's id.
/// </summary>
/// <remarks>
/// Carries no secret, so it sits on the proxied users resource: the user is created with no
/// credential at all, and the link is the only way one is chosen. The user, their local
/// identity, their first membership and the invitation are one unit of work, and the email
/// leaves only once they are stored. The user is given no roles.
/// </remarks>
[RequiresPermission(EntityType.User, AccessType.Write)]
public class InviteUserCommand : ICreateCommand, IOrganizationScopedRequest
{
    /// <summary>
    /// The organization the user is made a member at, or <c>null</c> for the caller's active
    /// organization.
    /// </summary>
    public Guid? OrganizationId { get; set; }

    public string FirstName { get; set; } = string.Empty;

    /// <summary>Optional: some people have one name.</summary>
    public string? LastName { get; set; }

    /// <summary>
    /// The address the user signs in with and the invitation is sent to. Unique across the
    /// platform; verified once the user follows the link.
    /// </summary>
    public string Email { get; set; } = string.Empty;

    Guid? IOrganizationScopedRequest.TargetOrganizationId => OrganizationId;
}
