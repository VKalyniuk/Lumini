using Kmg.Lumini.BuildingBlocks.Bff.Infrastructure.Sessions;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Kmg.Lumini.BuildingBlocks.Bff.Infrastructure;

/// <summary>
/// The BFF layer's database: sessions, and the Data Protection keys ASP.NET Core keeps for
/// whatever asks it for a protector.
/// </summary>
/// <remarks>
/// Not a <c>WriteDbContext</c>: nothing here is an aggregate, there are no domain events to
/// dispatch, and there is no command pipeline to commit once per request. It owns the
/// migrations for the <c>bff</c> schema.
///
/// The session does not depend on the keys: the browser's token is random and only its hash
/// is stored. The keys live here so anything protected by one replica is readable by another
/// and survives a deployment. They are <b>not</b> encrypted at rest unless the host configures
/// <c>ProtectKeysWith*</c>; that is a deployment decision, recorded rather than assumed.
/// </remarks>
public sealed class BffDbContext(DbContextOptions<BffDbContext> options)
    : DbContext(options), IDataProtectionKeyContext
{
    internal DbSet<SessionRow> Sessions => Set<SessionRow>();

    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(BffSchema.Name);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BffDbContext).Assembly);
    }
}
