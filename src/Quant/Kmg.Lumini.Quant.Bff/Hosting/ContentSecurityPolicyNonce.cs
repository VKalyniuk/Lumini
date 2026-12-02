using System.Security.Cryptography;
using Kmg.Lumini.BuildingBlocks.Bff.Hosting;
using Microsoft.Net.Http.Headers;

namespace Kmg.Lumini.Quant.Bff.Hosting;

/// <summary>The middleware that gives every Quant response its own nonce and policy.</summary>
public static class ContentSecurityPolicyNonce
{
    /// <summary>
    /// Per request, creates a <see cref="CspNonce"/>, stores it under
    /// <see cref="CspNonce.ItemsKey"/> for the document shell to render into its inline scripts,
    /// and sets the <see cref="QuantContentSecurityPolicy"/> for it, before anything else runs:
    /// pages, static assets and the not-found page alike.
    /// </summary>
    /// <remarks>
    /// The nonce is made per request, not at startup, because the Blazor Web App renders its
    /// import map into each response; one nonce shared by every response would be one an
    /// attacker could read off any page and reuse. A status-code re-execution keeps
    /// <see cref="HttpContext.Items"/> and the headers, so the re-rendered page carries the
    /// same nonce as its header.
    /// <para>
    /// Every <c>text/html</c> response - a page or the not-found page - is also marked
    /// <c>Cache-Control: private, no-cache</c>: see <see cref="MarkHtmlPrivateAndNoCache"/>.
    /// </para>
    /// </remarks>
    public static WebApplication UseContentSecurityPolicyNonce(this WebApplication app)
    {
        var isDevelopment = app.Environment.IsDevelopment();

        app.Use((context, next) =>
        {
            var nonce = CspNonce.Create(RandomNumberGenerator.Fill);
            context.Items[CspNonce.ItemsKey] = nonce;
            ContentSecurityPolicy.Apply(context.Response, QuantContentSecurityPolicy.ForNonce(nonce, isDevelopment));

            // A page carries this request's nonce, so no shared cache may store it and replay
            // that nonce to other visitors: "private" forbids shared caches (RFC 9111 5.2.2.7),
            // "no-cache" makes the browser revalidate. Never "no-store", which would also
            // shut the page out of the back/forward cache.
            // This hook must stay first in the pipeline: OnStarting callbacks run in reverse
            // order of registration, so the one registered first runs last and its value wins
            // over anything a later component sets. The status-code re-execution writes the
            // not-found page to this same response, so the hook covers it too.
            context.Response.OnStarting(MarkHtmlPrivateAndNoCache, context.Response);
            return next(context);
        });

        return app;
    }

    /// <summary>
    /// Sets <c>Cache-Control: private, no-cache</c>, overwriting any value, when the response's
    /// media type is <c>text/html</c> (parameters such as <c>charset</c> ignored). Any other
    /// response, and one with no content type, is left alone.
    /// </summary>
    private static Task MarkHtmlPrivateAndNoCache(object state)
    {
        var response = (HttpResponse)state;
        if (MediaTypeHeaderValue.TryParse(response.ContentType, out var contentType)
            && contentType.MediaType.Equals("text/html", StringComparison.OrdinalIgnoreCase))
        {
            response.Headers.CacheControl = "private, no-cache";
        }

        return Task.CompletedTask;
    }
}
