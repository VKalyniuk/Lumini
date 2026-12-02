using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Kmg.Lumini.Customer.Infrastructure.Domain;

/// <summary>
/// Design-time factory for <see cref="CustomerWriteDbContext"/> so the EF Core tools
/// (<c>dotnet ef migrations</c>) can build it without starting the host. Only the write context
/// owns migrations.
/// </summary>
public sealed class CustomerWriteDbContextFactory : DesignTimeDbContextFactoryBase<CustomerWriteDbContext>
{
    protected override string ConnectionName => "customer";

    protected override CustomerWriteDbContext Create(DbContextOptions<CustomerWriteDbContext> options) => new(options);
}
