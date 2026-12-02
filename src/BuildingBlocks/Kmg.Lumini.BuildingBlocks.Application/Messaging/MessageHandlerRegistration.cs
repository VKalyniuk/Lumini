using System.Reflection;
using Microsoft.Extensions.DependencyInjection;

namespace Kmg.Lumini.BuildingBlocks.Application.Messaging;

/// <summary>A message handler the bus can dispatch to: the message it handles and its own type.</summary>
public sealed record MessageHandlerDescriptor(Type MessageType, Type HandlerType);

public static class MessageHandlerRegistration
{
    /// <summary>
    /// Registers every <see cref="IMessageHandler{TMessage}"/> in <paramref name="assembly"/>, scoped,
    /// and describes each to the bus, which binds the consumer's queue to the messages they handle.
    /// Called by the Application layer of a service that consumes messages.
    /// </summary>
    public static IServiceCollection AddMessageHandlersFromAssembly(this IServiceCollection services, Assembly assembly)
    {
        var handlers = assembly.GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false })
            .SelectMany(type => type.GetInterfaces()
                .Where(contract => contract.IsGenericType && contract.GetGenericTypeDefinition() == typeof(IMessageHandler<>))
                .Select(contract => new MessageHandlerDescriptor(contract.GetGenericArguments()[0], type)));

        foreach (var handler in handlers)
        {
            services.AddScoped(handler.HandlerType);
            services.AddSingleton(handler);
        }

        return services;
    }
}
