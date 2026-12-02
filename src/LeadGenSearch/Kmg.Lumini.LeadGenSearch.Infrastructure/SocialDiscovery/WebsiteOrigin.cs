using System.Globalization;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.SocialDiscovery;

/// <summary>
/// The exact canonical HTTPS origin of a submitted website URL (spec LG-014, rules 3 and 4): the
/// IDN (ASCII) form of its DNS host, lowercase and without a final dot, on the default port.
/// </summary>
/// <remarks>
/// The submitted path, query and fragment are discarded; only the root and <c>robots.txt</c> of
/// the origin are ever fetched. An origin is allowed only when it equals an allowlist entry
/// exactly - no wildcards and no implied subdomains.
/// </remarks>
internal sealed class WebsiteOrigin
{
    /// <summary>The fixed message of every refused URL; it never echoes the input.</summary>
    public const string InvalidUrlMessage =
        "The website URL must be an HTTPS URL of a DNS host on the default port, without credentials.";

    private const int MaxHostLength = 253;

    private const int MaxLabelLength = 63;

    private static readonly IdnMapping Idn = new() { AllowUnassigned = false, UseStd3AsciiRules = true };

    private WebsiteOrigin(string host)
    {
        Host = host;
        Origin = $"https://{host}";
        Homepage = new Uri($"https://{host}/");
        Robots = new Uri($"https://{host}/robots.txt");
    }

    /// <summary>The canonical ASCII DNS host, such as <c>xn--bcher-kva.example</c>.</summary>
    public string Host { get; }

    /// <summary>The canonical origin, such as <c>https://example.com</c>, compared with the allowlist.</summary>
    public string Origin { get; }

    /// <summary>The origin's root page, the only page inspected.</summary>
    public Uri Homepage { get; }

    /// <summary>The origin's robots policy.</summary>
    public Uri Robots { get; }

    /// <summary>The canonical origin of <paramref name="websiteUrl"/>.</summary>
    /// <exception cref="ArgumentException">
    /// The URL is malformed, not HTTPS, carries credentials or a non-default port, names an IP
    /// literal, or its host is ambiguous or invalid. The message is <see cref="InvalidUrlMessage"/>.
    /// </exception>
    public static WebsiteOrigin Parse(string? websiteUrl) =>
        TryParse(websiteUrl, out var origin)
            ? origin
            : throw new ArgumentException(InvalidUrlMessage, nameof(websiteUrl));

    /// <summary>Whether this origin equals one of <paramref name="allowedOrigins"/> exactly.</summary>
    public bool IsAllowedBy(IEnumerable<string> allowedOrigins) =>
        allowedOrigins.Any(allowed => string.Equals(allowed, Origin, StringComparison.Ordinal));

    public override string ToString() => Origin;

    private static bool TryParse(string? websiteUrl, out WebsiteOrigin origin)
    {
        origin = null!;
        var url = websiteUrl?.Trim();

        if (string.IsNullOrEmpty(url)
            || !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            || url.Any(c => char.IsControl(c) || char.IsWhiteSpace(c) || c == '\\'))
        {
            return false;
        }

        // The authority is read from the raw text too, so an empty userinfo ("https://@host") or
        // an escaped host, which Uri would quietly normalize, is refused rather than reinterpreted.
        var rest = url.AsSpan("https://".Length);
        var end = rest.IndexOfAny('/', '?', '#');
        var authority = end < 0 ? rest : rest[..end];
        if (authority.IsEmpty || authority.Contains('@') || authority.Contains('%') || authority.Contains('['))
            return false;

        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)
            || uri.Scheme != Uri.UriSchemeHttps
            || uri.HostNameType != UriHostNameType.Dns
            || uri.UserInfo.Length > 0
            || !uri.IsDefaultPort
            || uri.Port != 443)
        {
            return false;
        }

        string host;
        try
        {
            host = uri.IdnHost;
        }
        catch (UriFormatException)
        {
            return false;
        }

        if (host.EndsWith('.'))
            host = host[..^1];
        host = host.ToLowerInvariant();

        if (!IsCanonicalDnsHost(host))
            return false;

        origin = new WebsiteOrigin(host);
        return true;
    }

    /// <summary>
    /// Whether <paramref name="host"/> is lowercase letter-digit-hyphen labels of valid length,
    /// with valid punycode, and does not end in an all-numeric label an address parser could read.
    /// </summary>
    private static bool IsCanonicalDnsHost(string host)
    {
        if (host.Length == 0 || host.Length > MaxHostLength)
            return false;

        var labels = host.Split('.');
        foreach (var label in labels)
        {
            if (label.Length == 0
                || label.Length > MaxLabelLength
                || label[0] == '-'
                || label[^1] == '-'
                || !label.All(c => c is (>= 'a' and <= 'z') or (>= '0' and <= '9') or '-'))
            {
                return false;
            }
        }

        if (labels[^1].All(char.IsAsciiDigit))
            return false;

        try
        {
            // Round-trips the punycode, refusing an "xn--" label that does not decode to a valid name.
            return string.Equals(Idn.GetAscii(Idn.GetUnicode(host)), host, StringComparison.Ordinal);
        }
        catch (ArgumentException)
        {
            return false;
        }
    }
}
