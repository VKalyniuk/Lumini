using Kmg.Lumini.Access.Domain.Roles;

namespace Kmg.Lumini.Access.Domain.Users;

/// <summary>
/// One role assigned on one of a user's memberships. A user owns their assignments; the
/// triple (<see cref="UserId"/>, <see cref="ApplicationId"/>, <see cref="RoleId"/>) is unique,
/// so a role is held on a membership once or not at all, and the same role on two memberships
/// is two assignments.
/// </summary>
/// <remarks>
/// The assignment deliberately records nothing but the ids. What the role permits is read
/// from the role on every request, so revoking a grant takes effect immediately rather than
/// for whoever is assigned it next; where it applies is read from the membership.
/// </remarks>
public sealed class UserRole
{
    public UserId UserId { get; private set; }

    /// <summary>The application of the membership the role is assigned on.</summary>
    public ApplicationId ApplicationId { get; private set; }

    public RoleId RoleId { get; private set; }

    private UserRole(UserId userId, ApplicationId applicationId, RoleId roleId)
    {
        UserId = userId;
        ApplicationId = applicationId;
        RoleId = roleId;
    }

    // Required by EF Core to materialize the row before setting its state.
    private UserRole()
    {
    }

    internal static UserRole Assign(UserId userId, ApplicationId applicationId, RoleId roleId) =>
        new(userId, applicationId, roleId);
}
