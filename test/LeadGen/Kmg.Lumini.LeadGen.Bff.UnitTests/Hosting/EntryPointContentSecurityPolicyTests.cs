using System.Security.Cryptography;
using System.Text;
using Kmg.Lumini.BuildingBlocks.Bff.Hosting;
using Kmg.Lumini.LeadGen.Bff.Hosting;
using Microsoft.Extensions.FileProviders;

namespace Kmg.Lumini.LeadGen.Bff.UnitTests.Hosting;

public class EntryPointContentSecurityPolicyTests
{
    private const string ImportMap = "{\n  \"imports\": {\n    \"./_framework/dotnet.js\": \"./_framework/dotnet.abc123.js\"\n  }\n}";

    // Computed here the way a browser does, independently of the code under test.
    private static string Sha256Source(string text) =>
        $"'sha256-{Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(text)))}'";

    // Directive name -> its sources, as a browser splits a policy.
    private static Dictionary<string, string[]> Directives(string policy) =>
        policy.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(directive => directive.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            .ToDictionary(parts => parts[0], parts => parts[1..]);

    private static string Page(string head, string body = "") =>
        $"<!DOCTYPE html>\n<html>\n<head>\n{head}\n</head>\n<body>\n{body}\n</body>\n</html>\n";

    [Fact]
    public void InlineScriptHashes_ImportMap_ReturnsTheSha256OfItsExactContent()
    {
        var html = Page($"<script type=\"importmap\">{ImportMap}</script>");

        EntryPointContentSecurityPolicy.InlineScriptHashes(html).ShouldBe([Sha256Source(ImportMap)]);
    }

    [Fact]
    public void InlineScriptHashes_ScriptWithSrc_IsNotHashed()
    {
        // A script with a src is allowed by 'self'; its (empty) text is not a script.
        var html = Page("", "<script src=\"_framework/blazor.webassembly.js\"></script>");

        EntryPointContentSecurityPolicy.InlineScriptHashes(html).ShouldBeEmpty();
    }

    [Fact]
    public void InlineScriptHashes_NoInlineScript_ReturnsNone()
    {
        EntryPointContentSecurityPolicy.InlineScriptHashes(Page("<title>LeadGen</title>")).ShouldBeEmpty();
    }

    [Fact]
    public void InlineScriptHashes_SeveralInlineScripts_ReturnsOneHashEach()
    {
        var html = Page(
            $"<script type=\"importmap\">{ImportMap}</script>",
            "<script>console.log('one');</script>\n<script src=\"a.js\"></script>\n<SCRIPT>console.log('two');</SCRIPT>");

        EntryPointContentSecurityPolicy.InlineScriptHashes(html).ShouldBe(
        [
            Sha256Source(ImportMap),
            Sha256Source("console.log('one');"),
            Sha256Source("console.log('two');")
        ]);
    }

    [Fact]
    public void InlineScriptHashes_WhitespaceAroundContent_IsHashedNotTrimmed()
    {
        var text = $"\n  {ImportMap}\n";

        EntryPointContentSecurityPolicy.InlineScriptHashes(Page($"<script type=\"importmap\">{text}</script>"))
            .ShouldBe([Sha256Source(text)]);
    }

    [Fact]
    public void InlineScriptHashes_CrLfLineEndings_AreHashedAsLf()
    {
        // The HTML parser turns CRLF and a lone CR into LF before the script's text exists.
        // Every line ends in CRLF, and the last one in a lone CR.
        var html = Page($"<script type=\"importmap\">{ImportMap}\r</script>").Replace("\n", "\r\n");

        EntryPointContentSecurityPolicy.InlineScriptHashes(html).ShouldBe([Sha256Source(ImportMap + "\n")]);
    }

    [Fact]
    public void ForEntryPoint_IndexHtmlPresent_HashesItsInlineScripts()
    {
        var webRoot = WebRoot(Page($"<script type=\"importmap\">{ImportMap}</script>"));

        Directives(EntryPointContentSecurityPolicy.ForEntryPoint(webRoot, isDevelopment: false))["script-src"]
            .ShouldBe(["'self'", "'wasm-unsafe-eval'", Sha256Source(ImportMap)]);
    }

    [Fact]
    public void ForEntryPoint_IndexHtmlMissing_ThrowsNamingTheFile()
    {
        var webRoot = Substitute.For<IFileProvider>();
        webRoot.GetFileInfo(SpaEntryPoint.File).Returns(new NotFoundFileInfo(SpaEntryPoint.File));

        Should.Throw<InvalidOperationException>(() => EntryPointContentSecurityPolicy.ForEntryPoint(webRoot, isDevelopment: false))
            .Message.ShouldContain(SpaEntryPoint.File);
    }

    [Fact]
    public void ForEntryPoint_Development_BuildsTheDevelopmentPolicy()
    {
        var html = Page($"<script type=\"importmap\">{ImportMap}</script>");

        EntryPointContentSecurityPolicy.ForEntryPoint(WebRoot(html), isDevelopment: true)
            .ShouldBe(ContentSecurityPolicy.Build([Sha256Source(ImportMap)], isDevelopment: true));
    }

    [Fact]
    public void ForEntryPoint_Policy_AdmitsNoOriginButItsOwn()
    {
        // LeadGen loads no script, style or font from another origin: no source in any
        // directive names an http: or https: scheme or URL.
        var policy = EntryPointContentSecurityPolicy.ForEntryPoint(
            WebRoot(Page($"<script type=\"importmap\">{ImportMap}</script>")), isDevelopment: false);

        Directives(policy).Values.SelectMany(sources => sources)
            .ShouldAllBe(source => !source.StartsWith("http:", StringComparison.OrdinalIgnoreCase)
                && !source.StartsWith("https:", StringComparison.OrdinalIgnoreCase));
    }

    private static IFileProvider WebRoot(string indexHtml)
    {
        var file = Substitute.For<IFileInfo>();
        file.Exists.Returns(true);
        file.CreateReadStream().Returns(_ => new MemoryStream(Encoding.UTF8.GetBytes(indexHtml)));

        var webRoot = Substitute.For<IFileProvider>();
        webRoot.GetFileInfo(SpaEntryPoint.File).Returns(file);
        return webRoot;
    }
}
