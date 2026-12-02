using Microsoft.AspNetCore.Http;

namespace Kmg.Lumini.Access.Sdk.Gate;

/// <summary>
/// Puts the token this request arrived with on the call a service makes to Access on the
/// caller's behalf, so Access answers about the same caller.
/// </summary>
/// <remarks>
/// The token was minted for the calling service's audience (<c>lumini:customer</c>,
/// <c>lumini:notifications</c>); Access accepts those on its <c>authorization</c> resource and
/// nowhere else. With no inbound token nothing is sent, and Access answers as it would to
/// anybody unauthenticated.
/// </remarks>
internal sealed class ForwardCallerTokenHandler(IHttpContextAccessor httpContext) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var authorization = httpContext.HttpContext?.Request.Headers.Authorization.ToString();
        if (!string.IsNullOrWhiteSpace(authorization))
        {
            request.Headers.TryAddWithoutValidation("Authorization", authorization);
        }

        return base.SendAsync(request, cancellationToken);
    }
}
