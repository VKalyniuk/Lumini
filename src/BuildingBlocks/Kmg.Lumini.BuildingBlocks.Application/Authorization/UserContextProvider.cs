using Kmg.Lumini.BuildingBlocks.Application.Caching;
using Kmg.Lumini.BuildingBlocks.Application.Identity;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;

namespace Kmg.Lumini.BuildingBlocks.Application.Authorization;

/// <summary>
/// Reads the caller's context through the cache, so a request whose caller is cached runs no
/// query to find out who they are and what they hold.
/// </summary>
/// <remarks>
/// <para>
/// Two entries, so that each can be invalidated from what a domain event knows: the identity's
/// user id, which an identity event names by issuer and subject, and the user's context in one
/// application, which a role or membership event names by user and application.
/// </para>
/// <para>
/// It only reads. On a miss it asks the source, and the source of the service that owns the
/// authorization data writes both entries while answering; any other service's source asks that
/// owner. One writer is what lets an invalidation be the only thing that has to happen when a
/// grant changes.
/// </para>
/// </remarks>
public sealed class UserContextProvider(
    ICallerIdentity callerIdentity,
    IUserContextSource source,
    ICacheReader cache) : IUserContextProvider
{
    private Task<UserContext>? _context;

    public Task<UserContext> GetAsync(CancellationToken cancellationToken = default) =>
        _context ??= LoadAsync(cancellationToken);

    private async Task<UserContext> LoadAsync(CancellationToken cancellationToken)
    {
        var caller = callerIdentity.Current
            ?? throw new NotAuthenticatedException("The request carries no identity.");

        var identityKey = AuthorizationCacheKeys.Identity(caller.Issuer, caller.Subject);

        if (await cache.GetAsync<Guid?>(identityKey, cancellationToken) is { } userId
            && await cache.GetAsync<UserContext>(
                AuthorizationCacheKeys.UserContext(userId, caller.ApplicationId),
                cancellationToken) is { } cached)
        {
            return cached;
        }

        return await source.LoadAsync(caller.ApplicationId, caller.Issuer, caller.Subject, cancellationToken)
            ?? throw new ForbiddenException("The caller belongs to no user.");
    }
}
