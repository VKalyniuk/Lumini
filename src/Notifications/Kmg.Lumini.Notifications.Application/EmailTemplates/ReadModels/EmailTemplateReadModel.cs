using Kmg.Lumini.Notifications.Domain.Templates;

namespace Kmg.Lumini.Notifications.Application.EmailTemplates.ReadModels;

/// <summary>Read-side projection of an <c>email_templates</c> row: one organization's override of one kind.</summary>
public sealed class EmailTemplateReadModel
{
    public Guid Id { get; init; }

    public Guid OrganizationId { get; init; }

    public TemplateKind Kind { get; init; }

    public string Subject { get; init; } = string.Empty;

    public string TextBody { get; init; } = string.Empty;

    public string? HtmlBody { get; init; }
}
