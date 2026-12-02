using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Sdk.Roles;
using Kmg.Lumini.Access.Sdk.Users.Queries;

namespace Kmg.Lumini.Access.Application.Users;

/// <summary>
/// Fetches the roles assigned on a user's membership in one application, with their access
/// grants. The membership must exist and lie within the caller's reach, answered not-found
/// either way.
/// </summary>
/// <remarks>
/// Every role on the membership is returned, including roles of organizations above the
/// caller's reach - a deliberate exception to "what you see is what you reach": a user's roles
/// are facts about the user, and an administrator shown only some of them would misjudge what
/// the user can do.
/// </remarks>
internal sealed class GetRoles(IReadDb db, ICallerScope callerScope) : IQueryHandler<GetUserRolesQuery, List<RoleDto>>
{
    public async Task<List<RoleDto>> Handle(GetUserRolesQuery request, CancellationToken cancellationToken)
    {
        var notFound = RoleMembership.NotFound(request.UserId, request.ApplicationId);

        var memberships = await db.UserMemberships
            .Where(membership => membership.UserId == request.UserId && membership.ApplicationId == request.ApplicationId)
            .Select(membership => membership.OrganizationId)
            .ToPaginatedListAsync(skip: 0, take: 1, cancellationToken);

        var organizationId = memberships.Items.Count == 0
            ? throw new NotFoundException(notFound)
            : memberships.Items[0];

        await MemberOrganization.EnsureVisibleAsync(callerScope, organizationId, notFound, cancellationToken);

        var assigned = db.UserRoles.Where(assignment =>
            assignment.UserId == request.UserId && assignment.ApplicationId == request.ApplicationId);

        // Reuse the paginated helper so this stays provider-agnostic across a real EF
        // context and an in-memory IQueryable in unit tests. A user's roles are bounded, so
        // one page covers them.
        var page = await db.Roles
            .Where(role => assigned.Any(assignment => assignment.RoleId == role.Id))
            .Select(role => new Roles.Get.RoleProjection(
                role.Id,
                role.OrganizationId,
                role.Name,
                db.RoleAccesses
                    .Where(access => access.RoleId == role.Id)
                    .Select(access => new Roles.Get.AccessProjection(access.EntityTypeAccessId, access.Access))
                    .ToList()))
            .ToPaginatedListAsync(skip: 0, take: int.MaxValue, cancellationToken);

        return page.Items.Select(Roles.Get.ToDto).ToList();
    }
}
