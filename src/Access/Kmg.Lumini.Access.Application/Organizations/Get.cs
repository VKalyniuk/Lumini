using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.BuildingBlocks.Sdk.Models;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Sdk.Organizations;
using Kmg.Lumini.Access.Sdk.Organizations.Queries;

namespace Kmg.Lumini.Access.Application.Organizations;

/// <summary>
/// The Organizations list page, one level at a time: the direct children of the caller's
/// active organization, or of one reached organization.
/// </summary>
/// <remarks>
/// An organization belongs to its parent, so the active organization's direct children are
/// what belongs to it - the list page rule. Expanding a row asks for the next level down, which
/// is the page's recorded exception; every child of a reached organization is reached as well,
/// so a reached parent's children need no filter of their own.
/// <para>
/// The id breaks ties in the order, so pages do not overlap or skip siblings that share a name.
/// </para>
/// </remarks>
internal sealed class Get(IReadDb db, ICallerScope scope) : IPaginatedQueryHandler<GetOrganizationsQuery, OrganizationNodeDto>
{
    public async Task<PaginatedList<OrganizationNodeDto>> Handle(GetOrganizationsQuery request, CancellationToken cancellationToken)
    {
        Guid parentId;
        if (request.ParentId is { } requested)
        {
            var reachable = await scope.ReachableOrganizationsAsync(cancellationToken);

            // Outside reach and unknown answer alike, so the refusal says nothing about existence.
            if (!await reachable.Where(id => id == requested).AnyAsync(cancellationToken))
            {
                throw new NotFoundException($"Organization '{requested}' was not found.");
            }

            parentId = requested;
        }
        else if (await scope.ActiveOrganizationAsync(cancellationToken) is { } active)
        {
            parentId = active.Value;
        }
        else
        {
            // The gate refuses a caller with no active organization first: a guard, not a path.
            return PaginatedList<OrganizationNodeDto>.Create([], request.Skip, request.Take, 0);
        }

        var children = db.OrganizationClosures
            .Where(closure => closure.AncestorId == parentId && closure.Depth == 1)
            .Select(closure => closure.DescendantId);

        return await db.Organizations
            .Where(organization => children.Contains(organization.Id))
            .OrderBy(organization => organization.Name)
            .ThenBy(organization => organization.Id)
            .Select(organization => new OrganizationNodeDto(
                organization.Id,
                organization.Name,
                organization.Level,
                parentId,
                db.OrganizationClosures.Any(closure => closure.AncestorId == organization.Id && closure.Depth == 1)))
            .ToPaginatedListAsync(request.Skip, request.Take, cancellationToken);
    }
}
