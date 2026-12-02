using Kmg.Lumini.LeadGenSearch.Sdk.SocialDiscovery;

namespace Kmg.Lumini.LeadGen.Web.Searches.SocialDiscovery;

/// <summary>
/// Which social link candidates become links, decided here so the rule is tested (spec LG-015,
/// R4).
/// </summary>
/// <remarks>
/// A candidate comes from a website the business does not control on our behalf, through the
/// service, so it is checked again here: only an absolute <c>https</c> address on one of LG-014's
/// approved hosts for the candidate's own platform, in one of that platform's profile path shapes,
/// becomes a link - opened in a new tab with <see cref="SearchLink.Rel"/>. A port, userinfo, a
/// percent-escape, a fragment, a query (except a Facebook <c>profile.php</c> numeric id), a
/// lookalike or subdomain host, another scheme or a non-profile path leaves the candidate
/// unavailable: its address is not shown, linked or fetched.
/// </remarks>
public static class SocialCandidateLinks
{
    /// <summary>The longest address accepted, as LG-014 bounds a website input.</summary>
    public const int MaxLength = 2048;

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

    /// <summary>
    /// <paramref name="url"/> as a new-tab link when it is a safe profile address of
    /// <paramref name="platform"/>; otherwise inert text saying the link is unavailable.
    /// </summary>
    public static SearchLink For(SocialPlatform platform, string? url)
    {
        if (Safe(platform, url) is { } address)
        {
            return new SearchLink(
                address,
                address,
                SocialDiscoveryMessages.CandidateAccessibleName(platform, address) + SearchMessages.OpensInNewTab);
        }

        return new SearchLink(
            SocialDiscoveryMessages.CandidateUnavailable,
            null,
            SocialDiscoveryMessages.CandidateUnavailable);
    }

    /// <summary>The address to link to, or <c>null</c> when <paramref name="url"/> is not a safe profile address of <paramref name="platform"/>.</summary>
    public static string? Safe(SocialPlatform platform, string? url)
    {
        if (string.IsNullOrEmpty(url) || url.Length > MaxLength)
        {
            return null;
        }

        // Taken exactly as given: no blank, control, non-ASCII, backslash, escape or fragment.
        if (url.Any(c => c <= ' ' || c >= '\u007F' || c is '\\' or '%' or '#'))
        {
            return null;
        }

        const string scheme = "https://";
        if (!url.StartsWith(scheme, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var rest = url[scheme.Length..];
        var question = rest.IndexOf('?');
        var query = question >= 0 ? rest[(question + 1)..] : null;
        if (question >= 0)
        {
            rest = rest[..question];
        }

        var slash = rest.IndexOf('/');
        if (slash <= 0)
        {
            return null;
        }

        // A bare host only: a port or userinfo is never an approved host.
        var host = rest[..slash].ToLowerInvariant();
        var path = rest[slash..];
        if (path.Length > 1 && path.EndsWith('/'))
        {
            path = path[..^1];
        }

        var segments = path[1..].Split('/');
        if (segments.Any(segment => segment.Length == 0))
        {
            return null;
        }

        var allowed = platform switch
        {
            SocialPlatform.Instagram => host is "instagram.com" or "www.instagram.com"
                && query is null
                && segments is [var name]
                && !InstagramReserved.Contains(name)
                && IsToken(name, "._"),

            SocialPlatform.Facebook => host is "facebook.com" or "www.facebook.com" or "m.facebook.com"
                && (segments is ["profile.php"]
                    ? query is not null && query.StartsWith("id=", StringComparison.Ordinal) && query.Length > 3 && query[3..].All(char.IsAsciiDigit)
                    : query is null && segments is [var page] && !FacebookReserved.Contains(page) && IsToken(page, ".")),

            SocialPlatform.LinkedIn => host is "linkedin.com" or "www.linkedin.com"
                && query is null
                && segments is ["company", var slug]
                && IsToken(slug, "-_."),

            SocialPlatform.YouTube => host is "youtube.com" or "www.youtube.com"
                && query is null
                && ((segments is [var handle] && handle.Length > 1 && handle[0] == '@' && IsToken(handle[1..], "-_."))
                    || (segments is [var route, var channel] && YouTubeNamedRoutes.Contains(route) && IsToken(channel, "-_."))),

            _ => false
        };

        return allowed ? url : null;
    }

    /// <summary>Whether <paramref name="segment"/> holds only ASCII letters, digits and <paramref name="extra"/>.</summary>
    private static bool IsToken(string segment, string extra) =>
        segment.Length > 0 && segment.All(c => char.IsAsciiLetterOrDigit(c) || extra.Contains(c));
}
