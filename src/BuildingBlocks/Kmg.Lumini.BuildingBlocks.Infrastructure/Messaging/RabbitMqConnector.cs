using RabbitMQ.Client;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.Messaging;

/// <summary>
/// Something this service runs over the broker connection - the publisher's confirm channel, the
/// consumer - set up on each new connection and dropped when it goes.
/// </summary>
internal interface IBrokerAttachment
{
    Task AttachAsync(IConnection connection, CancellationToken cancellationToken);

    void Detach();
}

/// <summary>The broker's address, from <c>ConnectionStrings:messaging</c>.</summary>
internal sealed record MessagingConnection(string ConnectionString, string ClientName);

/// <summary>
/// Connects to RabbitMQ, declares the shared exchange, and attaches the publisher and the consumer
/// this service registered.
/// </summary>
internal sealed class RabbitMqConnector(
    MessagingConnection connection,
    MessagingOptions options,
    IEnumerable<IBrokerAttachment> attachments) : IBrokerConnector
{
    public async Task<IBrokerConnection> ConnectAsync(CancellationToken cancellationToken)
    {
        var factory = new ConnectionFactory
        {
            Uri = new Uri(connection.ConnectionString),
            ClientProvidedName = connection.ClientName,
            // MessagingHost reconnects; the client's recovery would be a second loop beside it.
            AutomaticRecoveryEnabled = false,
            TopologyRecoveryEnabled = false,
        };

        var broker = await factory.CreateConnectionAsync(cancellationToken);
        var attached = new List<IBrokerAttachment>();
        try
        {
            var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            broker.ConnectionShutdownAsync += (_, _) =>
            {
                closed.TrySetResult();
                return Task.CompletedTask;
            };

            await using (var channel = await broker.CreateChannelAsync(cancellationToken: cancellationToken))
            {
                await channel.ExchangeDeclareAsync(
                    options.Exchange,
                    ExchangeType.Topic,
                    durable: true,
                    autoDelete: false,
                    cancellationToken: cancellationToken);
            }

            foreach (var attachment in attachments)
            {
                await attachment.AttachAsync(broker, cancellationToken);
                attached.Add(attachment);
            }

            return new Connection(broker, closed.Task, attached);
        }
        catch
        {
            await new Connection(broker, Task.CompletedTask, attached).DisposeAsync();
            throw;
        }
    }

    private sealed class Connection(IConnection broker, Task closed, IReadOnlyList<IBrokerAttachment> attached)
        : IBrokerConnection
    {
        public Task Closed { get; } = closed;

        public async ValueTask DisposeAsync()
        {
            foreach (var attachment in attached)
            {
                attachment.Detach();
            }

            await broker.DisposeAsync();
        }
    }
}
