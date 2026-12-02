using Kmg.Lumini.Platform.Web.Auth;

namespace Kmg.Lumini.Platform.Web.UnitTests.Auth;

public class InvitationTokenTests
{
    [Fact]
    public void FromUri_TokenInFragment_ReturnsToken() =>
        InvitationToken.FromUri("https://lumini.example/invitation#abc-DEF_123").ShouldBe("abc-DEF_123");

    [Fact]
    public void FromUri_NoFragment_ReturnsNull() =>
        InvitationToken.FromUri("https://lumini.example/invitation").ShouldBeNull();

    [Theory]
    [InlineData("https://lumini.example/invitation#")]
    [InlineData("https://lumini.example/invitation#   ")]
    public void FromUri_EmptyFragment_ReturnsNull(string uri) =>
        InvitationToken.FromUri(uri).ShouldBeNull();
}
