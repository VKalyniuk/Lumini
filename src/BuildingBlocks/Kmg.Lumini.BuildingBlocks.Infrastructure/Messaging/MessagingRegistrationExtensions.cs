using Kmg.Lumini.BuildingBlocks.Application.Messaging;
using Kmg.Lumini.BuildingBlocks.Infrastructure.Messaging.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.Messaging;

/// <summary>
/// Wires a service to the message bus: as a publisher (an outbox and its relay), as a consumer (a
/// queue, an inbox and the dispatcher), or both. Either way one <see cref="MessagingHost"/> holds the
/// connection, and the service starts and serves without a broker.
/// </summary>
public static class MessagingRegistrationExtensions
{
    /// <summary>
    /// Lets the service publish integration messages: <see cref="IMessagePublisher"/> stages them in
    /// its outbox, and a relay sends them once their commit is stored.
    /// </summary>
    /// <param name="builder">The host application builder.</param>
    /// <param name="connectionName">The broker's connection-string name (the AppHost resource name).</param>
    public static IHostApplicationBuilder AddMessagingPublisher(
        this IHostApplicationBuilder builder,
        string connectionName = "messaging")
    {
        builder.AddMessagingCore(connectionName);

        var services = builder.Services;
        services.TryAddSingleton<RabbitMqTransport>();
        services.TryAddSingleton<IMessageTransport>(provider => provider.GetRequiredService<RabbitMqTransport>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IBrokerAttachment, RabbitMqTransport>(
            provider => provider.GetRequiredService<RabbitMqTransport>()));

        services.TryAddScoped<IOutboxStore, EfOutboxStore>();
        services.TryAddScoped<IMessagePublisher, OutboxMessagePublisher>();
        services.TryAddScoped<OutboxRelay>();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, OutboxRelayService>());

        return builder;
    }

    /// <summary>
    /// Lets the service consume the messages its <see cref="IMessageHandler{TMessage}"/>s handle, from
    /// a queue named after it, each message handled once.
    /// </summary>
    /// <param name="builder">The host application builder.</param>
    /// <param name="queue">The service's queue: its own name, <c>customer</c>.</param>
    /// <param name="connectionName">The broker's connection-string name (the AppHost resource name).</param>
    public static IHostApplicationBuilder AddMessagingConsumer(
        this IHostApplicationBuilder builder,
        string queue,
        string connectionName = "messaging")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(queue);

        builder.AddMessagingCore(connectionName);

        var services = builder.Services;
        services.AddSingleton(new ConsumerQueue(queue));
        services.TryAddScoped<IInboxStore, EfInboxStore>();
        services.TryAddSingleton<MessageDispatcher>();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IBrokerAttachment, RabbitMqConsumer>());

        services.TryAddScoped<InboxCleanup>();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, InboxCleanupService>());

        return builder;
    }

    private static void AddMessagingCore(this IHostApplicationBuilder builder, string connectionName)
    {
        var connectionString = builder.Configuration.GetConnectionString(connectionName)
            ?? throw new InvalidOperationException(
                $"Connection string '{connectionName}' was not found. " +
                "Ensure the message broker is referenced from the AppHost or the connection string is configured.");

        var services = builder.Services;
        services.TryAddSingleton(MessagingOptions.From(builder.Configuration));
        services.TryAddSingleton(new MessagingConnection(connectionString, builder.Environment.ApplicationName));
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<IBrokerConnector, RabbitMqConnector>();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, MessagingHost>());
    }
}
