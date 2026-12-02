namespace Kmg.Lumini.BuildingBlocks.Infrastructure.Messaging;

/// <summary>
/// Where a publishing service keeps the messages it has yet to send: its <c>outbox_messages</c>
/// table, written through its write context.
/// </summary>
/// <remarks>
/// A port, so the publisher and the relay are tested without a database. One relay pass claims a
/// batch, marks each row, and completes; the claim holds until then, so two replicas never send the
/// same row from the outbox.
/// </remarks>
public interface IOutboxStore
{
    /// <summary>
    /// Adds a row to the unit of work in progress. Nothing is written until it commits, and then the
    /// row is written in the same transaction as the change that produced it.
    /// </summary>
    void Stage(OutboxEnvelope message);

    /// <summary>
    /// Claims up to <paramref name="batchSize"/> pending rows, oldest first, until
    /// <see cref="CompleteAsync"/>. Rows another relay holds are skipped, not waited for.
    /// </summary>
    Task<IReadOnlyList<OutboxEnvelope>> ClaimPendingAsync(int batchSize, CancellationToken cancellationToken);

    /// <summary>Marks a claimed row sent: the broker has confirmed it.</summary>
    void MarkSent(Guid id, DateTimeOffset sentAt);

    /// <summary>Leaves a claimed row pending, counting the attempt and recording why it failed.</summary>
    void MarkFailed(Guid id, string error);

    /// <summary>Stores the marks and releases the claim.</summary>
    Task CompleteAsync(CancellationToken cancellationToken);

    /// <summary>Deletes the rows sent before <paramref name="cutoff"/>.</summary>
    Task DeleteSentBeforeAsync(DateTimeOffset cutoff, CancellationToken cancellationToken);
}
