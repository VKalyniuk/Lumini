using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.Messaging.Persistence;

/// <summary>
/// The outbox in the service's own schema, through its write context.
/// </summary>
/// <remarks>
/// <see cref="Stage"/> only adds to the change tracker, so the row commits with the command. A relay
/// pass claims its rows inside a transaction with <c>FOR UPDATE SKIP LOCKED</c> - another replica
/// skips them rather than waiting or sending them too - and <see cref="CompleteAsync"/> stores the
/// marks and commits. A pass that fails before then rolls back, and its rows stay pending.
/// </remarks>
internal sealed class EfOutboxStore(WriteDbContext context) : IOutboxStore
{
    private IDbContextTransaction? _transaction;

    public void Stage(OutboxEnvelope message) =>
        context.Set<OutboxMessage>().Add(new OutboxMessage
        {
            Id = message.Id,
            Type = message.Type,
            Payload = message.Payload,
            OccurredAt = message.OccurredAt,
        });

    public async Task<IReadOnlyList<OutboxEnvelope>> ClaimPendingAsync(int batchSize, CancellationToken cancellationToken)
    {
        // A retried pass starts over: nothing it tracked before is still true.
        context.ChangeTracker.Clear();
        _transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        // The table name comes from the EF model, never from input; the batch size is a parameter.
        var sql = "SELECT * FROM " + Table() + " WHERE sent_at IS NULL ORDER BY occurred_at LIMIT {0} FOR UPDATE SKIP LOCKED";
        var rows = await context.Set<OutboxMessage>()
            .FromSqlRaw(sql, batchSize)
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new OutboxEnvelope(row.Id, row.Type, row.Payload, row.OccurredAt))
            .ToList();
    }

    public void MarkSent(Guid id, DateTimeOffset sentAt) => Tracked(id).SentAt = sentAt;

    public void MarkFailed(Guid id, string error)
    {
        var row = Tracked(id);
        row.Attempts++;
        row.LastError = error;
    }

    public async Task CompleteAsync(CancellationToken cancellationToken)
    {
        await context.SaveChangesAsync(cancellationToken);

        if (_transaction is not null)
        {
            await _transaction.CommitAsync(cancellationToken);
            await _transaction.DisposeAsync();
            _transaction = null;
        }
    }

    public Task DeleteSentBeforeAsync(DateTimeOffset cutoff, CancellationToken cancellationToken) =>
        context.Set<OutboxMessage>()
            .Where(row => row.SentAt != null && row.SentAt < cutoff)
            .ExecuteDeleteAsync(cancellationToken);

    private OutboxMessage Tracked(Guid id) =>
        context.Set<OutboxMessage>().Local.Single(row => row.Id == id);

    private string Table()
    {
        var entity = context.Model.FindEntityType(typeof(OutboxMessage))
            ?? throw new InvalidOperationException("The outbox is not mapped; call ApplyOutbox() in OnModelCreating.");

        return $"\"{entity.GetSchema()}\".\"{entity.GetTableName()}\"";
    }
}
