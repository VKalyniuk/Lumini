namespace Kmg.Lumini.Platform.Bff.Auth;

/// <summary>
/// What somebody with an outstanding password change may still do: change it, sign out, follow
/// an invitation link, and ask for or follow a password-reset link.
/// </summary>
/// <remarks>
/// Applied to the routes that act - everything under <c>/api</c>, and the rest of
/// <c>/auth</c> - and not to the application's own files. Blocking those too would leave
/// somebody staring at a blank page with no way to reach the screen that would let them out
/// of it.
/// </remarks>
internal static class MustChangePasswordGate
{
    public const string ChangePasswordRoute = "/auth/change-password";

    public const string SignOutRoute = "/auth/sign-out";

    /// <summary>
    /// How the client learns a change is outstanding. Allowed through, because a client that
    /// cannot ask what is wrong cannot show the screen that fixes it.
    /// </summary>
    public const string SessionRoute = "/auth/session";

    /// <summary>
    /// Following an invitation link sets a password by the token alone, whoever's session the
    /// browser happens to hold - including the one a person invited after the fact is still
    /// forced to change.
    /// </summary>
    public const string InvitationRoute = "/auth/invitation";

    /// <summary>
    /// Asking for a password-reset link and following one go by the address and the token alone,
    /// whoever's session the browser happens to hold.
    /// </summary>
    public const string ForgotPasswordRoute = "/auth/forgot-password";

    /// <inheritdoc cref="ForgotPasswordRoute"/>
    public const string ResetPasswordRoute = "/auth/reset-password";

    /// <summary>Whether this request may proceed.</summary>
    public static bool Allows(PathString path, bool mustChangePassword)
    {
        if (!mustChangePassword)
        {
            return true;
        }

        if (path.StartsWithSegments(ChangePasswordRoute)
            || path.StartsWithSegments(SignOutRoute)
            || path.StartsWithSegments(SessionRoute)
            || path.StartsWithSegments(InvitationRoute)
            || path.StartsWithSegments(ForgotPasswordRoute)
            || path.StartsWithSegments(ResetPasswordRoute))
        {
            return true;
        }

        return !path.StartsWithSegments("/api") && !path.StartsWithSegments("/auth");
    }
}
