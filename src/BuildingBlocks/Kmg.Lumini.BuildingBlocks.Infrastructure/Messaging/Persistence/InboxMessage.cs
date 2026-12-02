namespace Kmg.Lumini.BuildingBlocks.Infrastructure.Messaging.Persistence;

/// <summary>
/// One row of a consuming service's <c>inbox_messages</c>: a message one of its handlers has
/// handled, so a redelivery is acknowledged without running the handler again.
/// </summary>
internal sealed class InboxMessage
{
    public Guid MessageId { get; init; }

    public string Handler { get; init; } = string.Empty;

    public DateTimeOffset HandledAt { get; init; }
}
