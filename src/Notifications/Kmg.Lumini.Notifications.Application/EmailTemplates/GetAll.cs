using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.Notifications.Application.Database;
using Kmg.Lumini.Notifications.Domain.Templates;
using Kmg.Lumini.Notifications.Sdk.EmailTemplates;
using Kmg.Lumini.Notifications.Sdk.EmailTemplates.Queries;

namespace Kmg.Lumini.Notifications.Application.EmailTemplates;

/// <summary>
/// Every kind of email, in the kinds' order, with where the caller's active organization's text
/// for it comes from: its own override, the nearest ancestor's, or the default (spec 027).
/// </summary>
/// <remarks>
/// A list page that follows the active organization, as the rule wants: it shows what this
/// organization sends, never another's.
/// </remarks>
internal sealed class GetAll(IReadDb db, ICallerContext callerContext, IOrganizationAncestry ancestry)
    : IQueryHandler<GetEmailTemplatesQuery, IReadOnlyList<EmailTemplateSummaryDto>>
{
    public async Task<IReadOnlyList<EmailTemplateSummaryDto>> Handle(
        GetEmailTemplatesQuery request,
        CancellationToken cancellationToken)
    {
        var (organization, ancestors) = await TemplateScope.OfCallerAsync(callerContext, ancestry, cancellationToken);
        var path = EmailTemplateResolution.PathOf(ancestors);
        var ids = path.ToArray();
        var kinds = Enum.GetValues<TemplateKind>();

        // At most one row per kind for each organization on the path.
        var onPath = await db.EmailTemplates
            .Where(template => ids.Contains(template.OrganizationId))
            .Select(template => new { template.Kind, template.OrganizationId })
            .ToPaginatedListAsync(skip: 0, take: kinds.Length * ids.Length, cancellationToken);

        return kinds
            .Select(kind =>
            {
                var nearest = EmailTemplateResolution.Nearest(
                    path, onPath.Items.Where(row => row.Kind == kind), row => row.OrganizationId);
                var (source, sourceOrganization) = TemplateSources.Of(organization, nearest?.OrganizationId);

                return new EmailTemplateSummaryDto(
                    TemplateKinds.ToContract(kind), TemplateKinds.NameOf(kind), source, sourceOrganization);
            })
            .ToList();
    }
}
