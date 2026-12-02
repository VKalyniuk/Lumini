namespace Kmg.Lumini.LeadGen.Bff.Hosting;

/// <summary>
/// Answers 404 for anything under <c>/api</c> that no proxy route matched, by path or by method.
/// </summary>
/// <remarks>
/// Without it such a request reaches the SPA fallback and the caller gets <c>index.html</c> with
/// HTTP 200 - which a typed SDK client then fails to deserialize, reporting a wiring mistake as a
/// parsing error. Every method, so a declared path asked with a method its route does not admit
/// lands here too, and is never forwarded (spec LG-006, rule 7). Mapped after the proxy, whose
/// literal routes still win.
/// </remarks>
public static class ApiFallback
{
    public const string Pattern = "/api/{**path}";

    public static IEndpointConventionBuilder MapApiFallback(this IEndpointRouteBuilder endpoints) =>
        endpoints.Map(Pattern, () => Results.NotFound());
}
