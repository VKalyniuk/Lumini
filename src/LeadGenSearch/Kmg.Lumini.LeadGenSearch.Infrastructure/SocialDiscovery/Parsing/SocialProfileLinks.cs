using Kmg.Lumini.LeadGenSearch.Application.SocialDiscovery;
using Kmg.Lumini.LeadGenSearch.Sdk.SocialDiscovery;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.SocialDiscovery.Parsing;

/// <summary>
/// Recognizes a link as a supported social profile and gives its canonical HTTPS form (spec
/// LG-014, Contracts, canonical candidate rules).
/// </summary>
/// <remarks>
/// Only the exact approved hosts and profile path shapes count; a redirector, a shortener, a
/// lookalike or subdomain host, a port, userinfo, a percent-escape, a control or non-ASCII
/// character, an empty segment or a non-profile path does not. Hosts compare case-insensitively
/// and map to the platform's non-www host; paths keep their case and lose one trailing slash.
/// The fragment and query are dropped, except a Facebook <c>profile.php</c> link's numeric
/// <c>id</c>.
/// </remarks>
internal static class SocialProfileLinks
{
    private static readonly HashSet<string> InstagramReserved = new(StringComparer.OrdinalIgnoreCase)
    {
        "accounts", "about", "developer", "explore", "p", "reel", "reels", "stories", "direct", "share", "sharing", "oauth",
    };

    private static readonly HashSet<string> FacebookReserved = new(StringComparer.OrdinalIgnoreCase)
    {
        "sharer", "sharer.php", "share", "share.php", "dialog", "login", "login.php", "logout.php", "plugins", "l.php",
        "groups", "events", "watch", "reel", "reels", "story.php", "photo.php", "permalink.php", "home.php", "pages",
        "profile.php", "help", "policies", "privacy", "settings", "marketplace", "gaming", "hashtag", "search",
        "notifications", "messages", "friends", "people", "business", "ads", "legal", "terms", "recover", "checkpoint",
    };

    private static readonly string[] YouTubeNamedRoutes = ["channel", "c", "user"];

    /// <summary>Recognizes <paramref name="url"/> as a supported profile link.</summary>
    /// <param name="url">An absolute link observed on the homepage.</param>
    /// <param name="platform">The platform it belongs to, when supported.</param>
    /// <param name="canonical">Its canonical HTTPS URL, when supported.</param>
    /// <returns>Whether it is a supported public profile link.</returns>
    public static bool TryNormalize(string? url, out SocialPlatform platform, out string canonical)
    {
        platform = default;
        canonical = string.Empty;

        if (string.IsNullOrEmpty(url) || url.Length > SocialDiscoveryInput.MaxWebsiteUrlLength)
            return false;
        if (url.Any(c => c <= ' ' || c >= '\u007F' || c is '\\' or '%'))
            return false;

        string rest;
        if (url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            rest = url[8..];
        else if (url.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
            rest = url[7..];
        else
            return false;

        var hash = rest.IndexOf('#');
        if (hash >= 0)
            rest = rest[..hash];

        var question = rest.IndexOf('?');
        var query = question >= 0 ? rest[(question + 1)..] : string.Empty;
        if (question >= 0)
            rest = rest[..question];

        var slash = rest.IndexOf('/');
        if (slash <= 0)
            return false;

        // The authority is a bare host: a port or userinfo is never an approved host.
        var host = rest[..slash].ToLowerInvariant();
        if (host.Contains(':') || host.Contains('@'))
            return false;

        var path = rest[slash..];
        if (path.Length > 1 && path.EndsWith('/'))
            path = path[..^1];

        var segments = path[1..].Split('/');
        if (segments.Any(segment => segment.Length == 0))
            return false;

        switch (host)
        {
            case "instagram.com" or "www.instagram.com":
                platform = SocialPlatform.Instagram;
                return segments.Length == 1
                    && !InstagramReserved.Contains(segments[0])
                    && IsToken(segments[0], "._")
                    && Canonical("instagram.com", path, out canonical);

            case "facebook.com" or "www.facebook.com" or "m.facebook.com":
                platform = SocialPlatform.Facebook;
                if (segments is ["profile.php"])
                {
                    return TryNumericId(query, out var id)
                        && Canonical("facebook.com", "/profile.php?id=" + id, out canonical);
                }

                return segments.Length == 1
                    && !FacebookReserved.Contains(segments[0])
                    && IsToken(segments[0], ".")
                    && Canonical("facebook.com", path, out canonical);

            case "linkedin.com" or "www.linkedin.com":
                platform = SocialPlatform.LinkedIn;
                return segments is ["company", var slug]
                    && IsToken(slug, "-_.")
                    && Canonical("linkedin.com", path, out canonical);

            case "youtube.com" or "www.youtube.com":
                platform = SocialPlatform.YouTube;
                var isHandle = segments is [var handle] && handle.Length > 1 && handle[0] == '@' && IsToken(handle[1..], "-_.");
                var isNamed = segments is [var route, var name] && YouTubeNamedRoutes.Contains(route) && IsToken(name, "-_.");
                return (isHandle || isNamed) && Canonical("youtube.com", path, out canonical);

            default:
                return false;
        }
    }

    private static bool Canonical(string host, string pathAndQuery, out string canonical)
    {
        canonical = "https://" + host + pathAndQuery;
        return true;
    }

    /// <summary>Whether <paramref name="segment"/> holds only ASCII letters, digits and <paramref name="extra"/>.</summary>
    private static bool IsToken(string segment, string extra) =>
        segment.Length > 0 && segment.All(c => char.IsAsciiLetterOrDigit(c) || extra.Contains(c));

    /// <summary>Reads the one numeric <c>id</c> of a query; other parameters are dropped.</summary>
    private static bool TryNumericId(string query, out string id)
    {
        id = string.Empty;
        var ids = query.Split('&')
            .Where(pair => pair.StartsWith("id=", StringComparison.Ordinal))
            .Select(pair => pair[3..])
            .ToList();

        if (ids is not [var only] || only.Length == 0 || !only.All(char.IsAsciiDigit))
            return false;

        id = only;
        return true;
    }
}
