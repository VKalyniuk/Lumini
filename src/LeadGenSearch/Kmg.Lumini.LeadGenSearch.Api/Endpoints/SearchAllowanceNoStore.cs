using Kmg.Lumini.LeadGenSearch.Sdk;

namespace Kmg.Lumini.LeadGenSearch.Api.Endpoints;

/// <summary>
/// Marks every answer on the allowance path <c>Cache-Control: no-store</c> (spec LG-016, R7):
/// the snapshot, and every refusal or failure on the way to it.
/// </summary>
/// <remarks>
/// Middleware, not an endpoint filter, because a filter runs only once the endpoint executes;
/// authentication, authorization, binding, a wrong method and an unhandled exception all answer
/// before or around it. It runs ahead of authentication and matches the path alone, whatever the
/// method. The header is set at once and again when the response starts, so a component that
/// clears the headers in between does not drop it.
/// </remarks>
internal static class SearchAllowanceNoStore
{
    /// <summary>The one path this applies to: <c>GET /api/searches/allowance</c>.</summary>
    internal const string Path = $"/api/{SearchEndpoints.Resource}{SearchEndpoints.Allowance}";

    public static IApplicationBuilder UseSearchAllowanceNoStore(this IApplicationBuilder app) =>
        app.Use(InvokeAsync);

    internal static Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        if (IsAllowancePath(context.Request.Path))
        {
            context.Response.Headers.CacheControl = "no-store";
            context.Response.OnStarting(MarkNoStore, context.Response);
        }

        return next(context);
    }

    /// <summary>
    /// The exact path, compared as routing compares it: ignoring case, and with the one trailing
    /// slash routing also accepts.
    /// </summary>
    private static bool IsAllowancePath(PathString path) =>
        path.Equals(Path, StringComparison.OrdinalIgnoreCase)
        || path.Equals(Path + "/", StringComparison.OrdinalIgnoreCase);

    private static Task MarkNoStore(object state)
    {
        ((HttpResponse)state).Headers.CacheControl = "no-store";
        return Task.CompletedTask;
    }
}
