using Kmg.Lumini.Platform.Bff.Auth;
using Microsoft.AspNetCore.Http;

namespace Kmg.Lumini.Platform.Bff.UnitTests.Auth;

public class MustChangePasswordGateTests
{
    [Theory]
    [InlineData("/auth/change-password")]
    [InlineData("/auth/sign-out")]
    [InlineData("/auth/session")]
    public void MustChangePassword_BlocksEveryRouteExceptChangePasswordAndSignOut(string allowed)
    {
        // The two ways out - replace the password somebody else chose, or leave - plus the
        // route that tells the client which screen to show.
        MustChangePasswordGate.Allows(new PathString(allowed), mustChangePassword: true).ShouldBeTrue();

        foreach (var blocked in new[]
                 {
                     "/api/users/me",
                     "/api/roles",
                     "/auth/change-email",
                     "/auth/users/c1000000-0000-0000-0000-000000000001/password"
                 })
        {
            MustChangePasswordGate.Allows(new PathString(blocked), mustChangePassword: true)
                .ShouldBeFalse($"{blocked} should be blocked while a password change is outstanding");
        }
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/index.html")]
    [InlineData("/_framework/blazor.webassembly.js")]
    public void MustChangePassword_LeavesTheApplicationsOwnFilesAlone(string path)
    {
        // Blocking these too would leave somebody staring at a blank page with no way to
        // reach the screen that lets them out of it.
        MustChangePasswordGate.Allows(new PathString(path), mustChangePassword: true).ShouldBeTrue();
    }

    [Theory]
    [InlineData("/api/users/me")]
    [InlineData("/auth/change-email")]
    public void WithNoOutstandingChange_NothingIsBlocked(string path)
    {
        MustChangePasswordGate.Allows(new PathString(path), mustChangePassword: false).ShouldBeTrue();
    }

    [Fact]
    public void Allows_InvitationRouteWhileMustChangePassword_ReturnsTrue()
    {
        // The token is the proof there, not the session: somebody invited after the fact may
        // still hold a session that is forced to change its password.
        MustChangePasswordGate.Allows(new PathString("/auth/invitation"), mustChangePassword: true).ShouldBeTrue();
    }

    [Fact]
    public void Allows_ForgotPasswordRouteWhileMustChangePassword_ReturnsTrue() =>
        MustChangePasswordGate.Allows(new PathString("/auth/forgot-password"), mustChangePassword: true).ShouldBeTrue();

    [Fact]
    public void Allows_ResetPasswordRouteWhileMustChangePassword_ReturnsTrue() =>
        MustChangePasswordGate.Allows(new PathString("/auth/reset-password"), mustChangePassword: true).ShouldBeTrue();
}
