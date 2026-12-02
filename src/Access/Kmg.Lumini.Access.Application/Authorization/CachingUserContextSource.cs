using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Application.Caching;

namespace Kmg.Lumini.Access.Application.Authorization;

/// <summary>
/// Writes what <see cref="UserContextSource"/> answers into the shared cache. Access owns the
/// authorization data, so it is the one writer of these entries: the gate in every service only
/// reads them, and another service on a miss asks Access, which fills the cache through here.
/// </summary>
/// <remarks>
/// <para>
/// Both entries carry the backstop lifetime, so an invalidation that is missed cannot keep a
/// stale grant alive for longer than that.
/// </para>
/// <para>
/// An absent answer is never cached: an identity that maps to no user today may map to one
/// after the next command, and nothing would remove a cached "nobody".
/// </para>
/// </remarks>
internal sealed class CachingUserContextSource(UserContextSource source, ICacheService cache) : IUserContextSource
{
    public async Task<UserContext?> LoadAsync(
        Guid? applicationId,
        string issuer,
        string subject,
        CancellationToken cancellationToken = default)
    {
        var loaded = await source.LoadAsync(applicationId, issuer, subject, cancellationToken);
        if (loaded is null)
        {
            return null;
        }

        await cache.SetAsync(
            AuthorizationCacheKeys.Identity(issuer, subject),
            loaded.UserId,
            AuthorizationCacheKeys.BackstopLifetime,
            cancellationToken);
        await cache.SetAsync(
            AuthorizationCacheKeys.UserContext(loaded.UserId, applicationId),
            loaded,
            AuthorizationCacheKeys.BackstopLifetime,
            cancellationToken);

        return loaded;
    }
}
