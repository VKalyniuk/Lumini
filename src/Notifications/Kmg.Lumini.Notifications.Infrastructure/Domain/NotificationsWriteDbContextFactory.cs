using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Kmg.Lumini.Notifications.Infrastructure.Domain;

/// <summary>
/// Design-time factory for <see cref="NotificationsWriteDbContext"/> so the EF Core tools
/// (<c>dotnet ef migrations</c>) can build it without starting the host.
/// </summary>
public sealed class NotificationsWriteDbContextFactory : DesignTimeDbContextFactoryBase<NotificationsWriteDbContext>
{
    protected override string ConnectionName => "notifications";

    protected override NotificationsWriteDbContext Create(DbContextOptions<NotificationsWriteDbContext> options) => new(options);
}
