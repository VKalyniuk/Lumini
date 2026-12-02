using Microsoft.Extensions.Configuration;

namespace Kmg.Lumini.Notifications.Application;

/// <summary>
/// Where the links in emails point: the public address of the frontend that serves the pages
/// they open - <c>/invitation</c>, <c>/reset-password</c> - from the <c>Frontend</c>
/// configuration section.
/// </summary>
/// <remarks>
/// One address for every email, whichever application the user belongs to: the Platform
/// frontend is the only one there is (spec 024, OQ8). It belongs to the frontend, not to any one
/// email, so every link is built from it (spec 025, OQ3). Required, with no default - a guessed
/// address would send every link somewhere that is not this deployment.
/// </remarks>
internal sealed class FrontendOptions
{
    public const string Section = "Frontend";

    public required Uri BaseUrl { get; init; }

    /// <summary>
    /// The link to <paramref name="page"/> with <paramref name="token"/> in its fragment, which
    /// browsers never send to a server: the token stays out of ingress and proxy logs, and the
    /// page reads it and posts it in a body.
    /// </summary>
    public string LinkTo(string page, string token) => $"{BaseUrl.AbsoluteUri.TrimEnd('/')}/{page}#{token}";

    /// <summary>Reads and checks the section.</summary>
    /// <exception cref="InvalidOperationException">
    /// <c>BaseUrl</c> is missing, or not an absolute http or https URL.
    /// </exception>
    public static FrontendOptions Read(IConfiguration configuration)
    {
        var value = configuration[$"{Section}:BaseUrl"];

        if (string.IsNullOrWhiteSpace(value)
            || !Uri.TryCreate(value, UriKind.Absolute, out var url)
            || (url.Scheme != Uri.UriSchemeHttps && url.Scheme != Uri.UriSchemeHttp))
        {
            throw new InvalidOperationException(
                $"{Section}:BaseUrl must be the absolute http(s) address of the Platform frontend, "
                + $"which the links in emails point to; it is '{value}'.");
        }

        return new FrontendOptions { BaseUrl = url };
    }
}
