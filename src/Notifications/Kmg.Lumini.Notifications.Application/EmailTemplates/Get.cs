using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.Notifications.Application.Database;
using Kmg.Lumini.Notifications.Domain.Templates;
using Kmg.Lumini.Notifications.Sdk.EmailTemplates;
using Kmg.Lumini.Notifications.Sdk.EmailTemplates.Queries;

namespace Kmg.Lumini.Notifications.Application.EmailTemplates;

/// <summary>
/// The text one kind of email is sent with for the caller's active organization: the override
/// nearest to it on its path to the root, or the default (spec 027). <c>null</c> only for a kind
/// that is not defined, which the endpoint answers 404.
/// </summary>
internal sealed class Get(IReadDb db, ICallerContext callerContext, IOrganizationAncestry ancestry)
    : IQueryHandler<GetEmailTemplateQuery, EmailTemplateDto?>
{
    public async Task<EmailTemplateDto?> Handle(GetEmailTemplateQuery request, CancellationToken cancellationToken)
    {
        if (TemplateKinds.ToDomain(request.Kind) is not { } kind)
        {
            return null;
        }

        var (organization, ancestors) = await TemplateScope.OfCallerAsync(callerContext, ancestry, cancellationToken);
        var path = EmailTemplateResolution.PathOf(ancestors);
        var ids = path.ToArray();

        // At most one row per organization on the path.
        var onPath = await db.EmailTemplates
            .Where(template => template.Kind == kind && ids.Contains(template.OrganizationId))
            .ToPaginatedListAsync(skip: 0, take: path.Count, cancellationToken);

        var nearest = EmailTemplateResolution.Nearest(path, onPath.Items, template => template.OrganizationId);
        var (source, sourceOrganization) = TemplateSources.Of(organization, nearest?.OrganizationId);

        if (nearest is not null)
        {
            return Dto(kind, nearest.Subject, nearest.TextBody, nearest.HtmlBody, source, sourceOrganization);
        }

        var fallback = EmailTemplateDefaults.For(kind);
        return Dto(kind, fallback.Subject, fallback.TextBody, fallback.HtmlBody, source, sourceOrganization);
    }

    private static EmailTemplateDto Dto(
        TemplateKind kind,
        string subject,
        string textBody,
        string? htmlBody,
        EmailTemplateSource source,
        Guid? sourceOrganization) =>
        new(
            TemplateKinds.ToContract(kind),
            TemplateKinds.NameOf(kind),
            subject,
            textBody,
            htmlBody,
            source,
            sourceOrganization,
            EmailTemplate.Placeholders);
}
