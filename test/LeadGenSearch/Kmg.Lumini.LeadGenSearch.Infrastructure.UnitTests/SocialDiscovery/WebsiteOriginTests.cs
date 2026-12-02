using Kmg.Lumini.LeadGenSearch.Infrastructure.SocialDiscovery;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.UnitTests.SocialDiscovery;

// Spec LG-014, rules 3 and 4: the submitted URL is reduced to its exact canonical HTTPS origin,
// compared with the allowlist exactly, and refused before any network work when unsafe.
public sealed class WebsiteOriginTests
{
    [Fact]
    public void WebsiteOrigin_UnicodeAliasesOrUnsafeInput_UsesExactCanonicalHttpsAllowlist()
    {
        string[] allowlist = ["https://example.com", "https://xn--bcher-kva.example"];

        // Case, a final dot, the default port and the path, query and fragment all fall away.
        foreach (var url in new[]
        {
            "https://example.com",
            "  https://EXAMPLE.com/about?utm=1#team  ",
            "HTTPS://example.com./",
            "https://example.com:443/contact",
        })
        {
            var origin = WebsiteOrigin.Parse(url);
            origin.Origin.ShouldBe("https://example.com", url);
            origin.Homepage.ToString().ShouldBe("https://example.com/", url);
            origin.Robots.ToString().ShouldBe("https://example.com/robots.txt", url);
            origin.IsAllowedBy(allowlist).ShouldBeTrue(url);
        }

        // A Unicode host is compared in its IDN form.
        var unicode = WebsiteOrigin.Parse("https://Bücher.example/shop");
        unicode.Host.ShouldBe("xn--bcher-kva.example");
        unicode.IsAllowedBy(allowlist).ShouldBeTrue();

        // No implied subdomain, parent or lookalike is allowed.
        foreach (var url in new[] { "https://www.example.com", "https://shop.example.com", "https://example.com.evil.test", "https://example.co" })
            WebsiteOrigin.Parse(url).IsAllowedBy(allowlist).ShouldBeFalse(url);
        WebsiteOrigin.Parse("https://example.com").IsAllowedBy([]).ShouldBeFalse();

        foreach (var url in new[]
        {
            "",
            "example.com",
            "http://example.com",
            "ftp://example.com",
            "https://user:secret@example.com",
            "https://@example.com",
            "https://example.com:8443",
            "https://example.com:80",
            "https://93.184.215.14",
            "https://[2606:2800:21f:cb07:6820:80da:af6b:8b2c]",
            "https://0x7f.1",
            "https://127.1",
            "https://example.com..",
            "https://exa%6Dple.com",
            "https://example.com\\@evil.test",
            "https://exa mple.com",
            "https://-example.com",
            "https://exa_mple.com",
            "https://xn--zz.example",
            "https://localhost.123",
        })
        {
            var refused = Should.Throw<ArgumentException>(() => WebsiteOrigin.Parse(url), url);
            refused.Message.ShouldStartWith(WebsiteOrigin.InvalidUrlMessage);
        }
    }
}
