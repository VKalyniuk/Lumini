using Kmg.Lumini.BuildingBlocks.Application.Caching;

namespace Kmg.Lumini.BuildingBlocks.Application.Authorization;

/// <summary>
/// The cache keys authorization reads and invalidates, in one place so that the code filling
/// an entry and the code removing it can never build two different keys for one thing.
/// </summary>
/// <remarks>
/// Built with <see cref="CacheKey.ForExact"/>: an identity's subject is compared ordinally, so a
/// key that folded case would merge two distinct identities into one entry.
/// </remarks>
public static class AuthorizationCacheKeys
{
    /// <summary>
    /// How long an identity or user-context entry lives at most. Invalidation on change is the
    /// mechanism; this only bounds how long an entry a missed invalidation left stale can be
    /// believed.
    /// </summary>
    public static readonly TimeSpan BackstopLifetime = TimeSpan.FromHours(1);

    /// <summary>The key mapping an identity to its user id.</summary>
    public static string Identity(string issuer, string subject) =>
        CacheKey.ForExact("authz-identity", issuer, subject);

    /// <summary>
    /// The key of a user's context in one application, with <c>none</c> standing for a request
    /// that names no application.
    /// </summary>
    public static string UserContext(Guid userId, Guid? applicationId) =>
        CacheKey.ForExact("authz-user-context", userId.ToString("D"), applicationId?.ToString("D") ?? "none");

    /// <summary>The key of an organization's ancestry: itself and everything above it.</summary>
    public static string OrganizationAncestry(Guid organizationId) =>
        CacheKey.ForExact("authz-ancestry", organizationId.ToString("D"));
}
