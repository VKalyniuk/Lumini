using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.BuildingBlocks.Sdk.Models;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Sdk.Organizations;
using Kmg.Lumini.Access.Sdk.Users.Queries;

namespace Kmg.Lumini.Access.Application.Users;

/// <summary>
/// Lists the organizations within the caller's reach, top-down (by level, then name), the
/// same shape as the organization list. A parent is named only while it is itself within
/// reach: the tree a client draws from this is the reach, and no id outside it leaks through.
/// </summary>
internal sealed class GetReachableOrganizations(IReadDb db, ICallerScope scope)
    : IPaginatedQueryHandler<GetReachableOrganizationsQuery, OrganizationDto>
{
    public async Task<PaginatedList<OrganizationDto>> Handle(
        GetReachableOrganizationsQuery request,
        CancellationToken cancellationToken)
    {
        var reachable = await scope.ReachableOrganizationsAsync(cancellationToken);

        return await db.Organizations
            .Where(organization => reachable.Contains(organization.Id))
            .OrderBy(organization => organization.Level)
            .ThenBy(organization => organization.Name)
            .Select(organization => new OrganizationDto(
                organization.Id,
                organization.Name,
                organization.Level,
                db.OrganizationClosures
                    .Where(closure => closure.DescendantId == organization.Id
                        && closure.Depth == 1
                        && reachable.Contains(closure.AncestorId))
                    .Select(closure => (Guid?)closure.AncestorId)
                    .FirstOrDefault()))
            .ToPaginatedListAsync(request.Skip, request.Take, cancellationToken);
    }
}
