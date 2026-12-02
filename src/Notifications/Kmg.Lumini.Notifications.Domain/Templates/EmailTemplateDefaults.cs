namespace Kmg.Lumini.Notifications.Domain.Templates;

/// <summary>
/// The built-in text of each kind of email: what it sends until an administrator changes it,
/// and again once they restore the default (spec 026). Never persisted.
/// </summary>
/// <remarks>
/// <para>
/// These are the texts Lumini sent before templates could be edited (specs 024 and 025), with
/// placeholders where the values went. A test pins each rendering to that text, so an email
/// nobody has edited reads exactly as it did.
/// </para>
/// <para>
/// The link carries its token in the fragment, which browsers never send to a server: it stays
/// out of ingress and proxy logs, and the page reads it and posts it in a body.
/// </para>
/// </remarks>
public static class EmailTemplateDefaults
{
    private static readonly EmailTemplate Invitation = EmailTemplate.BuiltIn(
        TemplateKind.Invitation,
        "You're invited to Lumini",
        "Hello {{FirstName}},\n\n"
        + "You have been invited to Lumini. Open the link below to choose your password:\n\n"
        + "{{Link}}\n\n"
        + "The link works once and expires on {{ExpiresAt}}. If it has expired, ask your administrator "
        + "to send a new one.\n\n"
        + "If you did not expect this email, you can ignore it.\n",
        "<p>Hello {{FirstName}},</p>"
        + "<p>You have been invited to Lumini. Open the link below to choose your password:</p>"
        + "<p><a href=\"{{Link}}\">Choose your password</a></p>"
        + "<p>The link works once and expires on {{ExpiresAt}}. If it has expired, ask your administrator "
        + "to send a new one.</p>"
        + "<p>If you did not expect this email, you can ignore it.</p>");

    private static readonly EmailTemplate PasswordReset = EmailTemplate.BuiltIn(
        TemplateKind.PasswordReset,
        "Reset your Lumini password",
        "Hello {{FirstName}},\n\n"
        + "Somebody asked to reset your Lumini password. Open the link below to choose a new one:\n\n"
        + "{{Link}}\n\n"
        + "The link works once and expires on {{ExpiresAt}}. If it has expired, ask for a new one on "
        + "the sign-in page.\n\n"
        + "If you did not ask for this, ignore this email; your password has not changed.\n",
        "<p>Hello {{FirstName}},</p>"
        + "<p>Somebody asked to reset your Lumini password. Open the link below to choose a new one:</p>"
        + "<p><a href=\"{{Link}}\">Choose a new password</a></p>"
        + "<p>The link works once and expires on {{ExpiresAt}}. If it has expired, ask for a new one on "
        + "the sign-in page.</p>"
        + "<p>If you did not ask for this, ignore this email; your password has not changed.</p>");

    /// <summary>The built-in template for <paramref name="kind"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="kind"/> is not a defined kind.</exception>
    public static EmailTemplate For(TemplateKind kind) => kind switch
    {
        TemplateKind.Invitation => Invitation,
        TemplateKind.PasswordReset => PasswordReset,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "There is no default for this kind of email."),
    };
}
