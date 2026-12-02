using Kmg.Lumini.BuildingBlocks.Bff.Hosting;
using Microsoft.AspNetCore.Http;

namespace Kmg.Lumini.BuildingBlocks.Bff.UnitTests.Hosting;

public class ContentSecurityPolicyTests
{
    private const string Hash = "'sha256-AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA='";

    // Directive name -> its sources, as a browser splits a policy.
    private static Dictionary<string, string[]> Directives(string policy) =>
        policy.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(directive => directive.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            .ToDictionary(parts => parts[0], parts => parts[1..]);

    private static Dictionary<string, string[]> Production() => Directives(ContentSecurityPolicy.Build([Hash], isDevelopment: false));

    private static Dictionary<string, string[]> Development() => Directives(ContentSecurityPolicy.Build([Hash], isDevelopment: true));

    [Fact]
    public void Build_WithScriptHashes_AllowsSelfWasmAndExactlyThoseHashes()
    {
        const string other = "'sha256-BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB='";

        var policy = Directives(ContentSecurityPolicy.Build([Hash, other], isDevelopment: false));

        policy["script-src"].ShouldBe(["'self'", "'wasm-unsafe-eval'", Hash, other]);
    }

    [Fact]
    public void Build_WithNonceSource_AllowsSelfWasmAndExactlyThatNonce()
    {
        const string nonce = "'nonce-AAAAAAAAAAAAAAAAAAAAAA=='";

        var policy = Directives(ContentSecurityPolicy.Build([nonce], isDevelopment: false));

        policy["script-src"].ShouldBe(["'self'", "'wasm-unsafe-eval'", nonce]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Build_Always_AllowsNeitherUnsafeInlineNorUnsafeEvalScript(bool isDevelopment)
    {
        var scriptSources = Directives(ContentSecurityPolicy.Build([Hash], isDevelopment))["script-src"];

        scriptSources.ShouldNotContain("'unsafe-inline'");
        scriptSources.ShouldNotContain("'unsafe-eval'");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Build_Always_AllowsInlineStyleInAttributesOnly(bool isDevelopment)
    {
        var policy = Directives(ContentSecurityPolicy.Build([Hash], isDevelopment));

        policy["style-src"].ShouldBe(["'self'"]);
        policy["style-src-attr"].ShouldBe(["'unsafe-inline'"]);
        policy.ShouldNotContainKey("style-src-elem");
    }

    [Fact]
    public void Build_NotDevelopment_ConnectsAndLoadsFromTheOwnOriginOnly()
    {
        var policy = Production();

        policy["default-src"].ShouldBe(["'self'"]);
        policy["style-src"].ShouldBe(["'self'"]);
        policy["img-src"].ShouldBe(["'self'", "data:"]);
        policy["font-src"].ShouldBe(["'self'"]);
        policy["connect-src"].ShouldBe(["'self'"]);
    }

    [Fact]
    public void Build_Development_AlsoConnectsToLocalhostWebSockets()
    {
        Development()["connect-src"].ShouldBe(["'self'", "ws://localhost:*", "wss://localhost:*"]);
    }

    [Fact]
    public void Build_Development_RelaxesNothingButConnectSrc()
    {
        var production = Production();
        var development = Development();

        development.Keys.ShouldBe(production.Keys, ignoreOrder: true);
        foreach (var name in production.Keys.Where(name => name != "connect-src"))
        {
            development[name].ShouldBe(production[name], name);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Build_Always_ForbidsFramingPluginsAndAForeignBase(bool isDevelopment)
    {
        var policy = Directives(ContentSecurityPolicy.Build([Hash], isDevelopment));

        policy["frame-ancestors"].ShouldBe(["'none'"]);
        policy["object-src"].ShouldBe(["'none'"]);
        policy["base-uri"].ShouldBe(["'self'"]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Build_Always_RestrictsFormsToTheOwnOrigin(bool isDevelopment)
    {
        Directives(ContentSecurityPolicy.Build([Hash], isDevelopment))["form-action"].ShouldBe(["'self'"]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Build_Always_AdmitsDataUrlsForImagesOnly(bool isDevelopment)
    {
        var policy = Directives(ContentSecurityPolicy.Build([Hash], isDevelopment));

        policy["img-src"].ShouldContain("data:");
        policy.Where(directive => directive.Key != "img-src")
            .ShouldAllBe(directive => !directive.Value.Contains("data:"));
    }

    [Fact]
    public void Apply_AnyResponse_SetsTheEnforcingHeader()
    {
        var context = new DefaultHttpContext();

        ContentSecurityPolicy.Apply(context.Response, "default-src 'self'");

        context.Response.Headers["Content-Security-Policy"].ToString().ShouldBe("default-src 'self'");
        context.Response.Headers.ContainsKey("Content-Security-Policy-Report-Only").ShouldBeFalse();
    }

    [Fact]
    public void Apply_HeaderAlreadyPresent_ReplacesIt()
    {
        var context = new DefaultHttpContext();
        context.Response.Headers["Content-Security-Policy"] = "default-src *";

        ContentSecurityPolicy.Apply(context.Response, "default-src 'self'");

        context.Response.Headers["Content-Security-Policy"].ToArray().ShouldBe(["default-src 'self'"]);
    }
}
