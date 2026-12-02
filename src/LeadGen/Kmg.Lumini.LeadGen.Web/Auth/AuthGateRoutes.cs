namespace Kmg.Lumini.LeadGen.Web.Auth;

/// <summary>
/// The pages the auth gate leaves alone whatever state the caller is in, and where it sends
/// everybody else.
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

    /// <summary>
    /// Where the gate sends somebody in <paramref name="status"/> who asked for
    /// <paramref name="path"/>, or <c>null</c> to leave them there. The sign-in, forced-change and
    /// no-access screens are themselves reachable in the state that demands them, or nobody could
    /// ever leave it; somebody able to work, or waiting on a retry, has no business on them.
    /// </summary>
    public static string? RedirectFor(AuthStatus status, string path)
    {
        var trimmed = path.TrimEnd('/');

        if (IsOpen(trimmed) || status == AuthStatus.Unknown)
        {
            return null;
        }

        var destination = status switch
        {
            AuthStatus.SignedOut => "/sign-in",
            AuthStatus.MustChangePassword => "/change-password",
            AuthStatus.NoAccess => "/no-access",
            _ => null
        };

        if (destination is null)
        {
            return IsStatusScreen(trimmed) ? "/" : null;
        }

        return string.Equals(trimmed, destination, StringComparison.OrdinalIgnoreCase) ? null : destination;
    }

    /// <summary>
    /// Whether the gate shows the retry panel instead of <paramref name="path"/>: the user's context
    /// could not be loaded, so no product page may act as if it knew what they hold. The open pages
    /// still render, since they never needed the context.
    /// </summary>
    public static bool ShowsContextError(AuthStatus status, string path) =>
        status == AuthStatus.ContextUnavailable && !IsOpen(path);

    private static bool IsStatusScreen(string path) =>
        path.Equals("/sign-in", StringComparison.OrdinalIgnoreCase)
        || path.Equals("/change-password", StringComparison.OrdinalIgnoreCase)
        || path.Equals("/no-access", StringComparison.OrdinalIgnoreCase);
}
