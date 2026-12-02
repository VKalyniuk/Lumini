using Kmg.Lumini.Access.Application.Applications.ReadModels;
using Kmg.Lumini.Access.Application.Organizations.ReadModels;
using Kmg.Lumini.Access.Application.Roles.ReadModels;
using Kmg.Lumini.Access.Application.Users.ReadModels;

namespace Kmg.Lumini.Access.Application.Database;

/// <summary>
/// Read-side query surface for the Access service. Implemented by the read
/// DbContext in Infrastructure; exposes read models as <see cref="IQueryable{T}"/>
/// so query handlers compose and paginate them (e.g. via <c>ToPaginatedListAsync</c>)
/// without depending on a concrete DbContext.
/// </summary>
public interface IReadDb
{
    IQueryable<UserReadModel> Users { get; }

    IQueryable<UserIdentityReadModel> UserIdentities { get; }

    IQueryable<UserRoleReadModel> UserRoles { get; }

    IQueryable<UserMembershipReadModel> UserMemberships { get; }

    IQueryable<UserActiveOrganizationReadModel> UserLastActiveOrganizations { get; }

    IQueryable<InvitationReadModel> Invitations { get; }

    IQueryable<OrganizationReadModel> Organizations { get; }

    IQueryable<OrganizationClosureReadModel> OrganizationClosures { get; }

    IQueryable<ApplicationReadModel> Applications { get; }

    IQueryable<RoleReadModel> Roles { get; }

    IQueryable<RoleAccessReadModel> RoleAccesses { get; }
}
