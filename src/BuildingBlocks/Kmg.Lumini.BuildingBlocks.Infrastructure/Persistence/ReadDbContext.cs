using Microsoft.EntityFrameworkCore;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;

/// <summary>
/// Base class for a service's <b>read-side</b> DbContext — the query side of CQRS.
/// Change tracking is disabled by default (it is a projection surface, never a
/// unit of work) and saving is blocked. Bind it to a dedicated read connection
/// name so it can later be pointed at a replica without touching application code.
/// </summary>
/// <remarks>
/// Today the read and write connection names can resolve to the same physical
/// database; the split is expressed in configuration so the two sides can diverge
/// (e.g. a read replica) without code changes.
/// </remarks>
public abstract class ReadDbContext : DbContext
{
    protected ReadDbContext(DbContextOptions options)
        : base(options)
    {
        // Defence in depth: queries never need tracking on the read side, and this
        // holds regardless of how the context was constructed (host or design-time).
        ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking;
        ChangeTracker.AutoDetectChangesEnabled = false;
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess) =>
        throw new InvalidOperationException(
            "The read DbContext is read-only. Persist changes through the write DbContext (commands).");

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default) =>
        throw new InvalidOperationException(
            "The read DbContext is read-only. Persist changes through the write DbContext (commands).");
}
