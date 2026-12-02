using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Queries;

namespace Kmg.Lumini.Access.Sdk.Users.Queries;

/// <summary>
/// The applications a membership in <see cref="OrganizationId"/> can be in: those of that
/// organization and of every organization above it, ordered by name. A lookup for a form
/// field, not a list page.
/// </summary>
/// <remarks>
/// Names applications above the caller's reach as well, which
/// <see cref="Commands.AddUserMembershipCommand"/> already accepts: it shows what the caller may
/// already do, and grants nothing new. Organization-scoped, not <see cref="IScopedRequest"/>: a
/// <c>User</c> target id is resolved as a user, so an organization id there would be refused
/// for everyone. Deliberately not paginated, for the reason <see cref="GetUserRolesQuery"/>
/// gives.
/// </remarks>
[RequiresPermission(EntityType.User, AccessType.Write)]
public class GetMembershipApplicationsQuery : IQuery<List<MembershipApplicationDto>>, IOrganizationScopedRequest
{
    /// <summary>The organization the membership would be in.</summary>
    public Guid OrganizationId { get; set; }

    Guid? IOrganizationScopedRequest.TargetOrganizationId => OrganizationId;
}
