namespace Kmg.Lumini.Access.Application.Users.ReadModels;

/// <summary>
/// Read-side projection of one role assigned to a user. What the role permits is not
/// stored here; it is read from the role's own grants, so a change to those takes effect
/// for everyone holding the role at once.
/// </summary>
public sealed class UserRoleReadModel
{
    public Guid UserId { get; init; }

    /// <summary>The application of the membership the role is assigned on.</summary>
    public Guid ApplicationId { get; init; }

    public Guid RoleId { get; init; }
}
