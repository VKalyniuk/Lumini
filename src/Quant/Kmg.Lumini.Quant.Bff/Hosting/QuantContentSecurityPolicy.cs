using Kmg.Lumini.BuildingBlocks.Bff.Hosting;

namespace Kmg.Lumini.Quant.Bff.Hosting;

/// <summary>
/// The Content Security Policy a Quant response carries: the shared
/// <see cref="ContentSecurityPolicy"/> directive set, admitting inline script by the request's
/// nonce only.
/// </summary>
/// <remarks>
/// The import map and the theme boot script are the page's inline scripts, and both are
/// rendered with the nonce. No hash is listed: the import map's content changes with every
/// build, and a nonce admits it without reading it.
/// </remarks>
public static class QuantContentSecurityPolicy
{
    /// <summary>The policy value admitting script carrying <paramref name="nonce"/>.</summary>
    public static string ForNonce(string nonce, bool isDevelopment) =>
        ContentSecurityPolicy.Build([$"'nonce-{nonce}'"], isDevelopment);
}
