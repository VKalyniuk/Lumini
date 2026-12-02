using Kmg.Lumini.BuildingBlocks.Application.Caching;

namespace Kmg.Lumini.Access.Application.Credentials;

/// <summary>
/// The per-email half of what replaced lockout: how many failed attempts an address may
/// make, over what window, and under which cache key they are counted.
/// </summary>
/// <remarks>
/// Counting per address rather than locking the credential is the point. A lock is a
/// denial-of-service primitive handed to anybody who knows somebody's sign-in handle; a rate
/// costs an attacker the same time and costs the owner nothing, because a correct password is
/// never refused.
///
/// Only failures count, and a success clears the count: somebody who mistypes twice and then
/// gets it right does not carry a countdown around for a quarter of an hour.
/// </remarks>
internal static class SignInThrottle
{
    /// <summary>Failed attempts allowed per address within <see cref="Window"/>.</summary>
    public const int MaxFailedAttempts = 10;

    /// <summary>How long a count of failures lives.</summary>
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(15);

    /// <summary>The cache key failures for an address are counted under.</summary>
    public static string KeyFor(string normalizedEmail) => CacheKey.For("sign-in", normalizedEmail);
}
