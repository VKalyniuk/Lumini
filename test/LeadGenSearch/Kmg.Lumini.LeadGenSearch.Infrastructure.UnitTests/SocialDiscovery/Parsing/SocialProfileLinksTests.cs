using Kmg.Lumini.LeadGenSearch.Infrastructure.SocialDiscovery.Parsing;
using Kmg.Lumini.LeadGenSearch.Sdk.SocialDiscovery;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.UnitTests.SocialDiscovery.Parsing;

public sealed class SocialProfileLinksTests
{
    [Theory]
    // Supported profiles: HTTPS, the non-www host, case-kept path, no trailing slash, query or fragment.
    [InlineData("https://instagram.com/acme", SocialPlatform.Instagram, "https://instagram.com/acme")]
    [InlineData("http://WWW.Instagram.com/Acme.Shop_1/?igsh=abc#top", SocialPlatform.Instagram, "https://instagram.com/Acme.Shop_1")]
    [InlineData("https://www.facebook.com/AcmeBakery/", SocialPlatform.Facebook, "https://facebook.com/AcmeBakery")]
    [InlineData("https://m.facebook.com/acme.bakery?ref=page", SocialPlatform.Facebook, "https://facebook.com/acme.bakery")]
    [InlineData("https://facebook.com/profile.php?id=100012345&ref=bookmarks", SocialPlatform.Facebook, "https://facebook.com/profile.php?id=100012345")]
    [InlineData("https://www.linkedin.com/company/acme-inc/?trk=footer", SocialPlatform.LinkedIn, "https://linkedin.com/company/acme-inc")]
    [InlineData("https://www.youtube.com/@AcmeTV?si=x", SocialPlatform.YouTube, "https://youtube.com/@AcmeTV")]
    [InlineData("https://youtube.com/channel/UC1234567890abcdef", SocialPlatform.YouTube, "https://youtube.com/channel/UC1234567890abcdef")]
    [InlineData("https://youtube.com/c/AcmeTV/", SocialPlatform.YouTube, "https://youtube.com/c/AcmeTV")]
    [InlineData("https://youtube.com/user/acmetv", SocialPlatform.YouTube, "https://youtube.com/user/acmetv")]
    // Lookalike, subdomain, redirector and shortener hosts.
    [InlineData("https://instagram.com.evil.example/acme", null, null)]
    [InlineData("https://evilinstagram.com/acme", null, null)]
    [InlineData("https://business.instagram.com/acme", null, null)]
    [InlineData("https://l.facebook.com/l.php?u=https%3A%2F%2Fevil.example", null, null)]
    [InlineData("https://fb.me/acme", null, null)]
    [InlineData("https://youtu.be/abc123", null, null)]
    [InlineData("https://lnkd.in/acme", null, null)]
    [InlineData("https://instagram.com@evil.example/acme", null, null)]
    [InlineData("https://user@instagram.com/acme", null, null)]
    [InlineData("https://instagram.com:443/acme", null, null)]
    [InlineData("https://instagram.com./acme", null, null)]
    // Other schemes and malformed links.
    [InlineData("ftp://instagram.com/acme", null, null)]
    [InlineData("instagram.com/acme", null, null)]
    [InlineData("https://instagram.com", null, null)]
    [InlineData("https://instagram.com/", null, null)]
    [InlineData("https://instagram.com//acme", null, null)]
    [InlineData("https://instagram.com/acme//", null, null)]
    [InlineData("https://instagram.com/ac%2Fme", null, null)]
    [InlineData("https://instagram.com/ac\\me", null, null)]
    [InlineData("https://instagram.com/ac me", null, null)]
    [InlineData("https://instagram.com/ac\tme", null, null)]
    [InlineData("https://xn--instagram-abc.com/acme", null, null)]
    [InlineData("", null, null)]
    [InlineData(null, null, null)]
    // Non-profile paths.
    [InlineData("https://instagram.com/p/C0abc", null, null)]
    [InlineData("https://instagram.com/explore", null, null)]
    [InlineData("https://instagram.com/Reels", null, null)]
    [InlineData("https://facebook.com/sharer.php?u=https://example.com", null, null)]
    [InlineData("https://facebook.com/sharer/sharer.php", null, null)]
    [InlineData("https://facebook.com/groups/acme", null, null)]
    [InlineData("https://facebook.com/l.php", null, null)]
    [InlineData("https://facebook.com/watch", null, null)]
    [InlineData("https://facebook.com/story.php", null, null)]
    [InlineData("https://facebook.com/profile.php", null, null)]
    [InlineData("https://facebook.com/profile.php?id=acme", null, null)]
    [InlineData("https://facebook.com/profile.php?id=1&id=2", null, null)]
    [InlineData("https://linkedin.com/in/jane-doe", null, null)]
    [InlineData("https://linkedin.com/company", null, null)]
    [InlineData("https://linkedin.com/company/acme/jobs", null, null)]
    [InlineData("https://youtube.com/watch?v=abc123", null, null)]
    [InlineData("https://youtube.com/shorts/abc123", null, null)]
    [InlineData("https://youtube.com/redirect?q=https://evil.example", null, null)]
    [InlineData("https://youtube.com/@", null, null)]
    [InlineData("https://m.youtube.com/@acme", null, null)]
    public void SocialProfileLinks_HostPathQueriesAndLookalikes_NormalizesOnlySupportedPublicCandidates(
        string? url, SocialPlatform? expectedPlatform, string? expectedCanonical)
    {
        var supported = SocialProfileLinks.TryNormalize(url, out var platform, out var canonical);

        supported.ShouldBe(expectedCanonical is not null);
        canonical.ShouldBe(expectedCanonical ?? string.Empty);
        if (supported)
            platform.ShouldBe(expectedPlatform!.Value);
    }
}
