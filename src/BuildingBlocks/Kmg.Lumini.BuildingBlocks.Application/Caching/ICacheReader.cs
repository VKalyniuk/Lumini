namespace Kmg.Lumini.BuildingBlocks.Application.Caching;

/// <summary>
/// The reading half of <see cref="ICacheService"/>. A class that may read entries but must not
/// write them takes this, so the rule is a property of what it was given rather than a sentence
/// in a document: the shared authorization gate reads the entries the owner of the
/// authorization data writes, in every service that composes it.
/// </summary>
public interface ICacheReader
{
    /// <summary>
    /// The value stored under the key, or <c>default</c> when it is absent, expired, or of
    /// another shape.
    /// </summary>
    Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default);
}
