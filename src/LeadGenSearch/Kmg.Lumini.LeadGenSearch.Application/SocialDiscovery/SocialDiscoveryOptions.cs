using System.Net;
using Microsoft.Extensions.Configuration;

namespace Kmg.Lumini.LeadGenSearch.Application.SocialDiscovery;

/// <summary>
/// Whether and how far social discovery may inspect a business's homepage, from the
/// <c>SocialDiscovery</c> section (spec LG-014, rules 3, 5, 6 and 10). Off, with an empty
/// allowlist, unless configured; every budget defaults to the spec's bound, which is also its
/// ceiling.
/// </summary>
/// <remarks>
/// A configured value out of bounds, or an allowlist entry that is not an exact canonical HTTPS
/// origin, stops startup instead of silently disabling or loosening the network checks.
/// </remarks>
public sealed class SocialDiscoveryOptions
{
    public const string Section = "SocialDiscovery";

    public static readonly TimeSpan MaxTimeout = TimeSpan.FromSeconds(10);

    public const int MaxRobotsBytes = 64 * 1024;

    public const int MaxHomepageBytes = 512 * 1024;

    public const int MaxResponseHeaderBytes = 16 * 1024;

    public const int MaxInFlightPerOrganization = 1;

    public const int MaxStartsPerOrganizationPerMinute = 5;

    public const int MaxInFlightGlobally = 4;

    public const int MaxOrganizationKeys = 1024;

    /// <summary>
    /// Whether discovery may fetch at all. Effective only with Google Places enabled and a
    /// nonempty <see cref="AllowedOrigins"/>.
    /// </summary>
    public bool Enabled { get; set; }

    /// <summary>
    /// The exact canonical HTTPS origins, such as <c>https://example.com</c>, whose operators'
    /// permission for automated access is recorded. No wildcards and no implied subdomains; empty
    /// fetches nothing.
    /// </summary>
    public string[] AllowedOrigins { get; set; } = [];

    /// <summary>
    /// Deployment-internal networks in CIDR notation, refused in addition to - never instead of -
    /// every non-public address.
    /// </summary>
    public string[] InternalNetworks { get; set; } = [];

    /// <summary>The one deadline over admission, resolution, robots and homepage.</summary>
    public TimeSpan Timeout { get; set; } = MaxTimeout;

    /// <summary>The most bytes of <c>robots.txt</c> read.</summary>
    public int RobotsBytes { get; set; } = MaxRobotsBytes;

    /// <summary>The most bytes of the homepage read.</summary>
    public int HomepageBytes { get; set; } = MaxHomepageBytes;

    /// <summary>The most bytes of headers one response may carry.</summary>
    public int ResponseHeaderBytes { get; set; } = MaxResponseHeaderBytes;

    /// <summary>How many discoveries one organization may have under way on this instance.</summary>
    public int InFlightPerOrganization { get; set; } = MaxInFlightPerOrganization;

    /// <summary>How many discoveries one organization may start in one UTC minute on this instance.</summary>
    public int StartsPerOrganizationPerMinute { get; set; } = MaxStartsPerOrganizationPerMinute;

    /// <summary>How many discoveries may be under way on this instance, over all organizations.</summary>
    public int InFlightGlobally { get; set; } = MaxInFlightGlobally;

    /// <summary>How many organizations this instance's admission keeps state for.</summary>
    public int OrganizationKeys { get; set; } = MaxOrganizationKeys;

    /// <summary>
    /// Reads and validates the <c>SocialDiscovery</c> section, keeping the default of anything it
    /// leaves out.
    /// </summary>
    /// <exception cref="InvalidOperationException">A configured value is invalid.</exception>
    public static SocialDiscoveryOptions Read(IConfiguration configuration)
    {
        var options = new SocialDiscoveryOptions();
        configuration.GetSection(Section).Bind(options);
        options.Validate();
        return options;
    }

    /// <summary>Checks every bound, allowlist entry and internal network.</summary>
    /// <exception cref="InvalidOperationException">A value is invalid; the message names the setting, not its value.</exception>
    public void Validate()
    {
        var errors = new List<string>();

        if (Timeout <= TimeSpan.Zero || Timeout > MaxTimeout)
            errors.Add($"{Section}:{nameof(Timeout)} must be positive and at most {MaxTimeout}.");

        Bound(errors, nameof(RobotsBytes), RobotsBytes, MaxRobotsBytes);
        Bound(errors, nameof(HomepageBytes), HomepageBytes, MaxHomepageBytes);
        Bound(errors, nameof(ResponseHeaderBytes), ResponseHeaderBytes, MaxResponseHeaderBytes);
        Bound(errors, nameof(InFlightPerOrganization), InFlightPerOrganization, MaxInFlightPerOrganization);
        Bound(errors, nameof(StartsPerOrganizationPerMinute), StartsPerOrganizationPerMinute, MaxStartsPerOrganizationPerMinute);
        Bound(errors, nameof(InFlightGlobally), InFlightGlobally, MaxInFlightGlobally);
        Bound(errors, nameof(OrganizationKeys), OrganizationKeys, MaxOrganizationKeys);

        for (var i = 0; i < AllowedOrigins.Length; i++)
        {
            if (!IsCanonicalHttpsOrigin(AllowedOrigins[i]))
                errors.Add($"{Section}:{nameof(AllowedOrigins)}:{i} must be an exact canonical HTTPS origin such as https://example.com.");
        }

        for (var i = 0; i < InternalNetworks.Length; i++)
        {
            if (!IsNetwork(InternalNetworks[i]))
                errors.Add($"{Section}:{nameof(InternalNetworks)}:{i} must be a network in CIDR notation.");
        }

        if (errors.Count > 0)
            throw new InvalidOperationException(string.Join(" ", errors));
    }

    private static void Bound(List<string> errors, string name, int value, int max)
    {
        if (value <= 0 || value > max)
            errors.Add($"{Section}:{name} must be positive and at most {max}.");
    }

    /// <summary>Whether <paramref name="cidr"/> is an address and prefix length with no host bits set.</summary>
    private static bool IsNetwork(string? cidr)
    {
        var slash = cidr?.IndexOf('/') ?? -1;
        return slash > 0
            && IPNetwork.TryParse(cidr, out var network)
            && IPAddress.TryParse(cidr.AsSpan(0, slash), out var address)
            && address.Equals(network.BaseAddress);
    }

    /// <summary>
    /// Whether <paramref name="origin"/> is written exactly as <c>https://</c> and a lowercase
    /// ASCII (IDN) DNS host: no port, path, query, fragment, userinfo, final dot, wildcard or IP
    /// literal.
    /// </summary>
    private static bool IsCanonicalHttpsOrigin(string? origin)
    {
        if (string.IsNullOrEmpty(origin)
            || origin.Contains('*')
            || !Uri.TryCreate(origin, UriKind.Absolute, out var uri)
            || uri.Scheme != Uri.UriSchemeHttps
            || uri.HostNameType != UriHostNameType.Dns
            || uri.IdnHost.EndsWith('.'))
        {
            return false;
        }

        return string.Equals(origin, $"https://{uri.IdnHost}", StringComparison.Ordinal);
    }
}
