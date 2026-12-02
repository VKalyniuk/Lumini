using Kmg.Lumini.BuildingBlocks.Application.Caching;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.Caching;

/// <summary>
/// The cache operations one command has made necessary - entries to remove or replace - held
/// until <c>CommitUnitOfWorkBehavior</c> knows whether the command committed. Scoped, so one
/// request's operations are never applied by another.
/// </summary>
/// <remarks>
/// One operation per key: two events touching one user queue their context once, and it is
/// removed once; when a key is queued twice, the last operation wins and the key keeps its
/// first-queued place.
/// </remarks>
public sealed class CacheInvalidationQueue : ICacheInvalidation
{
    private readonly List<string> _keys = [];
    private readonly Dictionary<string, PendingCacheOperation> _operations = new(StringComparer.Ordinal);

    public void Remove(string key)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);

        Queue(new PendingCacheOperation(key, (cache, cancellationToken) => cache.RemoveAsync(key, cancellationToken)));
    }

    public void Replace<T>(string key, T value, TimeSpan? lifetime)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);

        // The closure keeps T, so the value is written as its own type.
        Queue(new PendingCacheOperation(
            key,
            (cache, cancellationToken) => cache.SetAsync(key, value, lifetime, cancellationToken)));
    }

    /// <summary>Hands over every queued operation, in the order their keys were first queued, and empties the queue.</summary>
    internal IReadOnlyList<PendingCacheOperation> TakeAll()
    {
        var operations = _keys.Select(key => _operations[key]).ToList();
        Clear();

        return operations;
    }

    /// <summary>Forgets every queued operation: the change they belonged to was not stored.</summary>
    public void Clear()
    {
        _keys.Clear();
        _operations.Clear();
    }

    private void Queue(PendingCacheOperation operation)
    {
        if (!_operations.ContainsKey(operation.Key))
        {
            _keys.Add(operation.Key);
        }

        _operations[operation.Key] = operation;
    }
}

/// <summary>A queued cache operation: the key it concerns and how to apply it to the store.</summary>
internal sealed record PendingCacheOperation(string Key, Func<ICacheService, CancellationToken, Task> Apply);
