using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Sdk.Roles;
using Kmg.Lumini.Access.Sdk.Roles.Queries;

namespace Kmg.Lumini.Access.Application.Roles;

/// <summary>Fetches a single role by id (with its access grants), or null when it does not exist.</summary>
internal sealed class GetById(IReadDb db, ICallerScope scope) : IQueryHandler<GetRoleByIdQuery, RoleDto?>
{
    public async Task<RoleDto?> Handle(GetRoleByIdQuery request, CancellationToken cancellationToken)
    {
        // Reuse the paginated helper (take 1) so this is provider-agnostic across a real
        // EF context and an in-memory IQueryable in unit tests.
        // Out of scope answers not-found, not forbidden.
        var visible = await scope.ReachableOrganizationsAsync(cancellationToken);

        var page = await db.Roles
            .Where(role => role.Id == request.Id && visible.Contains(role.OrganizationId))
            .Select(role => new Get.RoleProjection(
                role.Id,
                role.OrganizationId,
                role.Name,
                db.RoleAccesses
                    .Where(access => access.RoleId == role.Id)
                    .Select(access => new Get.AccessProjection(access.EntityTypeAccessId, access.Access))
                    .ToList()))
            .ToPaginatedListAsync(skip: 0, take: 1, cancellationToken);

        var role = page.Items.FirstOrDefault();
        return role is null ? null : Get.ToDto(role);
    }
}
