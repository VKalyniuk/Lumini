using System.Net;
using Kmg.Lumini.LeadGenSearch.Infrastructure.SocialDiscovery.Parsing;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.UnitTests.SocialDiscovery.Parsing;

public sealed class ConservativeRobotsPolicyTests
{
    [Theory]
    // An explicit absence imposes no restriction.
    [InlineData(404, null, nameof(RobotsVerdict.Allowed))]
    [InlineData(410, null, nameof(RobotsVerdict.Allowed))]
    // A refusal to show the policy denies.
    [InlineData(401, null, nameof(RobotsVerdict.Denied))]
    [InlineData(403, null, nameof(RobotsVerdict.Denied))]
    // Any other answer is no policy at all.
    [InlineData(500, null, nameof(RobotsVerdict.Failed))]
    [InlineData(301, null, nameof(RobotsVerdict.Failed))]
    [InlineData(200, null, nameof(RobotsVerdict.Failed))]
    // Blank, comment-only and other crawlers' policies impose nothing on this one.
    [InlineData(200, "", nameof(RobotsVerdict.Allowed))]
    [InlineData(200, "\xFEFF# nothing here\r\n\r\n", nameof(RobotsVerdict.Allowed))]
    [InlineData(200, "User-agent: Googlebot\nDisallow: /", nameof(RobotsVerdict.Allowed))]
    [InlineData(200, "User-agent: *\nDisallow:", nameof(RobotsVerdict.Allowed))]
    [InlineData(200, "User-agent: *\nAllow: /\n", nameof(RobotsVerdict.Allowed))]
    [InlineData(200, "User-agent: Googlebot\nUser-agent: *\nDisallow:  # empty permits\n", nameof(RobotsVerdict.Allowed))]
    // Any nonempty Disallow in the chosen group denies, whatever Allow says.
    [InlineData(200, "User-agent: *\nDisallow: /private", nameof(RobotsVerdict.Denied))]
    [InlineData(200, "User-agent: *\nAllow: /\nDisallow: /admin", nameof(RobotsVerdict.Denied))]
    [InlineData(200, "user-agent: luminileadgen\ndisallow: /", nameof(RobotsVerdict.Denied))]
    // This crawler's own group wins over the * group, in both directions.
    [InlineData(200, "User-agent: *\nDisallow: /\n\nUser-agent: LuminiLeadGen\nDisallow:", nameof(RobotsVerdict.Allowed))]
    [InlineData(200, "User-agent: *\nDisallow:\n\nUser-agent: LuminiLeadGen\nDisallow: /x", nameof(RobotsVerdict.Denied))]
    // Unsupported directives, malformed groups and ambiguous duplicates refuse.
    [InlineData(200, "User-agent: *\nDisallow:\nSitemap: https://example.com/sitemap.xml", nameof(RobotsVerdict.Unsupported))]
    [InlineData(200, "User-agent: *\nCrawl-delay: 10", nameof(RobotsVerdict.Unsupported))]
    [InlineData(200, "Disallow: /\nUser-agent: *", nameof(RobotsVerdict.Unsupported))]
    [InlineData(200, "User-agent *\nDisallow:", nameof(RobotsVerdict.Unsupported))]
    [InlineData(200, "User-agent:\nDisallow:", nameof(RobotsVerdict.Unsupported))]
    [InlineData(200, "User-agent: LuminiLeadGen/1.0\nDisallow:", nameof(RobotsVerdict.Unsupported))]
    [InlineData(200, "User-agent: *\nDisallow:\n\nUser-agent: *\nDisallow: /", nameof(RobotsVerdict.Unsupported))]
    [InlineData(200, "User-agent: LuminiLeadGen\nDisallow:\n\nUser-agent: luminileadgen\nDisallow:", nameof(RobotsVerdict.Unsupported))]
    public void ConservativeRobotsPolicy_ExplicitAbsentDeniedOrUnsupportedPolicy_ControlsHomepageFetch(
        int status, string? body, string expected)
    {
        ConservativeRobotsPolicy.Decide((HttpStatusCode)status, body).ToString().ShouldBe(expected);
    }
}
