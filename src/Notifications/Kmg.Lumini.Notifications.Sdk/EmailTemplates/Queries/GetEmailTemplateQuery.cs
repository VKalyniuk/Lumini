using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Queries;

namespace Kmg.Lumini.Notifications.Sdk.EmailTemplates.Queries;

/// <summary>
/// The text the caller's active organization sends one kind of email with, or <c>null</c> for a
/// kind that is not defined. A defined kind always answers: its default, when nobody on the path
/// overrides it.
/// </summary>
/// <remarks>Acts in the active organization, as every template request does (spec 027).</remarks>
[RequiresPermission(EntityType.EmailTemplate, AccessType.Read)]
public class GetEmailTemplateQuery : IQuery<EmailTemplateDto?>, IOrganizationScopedRequest
{
    public EmailTemplateKind Kind { get; set; }

    Guid? IOrganizationScopedRequest.TargetOrganizationId => null;
}
