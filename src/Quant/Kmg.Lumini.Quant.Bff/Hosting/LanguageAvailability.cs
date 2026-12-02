using Kmg.Lumini.Quant.Web.Localisation;
using Microsoft.AspNetCore.Components.Endpoints;
using Microsoft.AspNetCore.Diagnostics;

namespace Kmg.Lumini.Quant.Bff.Hosting;

/// <summary>The middleware that sends a page not offered in its URL's language to English (spec Q-059, R6, R10).</summary>
public static class LanguageAvailability
{
    /// <summary>
    /// Runs <see cref="InvokeAsync"/> for every request, with the <see cref="IOfferedLanguages"/>
    /// read per request (spec Q-058 changes them at run time). It goes after an explicit
    /// <c>UseRouting()</c>, which gives it the endpoint.
    /// </summary>
    public static WebApplication UseLanguageAvailability(this WebApplication app)
    {
        app.Use((context, next) =>
            InvokeAsync(context, next, context.RequestServices.GetRequiredService<IOfferedLanguages>()));
        return app;
    }

    /// <summary>
    /// An es/uk request whose endpoint is a page (<see cref="ComponentTypeMetadata"/>) not
    /// offered in that language - not enabled or not translated - answers 302 to the English URL
    /// of the same page, query kept. An endpoint without a page type (a static asset,
    /// <c>/health</c>), an English request and a request with no language feature pass through.
    /// A re-executed request (<see cref="IStatusCodeReExecuteFeature"/>) is never redirected: it
    /// keeps its status and renders in English when its page is not offered in the requested
    /// language (R10).
    /// </summary>
    public static Task InvokeAsync(HttpContext context, RequestDelegate next, IOfferedLanguages offered)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);
        ArgumentNullException.ThrowIfNull(offered);
        var page = context.GetEndpoint()?.Metadata.GetMetadata<ComponentTypeMetadata>()?.Type;
        if (page is null
            || context.Features.Get<IQuantLanguageFeature>() is not QuantLanguageFeature feature
            || feature.Requested == QuantLanguage.En
            || QuantText.Offered(page, offered).Contains(feature.Requested))
        {
            return next(context);
        }

        if (context.Features.Get<IStatusCodeReExecuteFeature>() is not null)
        {
            feature.Language = QuantLanguage.En;
            return next(context);
        }

        var request = context.Request;
        context.Response.Redirect(
            feature.EnglishPathBase.Add(request.Path).Add(request.QueryString).ToString(), permanent: false);
        return Task.CompletedTask;
    }
}
