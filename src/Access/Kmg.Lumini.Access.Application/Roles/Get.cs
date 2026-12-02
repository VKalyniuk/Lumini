using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.BuildingBlocks.Domain.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Models;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Domain.Roles;
using Kmg.Lumini.Access.Sdk.Roles;
using Kmg.Lumini.Access.Sdk.Roles.Queries;
using AccessType = Kmg.Lumini.BuildingBlocks.Sdk.Authorization.AccessType;

namespace Kmg.Lumini.Access.Application.Roles;

/// <summary>
/// The Roles list page: the roles of the caller's active organization itself, not of the
/// organizations below it, ordered by name, with each role's access grants. Entity-type
/// names are resolved from the hardcoded catalog after materialization (they are not
/// stored), so that projection happens in memory.
/// </summary>
/// <remarks>
/// The active organization always lies within the caller's reach, so this only ever narrows
/// what the caller sees. With no active organization the page is empty; the gate refuses
/// such a caller before this runs, so that is a guard rather than a path.
/// </remarks>
internal sealed class Get(IReadDb db, ICallerScope scope) : IPaginatedQueryHandler<GetRolesQuery, RoleDto>
{
    public async Task<PaginatedList<RoleDto>> Handle(GetRolesQuery request, CancellationToken cancellationToken)
    {
        var active = (await scope.ActiveOrganizationAsync(cancellationToken))?.Value;

        var page = await db.Roles
            .Where(role => active != null && role.OrganizationId == active)
            .OrderBy(role => role.Name)
            .Select(role => new RoleProjection(
                role.Id,
                role.OrganizationId,
                role.Name,
                db.RoleAccesses
                    .Where(access => access.RoleId == role.Id)
                    .Select(access => new AccessProjection(access.EntityTypeAccessId, access.Access))
                    .ToList()))
            .ToPaginatedListAsync(request.Skip, request.Take, cancellationToken);

        var items = page.Items.Select(ToDto).ToList();
        return PaginatedList<RoleDto>.Create(items, page.Skip, page.Take, page.TotalCount);
    }

    internal static RoleDto ToDto(RoleProjection role) =>
        new(
            role.Id,
            role.OrganizationId,
            role.Name,
            role.Accesses
                .Select(access => new RoleAccessDto(
                    access.EntityTypeAccessId,
                    EntityTypeAccess.FromId(access.EntityTypeAccessId)?.Name ?? string.Empty,
                    access.Access))
                .ToList());

    internal sealed record RoleProjection(Guid Id, Guid OrganizationId, string Name, List<AccessProjection> Accesses);

    internal sealed record AccessProjection(int EntityTypeAccessId, AccessType Access);
}
