using Kmg.Lumini.BuildingBlocks.Application.Caching;
using Kmg.Lumini.BuildingBlocks.Infrastructure.Caching;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.UnitTests.Caching;

public class CacheInvalidationQueueTests
{
    [Fact]
    public void Remove_SameKeyTwice_IsRemovedOnce()
    {
        // Two events touching one user queue their context twice; it is removed once.
        var queue = new CacheInvalidationQueue();

        queue.Remove("user-context:a");
        queue.Remove("ancestry:b");
        queue.Remove("user-context:a");

        queue.TakeAll().Select(operation => operation.Key).ShouldBe(["user-context:a", "ancestry:b"]);
        queue.TakeAll().ShouldBeEmpty();
    }

    [Fact]
    public async Task Replace_ThenRemove_KeepsRemove()
    {
        var queue = new CacheInvalidationQueue();
        var cache = Substitute.For<ICacheService>();

        queue.Replace("app-context:a", "settings", null);
        queue.Remove("app-context:a");

        await ApplyAll(queue, cache);

        await cache.Received(1).RemoveAsync("app-context:a", Arg.Any<CancellationToken>());
        await cache.DidNotReceiveWithAnyArgs().SetAsync<string>(default!, default!, default, default);
    }

    [Fact]
    public async Task Remove_ThenReplace_KeepsReplace()
    {
        var queue = new CacheInvalidationQueue();
        var cache = Substitute.For<ICacheService>();

        queue.Remove("app-context:a");
        queue.Replace("app-context:a", "settings", null);

        await ApplyAll(queue, cache);

        await cache.Received(1).SetAsync("app-context:a", "settings", null, Arg.Any<CancellationToken>());
        await cache.DidNotReceiveWithAnyArgs().RemoveAsync(default!, default);
    }

    [Fact]
    public async Task Replace_Twice_KeepsLast()
    {
        var queue = new CacheInvalidationQueue();
        var cache = Substitute.For<ICacheService>();
        var lifetime = TimeSpan.FromMinutes(5);

        queue.Replace("app-context:a", "first", null);
        queue.Replace("app-context:a", "second", lifetime);

        await ApplyAll(queue, cache);

        await cache.Received(1).SetAsync("app-context:a", "second", lifetime, Arg.Any<CancellationToken>());
        await cache.DidNotReceive().SetAsync("app-context:a", "first", Arg.Any<TimeSpan?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public void TakeAll_SeveralKeys_KeepsFirstQueuedOrder()
    {
        var queue = new CacheInvalidationQueue();

        queue.Remove("a");
        queue.Replace("b", 1, null);
        queue.Remove("c");
        queue.Replace("a", 2, null);

        queue.TakeAll().Select(operation => operation.Key).ShouldBe(["a", "b", "c"]);
    }

    private static async Task ApplyAll(CacheInvalidationQueue queue, ICacheService cache)
    {
        foreach (var operation in queue.TakeAll())
        {
            await operation.Apply(cache, CancellationToken.None);
        }
    }
}
