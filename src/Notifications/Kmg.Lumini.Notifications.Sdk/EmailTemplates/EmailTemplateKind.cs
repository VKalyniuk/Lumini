namespace Kmg.Lumini.Notifications.Sdk.EmailTemplates;

/// <summary>
/// The kinds of email that have a template. A route names a kind by its member name
/// (<c>/api/email-templates/Invitation</c>).
/// </summary>
/// <remarks>
/// Mirrors the Notifications domain's own kind, which a unit test pins by value and name.
/// </remarks>
public enum EmailTemplateKind
{
    Invitation = 1,

    PasswordReset = 2,
}
