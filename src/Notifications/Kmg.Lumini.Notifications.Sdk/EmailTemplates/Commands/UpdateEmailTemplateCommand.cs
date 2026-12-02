using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Commands;

namespace Kmg.Lumini.Notifications.Sdk.EmailTemplates.Commands;

/// <summary>
/// Overrides the text one kind of email is sent with for the caller's active organization: stores
/// its override, or changes it (spec 027). A template that could send a broken email is refused
/// (400) and nothing is stored; the last save wins.
/// </summary>
/// <remarks>
/// A plain command, not an <see cref="IUpdateCommand"/>: a template is addressed by its kind, not
/// a <see cref="Guid"/> id. Acts in the active organization, as every template request does.
/// </remarks>
[RequiresPermission(EntityType.EmailTemplate, AccessType.Write)]
public class UpdateEmailTemplateCommand : ICommand, IOrganizationScopedRequest
{
    public EmailTemplateKind Kind { get; set; }

    public string Subject { get; set; } = string.Empty;

    public string TextBody { get; set; } = string.Empty;

    /// <summary>The HTML alternative; empty or whitespace means none.</summary>
    public string? HtmlBody { get; set; }

    Guid? IOrganizationScopedRequest.TargetOrganizationId => null;
}
