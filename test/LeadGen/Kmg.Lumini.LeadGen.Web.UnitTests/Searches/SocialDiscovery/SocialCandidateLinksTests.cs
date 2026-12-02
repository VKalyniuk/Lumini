using Kmg.Lumini.LeadGen.Web.Searches;
using Kmg.Lumini.LeadGen.Web.Searches.SocialDiscovery;
using Kmg.Lumini.LeadGenSearch.Sdk.SocialDiscovery;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Searches.SocialDiscovery;

public class SocialCandidateLinksTests
{
    [Fact]
    public void SocialCandidateLinks_UnexpectedHostUnsafeSchemeOrPath_DoesNotCreateClickableLink()
    {
        // LG-014's canonical shapes on approved hosts become new-tab links, as given.
        var safe = new (SocialPlatform Platform, string Url)[]
        {
            (SocialPlatform.Instagram, "https://instagram.com/bakery.lviv"),
            (SocialPlatform.Facebook, "https://facebook.com/bakery.lviv"),
            (SocialPlatform.Facebook, "https://facebook.com/profile.php?id=100012345"),
            (SocialPlatform.LinkedIn, "https://linkedin.com/company/bakery-lviv"),
            (SocialPlatform.YouTube, "https://youtube.com/@bakery_lviv"),
            (SocialPlatform.YouTube, "https://youtube.com/channel/UC123abc")
        };

        foreach (var (platform, url) in safe)
        {
            var link = SocialCandidateLinks.For(platform, url);
            link.Href.ShouldBe(url);
            link.Text.ShouldBe(url);
            link.IsExternal.ShouldBeTrue();
            link.AccessibleName.ShouldContain(SocialDiscoveryMessages.PlatformName(platform));
            link.AccessibleName.ShouldContain(SearchMessages.OpensInNewTab);
        }

        SearchLink.Target.ShouldBe("_blank");
        SearchLink.Rel.ShouldBe("noopener noreferrer");

        var unsafeLinks = new (SocialPlatform Platform, string? Url)[]
        {
            (SocialPlatform.Instagram, null),
            (SocialPlatform.Instagram, ""),
            (SocialPlatform.Instagram, "http://instagram.com/bakery"),
            (SocialPlatform.Instagram, "javascript:alert(1)"),
            (SocialPlatform.Instagram, "data:text/html,<script>alert(1)</script>"),
            (SocialPlatform.Instagram, "//instagram.com/bakery"),
            (SocialPlatform.Instagram, "/bakery"),
            (SocialPlatform.Instagram, "https://instagram.com.evil.example/bakery"),
            (SocialPlatform.Instagram, "https://evil.instagram.com/bakery"),
            (SocialPlatform.Instagram, "https://instagram.com:8443/bakery"),
            (SocialPlatform.Instagram, "https://user@instagram.com/bakery"),
            (SocialPlatform.Instagram, "https://instagram.com/bakery?utm=1"),
            (SocialPlatform.Instagram, "https://instagram.com/bakery#top"),
            (SocialPlatform.Instagram, "https://instagram.com/bak%65ry"),
            (SocialPlatform.Instagram, "https://instagram.com/p/abc"),
            (SocialPlatform.Instagram, "https://instagram.com/explore"),
            (SocialPlatform.Instagram, "https://instagram.com/bakery/reels"),
            (SocialPlatform.Instagram, " https://instagram.com/bakery"),
            (SocialPlatform.Instagram, "https://instagram.com/bakеry"),
            (SocialPlatform.Instagram, "https://instagram.com"),

            // A link of another platform is not this platform's candidate.
            (SocialPlatform.Facebook, "https://instagram.com/bakery"),
            (SocialPlatform.Facebook, "https://facebook.com/sharer.php"),
            (SocialPlatform.Facebook, "https://facebook.com/profile.php?id=12a"),
            (SocialPlatform.Facebook, "https://facebook.com/profile.php?id=1&next=https://evil.example"),
            (SocialPlatform.Facebook, "https://l.facebook.com/l.php?u=https://evil.example"),
            (SocialPlatform.LinkedIn, "https://linkedin.com/in/someone"),
            (SocialPlatform.LinkedIn, "https://lnkd.in/abc"),
            (SocialPlatform.YouTube, "https://youtube.com/watch?v=abc"),
            (SocialPlatform.YouTube, "https://youtu.be/abc"),
            (SocialPlatform.YouTube, "https://youtube.com/@"),
            ((SocialPlatform)9, "https://instagram.com/bakery"),
            (SocialPlatform.Instagram, "https://instagram.com/" + new string('a', SocialCandidateLinks.MaxLength))
        };

        foreach (var (platform, url) in unsafeLinks)
        {
            SocialCandidateLinks.Safe(platform, url).ShouldBeNull(url);

            var link = SocialCandidateLinks.For(platform, url);
            link.Href.ShouldBeNull(url);
            link.IsExternal.ShouldBeFalse();

            // Unavailable, and the address itself is not shown either.
            link.Text.ShouldBe(SocialDiscoveryMessages.CandidateUnavailable);
            link.AccessibleName.ShouldBe(SocialDiscoveryMessages.CandidateUnavailable);
        }
    }
}
