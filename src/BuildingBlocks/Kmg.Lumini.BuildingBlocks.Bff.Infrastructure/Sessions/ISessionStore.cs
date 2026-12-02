namespace Kmg.Lumini.BuildingBlocks.Bff.Infrastructure.Sessions;

/// <summary>
/// Where signed-in people are remembered. A query store rather than a cache: revoking by
/// person is a search over rows, not a keyed lookup, and a session that quietly disappeared
/// early would sign somebody out mid-task.
/// </summary>
public interface ISessionStore
{
    /// <summary>Records a new session, found from now on by the hash of the token its browser holds.</summary>
    Task AddAsync(Session session, byte[] tokenHash, CancellationToken cancellationToken = default);

    /// <summary>
    /// The session whose token hashes to this, or <c>null</c> when it is unknown or expired.
    /// </summary>
    Task<Session?> FindByTokenHashAsync(byte[] tokenHash, CancellationToken cancellationToken = default);

    /// <summary>Pushes the idle expiry out, for a session that is being used.</summary>
    Task SlideAsync(Guid sessionId, DateTimeOffset idleExpiresAt, CancellationToken cancellationToken = default);

    /// <summary>Clears the outstanding-change flag, once the owner has changed their password.</summary>
    Task ClearMustChangePasswordAsync(Guid sessionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Moves a session to another organization. Only once the service has accepted the move:
    /// a session moved first would stand somewhere the service then refused.
    /// </summary>
    Task SetActiveOrganizationAsync(Guid sessionId, Guid organizationId, CancellationToken cancellationToken = default);

    /// <summary>Ends one session.</summary>
    Task RemoveAsync(Guid sessionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ends every session belonging to a person, in every application, optionally sparing
    /// one - the one whose owner is doing the changing.
    /// </summary>
    Task RemoveForUserAsync(Guid userId, Guid? exceptSessionId = null, CancellationToken cancellationToken = default);
}
