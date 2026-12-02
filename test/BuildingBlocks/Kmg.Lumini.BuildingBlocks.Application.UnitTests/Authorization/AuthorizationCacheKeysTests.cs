using Kmg.Lumini.BuildingBlocks.Application.Authorization;

namespace Kmg.Lumini.BuildingBlocks.Application.UnitTests.Authorization;

public class AuthorizationCacheKeysTests
{
    private static readonly Guid Dana = new("0d000000-0000-0000-0000-000000000001");
    private static readonly Guid Platform = new("a2000000-0000-0000-0000-000000000001");

    [Fact]
    public void Identity_WithSubjectsDifferingOnlyInCase_GivesDifferentKeys()
    {
        AuthorizationCacheKeys.Identity("https://login.example.com", "AbC")
            .ShouldNotBe(AuthorizationCacheKeys.Identity("https://login.example.com", "abc"));
    }

    [Fact]
    public void UserContext_WithNoApplication_DiffersFromEveryApplication()
    {
        var none = AuthorizationCacheKeys.UserContext(Dana, applicationId: null);

        none.ShouldNotBe(AuthorizationCacheKeys.UserContext(Dana, Platform));
        none.ShouldNotBe(AuthorizationCacheKeys.UserContext(Dana, Guid.Empty));
        none.ShouldBe(AuthorizationCacheKeys.UserContext(Dana, applicationId: null));
    }
}
