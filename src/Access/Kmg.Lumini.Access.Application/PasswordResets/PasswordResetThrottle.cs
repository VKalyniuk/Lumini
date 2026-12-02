using Kmg.Lumini.BuildingBlocks.Application.Caching;

namespace Kmg.Lumini.Access.Application.PasswordResets;

/// <summary>
/// How many password-reset requests an address may make, over what window, and under which
/// cache key they are counted.
/// </summary>
/// <remarks>
/// <para>
/// The BFF limits requests per source address only; without this, anybody who knows an address
/// could fill its inbox. Every request counts, eligible or not, so the count itself reveals
/// nothing about the address.
/// </para>
/// <para>
/// The window is fixed from the first request and never extended, unlike
/// <c>SignInThrottle</c>'s, whose every write renews the entry's lifetime. Renewed here, one
/// request every 50 minutes would keep an address throttled forever and its owner without a
/// link. So the entry carries the instant its window ends, and every write passes the lifetime
/// that is left.
/// </para>
/// </remarks>
internal static class PasswordResetThrottle
{
    /// <summary>Requests allowed per address within <see cref="Window"/>.</summary>
    public const int MaxRequests = 3;

    /// <summary>How long a window lasts from the first request in it.</summary>
    public static readonly TimeSpan Window = TimeSpan.FromHours(1);

    /// <summary>The cache key requests for an address are counted under.</summary>
    public static string KeyFor(string normalizedEmail) => CacheKey.For("password-reset", normalizedEmail);

    /// <summary>
    /// Counts a request for <paramref name="normalizedEmail"/> at <paramref name="now"/>.
    /// <c>false</c> when the address has used up its window, in which case nothing is written.
    /// </summary>
    public static async Task<bool> TryCountAsync(
        ICacheService cache,
        string normalizedEmail,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var key = KeyFor(normalizedEmail);

        var count = await cache.GetAsync<RequestCount>(key, cancellationToken);
        if (count is null || count.WindowEndsAt <= now)
        {
            count = new RequestCount(0, now + Window);
        }

        if (count.Requests >= MaxRequests)
        {
            return false;
        }

        await cache.SetAsync(key, count with { Requests = count.Requests + 1 }, count.WindowEndsAt - now, cancellationToken);

        return true;
    }

    /// <summary>The requests counted in the current window, and the instant it ends.</summary>
    public sealed record RequestCount(int Requests, DateTimeOffset WindowEndsAt);
}
