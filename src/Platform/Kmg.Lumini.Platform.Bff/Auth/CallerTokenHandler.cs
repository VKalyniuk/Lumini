using System.Net.Http.Headers;

namespace Kmg.Lumini.Platform.Bff.Auth;

/// <summary>
/// Puts the caller token on SDK calls the BFF makes on somebody's behalf, so an unproxied
/// route reaches the Access service carrying the same identity a proxied one would.
/// </summary>
/// <remarks>
/// Nothing is added when there is no session, which is exactly right for sign-in: verifying
/// a credential is what produces an identity, so it cannot require one.
/// </remarks>
internal sealed class CallerTokenHandler(
    IHttpContextAccessor httpContext,
    CallerTokenFactory tokens) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var session = httpContext.HttpContext?.RequestServices.GetService<CurrentSession>()?.Value;

        if (session is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokens.Mint(session, CallerTokenAudience.ForSdk));
        }

        return base.SendAsync(request, cancellationToken);
    }
}
