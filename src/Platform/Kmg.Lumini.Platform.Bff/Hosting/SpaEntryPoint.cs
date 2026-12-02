using Microsoft.AspNetCore.StaticFiles;

namespace Kmg.Lumini.Platform.Bff.Hosting;

/// <summary>
/// Serves the Blazor client's <c>index.html</c> for every path no other endpoint claimed, and
/// tells the browser to check it again before every use.
/// </summary>
/// <remarks>
/// <c>index.html</c> is the one file that names everything else by fingerprint: its import map
/// points at <c>_framework/dotnet.&lt;hash&gt;.js</c> and <c>js/dialog.&lt;hash&gt;.js</c>. Served
/// with an <c>ETag</c> and no <c>Cache-Control</c>, a browser may reuse it heuristically after a
/// new build, and a stale import map names files that no longer exist - the client stops at
/// <i>Loading</i>, or fails its first dynamic import. <c>no-cache</c> still lets it keep the
/// copy; it only has to revalidate it, which the <c>ETag</c> makes a 304 when nothing changed.
/// The fingerprinted files themselves stay cacheable: a new build gives them new names.
/// </remarks>
public static class SpaEntryPoint
{
    public const string File = "index.html";

    public const string CacheControl = "no-cache";

    public static StaticFileOptions Options() => new()
    {
        OnPrepareResponse = context => context.Context.Response.Headers.CacheControl = CacheControl
    };

    /// <summary>The SPA fallback: <see cref="File"/>, revalidated before every use.</summary>
    public static IEndpointConventionBuilder MapSpaEntryPoint(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapFallbackToFile(File, Options());
}
