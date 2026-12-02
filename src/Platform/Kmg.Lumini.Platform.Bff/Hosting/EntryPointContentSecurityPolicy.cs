using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Kmg.Lumini.BuildingBlocks.Bff.Hosting;
using Microsoft.Extensions.FileProviders;

namespace Kmg.Lumini.Platform.Bff.Hosting;

/// <summary>
/// The Content Security Policy every response of this BFF carries: the shared
/// <see cref="ContentSecurityPolicy"/> directive set, admitting the inline scripts of
/// <c>index.html</c> by hash.
/// </summary>
/// <remarks>
/// The one inline script is the import map the build fills with fingerprinted names, so its
/// hash changes with every build and is taken from the served file at startup rather than
/// written down.
/// </remarks>
public static partial class EntryPointContentSecurityPolicy
{
    /// <summary>
    /// Sets the policy on every response, before anything else runs: static assets,
    /// <c>/auth/*</c>, proxied <c>/api/*</c> and the SPA fallback alike. A browser applies it to
    /// documents and ignores it on JSON.
    /// </summary>
    /// <remarks>Reads <c>index.html</c> once, here; see <see cref="ForEntryPoint"/>.</remarks>
    public static WebApplication UseContentSecurityPolicy(this WebApplication app)
    {
        var policy = ForEntryPoint(app.Environment.WebRootFileProvider, app.Environment.IsDevelopment());

        app.Use((context, next) =>
        {
            ContentSecurityPolicy.Apply(context.Response, policy);
            return next(context);
        });

        return app;
    }

    /// <summary>
    /// The policy for the <see cref="SpaEntryPoint.File"/> this BFF serves from
    /// <paramref name="webRoot"/>, with the hashes of its inline scripts.
    /// </summary>
    /// <exception cref="InvalidOperationException">The file is not in the web root.</exception>
    /// <remarks>
    /// A BFF without its <c>index.html</c> refuses to start rather than send a policy with no
    /// hash: that would answer every page with a client that never starts, and say nothing
    /// about why.
    /// </remarks>
    public static string ForEntryPoint(IFileProvider webRoot, bool isDevelopment)
    {
        var file = webRoot.GetFileInfo(SpaEntryPoint.File);
        if (!file.Exists)
        {
            throw new InvalidOperationException(
                $"The web root has no {SpaEntryPoint.File}, so this BFF cannot hash the scripts its "
                + "Content Security Policy must allow.");
        }

        using var reader = new StreamReader(file.CreateReadStream(), Encoding.UTF8);
        return ContentSecurityPolicy.Build(InlineScriptHashes(reader.ReadToEnd()), isDevelopment);
    }

    /// <summary>
    /// The <c>'sha256-...'</c> source of every <c>&lt;script&gt;</c> in <paramref name="html"/>
    /// that has no <c>src</c>, in document order.
    /// </summary>
    /// <remarks>
    /// A browser hashes a script's text as its HTML parser produced it: CRLF and a lone CR are
    /// already LF by then, and nothing is trimmed. A checkout with <c>core.autocrlf</c> gives
    /// <c>index.html</c> CRLF line endings, so hashing the raw bytes would never match.
    /// </remarks>
    public static IReadOnlyList<string> InlineScriptHashes(string html) =>
        ScriptElement().Matches(html)
            .Where(script => !SrcAttribute().IsMatch(script.Groups["attributes"].Value))
            .Select(script => HashSource(script.Groups["text"].Value))
            .ToList();

    private static string HashSource(string text)
    {
        var parsed = text.Replace("\r\n", "\n").Replace('\r', '\n');
        return $"'sha256-{Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(parsed)))}'";
    }

    [GeneratedRegex(@"<script\b(?<attributes>[^>]*)>(?<text>.*?)</script\s*>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex ScriptElement();

    [GeneratedRegex(@"\bsrc\s*=", RegexOptions.IgnoreCase)]
    private static partial Regex SrcAttribute();
}
