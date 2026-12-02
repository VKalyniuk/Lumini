using Kmg.Lumini.Access.Sdk.Roles;
using Kmg.Lumini.Access.Sdk.Users;

namespace Kmg.Lumini.Platform.Web.Users;

/// <summary>
/// The decisions the user page makes about its Memberships section: which applications "Add
/// membership" offers and which controls show. Kept in plain C#, with the caller's grants
/// passed in as two answers rather than the auth state itself, so it is tested without
/// rendering or HTTP.
/// </summary>
/// <remarks>
/// Hiding a control is a convenience, not a check: the server decides. So nothing here depends
/// on the caller's reach, which the page does not know. A role from above it is offered for
/// removal like any other, and the last listed membership is offered for removal too - the user
/// may have memberships outside reach that the list leaves out, so only the server knows which
/// one is the last.
/// </remarks>
public sealed class MembershipList(IReadOnlyList<UserMembershipDto> memberships, bool canWriteUser, bool canWriteRole)
{
    /// <summary>The memberships in the order the server returned them: by application name.</summary>
    public IReadOnlyList<UserMembershipDto> Memberships { get; } = memberships;

    /// <summary>Whether "Add membership" shows.</summary>
    public bool CanAddMembership => canWriteUser;

    /// <summary>Whether a membership's Move shows.</summary>
    public bool CanMove(UserMembershipDto membership) => canWriteUser;

    /// <summary>Whether a membership's Remove shows, on the last listed one as well.</summary>
    public bool CanRemove(UserMembershipDto membership) => canWriteUser;

    /// <summary>Whether a membership's "Add role" shows.</summary>
    public bool CanAddRole(UserMembershipDto membership) => canWriteRole;

    /// <summary>Whether a role's "×" shows, wherever the role is from.</summary>
    public bool CanRemoveRole(UserMembershipDto membership, RoleDto role) => canWriteRole;

    /// <summary>
    /// The applications "Add membership" offers: the lookup for the chosen organization, less the
    /// applications the user already has a listed membership in, in the lookup's order.
    /// </summary>
    public IReadOnlyList<MembershipApplicationDto> ApplicationsToAdd(IEnumerable<MembershipApplicationDto> available)
    {
        var held = Memberships.Select(membership => membership.ApplicationId).ToHashSet();

        return available.Where(application => !held.Contains(application.Id)).ToList();
    }
}
