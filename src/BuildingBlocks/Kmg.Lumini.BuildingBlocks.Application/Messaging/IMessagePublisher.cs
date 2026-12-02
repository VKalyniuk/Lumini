using Kmg.Lumini.BuildingBlocks.Sdk.Messaging;

namespace Kmg.Lumini.BuildingBlocks.Application.Messaging;

/// <summary>
/// Publishes an integration message to the other services, once the change that produced it is
/// stored.
/// </summary>
/// <remarks>
/// Publishing stages the message; nothing reaches the broker until the unit of work commits, and a
/// unit of work that fails takes the message with it. Call it from a domain-event handler, which
/// runs inside the commit.
/// </remarks>
public interface IMessagePublisher
{
    Task Publish(IIntegrationMessage message, CancellationToken cancellationToken = default);
}
