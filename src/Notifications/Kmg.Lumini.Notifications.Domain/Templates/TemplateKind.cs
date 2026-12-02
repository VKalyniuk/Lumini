namespace Kmg.Lumini.Notifications.Domain.Templates;

/// <summary>
/// The kinds of email that have a template: one per kind, for the whole platform (spec 026).
/// </summary>
/// <remarks>
/// The values are stored and must stay equal to the Sdk's <c>EmailTemplateKind</c>, which a
/// unit test pins by value and name. A new email adds its kind, its default and its
/// placeholders in its own spec.
/// </remarks>
public enum TemplateKind
{
    Invitation = 1,

    PasswordReset = 2,
}
