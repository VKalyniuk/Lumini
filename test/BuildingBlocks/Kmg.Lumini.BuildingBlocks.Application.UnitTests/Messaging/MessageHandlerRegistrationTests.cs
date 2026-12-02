using Kmg.Lumini.BuildingBlocks.Application.Messaging;
using Kmg.Lumini.BuildingBlocks.Sdk.Messaging;
using Microsoft.Extensions.DependencyInjection;

namespace Kmg.Lumini.BuildingBlocks.Application.UnitTests.Messaging;

public sealed class MessageHandlerRegistrationTests
{
    public sealed record SampleMessage : IIntegrationMessage;

    private sealed class SampleHandler : IMessageHandler<SampleMessage>
    {
        public Task Handle(SampleMessage message, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private abstract class AbstractHandler : IMessageHandler<SampleMessage>
    {
        public abstract Task Handle(SampleMessage message, CancellationToken cancellationToken);
    }

    [Fact]
    public void AddMessageHandlersFromAssembly_RegistersEachHandlerScopedAndDescribesIt()
    {
        var services = new ServiceCollection();

        services.AddMessageHandlersFromAssembly(typeof(MessageHandlerRegistrationTests).Assembly);

        services.ShouldContain(descriptor =>
            descriptor.ServiceType == typeof(SampleHandler) && descriptor.Lifetime == ServiceLifetime.Scoped);
        services.ShouldNotContain(descriptor => descriptor.ServiceType == typeof(AbstractHandler));
        services
            .Where(descriptor => descriptor.ServiceType == typeof(MessageHandlerDescriptor))
            .Select(descriptor => descriptor.ImplementationInstance)
            .ShouldBe([new MessageHandlerDescriptor(typeof(SampleMessage), typeof(SampleHandler))]);
    }
}
