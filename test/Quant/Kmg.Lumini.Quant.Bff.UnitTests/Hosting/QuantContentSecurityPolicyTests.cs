using Kmg.Lumini.Quant.Bff.Hosting;

namespace Kmg.Lumini.Quant.Bff.UnitTests.Hosting;

public class QuantContentSecurityPolicyTests
{
    private const string Nonce = "AQIDBAUGBwgJCgsMDQ4PEA==";

    // Directive name -> its sources, as a browser splits a policy.
    private static Dictionary<string, string[]> Directives(string policy) =>
        policy.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(directive => directive.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            .ToDictionary(parts => parts[0], parts => parts[1..]);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ForNonce_Always_AdmitsScriptByThatNonceAndNoHash(bool isDevelopment)
    {
        var scriptSources = Directives(QuantContentSecurityPolicy.ForNonce(Nonce, isDevelopment))["script-src"];

        scriptSources.ShouldBe(["'self'", "'wasm-unsafe-eval'", $"'nonce-{Nonce}'"]);
        scriptSources.ShouldNotContain(source => source.StartsWith("'sha256-"));
        scriptSources.ShouldNotContain("'unsafe-inline'");
    }

    [Fact]
    public void ForNonce_Development_AlsoConnectsToLocalhostWebSockets()
    {
        Directives(QuantContentSecurityPolicy.ForNonce(Nonce, isDevelopment: true))["connect-src"]
            .ShouldBe(["'self'", "ws://localhost:*", "wss://localhost:*"]);
        Directives(QuantContentSecurityPolicy.ForNonce(Nonce, isDevelopment: false))["connect-src"]
            .ShouldBe(["'self'"]);
    }
}
