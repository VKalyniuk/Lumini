namespace Kmg.Lumini.BuildingBlocks.Infrastructure.Messaging.Persistence;

/// <summary>
/// One row of a publishing service's <c>outbox_messages</c>: a message waiting to be sent, or sent
/// and kept until the retention runs out.
/// </summary>
internal sealed class OutboxMessage
{
    /// <summary>The message id, which the consumer's inbox is keyed by.</summary>
    public Guid Id { get; init; }

    /// <summary>The message name: the routing key.</summary>
    public string Type { get; init; } = string.Empty;

    /// <summary>The message as JSON, stored as <c>jsonb</c>.</summary>
    public string Payload { get; init; } = string.Empty;

    public DateTimeOffset OccurredAt { get; init; }

    /// <summary>When the broker confirmed it; <c>null</c> while it is pending.</summary>
    public DateTimeOffset? SentAt { get; set; }

    /// <summary>Sends that failed. For diagnosis only: the outbox retries without limit.</summary>
    public int Attempts { get; set; }

    public string? LastError { get; set; }
}
