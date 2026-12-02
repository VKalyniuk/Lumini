using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.Messaging.Persistence;

/// <summary>The inbox in the service's own schema, through its write context.</summary>
internal sealed class EfInboxStore(WriteDbContext context) : IInboxStore
{
    public Task<bool> HasHandledAsync(Guid messageId, string handler, CancellationToken cancellationToken) =>
        context.Set<InboxMessage>()
            .AnyAsync(row => row.MessageId == messageId && row.Handler == handler, cancellationToken);

    public void Record(Guid messageId, string handler, DateTimeOffset handledAt) =>
        context.Set<InboxMessage>().Add(new InboxMessage
        {
            MessageId = messageId,
            Handler = handler,
            HandledAt = handledAt,
        });

    public Task DeleteHandledBeforeAsync(DateTimeOffset cutoff, CancellationToken cancellationToken) =>
        context.Set<InboxMessage>()
            .Where(row => row.HandledAt < cutoff)
            .ExecuteDeleteAsync(cancellationToken);
}
