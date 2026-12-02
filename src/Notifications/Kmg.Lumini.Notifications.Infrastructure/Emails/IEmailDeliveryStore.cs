using Kmg.Lumini.Notifications.Domain.Emails;

namespace Kmg.Lumini.Notifications.Infrastructure.Emails;

/// <summary>
/// Where the delivery relay finds what to send: the <c>email_deliveries</c> table, through the write
/// context.
/// </summary>
/// <remarks>
/// A port, so the relay is tested without a database. Each claim opens a transaction of its own and
/// holds its row until <see cref="CompleteAsync"/>, so the row is locked for the whole send and a
/// second replica skips it rather than send it too.
/// </remarks>
public interface IEmailDeliveryStore
{
    /// <summary>
    /// Begins a transaction and claims the pending delivery due longest ago, if any is due at
    /// <paramref name="now"/>; a delivery another relay holds is skipped, not waited for. Returns
    /// <c>null</c>, holding nothing, when none is due.
    /// </summary>
    Task<EmailDelivery?> ClaimNextDueAsync(DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>Stores what became of the claimed delivery, commits, and releases the claim.</summary>
    Task CompleteAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Deletes the sent deliveries sent before <paramref name="sentBefore"/> and the failed ones
    /// failed before <paramref name="failedBefore"/>.
    /// </summary>
    Task DeleteFinishedAsync(DateTimeOffset sentBefore, DateTimeOffset failedBefore, CancellationToken cancellationToken);
}
