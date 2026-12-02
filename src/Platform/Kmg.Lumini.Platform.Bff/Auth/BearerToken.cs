namespace Kmg.Lumini.Platform.Bff.Auth;

/// <summary>
/// Reads the session token a browser presents: the parameter of an
/// <c>Authorization: Bearer</c> header, and nothing else.
/// </summary>
/// <remarks>
/// The scheme is matched in any letter case, because RFC 9110 makes it case-insensitive; the
/// parameter is returned exactly as sent, because it is compared by hash and a client that
/// changed it has sent a different token. Anything else - no header, two of them, another
/// scheme, a scheme with nothing after it - is a request with no token, not a malformed one:
/// it is answered as anonymous rather than refused.
/// </remarks>
internal static class BearerToken
{
    public const string Scheme = "Bearer";

    public static string? Read(HttpRequest request)
    {
        var values = request.Headers.Authorization;
        if (values.Count != 1)
        {
            return null;
        }

        var header = values[0];
        if (string.IsNullOrEmpty(header))
        {
            return null;
        }

        var space = header.IndexOf(' ');
        if (space < 0 || !header.AsSpan(0, space).Equals(Scheme, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var parameter = header[(space + 1)..].TrimStart(' ');

        return parameter.Length == 0 ? null : parameter;
    }
}
