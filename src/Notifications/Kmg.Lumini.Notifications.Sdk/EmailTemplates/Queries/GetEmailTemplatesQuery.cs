using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Queries;

namespace Kmg.Lumini.Notifications.Sdk.EmailTemplates.Queries;

/// <summary>
/// Every kind of email, and where the caller's active organization's text for it comes from
/// (spec 027).
/// </summary>
/// <remarks>A list page: it follows the active organization, and the request acts there.</remarks>
[RequiresPermission(EntityType.EmailTemplate, AccessType.Read)]
public class GetEmailTemplatesQuery : IQuery<IReadOnlyList<EmailTemplateSummaryDto>>, IOrganizationScopedRequest
{
    Guid? IOrganizationScopedRequest.TargetOrganizationId => null;
}
