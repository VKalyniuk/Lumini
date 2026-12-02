using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Sdk.Organizations;
using Kmg.Lumini.Access.Sdk.Users.Queries;

namespace Kmg.Lumini.Access.Application.Users;

/// <summary>
/// The reached ancestors of a reached organization and the organization itself, top-down.
/// </summary>
/// <remarks>
/// Reach is a set of whole subtrees, so the reached ancestors of a reached organization are one
/// unbroken run from it up to the root of reach that holds it: filtering its ancestry by reach
/// is what stops the path at the edge.
/// </remarks>
internal sealed class GetReachableOrganizationPath(IReadDb db, ICallerScope scope)
    : IQueryHandler<GetReachableOrganizationPathQuery, List<OrganizationNodeDto>>
{
    public async Task<List<OrganizationNodeDto>> Handle(
        GetReachableOrganizationPathQuery request,
        CancellationToken cancellationToken)
    {
        var reachable = await scope.ReachableOrganizationsAsync(cancellationToken);
        var target = request.OrganizationId;

        // Outside reach and unknown answer alike, so the refusal says nothing about existence.
        if (!await reachable.Where(id => id == target).AnyAsync(cancellationToken))
        {
            throw new NotFoundException($"Organization '{target}' was not found.");
        }

        var path = await db.OrganizationClosures
            .Where(closure => closure.DescendantId == target && reachable.Contains(closure.AncestorId))
            .Join(
                db.Organizations,
                closure => closure.AncestorId,
                organization => organization.Id,
                (closure, organization) => new { closure.Depth, organization })
            .OrderByDescending(step => step.Depth)
            .Select(step => new OrganizationNodeDto(
                step.organization.Id,
                step.organization.Name,
                step.organization.Level,
                db.OrganizationClosures
                    .Where(closure => closure.DescendantId == step.organization.Id
                        && closure.Depth == 1
                        && reachable.Contains(closure.AncestorId))
                    .Select(closure => (Guid?)closure.AncestorId)
                    .FirstOrDefault(),
                db.OrganizationClosures.Any(closure => closure.AncestorId == step.organization.Id && closure.Depth == 1)))
            .ToPaginatedListAsync(skip: 0, take: int.MaxValue, cancellationToken);

        return path.Items;
    }
}
