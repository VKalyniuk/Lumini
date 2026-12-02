using Kmg.Lumini.BuildingBlocks.Infrastructure.Caching;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute.ExceptionExtensions;
using StackExchange.Redis;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.UnitTests.Caching;

public class RedisCacheServiceTests
{
    private sealed record Shape(string Name, int Count);

    private readonly IDatabase _database = Substitute.For<IDatabase>();
    private readonly RedisCacheService _cache;

    public RedisCacheServiceTests()
    {
        var connection = Substitute.For<IConnectionMultiplexer>();
        connection.GetDatabase(Arg.Any<int>(), Arg.Any<object?>()).Returns(_database);
        _cache = new RedisCacheService(connection, NullLogger<RedisCacheService>.Instance);
    }

    private static RedisConnectionException StoreDown() =>
        new(ConnectionFailureType.UnableToConnect, "The cache is down.");

    [Fact]
    public async Task GetAsync_KeyAbsent_ReturnsDefault()
    {
        _database.StringGetAsync("key", CommandFlags.None).Returns(RedisValue.Null);

        var value = await _cache.GetAsync<int?>("key", TestContext.Current.CancellationToken);

        value.ShouldBeNull();
    }

    [Fact]
    public async Task GetAsync_ValueOfOtherShape_ReturnsDefault()
    {
        _database.StringGetAsync("key", CommandFlags.None).Returns((RedisValue)"[1,2,3]");

        var value = await _cache.GetAsync<Shape>("key", TestContext.Current.CancellationToken);

        value.ShouldBeNull();
    }

    [Fact]
    public async Task GetAsync_StoredValue_ReturnsDeserialized()
    {
        var stored = new Shape("throttle", 3);
        _database.StringGetAsync("key", CommandFlags.None)
            .Returns((RedisValue)CacheValueSerializer.Serialize(stored));

        var value = await _cache.GetAsync<Shape>("key", TestContext.Current.CancellationToken);

        value.ShouldBe(stored);
        _database.ReceivedCalls().ShouldHaveSingleItem();
    }

    [Fact]
    public async Task SetAsync_WithLifetime_PassesExpiry()
    {
        var value = new Shape("throttle", 3);

        await _cache.SetAsync("key", value, TimeSpan.FromMinutes(15), TestContext.Current.CancellationToken);

        await _database.Received(1).StringSetAsync(
            "key", CacheValueSerializer.Serialize(value), TimeSpan.FromMinutes(15), When.Always, CommandFlags.None);
        _database.ReceivedCalls().ShouldHaveSingleItem();
    }

    [Fact]
    public async Task SetAsync_NullLifetime_PassesNoExpiry()
    {
        await _cache.SetAsync("key", 7, null, TestContext.Current.CancellationToken);

        await _database.Received(1).StringSetAsync("key", "7", null, When.Always, CommandFlags.None);
        _database.ReceivedCalls().ShouldHaveSingleItem();
    }

    [Fact]
    public async Task SetAsync_SubSecondLifetime_KeepsMilliseconds()
    {
        await _cache.SetAsync("key", 7, TimeSpan.FromMilliseconds(1500.4), TestContext.Current.CancellationToken);

        await _database.Received(1).StringSetAsync(
            "key", "7", TimeSpan.FromMilliseconds(1500), When.Always, CommandFlags.None);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1000)]
    public async Task SetAsync_NonPositiveLifetime_DeletesKey(int milliseconds)
    {
        await _cache.SetAsync("key", 7, TimeSpan.FromMilliseconds(milliseconds), TestContext.Current.CancellationToken);

        await _database.Received(1).KeyDeleteAsync("key", CommandFlags.None);
        _database.ReceivedCalls().ShouldHaveSingleItem();
    }

    [Fact]
    public async Task RemoveAsync_Always_DeletesKey()
    {
        await _cache.RemoveAsync("key", TestContext.Current.CancellationToken);

        await _database.Received(1).KeyDeleteAsync("key", CommandFlags.None);
        _database.ReceivedCalls().ShouldHaveSingleItem();
    }

    [Fact]
    public async Task GetAsync_StoreThrows_Propagates()
    {
        // Never a miss: a throttle read as a miss would fail open.
        _database.StringGetAsync("key", CommandFlags.None).ThrowsAsync(StoreDown());

        await Should.ThrowAsync<RedisConnectionException>(
            () => _cache.GetAsync<int?>("key", TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task SetAsync_StoreThrows_Propagates()
    {
        _database.StringSetAsync(
                Arg.Any<RedisKey>(), Arg.Any<RedisValue>(), Arg.Any<TimeSpan?>(), Arg.Any<When>(), Arg.Any<CommandFlags>())
            .ThrowsAsync(StoreDown());

        await Should.ThrowAsync<RedisConnectionException>(
            () => _cache.SetAsync("key", 7, TimeSpan.FromMinutes(1), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task RemoveAsync_StoreThrows_Propagates()
    {
        _database.KeyDeleteAsync("key", CommandFlags.None).ThrowsAsync(StoreDown());

        await Should.ThrowAsync<RedisConnectionException>(
            () => _cache.RemoveAsync("key", TestContext.Current.CancellationToken));
    }
}
