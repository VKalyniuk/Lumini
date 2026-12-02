using Kmg.Lumini.LeadGenSearch.Application.SocialDiscovery;
using Kmg.Lumini.LeadGenSearch.Sdk.SocialDiscovery;

namespace Kmg.Lumini.LeadGenSearch.PilotHost;

/// <summary>
/// The pilot host's <see cref="IWebsiteSocialDiscovery"/>: a fixed observation per synthetic
/// origin, never a DNS lookup, connection, <c>robots.txt</c> or homepage fetch (spec LG-020,
/// Contracts).
/// </summary>
/// <remarks>
/// <para>
/// Only <see cref="AllowedOrigins"/> are allowlisted, and only inside this host's synthetic-enabled
/// scenario; the production handler still refuses every other origin, a missing website and a
/// disabled feature before this port is called, and still applies its admission. An origin that
/// reaches this port without a script throws <see cref="ScriptedFixtureException"/>.
/// </para>
/// <para>
/// A found candidate is a synthetic link the handler reports as unverified; it asserts no official
/// profile. A fixture observation is no evidence of the real inspection's robots, parser, DNS, TLS
/// or egress behavior.
/// </para>
/// </remarks>
internal sealed class ScriptedWebsiteSocialDiscovery(TimeProvider clock) : IWebsiteSocialDiscovery
{
    /// <summary>The domain under which every synthetic website lives; <c>.invalid</c> never resolves.</summary>
    public const string FixtureDomain = "pilot-fixture.invalid";

    /// <summary>A completed inspection that found candidates on two platforms.</summary>
    public const string FoundOrigin = "https://found." + FixtureDomain;

    /// <summary>A completed inspection that found no candidate.</summary>
    public const string NotFoundOrigin = "https://not-found." + FixtureDomain;

    /// <summary>An inspection whose homepage fetch failed.</summary>
    public const string HomepageFailureOrigin = "https://homepage-failure." + FixtureDomain;

    /// <summary>A website outside the allowlist: the handler answers it as not checked, never calling this port.</summary>
    public const string UnlistedOrigin = "https://unlisted." + FixtureDomain;

    /// <summary>The origins the synthetic-enabled scenario allowlists, exactly.</summary>
    public static readonly IReadOnlyList<string> AllowedOrigins = [FoundOrigin, NotFoundOrigin, HomepageFailureOrigin];

    public Task<SocialDiscoveryResult> DiscoverAsync(SocialDiscoveryInput input, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var origin = OriginOf(input.WebsiteUrl);
        var homepage = origin + "/";

        var result = origin switch
        {
            // The retention script's website: its path is a sentinel, and so is its one candidate
            // (spec LG-036, R1).
            FoundOrigin when RetentionWebsiteToken(input.WebsiteUrl) is { } token => SocialDiscoveryResult.Completed(
                homepage,
                clock.GetUtcNow(),
                [
                    Found(SocialPlatform.Instagram, $"https://www.instagram.com/{RetentionSentinels.SocialFor(token)}"),
                    NotFound(SocialPlatform.Facebook),
                    NotFound(SocialPlatform.LinkedIn),
                    NotFound(SocialPlatform.YouTube),
                ]),
            FoundOrigin => SocialDiscoveryResult.Completed(
                homepage,
                clock.GetUtcNow(),
                [
                    Found(SocialPlatform.Instagram, "https://www.instagram.com/pilot.fixture.found"),
                    Found(SocialPlatform.Facebook, "https://www.facebook.com/pilot.fixture.found"),
                    NotFound(SocialPlatform.LinkedIn),
                    NotFound(SocialPlatform.YouTube),
                ]),
            NotFoundOrigin => SocialDiscoveryResult.Completed(
                homepage,
                clock.GetUtcNow(),
                [
                    NotFound(SocialPlatform.Instagram),
                    NotFound(SocialPlatform.Facebook),
                    NotFound(SocialPlatform.LinkedIn),
                    NotFound(SocialPlatform.YouTube),
                ]),
            HomepageFailureOrigin => SocialDiscoveryResult.Failed(SocialDiscoveryReason.FetchFailed, homepage),
            _ => throw new ScriptedFixtureException(
                "No pilot discovery script covers this website; the run must not inspect a real website."),
        };

        return Task.FromResult(result);
    }

    /// <summary>The lowercase <c>https://host</c> origin of <paramref name="websiteUrl"/>, or <c>null</c>.</summary>
    private static string? OriginOf(string websiteUrl) =>
        Uri.TryCreate(websiteUrl, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps
            ? "https://" + uri.IdnHost.TrimEnd('.').ToLowerInvariant()
            : null;

    /// <summary>The retention website token that is the whole path of <paramref name="websiteUrl"/>, or <c>null</c>.</summary>
    private static string? RetentionWebsiteToken(string websiteUrl) =>
        Uri.TryCreate(websiteUrl, UriKind.Absolute, out var uri)
        && uri.AbsolutePath.Trim('/') is var path
        && RetentionSentinels.IsWebsiteToken(path)
            ? path
            : null;

    private static SocialPlatformCheck Found(SocialPlatform platform, string candidate) =>
        new(platform, SocialCheckStatus.Found, [candidate], Truncated: false);

    private static SocialPlatformCheck NotFound(SocialPlatform platform) =>
        new(platform, SocialCheckStatus.NotFound, [], Truncated: false);
}
