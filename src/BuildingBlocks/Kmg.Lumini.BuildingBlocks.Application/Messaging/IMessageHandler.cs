using Kmg.Lumini.BuildingBlocks.Sdk.Messaging;

namespace Kmg.Lumini.BuildingBlocks.Application.Messaging;

/// <summary>
/// Handles one integration message another service published.
/// </summary>
/// <remarks>
/// Dispatched by the bus, not by MediatR's request pipeline, so no authorization gate runs: there
/// is no caller, and what the message reports was authorized by the service that published it. A
/// handler does exactly what its message says and nothing broader. Its changes and the record that
/// the message was handled commit together, once; a handler that throws commits nothing and the
/// message is retried.
/// </remarks>
public interface IMessageHandler<in TMessage>
    where TMessage : IIntegrationMessage
{
    Task Handle(TMessage message, CancellationToken cancellationToken);
}
