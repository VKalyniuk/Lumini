using Microsoft.EntityFrameworkCore;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;

/// <summary>
/// Base class for a service's <b>write-side</b> DbContext — the command side of
/// CQRS. It tracks changes and (when registered via <c>AddWriteDbContext</c>)
/// dispatches queued domain events as part of <c>SaveChanges</c>. The command
/// pipeline commits it once per command via <c>CommitUnitOfWorkBehavior</c>, so
/// handlers never call <c>SaveChanges</c> themselves.
/// </summary>
/// <remarks>
/// Derive a per-service context, expose <c>DbSet</c>s for the aggregates it owns,
/// and override <see cref="DbContext.OnModelCreating"/> to set the service schema
/// and apply entity configurations, e.g.:
/// <code>
/// protected override void OnModelCreating(ModelBuilder modelBuilder)
/// {
///     modelBuilder.HasDefaultSchema("customer");
///     modelBuilder.ApplyWriteModelConfigurations(typeof(AccessWriteDbContext).Assembly);
/// }
/// </code>
/// Reporting reads belong on the read context, not here.
/// </remarks>
public abstract class WriteDbContext : DbContext
{
    protected WriteDbContext(DbContextOptions options)
        : base(options)
    {
    }
}
