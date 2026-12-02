namespace Kmg.Lumini.Notifications.Sdk.EmailTemplates;

/// <summary>
/// The text the active organization sends one kind of email with: its own override, the nearest
/// ancestor's, or the default (spec 027).
/// </summary>
/// <param name="Name">The kind's display name.</param>
/// <param name="HtmlBody">The HTML alternative, or <c>null</c> when the email has none.</param>
/// <param name="Source">Whether the text is this organization's, an ancestor's, or the default.</param>
/// <param name="SourceOrganizationId">The organization whose override is shown; <c>null</c> for the default.</param>
/// <param name="Placeholders">The placeholder names a template may hold, written <c>{{Name}}</c>.</param>
public record EmailTemplateDto(
    EmailTemplateKind Kind,
    string Name,
    string Subject,
    string TextBody,
    string? HtmlBody,
    EmailTemplateSource Source,
    Guid? SourceOrganizationId,
    IReadOnlyList<string> Placeholders);
