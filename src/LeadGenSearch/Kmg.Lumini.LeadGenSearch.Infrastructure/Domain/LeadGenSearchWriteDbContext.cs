using Kmg.Lumini.BuildingBlocks.Infrastructure.Messaging.Persistence;
using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.LeadGenSearch.Domain.Businesses;
using Kmg.Lumini.LeadGenSearch.Domain.Leads;
using Kmg.Lumini.LeadGenSearch.Domain.Searches;
using Microsoft.EntityFrameworkCore;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.Domain;

/// <summary>
/// Write-side (command) DbContext for the LeadGenSearch service. Owns the service's schema and
/// migrations; write-side configurations (marked <see cref="IWriteModelConfiguration"/>) in this
/// assembly are applied automatically, the usage counters' tables among them.
/// </summary>
public sealed class LeadGenSearchWriteDbContext(DbContextOptions<LeadGenSearchWriteDbContext> options)
    : WriteDbContext(options)
{
    public DbSet<Search> Searches => Set<Search>();

    public DbSet<BusinessIdentity> BusinessIdentities => Set<BusinessIdentity>();

    public DbSet<Lead> Leads => Set<Lead>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(LeadGenSearchSchema.Name);
        modelBuilder.ApplyWriteModelConfigurations(typeof(LeadGenSearchWriteDbContext).Assembly);

        // LeadGenSearch consumes: its inbox lives in its own schema, beside the changes its handlers make.
        modelBuilder.ApplyInbox();
    }
}
