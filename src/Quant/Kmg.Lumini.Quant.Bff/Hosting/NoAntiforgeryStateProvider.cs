using Microsoft.AspNetCore.Components.Forms;

namespace Kmg.Lumini.Quant.Bff.Hosting;

/// <summary>
/// An <see cref="AntiforgeryStateProvider"/> that never has a token, replacing the framework's,
/// so no page asks the antiforgery service for one and no antiforgery cookie is set.
/// </summary>
/// <remarks>
/// Quant has no form post and no ambient credential in stage 1, so there is nothing to forge,
/// and the framework's provider would set a cookie on every page that renders a WebAssembly
/// island (DEC-16). Antiforgery comes back, as the framework default, with the first form post
/// or ambient credential.
/// </remarks>
public sealed class NoAntiforgeryStateProvider : AntiforgeryStateProvider
{
    /// <summary>No token, ever.</summary>
    public override AntiforgeryRequestToken? GetAntiforgeryToken() => null;
}
