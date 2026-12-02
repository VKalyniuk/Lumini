namespace Kmg.Lumini.BuildingBlocks.Application.Applications;

/// <summary>
/// The cache keys of application data, in one place so that Access writing an entry and a
/// frontend reading it can never build two different keys for one thing.
/// </summary>
/// <remarks>
/// Not built with <c>CacheKey.For</c>: a GUID is fixed-length and not personal, so neither
/// reason to digest a key applies, and the plain key is what lets a cache ACL name one
/// application's entry exactly (spec 030, the <c>quant</c> user).
/// </remarks>
public static class ApplicationCacheKeys
{
    /// <summary>The key of an application's <see cref="ApplicationContext"/>.</summary>
    public static string Context(Guid applicationId) => $"app-context:{applicationId:D}";
}
