using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.BuildingBlocks.Sdk.Models;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Sdk.Organizations;
using Kmg.Lumini.Access.Sdk.Users.Queries;

namespace Kmg.Lumini.Access.Application.Users;

/// <summary>
/// Finds organizations within the caller's reach by a fragment of their name, each with its
/// path inside reach.
/// </summary>
/// <remarks>
/// The match is <c>Name.ToLower().Contains(term)</c> rather than <c>EF.Functions.ILike</c>:
/// Npgsql translates it to <c>lower(name) LIKE</c> with the term escaped, and it still evaluates
/// over an in-memory queryable, which <c>ILike</c> does not. The paths are read in a second query
/// for the page's hits only, so a page costs two queries however deep the tree is.
/// </remarks>
internal sealed class SearchReachableOrganizations(IReadDb db, ICallerScope scope)
    : IPaginatedQueryHandler<SearchReachableOrganizationsQuery, OrganizationSearchHitDto>
{
    public async Task<PaginatedList<OrganizationSearchHitDto>> Handle(
        SearchReachableOrganizationsQuery request,
        CancellationToken cancellationToken)
    {
        var term = request.Search?.Trim();
        if (string.IsNullOrEmpty(term))
        {
            return PaginatedList<OrganizationSearchHitDto>.Create([], request.Skip, request.Take, 0);
        }

        var lowered = term.ToLower();
        var reachable = await scope.ReachableOrganizationsAsync(cancellationToken);

        var hits = await db.Organizations
            .Where(organization => reachable.Contains(organization.Id) && organization.Name.ToLower().Contains(lowered))
            .OrderBy(organization => organization.Level)
            .ThenBy(organization => organization.Name)
            .ThenBy(organization => organization.Id)
            .Select(organization => new HitProjection(organization.Id, organization.Name, organization.Level))
            .ToPaginatedListAsync(request.Skip, request.Take, cancellationToken);

        var ids = hits.Items.Select(hit => hit.Id).ToList();

        var steps = await db.OrganizationClosures
            .Where(closure => ids.Contains(closure.DescendantId)
                && closure.Depth > 0
                && reachable.Contains(closure.AncestorId))
            .Join(
                db.Organizations,
                closure => closure.AncestorId,
                organization => organization.Id,
                (closure, organization) => new StepProjection(closure.DescendantId, closure.Depth, organization.Name))
            .ToPaginatedListAsync(skip: 0, take: int.MaxValue, cancellationToken);

        var paths = steps.Items.ToLookup(step => step.DescendantId);

        var items = hits.Items
            .Select(hit => new OrganizationSearchHitDto(
                hit.Id,
                hit.Name,
                hit.Level,
                paths[hit.Id].OrderByDescending(step => step.Depth).Select(step => step.Name).ToList()))
            .ToList();

        return PaginatedList<OrganizationSearchHitDto>.Create(items, hits.Skip, hits.Take, hits.TotalCount);
    }

    private sealed record HitProjection(Guid Id, string Name, int Level);

    private sealed record StepProjection(Guid DescendantId, int Depth, string Name);
}
