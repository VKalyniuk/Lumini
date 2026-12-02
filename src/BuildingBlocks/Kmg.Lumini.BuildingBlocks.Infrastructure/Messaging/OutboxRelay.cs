using Microsoft.Extensions.Logging;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.Messaging;

/// <summary>
/// One pass over the outbox: sends the pending rows in the order written, marking each sent only
/// after the broker confirms it, and deletes the sent rows older than the retention.
/// </summary>
/// <remarks>
/// A send that fails leaves its row pending with the attempt counted, and ends the pass, so the
/// rows after it are not sent ahead of it; the next pass, <c>Messaging:Outbox:RetryDelay</c> later,
/// tries again. Without limit: a broker that is down is no reason to lose a message. A relay that
/// stops between the broker's confirm and the mark sends the row again - delivery is at least once,
/// and the consumer's inbox absorbs it.
/// </remarks>
public sealed class OutboxRelay(
    IOutboxStore outbox,
    IMessageTransport transport,
    MessagingOptions options,
    TimeProvider time,
    ILogger<OutboxRelay> logger)
{
    /// <summary>Runs one pass and says whether every pending row it claimed was sent.</summary>
    public async Task<bool> RelayOnce(CancellationToken cancellationToken)
    {
        await outbox.DeleteSentBeforeAsync(time.GetUtcNow() - options.Retention, cancellationToken);

        var pending = await outbox.ClaimPendingAsync(options.Outbox.BatchSize, cancellationToken);
        var allSent = true;

        foreach (var message in pending)
        {
            try
            {
                await transport.SendAsync(message, cancellationToken);
            }
            catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogWarning(
                    exception,
                    "The outbox message {MessageId} ({MessageType}) could not be sent; it stays pending and is retried.",
                    message.Id,
                    message.Type);
                outbox.MarkFailed(message.Id, exception.Message);
                allSent = false;
                break;
            }

            outbox.MarkSent(message.Id, time.GetUtcNow());
        }

        await outbox.CompleteAsync(cancellationToken);

        return allSent;
    }
}
