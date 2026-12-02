namespace Kmg.Lumini.BuildingBlocks.Infrastructure.Messaging;

/// <summary>A queue as it is declared on the broker: its name and its arguments.</summary>
public sealed record QueueDeclaration(string Name, IReadOnlyDictionary<string, object?> Arguments);

/// <summary>
/// What a consuming service declares on the broker: the shared topic exchange, its queue bound to the
/// names of the messages it handles, and beside it a retry queue and a dead-letter queue.
/// </summary>
/// <remarks>
/// A message whose handler throws is rejected on <c>&lt;queue&gt;</c>, whose dead-letter target is
/// <c>&lt;queue&gt;.retry</c>; that queue holds it for <c>Messaging:Retry:Delay</c> (its TTL) and
/// dead-letters it back to <c>&lt;queue&gt;</c>. A message out of retries is published to
/// <c>&lt;queue&gt;.dead</c>, where it waits for a person. All three are durable quorum queues, and
/// the dead-letter targets go through the default exchange, which routes by queue name.
/// </remarks>
public sealed record ConsumerTopology(
    string Exchange,
    QueueDeclaration Queue,
    QueueDeclaration RetryQueue,
    QueueDeclaration DeadLetterQueue,
    IReadOnlyList<string> RoutingKeys)
{
    private const string QueueType = "x-queue-type";
    private const string DeadLetterExchange = "x-dead-letter-exchange";
    private const string DeadLetterRoutingKey = "x-dead-letter-routing-key";
    private const string MessageTtl = "x-message-ttl";

    /// <summary>The default exchange: it routes a message to the queue its routing key names.</summary>
    public const string DefaultExchange = "";

    public static ConsumerTopology Declare(string queue, IEnumerable<string> messageNames, MessagingOptions options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(queue);

        var retryQueue = queue + ".retry";

        return new ConsumerTopology(
            options.Exchange,
            new QueueDeclaration(queue, new Dictionary<string, object?>
            {
                [QueueType] = "quorum",
                [DeadLetterExchange] = DefaultExchange,
                [DeadLetterRoutingKey] = retryQueue,
            }),
            new QueueDeclaration(retryQueue, new Dictionary<string, object?>
            {
                [QueueType] = "quorum",
                [MessageTtl] = (long)options.Retry.Delay.TotalMilliseconds,
                [DeadLetterExchange] = DefaultExchange,
                [DeadLetterRoutingKey] = queue,
            }),
            new QueueDeclaration(queue + ".dead", new Dictionary<string, object?>
            {
                [QueueType] = "quorum",
            }),
            messageNames.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList());
    }
}
