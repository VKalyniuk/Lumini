using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.Notifications.Application.Database;
using Kmg.Lumini.Notifications.Application.EmailTemplates.ReadModels;
using Microsoft.EntityFrameworkCore;

namespace Kmg.Lumini.Notifications.Infrastructure.Database;

/// <summary>
/// Read-side (query) DbContext for the Notifications service: no tracking, never writes, and owns
/// no migration. Implements <see cref="IReadDb"/> so query handlers compose its read models as
/// <see cref="IQueryable{T}"/>.
/// </summary>
public sealed class NotificationsReadDbContext(DbContextOptions<NotificationsReadDbContext> options)
    : ReadDbContext(options), IReadDb
{
    public IQueryable<EmailTemplateReadModel> EmailTemplates => Set<EmailTemplateReadModel>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(NotificationsSchema.Name);
        modelBuilder.ApplyReadModelConfigurations(typeof(NotificationsReadDbContext).Assembly);
    }
}
