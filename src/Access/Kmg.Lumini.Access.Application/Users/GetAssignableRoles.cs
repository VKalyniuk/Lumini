using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Sdk.Roles;
using Kmg.Lumini.Access.Sdk.Users.Queries;

namespace Kmg.Lumini.Access.Application.Users;

/// <summary>
/// The roles the caller may assign on a user's membership: every role whose organization is
/// on the membership's line - the membership's own, one below it, or one above it - and
/// within the caller's reach, which is what stops the line above at the caller's own
/// membership. Roles the membership already holds are left out.
/// </summary>
internal sealed class GetAssignableRoles(IReadDb db, ICallerScope callerScope)
    : IQueryHandler<GetAssignableRolesQuery, List<RoleDto>>
{
    public async Task<List<RoleDto>> Handle(GetAssignableRolesQuery request, CancellationToken cancellationToken)
    {
        var notFound = RoleMembership.NotFound(request.UserId, request.ApplicationId);

        var memberships = await db.UserMemberships
            .Where(membership => membership.UserId == request.UserId && membership.ApplicationId == request.ApplicationId)
            .Select(membership => membership.OrganizationId)
            .ToPaginatedListAsync(skip: 0, take: 1, cancellationToken);

        var member = memberships.Items.Count == 0
            ? throw new NotFoundException(notFound)
            : memberships.Items[0];

        await MemberOrganization.EnsureVisibleAsync(callerScope, member, notFound, cancellationToken);

        var reachable = await callerScope.ReachableOrganizationsAsync(cancellationToken);

        // Above and below the membership, itself included twice over - the closure's self row.
        var above = db.OrganizationClosures.Where(closure => closure.DescendantId == member).Select(closure => closure.AncestorId);
        var below = db.OrganizationClosures.Where(closure => closure.AncestorId == member).Select(closure => closure.DescendantId);

        var held = db.UserRoles
            .Where(assignment => assignment.UserId == request.UserId && assignment.ApplicationId == request.ApplicationId)
            .Select(assignment => assignment.RoleId);

        var page = await db.Roles
            .Where(role => reachable.Contains(role.OrganizationId)
                && (above.Contains(role.OrganizationId) || below.Contains(role.OrganizationId))
                && !held.Contains(role.Id))
            .Join(
                db.Organizations,
                role => role.OrganizationId,
                organization => organization.Id,
                (role, organization) => new { role, organization.Level })
            .OrderBy(joined => joined.Level)
            .ThenBy(joined => joined.role.Name)
            .ThenBy(joined => joined.role.Id)
            .Select(joined => new Roles.Get.RoleProjection(
                joined.role.Id,
                joined.role.OrganizationId,
                joined.role.Name,
                db.RoleAccesses
                    .Where(access => access.RoleId == joined.role.Id)
                    .Select(access => new Roles.Get.AccessProjection(access.EntityTypeAccessId, access.Access))
                    .ToList()))
            .ToPaginatedListAsync(skip: 0, take: int.MaxValue, cancellationToken);

        return page.Items.Select(Roles.Get.ToDto).ToList();
    }
}
