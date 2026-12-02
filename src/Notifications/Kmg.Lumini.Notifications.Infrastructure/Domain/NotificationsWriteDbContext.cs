using Kmg.Lumini.BuildingBlocks.Infrastructure.Messaging.Persistence;
using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.Notifications.Domain.Emails;
using Kmg.Lumini.Notifications.Domain.Templates;
using Microsoft.EntityFrameworkCore;

namespace Kmg.Lumini.Notifications.Infrastructure.Domain;

/// <summary>
/// Write-side (command) DbContext for the Notifications service. Owns the service's schema and
/// migrations; write-side configurations (marked <see cref="IWriteModelConfiguration"/>) in this
/// assembly are applied automatically.
/// </summary>
public sealed class NotificationsWriteDbContext(DbContextOptions<NotificationsWriteDbContext> options)
    : WriteDbContext(options)
{
    public DbSet<EmailDelivery> EmailDeliveries => Set<EmailDelivery>();

    public DbSet<EmailTemplate> EmailTemplates => Set<EmailTemplate>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(NotificationsSchema.Name);
        modelBuilder.ApplyWriteModelConfigurations(typeof(NotificationsWriteDbContext).Assembly);

        // Notifications consumes: its inbox lives in its own schema, beside the deliveries its
        // handlers record.
        modelBuilder.ApplyInbox();
    }
}
