using Kmg.Lumini.BuildingBlocks.Infrastructure.Messaging;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.UnitTests.Messaging;

public sealed class ConsumerTopologyTests
{
    [Fact]
    public void Declare_TheRetryQueueHasTheConfiguredDelayAndReturnsToTheQueue()
    {
        var options = new MessagingOptions { Exchange = "lumini" };
        options.Retry.Delay = TimeSpan.FromSeconds(45);

        var topology = ConsumerTopology.Declare("customer", ["OrganizationDeletedMessage"], options);

        // A rejected message goes from the queue to the retry queue...
        topology.Queue.Name.ShouldBe("customer");
        topology.Queue.Arguments["x-dead-letter-exchange"].ShouldBe("");
        topology.Queue.Arguments["x-dead-letter-routing-key"].ShouldBe("customer.retry");

        // ...waits there for the delay, and comes back.
        topology.RetryQueue.Name.ShouldBe("customer.retry");
        topology.RetryQueue.Arguments["x-message-ttl"].ShouldBe(45_000L);
        topology.RetryQueue.Arguments["x-dead-letter-exchange"].ShouldBe("");
        topology.RetryQueue.Arguments["x-dead-letter-routing-key"].ShouldBe("customer");

        topology.Exchange.ShouldBe("lumini");
        topology.RoutingKeys.ShouldBe(["OrganizationDeletedMessage"]);
        topology.Queue.Arguments["x-queue-type"].ShouldBe("quorum");
    }

    [Fact]
    public void Declare_TheDeadLetterQueueIsNamedAfterTheQueue()
    {
        var topology = ConsumerTopology.Declare("notifications", [], new MessagingOptions());

        topology.DeadLetterQueue.Name.ShouldBe("notifications.dead");
        topology.DeadLetterQueue.Arguments.ShouldNotContainKey("x-dead-letter-routing-key");
        topology.DeadLetterQueue.Arguments.ShouldNotContainKey("x-message-ttl");
    }
}
