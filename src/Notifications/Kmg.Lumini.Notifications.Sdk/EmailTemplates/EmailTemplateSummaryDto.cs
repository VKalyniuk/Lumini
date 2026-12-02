namespace Kmg.Lumini.Notifications.Sdk.EmailTemplates;

/// <summary>One kind of email on the templates list, as the active organization sends it.</summary>
/// <param name="Name">The kind's display name.</param>
/// <param name="Source">Whether the text is this organization's, an ancestor's, or the default.</param>
/// <param name="SourceOrganizationId">The organization whose override is sent; <c>null</c> for the default.</param>
public record EmailTemplateSummaryDto(
    EmailTemplateKind Kind,
    string Name,
    EmailTemplateSource Source,
    Guid? SourceOrganizationId);
