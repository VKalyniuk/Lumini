using System.Net;

namespace Kmg.Lumini.LeadGen.Web.Auth;

/// <summary>What the account pages say when a request fails, by the status it was answered with.</summary>
/// <remarks>
/// The account-flow subset of Platform.Web's <c>UserMessages</c>, with the same texts: LeadGen has
/// no user administration, so the messages for it are not ported.
/// </remarks>
public static class AccountMessages
{
    /// <summary>
    /// A sign-in that failed for any reason but the password, access or throttling: a server
    /// fault, the network, a timeout. It says nothing about the credentials or the account.
    /// </summary>
    public const string SignInUnavailable = "Sign-in is temporarily unavailable. Try again.";

    /// <summary>
    /// An account request that failed with no more specific text, including a write whose
    /// follow-up refresh failed: that does not prove the write was undone.
    /// </summary>
    public const string RequestFailed = "The request could not be completed. Try again.";

    /// <summary>
    /// A new password the service refused with 400. The password policy is configured in Access and
    /// the answer carries only the status, so the text names no length or other reason.
    /// </summary>
    public const string PasswordPolicyRejected = "That password does not meet the password requirements.";

    /// <summary>
    /// The hint shown where a new password is chosen. It promises no number, because the minimum
    /// length is configured in Access and the client does not know it.
    /// </summary>
    public const string PasswordPolicyHint =
        "Choose a new password that meets your organization's password requirements.";

    /// <summary>
    /// A failed <c>POST /auth/invitation</c>. Every way a link can be wrong - unknown, used,
    /// expired, replaced by a newer one - reads the same, because the service answers them alike.
    /// </summary>
    public static string ForAcceptInvitation(HttpStatusCode? status) => status switch
    {
        HttpStatusCode.NotFound or HttpStatusCode.Conflict => InvalidInvitation,
        HttpStatusCode.BadRequest => PasswordPolicyRejected,
        HttpStatusCode.TooManyRequests => "Too many attempts. Wait a minute and try again.",
        _ => "Your password could not be set."
    };

    /// <summary>What the invitation page says for a link that cannot be used, or no link at all.</summary>
    public const string InvalidInvitation =
        "This invitation link is invalid or has expired. Ask your administrator to send a new one.";

    /// <summary>
    /// What the forgot-password page says once it has asked, whatever the answer: it names no
    /// account, because the service does not tell whether there is one.
    /// </summary>
    public const string PasswordResetSent =
        "If that address belongs to an account whose address is verified, a link to reset the "
        + "password is on its way. If no email comes, ask your administrator for help.";

    /// <summary>A failed <c>POST /auth/forgot-password</c>; an empty address is refused by the form.</summary>
    public static string ForRequestPasswordReset(HttpStatusCode? status) => status switch
    {
        HttpStatusCode.TooManyRequests => "Too many attempts. Wait a minute and try again.",
        _ => "The request could not be sent. Try again."
    };

    /// <summary>
    /// A failed <c>POST /auth/reset-password</c>. Every way a link can be wrong - unknown, used,
    /// expired, replaced by a newer one, or for an address that changed - reads the same, because
    /// the service answers them alike.
    /// </summary>
    public static string ForResetPassword(HttpStatusCode? status) => status switch
    {
        HttpStatusCode.NotFound or HttpStatusCode.Conflict => InvalidPasswordReset,
        HttpStatusCode.BadRequest => PasswordPolicyRejected,
        HttpStatusCode.TooManyRequests => "Too many attempts. Wait a minute and try again.",
        _ => "Your password could not be set."
    };

    /// <summary>What the reset-password page says for a link that cannot be used, or no link at all.</summary>
    public const string InvalidPasswordReset = "This password-reset link is invalid or has expired.";
}
