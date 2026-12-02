using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Commands;

namespace Kmg.Lumini.Access.Sdk.Users.Commands;

/// <summary>Changes a user's first and last name.</summary>
/// <remarks>
/// The address they sign in with is not here: it is the owner's to change, through
/// <c>ChangeEmailCommand</c> and its password gate. Admitted through any one of the user's
/// memberships within the caller's reach, like reading the user.
/// </remarks>
[RequiresPermission(EntityType.User, AccessType.Write)]
public class UpdateUserCommand : IUpdateCommand, IScopedRequest
{
    public Guid Id { get; set; }

    public string FirstName { get; set; } = string.Empty;

    /// <summary>Optional: some people have one name. Empty clears it.</summary>
    public string? LastName { get; set; }

    Guid IScopedRequest.TargetId => Id;
}
