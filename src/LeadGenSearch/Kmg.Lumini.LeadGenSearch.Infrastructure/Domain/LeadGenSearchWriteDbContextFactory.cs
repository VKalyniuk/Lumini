using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.Domain;

/// <summary>
/// Design-time factory for <see cref="LeadGenSearchWriteDbContext"/> so the EF Core tools
/// (<c>dotnet ef migrations</c>) can build it without starting the host. Only the write context
/// owns migrations.
/// </summary>
public sealed class LeadGenSearchWriteDbContextFactory : DesignTimeDbContextFactoryBase<LeadGenSearchWriteDbContext>
{
    protected override string ConnectionName => "leadgensearch";

    protected override LeadGenSearchWriteDbContext Create(DbContextOptions<LeadGenSearchWriteDbContext> options) => new(options);
}
