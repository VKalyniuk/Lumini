namespace Kmg.Lumini.BuildingBlocks.Infrastructure.Messaging;

/// <summary>
/// Where a consuming service records the messages its handlers have handled: its
/// <c>inbox_messages</c> table, keyed by message id and handler, written through its write context.
/// </summary>
/// <remarks>
/// A port, so the dispatcher is tested without a database. The broker delivers at least once; the
/// inbox is what makes a handler run once.
/// </remarks>
public interface IInboxStore
{
    Task<bool> HasHandledAsync(Guid messageId, string handler, CancellationToken cancellationToken);

    /// <summary>
    /// Adds the record to the unit of work in progress, so it commits together with what the
    /// handler changed, or not at all.
    /// </summary>
    void Record(Guid messageId, string handler, DateTimeOffset handledAt);

    /// <summary>Deletes the records of messages handled before <paramref name="cutoff"/>.</summary>
    Task DeleteHandledBeforeAsync(DateTimeOffset cutoff, CancellationToken cancellationToken);
}
