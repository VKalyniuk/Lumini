using System.Net;
using Kmg.Lumini.LeadGenSearch.Application.SocialDiscovery;
using Kmg.Lumini.LeadGenSearch.Infrastructure.SocialDiscovery;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.UnitTests.SocialDiscovery;

// Spec LG-014, rule 5: only global unicast addresses outside the deployment's internal networks,
// judged after IPv4 mapping; one disallowed address refuses the whole resolution.
public sealed class PublicAddressPolicyTests
{
    private static readonly IPAddress PublicV4 = IPAddress.Parse("93.184.215.14");

    private static readonly IPAddress PublicV6 = IPAddress.Parse("2606:2800:21f:cb07:6820:80da:af6b:8b2c");

    [Fact]
    public void PublicAddressPolicy_NonGlobalMappedOrInternalAddress_RejectsWholeResolution()
    {
        var policy = new PublicAddressPolicy(new SocialDiscoveryOptions { InternalNetworks = ["8.8.8.0/24"] });

        policy.IsAllowed(PublicV4).ShouldBeTrue();
        policy.IsAllowed(PublicV6).ShouldBeTrue();

        foreach (var text in new[]
        {
            "0.0.0.0", "10.1.2.3", "100.64.0.1", "127.0.0.1", "169.254.169.254", "172.16.0.1",
            "192.0.0.8", "192.0.2.1", "192.168.1.1", "198.18.0.1", "198.51.100.7", "203.0.113.9",
            "224.0.0.1", "240.0.0.1", "255.255.255.255",
            "::", "::1", "fc00::1", "fd12:3456::1", "fe80::1", "fec0::1", "ff02::1", "100::1",
            "64:ff9b::a00:1", "2001:db8::1", "2002:a00:1::1", "2001:0:4136:e378::1", "3fff::1",
            "::ffff:127.0.0.1", "::ffff:10.0.0.1", "::ffff:169.254.169.254", "::127.0.0.1",
            "8.8.8.8", "::ffff:8.8.8.8",
        })
        {
            policy.IsAllowed(IPAddress.Parse(text)).ShouldBeFalse(text);
        }

        // A mapped public address is allowed and pinned as its IPv4 address.
        policy.Validate([IPAddress.Parse("::ffff:93.184.215.14"), PublicV6])
            .ShouldBe([PublicV4, PublicV6]);

        // One disallowed answer, or none, refuses the whole resolution.
        Should.Throw<WebsiteAddressRefusedException>(() => policy.Validate([PublicV4, IPAddress.Parse("10.0.0.1")]));
        Should.Throw<WebsiteAddressRefusedException>(() => policy.Validate([IPAddress.Parse("::ffff:192.168.0.1"), PublicV6]));
        Should.Throw<WebsiteAddressRefusedException>(() => policy.Validate([PublicV4, IPAddress.Parse("8.8.8.1")]));
        Should.Throw<WebsiteAddressRefusedException>(() => policy.Validate([]));

        // Internal networks supplement, never replace, the mandatory exclusions.
        var bare = new PublicAddressPolicy(new SocialDiscoveryOptions());
        bare.IsAllowed(IPAddress.Parse("8.8.8.8")).ShouldBeTrue();
        bare.IsAllowed(IPAddress.Parse("10.0.0.1")).ShouldBeFalse();
    }
}
