using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Commands;

namespace Kmg.Lumini.Access.Sdk.Users.Commands;

/// <summary>Registers a new user with their first identity. Returns the new user's id.</summary>
[RequiresPermission(EntityType.User, AccessType.Write)]
public class CreateUserCommand : ICreateCommand, IOrganizationScopedRequest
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
    /// The address the user signs in with. Unique across the platform and never verified:
    /// it is a handle that looks like an address, so nothing may treat it as a way to reach
    /// the person.
    /// </summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>The identity provider vouching for the user, e.g. <c>lumini:local</c>.</summary>
    public string Issuer { get; set; } = string.Empty;

    /// <summary>
    /// The provider's stable, opaque identifier for the user. Not an email address or a
    /// sign-in name: those change, and an identity that moves detaches a person from their
    /// account.
    /// </summary>
    public string Subject { get; set; } = string.Empty;

    Guid? IOrganizationScopedRequest.TargetOrganizationId => OrganizationId;
}
