using System.Security.Cryptography;
using System.Text;

namespace Kmg.Lumini.BuildingBlocks.Application.Caching;

/// <summary>
/// Builds the keys used with <see cref="ICacheService"/>: a readable scope, then a digest of
/// the parts that identify the entry.
/// </summary>
/// <remarks>
/// Digested rather than concatenated for two reasons. The key length stops depending on how
/// long the inputs are, and personal data - an email address, say - does not end up sitting
/// in a shared store as a key anybody can read off. It must be stable across processes and
/// restarts, which is why this hashes rather than using <see cref="object.GetHashCode"/>:
/// string hash codes are randomized per process, so a key built that way would find nothing
/// after a restart and silently reset every counter behind it.
/// </remarks>
public static class CacheKey
{
    /// <summary>
    /// A key for the given scope and parts. Parts are compared case-insensitively, so
    /// <c>Alice@Example.com</c> and <c>alice@example.com</c> land on the same entry.
    /// </summary>
    /// <exception cref="ArgumentException">The scope is empty, or no part is given.</exception>
    public static string For(string scope, params string[] parts) =>
        Build(scope, parts, part => part?.Trim().ToLowerInvariant() ?? string.Empty);

    /// <summary>
    /// A key for the given scope and parts, digested exactly as given: parts differing only in
    /// case or surrounding whitespace land on different entries. For identifiers compared
    /// ordinally - an identity provider's subject is one - where folding case would merge two
    /// distinct identities into one entry.
    /// </summary>
    /// <exception cref="ArgumentException">The scope is empty, or no part is given.</exception>
    public static string ForExact(string scope, params string[] parts) =>
        Build(scope, parts, part => part ?? string.Empty);

    private static string Build(string scope, string[] parts, Func<string, string> normalize)
    {
        if (string.IsNullOrWhiteSpace(scope))
        {
            throw new ArgumentException("Cache key scope must not be empty.", nameof(scope));
        }

        if (parts is null || parts.Length == 0)
        {
            throw new ArgumentException("A cache key needs at least one part.", nameof(parts));
        }

        var joined = string.Join('\u001f', parts.Select(normalize));
        var digest = SHA256.HashData(Encoding.UTF8.GetBytes(joined));

        return $"{scope.Trim().ToLowerInvariant()}:{Convert.ToHexStringLower(digest)}";
    }
}
