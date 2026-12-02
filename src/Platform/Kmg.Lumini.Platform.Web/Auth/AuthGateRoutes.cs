namespace Kmg.Lumini.Platform.Web.Auth;

/// <summary>
/// The pages the auth gate leaves alone whatever state the caller is in.
/// </summary>
/// <remarks>
/// The invitation and reset-password pages prove themselves with the token in their link, not
/// with a session: they have to open for somebody signed out, signed in as somebody else, forced
/// to change a password, or a member of nothing. A redirect would also drop the fragment, and
/// the token with it. The forgot-password page is for somebody who cannot sign in at all.
/// </remarks>
public static class AuthGateRoutes
{
    public const string Invitation = "/invitation";

    public const string ForgotPassword = "/forgot-password";

    public const string ResetPassword = "/reset-password";

    private static readonly string[] Open = [Invitation, ForgotPassword, ResetPassword];

    public static bool IsOpen(string path)
    {
        var trimmed = path.TrimEnd('/');

        return Open.Any(open => string.Equals(trimmed, open, StringComparison.OrdinalIgnoreCase));
    }
}
