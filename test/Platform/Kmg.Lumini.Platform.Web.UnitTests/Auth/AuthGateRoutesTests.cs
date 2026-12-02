using Kmg.Lumini.Platform.Web.Auth;

namespace Kmg.Lumini.Platform.Web.UnitTests.Auth;

public class AuthGateRoutesTests
{
    [Theory]
    [InlineData("/invitation")]
    [InlineData("/invitation/")]
    [InlineData("/Invitation")]
    public void IsOpen_InvitationPath_ReturnsTrue(string path) =>
        AuthGateRoutes.IsOpen(path).ShouldBeTrue();

    [Theory]
    [InlineData("/forgot-password")]
    [InlineData("/Forgot-Password/")]
    public void IsOpen_ForgotPasswordPath_ReturnsTrue(string path) =>
        AuthGateRoutes.IsOpen(path).ShouldBeTrue();

    [Theory]
    [InlineData("/reset-password")]
    [InlineData("/reset-password/")]
    public void IsOpen_ResetPasswordPath_ReturnsTrue(string path) =>
        AuthGateRoutes.IsOpen(path).ShouldBeTrue();

    [Theory]
    [InlineData("/")]
    [InlineData("/users")]
    [InlineData("/sign-in")]
    [InlineData("/invitations")]
    public void IsOpen_OtherPath_ReturnsFalse(string path) =>
        AuthGateRoutes.IsOpen(path).ShouldBeFalse();
}
