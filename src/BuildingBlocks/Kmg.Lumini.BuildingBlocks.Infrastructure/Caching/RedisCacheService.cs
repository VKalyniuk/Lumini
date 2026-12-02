using Kmg.Lumini.BuildingBlocks.Application.Caching;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.Caching;

/// <summary>
/// <see cref="ICacheService"/> over the shared Valkey server, so every service that registers it
/// reaches the same entries. Each member is one command: <c>GET</c>, <c>SET</c> with or without an
/// expiry, <c>DEL</c>.
/// </summary>
/// <remarks>
/// <para>
/// Every command runs immediately rather than through a unit of work. That is the point: a
/// sign-in throttle counter has to be recorded even when the command it belongs to answers with
/// a refusal, and it must not be rolled back by whatever the rest of that command does.
/// </para>
/// <para>
/// Values are <see cref="CacheValueSerializer"/>'s JSON as UTF-8 strings and keys are used
/// verbatim. The client takes no cancellation token; its timeouts bound every wait. A store
/// error - connection, timeout, <c>NOPERM</c> - propagates and is never read as a miss.
/// </para>
/// </remarks>
internal sealed class RedisCacheService(IConnectionMultiplexer connection, ILogger<RedisCacheService> logger)
    : ICacheService
{
    public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        var stored = await connection.GetDatabase().StringGetAsync(key, CommandFlags.None);

        if (stored.IsNull)
        {
            return default;
        }

        if (CacheValueSerializer.TryDeserialize<T>(stored.ToString(), out var value))
        {
            return value;
        }

        // Written by an older shape of the type. A miss, not an error: the caller rebuilds the
        // entry and overwrites it.
        logger.LogWarning("The cache entry {CacheKey} no longer deserializes; treating it as a miss.", key);
        return default;
    }

    public async Task SetAsync<T>(
        string key,
        T value,
        TimeSpan? lifetime,
        CancellationToken cancellationToken = default)
    {
        var database = connection.GetDatabase();

        // The server counts expiries in whole milliseconds, so that is the precision kept.
        TimeSpan? expiry = lifetime is { } span ? TimeSpan.FromMilliseconds((long)span.TotalMilliseconds) : null;

        // Expired equals absent: a lifetime that is already over leaves no entry behind.
        if (expiry <= TimeSpan.Zero)
        {
            await database.KeyDeleteAsync(key, CommandFlags.None);
            return;
        }

        var json = CacheValueSerializer.Serialize(value);
        await database.StringSetAsync(key, json, expiry, When.Always, CommandFlags.None);
    }

    public async Task RemoveAsync(string key, CancellationToken cancellationToken = default) =>
        await connection.GetDatabase().KeyDeleteAsync(key, CommandFlags.None);
}
