using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Application.Caching;

namespace Kmg.Lumini.Access.Application.Authorization;

/// <summary>
/// Writes what <see cref="OrganizationAncestrySource"/> answers into the shared cache. Access
/// owns the organization tree, so it is the one writer of these entries.
/// </summary>
/// <remarks>
/// A known ancestry is cached with no expiry: organizations never move, so it stays true until
/// the organization is deleted, and deleting it removes the entry. An empty one - an unknown
/// organization - is not cached, so one created a moment later is not hidden behind it.
/// </remarks>
internal sealed class CachingOrganizationAncestrySource(OrganizationAncestrySource source, ICacheService cache)
    : IOrganizationAncestrySource
{
    public async Task<IReadOnlyList<Guid>> LoadAsync(Guid organizationId, CancellationToken cancellationToken = default)
    {
        var ancestry = await source.LoadAsync(organizationId, cancellationToken);

        if (ancestry.Count > 0)
        {
            await cache.SetAsync(
                AuthorizationCacheKeys.OrganizationAncestry(organizationId),
                ancestry,
                lifetime: null,
                cancellationToken);
        }

        return ancestry;
    }
}
