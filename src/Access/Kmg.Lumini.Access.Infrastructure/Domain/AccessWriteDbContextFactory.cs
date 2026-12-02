using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Kmg.Lumini.Access.Infrastructure.Domain;

/// <summary>
/// Design-time factory for <see cref="AccessWriteDbContext"/> so the EF Core
/// tools (<c>dotnet ef migrations</c>) can build it without starting the host.
/// Only the write context owns migrations.
/// </summary>
public sealed class AccessWriteDbContextFactory : DesignTimeDbContextFactoryBase<AccessWriteDbContext>
{
    protected override string ConnectionName => "access";

    protected override AccessWriteDbContext Create(DbContextOptions<AccessWriteDbContext> options) => new(options);
}
