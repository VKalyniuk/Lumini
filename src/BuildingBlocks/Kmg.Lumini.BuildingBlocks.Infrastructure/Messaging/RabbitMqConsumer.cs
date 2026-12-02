using System.Text;
using Kmg.Lumini.BuildingBlocks.Application.Messaging;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.Messaging;

/// <summary>
/// Declares this service's queues and consumes its queue, carrying out what
/// <see cref="MessageDispatcher"/> decides for each message: acknowledge it, reject it into the
/// retry queue, or move it to the dead-letter queue.
/// </summary>
internal sealed class RabbitMqConsumer(
    ConsumerQueue queue,
    IEnumerable<MessageHandlerDescriptor> handlers,
    MessageDispatcher dispatcher,
    MessagingOptions options,
    ILogger<RabbitMqConsumer> logger) : IBrokerAttachment
{
    // One message at a time: the handlers commit to the service's database, and a burst of
    // messages is better queued on the broker than held in memory.
    private const ushort Prefetch = 1;

    private IChannel? _channel;

    public async Task AttachAsync(IConnection connection, CancellationToken cancellationToken)
    {
        var topology = ConsumerTopology.Declare(
            queue.Name,
            handlers.Select(handler => MessageName.Of(handler.MessageType)),
            options);

        var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);
        foreach (var declaration in new[] { topology.Queue, topology.RetryQueue, topology.DeadLetterQueue })
        {
            await channel.QueueDeclareAsync(
                declaration.Name,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: declaration.Arguments.ToDictionary(),
                cancellationToken: cancellationToken);
        }

        foreach (var routingKey in topology.RoutingKeys)
        {
            await channel.QueueBindAsync(topology.Queue.Name, topology.Exchange, routingKey, cancellationToken: cancellationToken);
        }

        await channel.BasicQosAsync(0, Prefetch, global: false, cancellationToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += (_, delivery) => ConsumeAsync(channel, topology, delivery);
        await channel.BasicConsumeAsync(topology.Queue.Name, autoAck: false, consumer, cancellationToken);

        _channel = channel;
    }

    public void Detach() => _channel = null;

    private async Task ConsumeAsync(IChannel channel, ConsumerTopology topology, BasicDeliverEventArgs delivery)
    {
        var cancellationToken = delivery.CancellationToken;

        if (!Guid.TryParse(delivery.BasicProperties.MessageId, out var messageId))
        {
            // Not one of ours: nothing could ever handle it, so it waits for a person.
            logger.LogError(
                "A message without a valid id arrived on {Queue}; it goes to the dead-letter queue.",
                topology.Queue.Name);
            await DeadLetterAsync(channel, topology, delivery, cancellationToken);
            return;
        }

        var message = new IncomingMessage(
            messageId,
            delivery.BasicProperties.Type ?? delivery.RoutingKey,
            Encoding.UTF8.GetString(delivery.Body.Span),
            delivery.BasicProperties.Headers?.ToDictionary());

        var disposition = await dispatcher.ConsumeAsync(message, cancellationToken);
        switch (disposition)
        {
            case Disposition.Acknowledge:
                await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, cancellationToken);
                break;
            case Disposition.Retry:
                // The queue dead-letters a rejected message to its retry queue, and the broker
                // counts the rejection in x-death.
                await channel.BasicRejectAsync(delivery.DeliveryTag, requeue: false, cancellationToken);
                break;
            case Disposition.DeadLetter:
                await DeadLetterAsync(channel, topology, delivery, cancellationToken);
                break;
        }
    }

    private static async Task DeadLetterAsync(
        IChannel channel,
        ConsumerTopology topology,
        BasicDeliverEventArgs delivery,
        CancellationToken cancellationToken)
    {
        await channel.BasicPublishAsync(
            ConsumerTopology.DefaultExchange,
            topology.DeadLetterQueue.Name,
            mandatory: false,
            new BasicProperties(delivery.BasicProperties),
            delivery.Body,
            cancellationToken);
        await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, cancellationToken);
    }
}
