using Kmg.Lumini.BuildingBlocks.Application.Caching;

namespace Kmg.Lumini.BuildingBlocks.Application.Authorization;

/// <summary>
/// Reads ancestries through the cache, and remembers each for the rest of the request.
/// </summary>
/// <remarks>
/// It only reads. On a miss it asks the source, and the source of the service that owns the
/// organization tree writes the entry while answering; any other service's source asks that
/// owner.
/// </remarks>
public sealed class OrganizationAncestry(IOrganizationAncestrySource source, ICacheReader cache)
    : IOrganizationAncestry
{
    private readonly Dictionary<Guid, IReadOnlyList<Guid>> _resolved = [];

    public async Task<IReadOnlyList<Guid>> AncestryOfAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        if (_resolved.TryGetValue(organizationId, out var known))
        {
            return known;
        }

        var key = AuthorizationCacheKeys.OrganizationAncestry(organizationId);
        var ancestry = await cache.GetAsync<IReadOnlyList<Guid>>(key, cancellationToken);

        ancestry ??= await source.LoadAsync(organizationId, cancellationToken);

        _resolved[organizationId] = ancestry;

        return ancestry;
    }
}
