using StackExchange.Redis;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.Caching;

/// <summary>
/// The client options <see cref="CacheRegistrationExtensions"/> connects with, registered on
/// their own so the connection is created from them on first use.
/// </summary>
internal sealed record RedisCacheConnection(ConfigurationOptions Options);
