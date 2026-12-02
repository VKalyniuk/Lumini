using Kmg.Lumini.BuildingBlocks.Application.Caching;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using StackExchange.Redis;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.Caching;

public static class CacheRegistrationExtensions
{
    /// <summary>
    /// Registers the shared cache: <see cref="ICacheService"/> over the Valkey server named by
    /// the <paramref name="connectionName"/> connection string, one connection per process.
    /// <see cref="ICacheReader"/> resolves to the same instance.
    /// </summary>
    /// <remarks>
    /// The cache is a dependency of its own: while it is down every read waits for the client's
    /// timeout and fails rather than reading as a miss, because a throttle read as a miss would
    /// fail open.
    /// </remarks>
    public static IHostApplicationBuilder AddRedisCache(this IHostApplicationBuilder builder, string connectionName)
    {
        AddConnection(builder, connectionName);

        builder.Services.AddSingleton<ICacheService, RedisCacheService>();

        // The reading half resolves the same instance: a reader is a narrower view of the one
        // store, not a second one.
        builder.Services.AddSingleton<ICacheReader>(services => services.GetRequiredService<ICacheService>());

        return builder;
    }

    /// <summary>
    /// Registers the reading half of the shared cache only: <see cref="ICacheReader"/> over the
    /// Valkey server named by the <paramref name="connectionName"/> connection string.
    /// <see cref="ICacheService"/> stays unresolvable, so nothing in the process can write.
    /// </summary>
    public static IHostApplicationBuilder AddRedisCacheReader(this IHostApplicationBuilder builder, string connectionName)
    {
        AddConnection(builder, connectionName);

        builder.Services.AddSingleton<ICacheReader, RedisCacheService>();

        return builder;
    }

    private static void AddConnection(IHostApplicationBuilder builder, string connectionName)
    {
        var connectionString = builder.Configuration.GetConnectionString(connectionName)
            ?? throw new InvalidOperationException(
                $"Connection string '{connectionName}' was not found. " +
                "Ensure the cache resource is referenced from the AppHost or the connection string is configured.");

        builder.Services.AddSingleton(new RedisCacheConnection(CreateOptions(connectionString)));

        // Created on first use, not at registration: building the host opens no socket.
        builder.Services.AddSingleton<IConnectionMultiplexer>(services =>
            ConnectionMultiplexer.Connect(services.GetRequiredService<RedisCacheConnection>().Options));
    }

    private static ConfigurationOptions CreateOptions(string connectionString)
    {
        var options = ConfigurationOptions.Parse(connectionString);

        // A server down at startup is retried in the background, not a startup failure.
        options.AbortOnConnectFail = false;

        // The client would otherwise subscribe to a configuration channel, write a tie-breaker
        // key and ask for the server's configuration at connect: commands the per-service ACL
        // users may not run.
        options.ConfigurationChannel = "";
        options.TieBreaker = "";
        options.CommandMap = CommandMap.Create(
            new HashSet<string> { "SUBSCRIBE", "CONFIG", "CLUSTER", "SENTINEL" },
            available: false);

        // The client's defaults, stated: they bound how long a read waits while the cache is down.
        options.ConnectTimeout = 5000;
        options.SyncTimeout = 5000;
        options.AsyncTimeout = 5000;

        return options;
    }
}
