using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.Access.Application.Database;

namespace Kmg.Lumini.Access.Application.Authorization;

/// <summary>
/// An organization's ancestry from Access's closure table, nearest first: the organization
/// itself, its parent, and so on up to the root.
/// </summary>
internal sealed class OrganizationAncestrySource(IReadDb db) : IOrganizationAncestrySource
{
    public async Task<IReadOnlyList<Guid>> LoadAsync(Guid organizationId, CancellationToken cancellationToken = default)
    {
        var ancestry = await db.OrganizationClosures
            .Where(closure => closure.DescendantId == organizationId)
            .OrderBy(closure => closure.Depth)
            .Select(closure => closure.AncestorId)
            .ToPaginatedListAsync(skip: 0, take: int.MaxValue, cancellationToken);

        return ancestry.Items;
    }
}
