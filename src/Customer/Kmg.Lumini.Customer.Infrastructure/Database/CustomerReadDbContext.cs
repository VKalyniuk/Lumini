using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.Customer.Application.Database;
using Kmg.Lumini.Customer.Application.Subscriptions.ReadModels;
using Microsoft.EntityFrameworkCore;

namespace Kmg.Lumini.Customer.Infrastructure.Database;

/// <summary>
/// Read-side (query) DbContext for the Customer service: no tracking, never writes. Implements
/// <see cref="IReadDb"/> so query handlers compose its read models as <see cref="IQueryable{T}"/>.
/// </summary>
public sealed class CustomerReadDbContext(DbContextOptions<CustomerReadDbContext> options)
    : ReadDbContext(options), IReadDb
{
    public IQueryable<SubscriptionReadModel> Subscriptions => Set<SubscriptionReadModel>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(CustomerSchema.Name);
        modelBuilder.ApplyReadModelConfigurations(typeof(CustomerReadDbContext).Assembly);
    }
}
