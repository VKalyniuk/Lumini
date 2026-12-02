namespace Kmg.Lumini.BuildingBlocks.Application.Authorization;

/// <summary>
/// The caller's <see cref="UserContext"/> for the request at hand: from the cache, or from the
/// service's <see cref="IUserContextSource"/> and then cached. Resolved once per request.
/// </summary>
public interface IUserContextProvider
{
    /// <exception cref="Domain.Exceptions.NotAuthenticatedException">The request carries no identity.</exception>
    /// <exception cref="Domain.Exceptions.ForbiddenException">The identity maps to no user.</exception>
    Task<UserContext> GetAsync(CancellationToken cancellationToken = default);
}
