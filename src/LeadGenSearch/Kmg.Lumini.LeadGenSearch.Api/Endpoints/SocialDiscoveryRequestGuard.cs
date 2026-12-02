namespace Kmg.Lumini.LeadGenSearch.Api.Endpoints;

/// <summary>
/// Guards the social discovery POST (spec LG-014, Contracts): marks every answer
/// <c>Cache-Control: no-store</c>, and refuses any query string before the shared data binder
/// runs, since the binder would otherwise let a query <c>WebsiteUrl</c> override the JSON body.
/// </summary>
/// <remarks>
/// Added inside the endpoint's <c>ResponseDecorator</c>, so the refusal is the 400 envelope. Its
/// message is fixed and never echoes the query; the route's id and rank stay authoritative, as
/// the binder makes them.
/// </remarks>
internal sealed class SocialDiscoveryRequestGuard : IEndpointFilter
{
    /// <summary>The largest request body accepted: a small JSON command, not uploaded HTML.</summary>
    public const long MaxBodyBytes = 8 * 1024;

    public const string QueryStringRefusedMessage =
        "This request takes no query string; send the website URL in the JSON body.";

    public ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;

        // Set first, so a refusal is not cached either.
        http.Response.Headers.CacheControl = "no-store";

        if (http.Request.QueryString.HasValue)
        {
            throw new ArgumentException(QueryStringRefusedMessage);
        }

        return next(context);
    }
}
