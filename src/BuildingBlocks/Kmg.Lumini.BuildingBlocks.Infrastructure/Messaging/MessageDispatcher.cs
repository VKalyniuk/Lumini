using System.Reflection;
using Kmg.Lumini.BuildingBlocks.Application.Caching;
using Kmg.Lumini.BuildingBlocks.Application.Messaging;
using Kmg.Lumini.BuildingBlocks.Infrastructure.Caching;
using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.BuildingBlocks.Sdk.Messaging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.Messaging;

/// <summary>The queue a consuming service reads, named after the service: <c>customer</c>.</summary>
public sealed record ConsumerQueue(string Name);

/// <summary>
/// Hands a received message to the handlers of its name, once each, and decides what becomes of a
/// message whose handler throws.
/// </summary>
/// <remarks>
/// Each message has a DI scope of its own, as a request does, so its write context, its cache
/// invalidations and its handlers' dependencies are its alone. A handler already recorded in the
/// inbox for the message is skipped; the others run, their records are added to the inbox, and the
/// whole is committed once through <see cref="UnitOfWork.CommitAsync"/> - the commit a command
/// gets. A handler that throws commits nothing.
/// <para>
/// No MediatR request pipeline is involved, so no authorization gate runs: a message has no caller,
/// and what it reports was authorized by the service that published it.
/// </para>
/// </remarks>
public sealed class MessageDispatcher(
    IServiceScopeFactory scopes,
    IEnumerable<MessageHandlerDescriptor> handlers,
    ConsumerQueue queue,
    MessagingOptions options,
    TimeProvider time,
    ILogger<MessageDispatcher> logger)
{
    private static readonly MethodInfo InvokeMethod =
        typeof(MessageDispatcher).GetMethod(nameof(Invoke), BindingFlags.NonPublic | BindingFlags.Static)!;

    private readonly ILookup<string, MessageHandlerDescriptor> _handlers =
        handlers.ToLookup(handler => MessageName.Of(handler.MessageType), StringComparer.Ordinal);

    /// <summary>
    /// Runs the message's handlers and records it in the inbox, in one commit; throws when a handler
    /// or the commit does.
    /// </summary>
    public async Task DispatchAsync(IncomingMessage message, CancellationToken cancellationToken)
    {
        var descriptors = _handlers[message.Type].ToList();
        if (descriptors.Count == 0)
        {
            logger.LogWarning(
                "The message {MessageId} ({MessageType}) has no handler in this service; it is acknowledged.",
                message.MessageId,
                message.Type);
            return;
        }

        await using var scope = scopes.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var inbox = services.GetRequiredService<IInboxStore>();

        foreach (var descriptor in descriptors)
        {
            var handlerName = HandlerName(descriptor);
            if (await inbox.HasHandledAsync(message.MessageId, handlerName, cancellationToken))
            {
                continue;
            }

            var body = MessageSerializer.Deserialize(message.Payload, descriptor.MessageType);
            var handler = services.GetRequiredService(descriptor.HandlerType);
            await (Task)InvokeMethod.MakeGenericMethod(descriptor.MessageType)
                .Invoke(null, [handler, body, cancellationToken])!;

            inbox.Record(message.MessageId, handlerName, time.GetUtcNow());
        }

        await UnitOfWork.CommitAsync(
            services.GetRequiredService<WriteDbContext>(),
            services.GetRequiredService<CacheInvalidationQueue>(),
            services.GetRequiredService<ICacheService>(),
            logger,
            cancellationToken);
    }

    /// <summary>
    /// Dispatches the message and says what the consumer is to do with it: acknowledge it, retry it
    /// after <c>Messaging:Retry:Delay</c>, or - once its retries reach <c>Messaging:Retry:Attempts</c>
    /// - move it to the dead-letter queue.
    /// </summary>
    public async Task<Disposition> ConsumeAsync(IncomingMessage message, CancellationToken cancellationToken)
    {
        try
        {
            await DispatchAsync(message, cancellationToken);
            return Disposition.Acknowledge;
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            var retries = DeliveryAttempts.RetriesSoFar(message.Headers, queue.Name);
            if (retries >= options.Retry.Attempts)
            {
                logger.LogError(
                    exception,
                    "The message {MessageId} ({MessageType}) failed after {Retries} retries; it goes to the dead-letter queue.",
                    message.MessageId,
                    message.Type,
                    retries);
                return Disposition.DeadLetter;
            }

            logger.LogWarning(
                exception,
                "The message {MessageId} ({MessageType}) failed; retry {Retry} of {Attempts} follows.",
                message.MessageId,
                message.Type,
                retries + 1,
                options.Retry.Attempts);
            return Disposition.Retry;
        }
    }

    // The handler's full name: stable while the class is, and unique within the service.
    private static string HandlerName(MessageHandlerDescriptor descriptor) =>
        descriptor.HandlerType.FullName ?? descriptor.HandlerType.Name;

    // Async, so a handler that throws before its first await faults the task rather than surfacing
    // from reflection wrapped in a TargetInvocationException.
    private static async Task Invoke<TMessage>(object handler, object message, CancellationToken cancellationToken)
        where TMessage : IIntegrationMessage =>
        await ((IMessageHandler<TMessage>)handler).Handle((TMessage)message, cancellationToken);
}
