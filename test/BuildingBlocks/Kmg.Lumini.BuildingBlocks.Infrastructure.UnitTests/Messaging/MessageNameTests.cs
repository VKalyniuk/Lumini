using Kmg.Lumini.BuildingBlocks.Infrastructure.Messaging;
using Kmg.Lumini.BuildingBlocks.Sdk.Messaging;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.UnitTests.Messaging;

public sealed class MessageNameTests
{
    private sealed record SomethingHappenedMessage(Guid Id) : IIntegrationMessage;

    // The name is the routing key and the outbox row's type: the record's own name, no namespace,
    // so moving a message between namespaces never changes what consumers bind to.
    [Fact]
    public void NameOf_IsTheRecordsName()
    {
        MessageName.Of<SomethingHappenedMessage>().ShouldBe("SomethingHappenedMessage");
        MessageName.Of(typeof(SomethingHappenedMessage)).ShouldBe("SomethingHappenedMessage");
    }
}
