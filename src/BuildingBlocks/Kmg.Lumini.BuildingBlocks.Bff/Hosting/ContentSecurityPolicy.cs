using Microsoft.AspNetCore.Http;

namespace Kmg.Lumini.BuildingBlocks.Bff.Hosting;

/// <summary>
/// The Content Security Policy every Lumini BFF sends: script only from its own origin, the
/// WebAssembly runtime, and the inline scripts the BFF names by hash or nonce.
/// </summary>
/// <remarks>
/// The session token sits in <c>localStorage</c>, where any script on the page can read it.
/// The rule against third-party script keeps out what we would write ourselves; this keeps
/// out what an injection would. Each BFF decides which inline scripts it admits and passes
/// their sources to <see cref="Build"/>; the rest of the directive set is the same for all.
/// </remarks>
public static class ContentSecurityPolicy
{
    /// <summary>The enforcing header; not the report-only one, since nothing collects reports.</summary>
    public const string HeaderName = "Content-Security-Policy";

    /// <summary>Sets <paramref name="policy"/> as the response's one policy header.</summary>
    public static void Apply(HttpResponse response, string policy) =>
        response.Headers[HeaderName] = policy;

    /// <summary>
    /// The policy value: everything from this origin only, plus what the client cannot start
    /// without, plus <paramref name="scriptSources"/> - each a <c>'sha256-...'</c> or a
    /// <c>'nonce-...'</c> source - in <c>script-src</c>.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item><c>'wasm-unsafe-eval'</c>: the .NET runtime compiles WebAssembly. Not
    /// <c>'unsafe-eval'</c>, which would admit JavaScript <c>eval</c> too.</item>
    /// <item><c>style-src-attr 'unsafe-inline'</c>: Platform's <c>TreeView</c> and
    /// <c>TreeGrid</c> indent rows with a <c>style</c> attribute computed from the depth. A
    /// <c>&lt;style&gt;</c> element stays refused.</item>
    /// <item><c>img-src data:</c>: the template's <c>.blazor-error-boundary</c> background in
    /// <c>app.css</c> is a <c>data:</c> SVG.</item>
    /// <item><c>frame-ancestors 'none'</c>: no Lumini page is embedded anywhere; allowing that
    /// is a decision of its own.</item>
    /// <item>In Development only, <c>connect-src</c> also admits localhost WebSockets, which
    /// hot reload opens to the IDE on another port.</item>
    /// </list>
    /// </remarks>
    public static string Build(IEnumerable<string> scriptSources, bool isDevelopment)
    {
        string[] directives =
        [
            "default-src 'self'",
            string.Join(' ', ["script-src", "'self'", "'wasm-unsafe-eval'", .. scriptSources]),
            "style-src 'self'",
            "style-src-attr 'unsafe-inline'",
            "img-src 'self' data:",
            "font-src 'self'",
            isDevelopment ? "connect-src 'self' ws://localhost:* wss://localhost:*" : "connect-src 'self'",
            "object-src 'none'",
            "base-uri 'self'",
            "form-action 'self'",
            "frame-ancestors 'none'"
        ];

        return string.Join("; ", directives);
    }
}
