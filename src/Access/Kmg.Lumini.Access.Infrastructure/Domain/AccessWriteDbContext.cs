using Kmg.Lumini.BuildingBlocks.Infrastructure.Messaging.Persistence;
using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Roles;
using Kmg.Lumini.Access.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace Kmg.Lumini.Access.Infrastructure.Domain;

/// <summary>
/// Write-side (command) DbContext for the Access service. Owns the service's
/// schema and migrations. Expose a <c>DbSet</c> per aggregate as the domain model
/// grows; write-side <c>IEntityTypeConfiguration</c>s (marked
/// <see cref="IWriteModelConfiguration"/>) in this assembly are applied automatically.
/// </summary>
public sealed class AccessWriteDbContext(DbContextOptions<AccessWriteDbContext> options)
    : WriteDbContext(options)
{
    public DbSet<User> Users => Set<User>();

    public DbSet<Organization> Organizations => Set<Organization>();

    public DbSet<OrganizationClosure> OrganizationClosures => Set<OrganizationClosure>();

    public DbSet<Kmg.Lumini.Access.Domain.Applications.Application> Applications =>
        Set<Kmg.Lumini.Access.Domain.Applications.Application>();

    public DbSet<Role> Roles => Set<Role>();

    public DbSet<RoleAccess> RoleAccesses => Set<RoleAccess>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(AccessSchema.Name);
        modelBuilder.ApplyWriteModelConfigurations(typeof(AccessWriteDbContext).Assembly);

        // Access publishes: its outbox lives in its own schema, beside the changes it reports.
        modelBuilder.ApplyOutbox();
    }
}
