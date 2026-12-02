using System.Text;
using RabbitMQ.Client;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.Messaging;

/// <summary>
/// Sends outbox messages to the shared exchange over a channel with publisher confirms: a send
/// completes only once the broker has taken the message, and throws when it refuses it or the
/// broker is not connected.
/// </summary>
/// <remarks>
/// Not mandatory: a message no queue is bound to is dropped by the broker rather than returned, so
/// a message nobody consumes never blocks the outbox behind it. A consumer's queue is durable, so
/// once it has been declared it receives every message from then on, its service running or not.
/// </remarks>
internal sealed class RabbitMqTransport(MessagingOptions options) : IMessageTransport, IBrokerAttachment
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private IChannel? _channel;

    public async Task AttachAsync(IConnection connection, CancellationToken cancellationToken)
    {
        _channel = await connection.CreateChannelAsync(
            new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true),
            cancellationToken);
    }

    public void Detach() => _channel = null;

    public async Task SendAsync(OutboxEnvelope message, CancellationToken cancellationToken)
    {
        var channel = _channel ?? throw new InvalidOperationException("The message broker is not connected.");

        var properties = new BasicProperties
        {
            MessageId = message.Id.ToString(),
            Type = message.Type,
            ContentType = "application/json",
            Persistent = true,
            Timestamp = new AmqpTimestamp(message.OccurredAt.ToUnixTimeSeconds()),
        };

        await _gate.WaitAsync(cancellationToken);
        try
        {
            // With confirmation tracking on, this completes once the broker confirms, and throws
            // a PublishException when it refuses.
            await channel.BasicPublishAsync(
                options.Exchange,
                message.Type,
                mandatory: false,
                properties,
                Encoding.UTF8.GetBytes(message.Payload),
                cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }
}
