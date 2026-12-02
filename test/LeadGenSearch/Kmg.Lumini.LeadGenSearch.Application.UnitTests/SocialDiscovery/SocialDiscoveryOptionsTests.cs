using Kmg.Lumini.LeadGenSearch.Application.SocialDiscovery;
using Microsoft.Extensions.Configuration;

namespace Kmg.Lumini.LeadGenSearch.Application.UnitTests.SocialDiscovery;

public class SocialDiscoveryOptionsTests
{
    private static SocialDiscoveryOptions Read(params (string Key, string Value)[] settings) =>
        SocialDiscoveryOptions.Read(new ConfigurationBuilder()
            .AddInMemoryCollection(settings.Select(s => KeyValuePair.Create<string, string?>($"SocialDiscovery:{s.Key}", s.Value)))
            .Build());

    [Theory]
    [InlineData("Timeout", "00:00:00")]
    [InlineData("Timeout", "-00:00:01")]
    [InlineData("Timeout", "00:00:11")]
    [InlineData("RobotsBytes", "0")]
    [InlineData("RobotsBytes", "65537")]
    [InlineData("HomepageBytes", "-1")]
    [InlineData("HomepageBytes", "524289")]
    [InlineData("ResponseHeaderBytes", "16385")]
    [InlineData("InFlightPerOrganization", "2")]
    [InlineData("StartsPerOrganizationPerMinute", "0")]
    [InlineData("InFlightGlobally", "5")]
    [InlineData("OrganizationKeys", "1025")]
    [InlineData("AllowedOrigins:0", "http://example.com")]
    [InlineData("AllowedOrigins:0", "https://example.com/")]
    [InlineData("AllowedOrigins:0", "https://example.com/about")]
    [InlineData("AllowedOrigins:0", "https://example.com?x=1")]
    [InlineData("AllowedOrigins:0", "https://example.com:443")]
    [InlineData("AllowedOrigins:0", "https://example.com:8443")]
    [InlineData("AllowedOrigins:0", "https://Example.com")]
    [InlineData("AllowedOrigins:0", "https://example.com.")]
    [InlineData("AllowedOrigins:0", "https://*.example.com")]
    [InlineData("AllowedOrigins:0", "https://user@example.com")]
    [InlineData("AllowedOrigins:0", "https://203.0.113.7")]
    [InlineData("AllowedOrigins:0", "https://[2001:db8::1]")]
    [InlineData("AllowedOrigins:0", "https://bücher.example")]
    [InlineData("AllowedOrigins:0", " https://example.com")]
    [InlineData("AllowedOrigins:0", "example.com")]
    [InlineData("InternalNetworks:0", "10.0.0.0")]
    [InlineData("InternalNetworks:0", "10.0.0.1/8")]
    [InlineData("InternalNetworks:0", "not-a-network")]
    public void SocialDiscoveryOptions_InvalidBoundsOrAllowlist_RejectsConfiguration(string key, string value)
    {
        var error = Should.Throw<InvalidOperationException>(() => Read((key, value)));

        error.Message.ShouldContain($"SocialDiscovery:{key.Split(':')[0]}");
    }

    [Fact]
    public void SocialDiscoveryOptions_MissingSettings_UsesDisabledBoundedDefaults()
    {
        var options = Read();

        options.Enabled.ShouldBeFalse();
        options.AllowedOrigins.ShouldBeEmpty();
        options.InternalNetworks.ShouldBeEmpty();
        options.Timeout.ShouldBe(TimeSpan.FromSeconds(10));
        options.RobotsBytes.ShouldBe(64 * 1024);
        options.HomepageBytes.ShouldBe(512 * 1024);
        options.ResponseHeaderBytes.ShouldBe(16 * 1024);
        options.InFlightPerOrganization.ShouldBe(1);
        options.StartsPerOrganizationPerMinute.ShouldBe(5);
        options.InFlightGlobally.ShouldBe(4);
        options.OrganizationKeys.ShouldBe(1024);

        // Valid settings, including a punycode host and internal networks, keep their values.
        var configured = Read(
            ("Enabled", "true"),
            ("AllowedOrigins:0", "https://example.com"),
            ("AllowedOrigins:1", "https://xn--bcher-kva.example"),
            ("InternalNetworks:0", "10.0.0.0/8"),
            ("InternalNetworks:1", "fd00::/8"),
            ("Timeout", "00:00:05"),
            ("HomepageBytes", "1024"));

        configured.Enabled.ShouldBeTrue();
        configured.AllowedOrigins.ShouldBe(["https://example.com", "https://xn--bcher-kva.example"]);
        configured.InternalNetworks.ShouldBe(["10.0.0.0/8", "fd00::/8"]);
        configured.Timeout.ShouldBe(TimeSpan.FromSeconds(5));
        configured.HomepageBytes.ShouldBe(1024);
        configured.RobotsBytes.ShouldBe(64 * 1024);
    }
}
