using System.Net;

namespace Kmg.Lumini.Platform.Web.Users;

/// <summary>What the user pages say when a request fails, by the status it was answered with.</summary>
public static class UserMessages
{
    public const string NoLongerSignedIn = "You are no longer signed in.";

    /// <summary>A failed <c>POST /api/users/invitations</c>.</summary>
    public static string ForCreate(HttpStatusCode? status) => status switch
    {
        HttpStatusCode.BadRequest => "Check the fields: a first name and an address are required.",
        HttpStatusCode.Conflict => "That address is already registered to a user.",
        HttpStatusCode.Forbidden => "You may not create users here.",
        HttpStatusCode.Unauthorized => NoLongerSignedIn,
        _ => "The user could not be created."
    };

    /// <summary>
    /// A failed <c>POST /auth/users/{userId}/password</c>. A refusal and an unknown user read
    /// the same: setting a password needs every membership of the user in reach, and saying
    /// which one was missing would say where else the user is.
    /// </summary>
    public static string ForSetPassword(HttpStatusCode? status) => status switch
    {
        HttpStatusCode.BadRequest => "That password does not meet the minimum length.",
        HttpStatusCode.Forbidden or HttpStatusCode.NotFound => "You may not set this user's password.",
        HttpStatusCode.Unauthorized => NoLongerSignedIn,
        _ => "The password could not be set."
    };

    /// <summary>
    /// A failed <c>POST /api/users/{userId}/invitation</c>. A refusal and an unknown user read the
    /// same, as for setting a password: an invitation opens the whole account.
    /// </summary>
    public static string ForResendInvitation(HttpStatusCode? status) => status switch
    {
        HttpStatusCode.Conflict => "An invitation cannot be sent: the address is already verified, or the user signs in through another provider.",
        HttpStatusCode.Forbidden or HttpStatusCode.NotFound => "You may not send this user an invitation.",
        HttpStatusCode.Unauthorized => NoLongerSignedIn,
        _ => "The invitation could not be sent."
    };

    /// <summary>
    /// A failed <c>POST /auth/invitation</c>. Every way a link can be wrong - unknown, used,
    /// expired, replaced by a newer one - reads the same, because the service answers them alike.
    /// </summary>
    public static string ForAcceptInvitation(HttpStatusCode? status) => status switch
    {
        HttpStatusCode.NotFound or HttpStatusCode.Conflict => InvalidInvitation,
        HttpStatusCode.BadRequest => "That password does not meet the minimum length.",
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
        HttpStatusCode.BadRequest => "That password does not meet the minimum length.",
        HttpStatusCode.TooManyRequests => "Too many attempts. Wait a minute and try again.",
        _ => "Your password could not be set."
    };

    /// <summary>What the reset-password page says for a link that cannot be used, or no link at all.</summary>
    public const string InvalidPasswordReset = "This password-reset link is invalid or has expired.";

    /// <summary>What a membership change refused, or aimed at nothing, says: the service answers both alike.</summary>
    public const string MembershipsRefused = "You may not change this user's memberships.";

    /// <summary>What a role change refused, or aimed at nothing, says: the service answers both alike.</summary>
    public const string RolesRefused = "You may not change this user's roles.";

    /// <summary>
    /// A failed read of a user's memberships, or of the roles on one, shown in the section while
    /// the user's fields stay shown.
    /// </summary>
    public static string ForReadMemberships(HttpStatusCode? status) => status switch
    {
        HttpStatusCode.Forbidden or HttpStatusCode.NotFound => "This user's memberships are not yours to see.",
        HttpStatusCode.Unauthorized => NoLongerSignedIn,
        _ => "The memberships could not be loaded."
    };

    /// <summary>
    /// A failed read of a dialog's choices: the applications "Add membership" offers, or the
    /// roles "Add role" offers (<paramref name="forRoles"/>).
    /// </summary>
    public static string ForReadMembershipChoices(HttpStatusCode? status, bool forRoles) => status switch
    {
        HttpStatusCode.Forbidden or HttpStatusCode.NotFound => forRoles ? RolesRefused : MembershipsRefused,
        HttpStatusCode.Unauthorized => NoLongerSignedIn,
        _ => "The list could not be loaded."
    };

    /// <summary>A failed <c>POST /api/users/{userId}/memberships</c>.</summary>
    public static string ForAddMembership(HttpStatusCode? status, string? serverMessage) =>
        ForChange(status, serverMessage, MembershipsRefused, "The membership could not be added.");

    /// <summary>
    /// A failed <c>PUT /api/users/{userId}/memberships/{applicationId}</c>. Unlike the other
    /// changes, a 403 here can carry a reason the caller can act on - keeping roles needs
    /// <c>Role</c> <c>Write</c>, or a role from above them only moves down - so it is shown.
    /// </summary>
    public static string ForMoveMembership(HttpStatusCode? status, string? serverMessage) =>
        status == HttpStatusCode.Forbidden && !string.IsNullOrWhiteSpace(serverMessage)
            ? serverMessage
            : ForChange(status, serverMessage, MembershipsRefused, "The membership could not be moved.");

    /// <summary>A failed <c>DELETE /api/users/{userId}/memberships/{applicationId}</c>.</summary>
    public static string ForRemoveMembership(HttpStatusCode? status, string? serverMessage) =>
        ForChange(status, serverMessage, MembershipsRefused, "The membership could not be removed.");

    /// <summary>A failed <c>POST /api/users/{userId}/memberships/{applicationId}/roles</c>.</summary>
    public static string ForAssignRole(HttpStatusCode? status, string? serverMessage) =>
        ForChange(status, serverMessage, RolesRefused, "The role could not be assigned.");

    /// <summary>A failed <c>DELETE /api/users/{userId}/memberships/{applicationId}/roles/{roleId}</c>.</summary>
    public static string ForRemoveRole(HttpStatusCode? status, string? serverMessage) =>
        ForChange(status, serverMessage, RolesRefused, "The role could not be removed.");

    // A 409 is a business rule or a race lost at commit, and its message already says which and
    // what to do; out of reach and not there read alike, as the service answers them.
    private static string ForChange(HttpStatusCode? status, string? serverMessage, string refused, string general) => status switch
    {
        HttpStatusCode.Conflict => string.IsNullOrWhiteSpace(serverMessage) ? general : serverMessage,
        HttpStatusCode.Forbidden or HttpStatusCode.NotFound => refused,
        HttpStatusCode.Unauthorized => NoLongerSignedIn,
        _ => general
    };

    /// <summary>
    /// A failed read of one user. The gate answers 403 for a user out of reach and the service
    /// 404 for one that is not there; the page does not say which.
    /// </summary>
    public static string ForRead(HttpStatusCode? status) => status switch
    {
        HttpStatusCode.Forbidden or HttpStatusCode.NotFound => "This user does not exist, or is not yours to see.",
        _ => "The user could not be loaded."
    };
}
