using Kmg.Lumini.Notifications.Domain.Emails;
using Kmg.Lumini.Notifications.Infrastructure.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Kmg.Lumini.Notifications.Infrastructure.Emails;

/// <summary>The deliveries in the service's own schema, through its write context.</summary>
/// <remarks>
/// Each claim begins a transaction and takes its row with <c>FOR UPDATE SKIP LOCKED</c>, so the row
/// stays locked while the email is sent and another replica skips it rather than wait or send it
/// too. <see cref="CompleteAsync"/> saves the delivery's new state and commits. A pass that fails
/// before then rolls back, and the delivery stays as it was.
/// </remarks>
internal sealed class EfEmailDeliveryStore(NotificationsWriteDbContext context) : IEmailDeliveryStore
{
    private IDbContextTransaction? _transaction;

    public async Task<EmailDelivery?> ClaimNextDueAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        // Each claim starts over: what an earlier one tracked is committed and done with.
        context.ChangeTracker.Clear();
        _transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        // The table and column names come from the EF model, never from input; the time is a parameter.
        var sql = "SELECT * FROM " + Table()
            + " WHERE status = 'Pending' AND next_attempt_at <= {0}"
            + " ORDER BY next_attempt_at LIMIT 1 FOR UPDATE SKIP LOCKED";
        var claimed = (await context.EmailDeliveries.FromSqlRaw(sql, now).ToListAsync(cancellationToken))
            .SingleOrDefault();

        if (claimed is null)
        {
            await EndTransactionAsync(cancellationToken);
        }

        return claimed;
    }

    public async Task CompleteAsync(CancellationToken cancellationToken)
    {
        await context.SaveChangesAsync(cancellationToken);
        await EndTransactionAsync(cancellationToken);
    }

    public Task DeleteFinishedAsync(DateTimeOffset sentBefore, DateTimeOffset failedBefore, CancellationToken cancellationToken) =>
        context.EmailDeliveries
            .Where(delivery =>
                (delivery.Status == EmailDeliveryStatus.Sent && delivery.SentAt < sentBefore)
                || (delivery.Status == EmailDeliveryStatus.Failed && delivery.FailedAt < failedBefore))
            .ExecuteDeleteAsync(cancellationToken);

    private async Task EndTransactionAsync(CancellationToken cancellationToken)
    {
        if (_transaction is null)
        {
            return;
        }

        await _transaction.CommitAsync(cancellationToken);
        await _transaction.DisposeAsync();
        _transaction = null;
    }

    private string Table()
    {
        var entity = context.Model.FindEntityType(typeof(EmailDelivery))
            ?? throw new InvalidOperationException("EmailDelivery is not mapped.");

        return $"\"{entity.GetSchema()}\".\"{entity.GetTableName()}\"";
    }
}
