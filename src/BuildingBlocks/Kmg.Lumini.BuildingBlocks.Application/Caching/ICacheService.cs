namespace Kmg.Lumini.BuildingBlocks.Application.Caching;

/// <summary>
/// Keyed storage shared by every service that registers it, reached through this port rather
/// than directly so the backing store - a Valkey server today - can change without touching
/// Domain or Application.
/// </summary>
/// <remarks>
/// <para>
/// Deliberately small: each operation maps to one command (<c>GET</c>, <c>SET</c> with or
/// without an expiry, <c>DEL</c>). No prefix, tag or scan operation, because those are what
/// would tie the interface to one store.
/// </para>
/// <para>
/// It is a cache, not a database: an entry may be gone before it expires, so nothing may store
/// state here that has to survive. Values are typed and serialized by the implementation; ask
/// for a nullable type (<c>int?</c>, <c>Guid?</c>) to tell a missing entry from a stored zero.
/// </para>
/// <para>
/// A stored value that no longer deserializes into <typeparamref name="T"/> - its type changed
/// shape since it was written - reads as absent, so the caller rebuilds it. Any other failure
/// - connection, timeout, a refused command - propagates from every member and is never read
/// as a miss: a throttle read as a miss would fail open. The cache is a dependency of its own,
/// so while it is down every read waits for the client's timeout and fails.
/// </para>
/// <para>
/// Writing is a separate decision from reading: whoever only needs to read takes
/// <see cref="ICacheReader"/>, which is how the shared authorization gate is kept from writing
/// entries only their owner may write.
/// </para>
/// </remarks>
public interface ICacheService : ICacheReader
{
    /// <summary>
    /// Stores a value under the key, replacing any current one, for <paramref name="lifetime"/>;
    /// <c>null</c> keeps it until it is removed.
    /// </summary>
    Task SetAsync<T>(string key, T value, TimeSpan? lifetime, CancellationToken cancellationToken = default);

    /// <summary>Removes the key. A no-op when it is not there.</summary>
    Task RemoveAsync(string key, CancellationToken cancellationToken = default);
}
