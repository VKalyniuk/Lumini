using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.Notifications.Application.EmailTemplates;
using Kmg.Lumini.Notifications.Domain.Templates;
using Microsoft.EntityFrameworkCore;

namespace Kmg.Lumini.Notifications.Infrastructure.Domain.Templates;

/// <summary>EF Core write-side repository for the <see cref="EmailTemplate"/> aggregate.</summary>
internal sealed class EmailTemplateRepository(NotificationsWriteDbContext context)
    : Repository<NotificationsWriteDbContext, EmailTemplate, EmailTemplateId>(context), IEmailTemplateRepository
{
    public Task<EmailTemplate?> GetAsync(Guid organizationId, TemplateKind kind, CancellationToken cancellationToken = default) =>
        Set.FirstOrDefaultAsync(
            template => template.OrganizationId == organizationId && template.Kind == kind,
            cancellationToken);

    public async Task<IReadOnlyList<EmailTemplate>> ListForAsync(
        TemplateKind kind,
        IReadOnlyCollection<Guid> organizationIds,
        CancellationToken cancellationToken = default)
    {
        var ids = organizationIds.ToArray();

        return await Set
            .Where(template => template.Kind == kind && ids.Contains(template.OrganizationId))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<EmailTemplate>> ListByOrganizationAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default) =>
        await Set.Where(template => template.OrganizationId == organizationId).ToListAsync(cancellationToken);
}
