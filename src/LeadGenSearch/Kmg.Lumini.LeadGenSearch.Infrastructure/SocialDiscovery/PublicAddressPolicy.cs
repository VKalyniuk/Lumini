using System.Net;
using System.Net.Sockets;
using Kmg.Lumini.LeadGenSearch.Application.SocialDiscovery;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.SocialDiscovery;

/// <summary>
/// Which resolved addresses a website connection may reach (spec LG-014, rule 5): only globally
/// routable unicast addresses outside the deployment's internal networks.
/// </summary>
/// <remarks>
/// IPv4 is refused in every special-purpose block that is not global; IPv6 must be global unicast
/// (<c>2000::/3</c>) outside the documentation, 6to4 and protocol blocks, which also refuses
/// loopback, unspecified, unique-local, link-local, multicast and NAT64 addresses. An
/// IPv4-mapped IPv6 address is judged as its IPv4 address. The configured internal networks
/// supplement these exclusions, never replace them. One disallowed address refuses the whole
/// resolution.
/// </remarks>
internal sealed class PublicAddressPolicy
{
    private static readonly IPNetwork[] NonGlobalV4 =
    [
        IPNetwork.Parse("0.0.0.0/8"),
        IPNetwork.Parse("10.0.0.0/8"),
        IPNetwork.Parse("100.64.0.0/10"),
        IPNetwork.Parse("127.0.0.0/8"),
        IPNetwork.Parse("169.254.0.0/16"),
        IPNetwork.Parse("172.16.0.0/12"),
        IPNetwork.Parse("192.0.0.0/24"),
        IPNetwork.Parse("192.0.2.0/24"),
        IPNetwork.Parse("192.88.99.0/24"),
        IPNetwork.Parse("192.168.0.0/16"),
        IPNetwork.Parse("198.18.0.0/15"),
        IPNetwork.Parse("198.51.100.0/24"),
        IPNetwork.Parse("203.0.113.0/24"),
        IPNetwork.Parse("224.0.0.0/4"),
        IPNetwork.Parse("240.0.0.0/4"),
    ];

    private static readonly IPNetwork GlobalUnicastV6 = IPNetwork.Parse("2000::/3");

    private static readonly IPNetwork[] NonGlobalV6 =
    [
        IPNetwork.Parse("2001::/23"),
        IPNetwork.Parse("2001:db8::/32"),
        IPNetwork.Parse("2002::/16"),
        IPNetwork.Parse("3fff::/20"),
    ];

    private readonly IPNetwork[] _internalNetworks;

    /// <summary>A policy with the mandatory exclusions and <paramref name="options"/>' internal networks.</summary>
    public PublicAddressPolicy(SocialDiscoveryOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _internalNetworks = [.. options.InternalNetworks.Select(network => IPNetwork.Parse(network))];
    }

    /// <summary>Whether a connection may reach <paramref name="address"/>.</summary>
    public bool IsAllowed(IPAddress address)
    {
        ArgumentNullException.ThrowIfNull(address);

        if (address.IsIPv4MappedToIPv6)
            address = address.MapToIPv4();

        if (_internalNetworks.Any(network => network.Contains(address)))
            return false;

        return address.AddressFamily switch
        {
            AddressFamily.InterNetwork => !NonGlobalV4.Any(network => network.Contains(address)),
            AddressFamily.InterNetworkV6 => address.ScopeId == 0
                && GlobalUnicastV6.Contains(address)
                && !NonGlobalV6.Any(network => network.Contains(address)),
            _ => false,
        };
    }

    /// <summary>
    /// The addresses of one resolution, all of them allowed; a connection is made only to one of
    /// these.
    /// </summary>
    /// <exception cref="WebsiteAddressRefusedException">
    /// The resolution is empty or any of its addresses is disallowed.
    /// </exception>
    public IReadOnlyList<IPAddress> Validate(IReadOnlyList<IPAddress> resolution)
    {
        ArgumentNullException.ThrowIfNull(resolution);

        if (resolution.Count == 0 || !resolution.All(IsAllowed))
            throw new WebsiteAddressRefusedException();

        return [.. resolution.Select(address => address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address)];
    }
}
