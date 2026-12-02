using Kmg.Lumini.BuildingBlocks.Infrastructure.Messaging.Persistence;
using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.Customer.Domain.Subscriptions;
using Microsoft.EntityFrameworkCore;

namespace Kmg.Lumini.Customer.Infrastructure.Domain;

/// <summary>
/// Write-side (command) DbContext for the Customer service. Owns the service's schema and
/// migrations; write-side configurations (marked <see cref="IWriteModelConfiguration"/>) in this
/// assembly are applied automatically.
/// </summary>
public sealed class CustomerWriteDbContext(DbContextOptions<CustomerWriteDbContext> options)
    : WriteDbContext(options)
{
    public DbSet<Subscription> Subscriptions => Set<Subscription>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(CustomerSchema.Name);
        modelBuilder.ApplyWriteModelConfigurations(typeof(CustomerWriteDbContext).Assembly);

        // Customer consumes: its inbox lives in its own schema, beside the changes its handlers make.
        modelBuilder.ApplyInbox();
    }
}
