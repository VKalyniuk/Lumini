using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.BuildingBlocks.Sdk.Models;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Application.Organizations.ReadModels;
using Kmg.Lumini.Access.Sdk.Organizations;
using Kmg.Lumini.Access.Sdk.Users.Queries;

namespace Kmg.Lumini.Access.Application.Users;

/// <summary>
/// One level of the caller's reach: its roots, or one reached organization's children.
/// </summary>
/// <remarks>
/// A root is a reached organization whose parent is not reached. That is what collapses a
/// membership nested inside another membership's subtree into it: its parent is reached, so it
/// is an ordinary node there rather than a second root. Every child of a reached organization
/// is reached as well, so a reached parent's children need no filter of their own.
/// <para>
/// The id breaks ties in the order, so pages do not overlap or skip siblings that share a name.
/// </para>
/// </remarks>
internal sealed class GetReachableOrganizationChildren(IReadDb db, ICallerScope scope)
    : IPaginatedQueryHandler<GetReachableOrganizationChildrenQuery, OrganizationNodeDto>
{
    public async Task<PaginatedList<OrganizationNodeDto>> Handle(
        GetReachableOrganizationChildrenQuery request,
        CancellationToken cancellationToken)
    {
        var reachable = await scope.ReachableOrganizationsAsync(cancellationToken);

        IQueryable<OrganizationReadModel> listed;
        if (request.ParentId is { } parentId)
        {
            // Outside reach and unknown answer alike, so the refusal says nothing about existence.
            if (!await reachable.Where(id => id == parentId).AnyAsync(cancellationToken))
            {
                throw new NotFoundException($"Organization '{parentId}' was not found.");
            }

            var children = db.OrganizationClosures
                .Where(closure => closure.AncestorId == parentId && closure.Depth == 1)
                .Select(closure => closure.DescendantId);

            listed = db.Organizations
                .Where(organization => children.Contains(organization.Id))
                .OrderBy(organization => organization.Name)
                .ThenBy(organization => organization.Id);
        }
        else
        {
            listed = db.Organizations
                .Where(organization => reachable.Contains(organization.Id)
                    && !db.OrganizationClosures.Any(closure => closure.DescendantId == organization.Id
                        && closure.Depth == 1
                        && reachable.Contains(closure.AncestorId)))
                .OrderBy(organization => organization.Level)
                .ThenBy(organization => organization.Name)
                .ThenBy(organization => organization.Id);
        }

        // Always a prefix from Skip, never a window: the client pages on from Skip + Items.Count.
        var take = request.Take;
        if (request.Include is { } include)
        {
            var ids = await listed
                .Select(organization => organization.Id)
                .ToPaginatedListAsync(skip: 0, take: int.MaxValue, cancellationToken);

            var position = ids.Items.IndexOf(include);
            if (position >= 0)
            {
                take = Math.Max(take, position - request.Skip + 1);
            }
        }

        return await listed
            .Select(organization => new OrganizationNodeDto(
                organization.Id,
                organization.Name,
                organization.Level,
                db.OrganizationClosures
                    .Where(closure => closure.DescendantId == organization.Id
                        && closure.Depth == 1
                        && reachable.Contains(closure.AncestorId))
                    .Select(closure => (Guid?)closure.AncestorId)
                    .FirstOrDefault(),
                db.OrganizationClosures.Any(closure => closure.AncestorId == organization.Id && closure.Depth == 1)))
            .ToPaginatedListAsync(request.Skip, take, cancellationToken);
    }
}
