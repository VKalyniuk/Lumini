using Kmg.Lumini.LeadGen.Web.Auth;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Auth;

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

    [Theory]
    [InlineData(AuthStatus.SignedOut, "/", "/sign-in")]
    [InlineData(AuthStatus.MustChangePassword, "/", "/change-password")]
    [InlineData(AuthStatus.NoAccess, "/", "/no-access")]
    [InlineData(AuthStatus.MustChangePassword, "/sign-in", "/change-password")]
    [InlineData(AuthStatus.NoAccess, "/sign-in", "/no-access")]
    public void RedirectFor_StatusDemandingAScreen_SendsThere(AuthStatus status, string path, string destination) =>
        AuthGateRoutes.RedirectFor(status, path).ShouldBe(destination);

    [Theory]
    [InlineData(AuthStatus.SignedOut, "/sign-in")]
    [InlineData(AuthStatus.MustChangePassword, "/change-password/")]
    [InlineData(AuthStatus.NoAccess, "/No-Access")]
    public void RedirectFor_AlreadyOnDemandedScreen_StaysPut(AuthStatus status, string path) =>
        AuthGateRoutes.RedirectFor(status, path).ShouldBeNull();

    [Theory]
    [InlineData(AuthStatus.Ready, "/sign-in")]
    [InlineData(AuthStatus.Ready, "/no-access")]
    [InlineData(AuthStatus.ContextUnavailable, "/sign-in")]
    [InlineData(AuthStatus.ContextUnavailable, "/change-password")]
    public void RedirectFor_ReadyOrContextUnavailableOnStatusScreen_GoesHome(AuthStatus status, string path) =>
        AuthGateRoutes.RedirectFor(status, path).ShouldBe("/");

    [Theory]
    [InlineData(AuthStatus.Ready, "/")]
    [InlineData(AuthStatus.ContextUnavailable, "/")]
    [InlineData(AuthStatus.Unknown, "/")]
    public void RedirectFor_ReadyContextUnavailableOrUnknownElsewhere_StaysPut(AuthStatus status, string path) =>
        AuthGateRoutes.RedirectFor(status, path).ShouldBeNull();

    [Theory]
    [InlineData(AuthStatus.SignedOut)]
    [InlineData(AuthStatus.MustChangePassword)]
    [InlineData(AuthStatus.NoAccess)]
    [InlineData(AuthStatus.Ready)]
    [InlineData(AuthStatus.ContextUnavailable)]
    public void RedirectFor_OpenPage_StaysPut(AuthStatus status) =>
        AuthGateRoutes.RedirectFor(status, "/reset-password").ShouldBeNull();

    [Fact]
    public void ShowsContextError_ContextUnavailableOnProductPage_ReturnsTrue() =>
        AuthGateRoutes.ShowsContextError(AuthStatus.ContextUnavailable, "/").ShouldBeTrue();

    [Fact]
    public void ShowsContextError_ContextUnavailableOnOpenPage_ReturnsFalse() =>
        AuthGateRoutes.ShowsContextError(AuthStatus.ContextUnavailable, "/invitation").ShouldBeFalse();

    [Theory]
    [InlineData(AuthStatus.Ready)]
    [InlineData(AuthStatus.NoAccess)]
    [InlineData(AuthStatus.SignedOut)]
    public void ShowsContextError_OtherStatus_ReturnsFalse(AuthStatus status) =>
        AuthGateRoutes.ShowsContextError(status, "/").ShouldBeFalse();
}
