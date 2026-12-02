using Kmg.Lumini.BuildingBlocks.Application.Messaging;
using Kmg.Lumini.BuildingBlocks.Sdk.Messaging;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.Messaging;

/// <summary>
/// Publishes by staging a row in the outbox; the relay sends it once the unit of work has committed.
/// Never touches the broker, so a message cannot leave for a change that is then rolled back.
/// </summary>
internal sealed class OutboxMessagePublisher(IOutboxStore outbox, TimeProvider time) : IMessagePublisher
{
    public Task Publish(IIntegrationMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        var now = time.GetUtcNow();
        outbox.Stage(new OutboxEnvelope(
            Guid.CreateVersion7(now),
            MessageName.Of(message.GetType()),
            MessageSerializer.Serialize(message),
            now));

        return Task.CompletedTask;
    }
}
