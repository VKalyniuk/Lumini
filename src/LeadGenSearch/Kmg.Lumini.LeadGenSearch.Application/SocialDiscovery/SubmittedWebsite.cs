using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace Kmg.Lumini.LeadGenSearch.Application.SocialDiscovery;

/// <summary>
/// The shape check of a submitted website URL that the discovery handler makes before any
/// admission or network work (spec LG-014, rule 4), and the exact canonical HTTPS origin it
/// compares with the allowlist (rule 3).
/// </summary>
/// <remarks>
/// It applies the same rules as the inspection's own origin parsing in Infrastructure, which
/// checks the origin again before it fetches: a malformed, non-HTTPS, credentialed,
/// non-default-port or IP-literal URL, or an ambiguous or invalid host, is refused here as bad
/// input, so it is never admitted.
/// </remarks>
internal static class SubmittedWebsite
{
    /// <summary>The fixed message of every refused URL; it never echoes the input.</summary>
    public const string InvalidUrlMessage =
        "The website URL must be an HTTPS URL of a DNS host on the default port, without credentials.";

    private const string HttpsPrefix = "https://";

    private const int MaxHostLength = 253;

    private const int MaxLabelLength = 63;

    private static readonly IdnMapping Idn = new() { AllowUnassigned = false, UseStd3AsciiRules = true };

    /// <summary>
    /// The canonical origin of <paramref name="websiteUrl"/>, such as <c>https://example.com</c>:
    /// the lowercase IDN (ASCII) host without a final dot; the path, query and fragment dropped.
    /// </summary>
    /// <returns>Whether the URL has an acceptable shape.</returns>
    public static bool TryGetOrigin(string websiteUrl, [NotNullWhen(true)] out string? origin)
    {
        origin = null;

        if (string.IsNullOrEmpty(websiteUrl)
            || !websiteUrl.StartsWith(HttpsPrefix, StringComparison.OrdinalIgnoreCase)
            || websiteUrl.Any(c => char.IsControl(c) || char.IsWhiteSpace(c) || c == '\\'))
        {
            return false;
        }

        // The authority is read from the raw text too, so an empty userinfo ("https://@host") or
        // an escaped host, which Uri would quietly normalize, is refused rather than reinterpreted.
        var rest = websiteUrl.AsSpan(HttpsPrefix.Length);
        var end = rest.IndexOfAny('/', '?', '#');
        var authority = end < 0 ? rest : rest[..end];
        if (authority.IsEmpty || authority.Contains('@') || authority.Contains('%') || authority.Contains('['))
            return false;

        if (!Uri.TryCreate(websiteUrl, UriKind.Absolute, out var uri)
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

        origin = HttpsPrefix + host;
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
