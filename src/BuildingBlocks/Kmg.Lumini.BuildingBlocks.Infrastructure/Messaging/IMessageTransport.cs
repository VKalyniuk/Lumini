namespace Kmg.Lumini.BuildingBlocks.Infrastructure.Messaging;

/// <summary>
/// The broker, as the outbox relay sees it.
/// </summary>
public interface IMessageTransport
{
    /// <summary>
    /// Sends a message to the exchange under its name, and completes only once the broker has
    /// confirmed it. Throws when the broker refuses it or cannot be reached.
    /// </summary>
    Task SendAsync(OutboxEnvelope message, CancellationToken cancellationToken);
}
