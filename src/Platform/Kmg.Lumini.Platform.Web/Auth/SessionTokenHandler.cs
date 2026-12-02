using System.Net.Http.Headers;

namespace Kmg.Lumini.Platform.Web.Auth;

/// <summary>
/// Puts the session token on every request this client makes to its BFF.
/// </summary>
/// <remarks>
/// Nothing is added when no token is held, which is exactly right for sign-in. Every client
/// in this application talks to the origin it was served from, so the token never goes
/// anywhere but the BFF that issued it; the BFF consumes it and never forwards it.
/// </remarks>
public sealed class SessionTokenHandler(ISessionTokenStore tokens) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var token = tokens.Get();

        if (!string.IsNullOrEmpty(token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return base.SendAsync(request, cancellationToken);
    }
}
