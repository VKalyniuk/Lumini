using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.LeadGenSearch.Application.Businesses.ReadModels;
using Kmg.Lumini.LeadGenSearch.Application.Database;
using Kmg.Lumini.LeadGenSearch.Application.Leads.ReadModels;
using Kmg.Lumini.LeadGenSearch.Application.Searches.ReadModels;
using Microsoft.EntityFrameworkCore;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.Database;

/// <summary>
/// Read-side (query) DbContext for the LeadGenSearch service: no tracking, never writes. Implements
/// <see cref="IReadDb"/> so query handlers compose its read models as <see cref="IQueryable{T}"/>.
/// </summary>
public sealed class LeadGenSearchReadDbContext(DbContextOptions<LeadGenSearchReadDbContext> options)
    : ReadDbContext(options), IReadDb
{
    public IQueryable<SearchReadModel> Searches => Set<SearchReadModel>();

    public IQueryable<SearchResultReadModel> SearchResults => Set<SearchResultReadModel>();

    public IQueryable<BusinessIdentityReadModel> BusinessIdentities => Set<BusinessIdentityReadModel>();

    public IQueryable<LeadReadModel> Leads => Set<LeadReadModel>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(LeadGenSearchSchema.Name);
        modelBuilder.ApplyReadModelConfigurations(typeof(LeadGenSearchReadDbContext).Assembly);
    }
}
