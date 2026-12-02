using Kmg.Lumini.BuildingBlocks.Application.Caching;

namespace Kmg.Lumini.BuildingBlocks.Application.UnitTests.Caching;

public class CacheKeyTests
{
    [Fact]
    public void CacheKey_ForTheSameInputs_IsStable()
    {
        // The guard is against building keys out of string.GetHashCode, which is randomized
        // per process: keys would still look fine and would stop matching after a restart,
        // quietly resetting every counter behind them. This value is written out in full so
        // a change of algorithm cannot slip through as "still deterministic".
        var key = CacheKey.For("sign-in", "alice@example.com");

        key.ShouldBe(CacheKey.For("sign-in", "alice@example.com"));
        key.ShouldBe("sign-in:ff8d9819fc0e12bf0d24892e45987e249a28dce836a85cad60e28eaaa8c6d976");
    }

    [Fact]
    public void CacheKey_IgnoresCaseAndSurroundingWhitespace()
    {
        CacheKey.For("sign-in", "  Alice@Example.COM ")
            .ShouldBe(CacheKey.For("sign-in", "alice@example.com"));
    }

    [Fact]
    public void CacheKey_ForDifferentScopes_Differs()
    {
        CacheKey.For("sign-in", "alice@example.com")
            .ShouldNotBe(CacheKey.For("password-reset", "alice@example.com"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void CacheKey_WithoutAScope_Throws(string scope)
    {
        Should.Throw<ArgumentException>(() => CacheKey.For(scope, "alice@example.com"));
    }

    [Fact]
    public void For_WithPartsDifferingOnlyInCase_GivesTheSameKey()
    {
        CacheKey.For("sign-in", "Alice@Example.com").ShouldBe(CacheKey.For("sign-in", "alice@example.com"));
    }

    [Fact]
    public void ForExact_WithPartsDifferingOnlyInCase_GivesDifferentKeys()
    {
        // Subjects are compared ordinally by the identity rules: "Abc" and "abc" are two people.
        CacheKey.ForExact("authz-identity", "issuer", "Abc")
            .ShouldNotBe(CacheKey.ForExact("authz-identity", "issuer", "abc"));
        CacheKey.ForExact("authz-identity", "issuer", " abc")
            .ShouldNotBe(CacheKey.ForExact("authz-identity", "issuer", "abc"));
    }
}
