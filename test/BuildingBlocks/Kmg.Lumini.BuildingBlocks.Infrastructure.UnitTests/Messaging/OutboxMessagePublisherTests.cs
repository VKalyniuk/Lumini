using System.Text.Json;
using Kmg.Lumini.BuildingBlocks.Infrastructure.Messaging;
using Kmg.Lumini.BuildingBlocks.Sdk.Messaging;
using Microsoft.Extensions.Time.Testing;

namespace Kmg.Lumini.BuildingBlocks.Infrastructure.UnitTests.Messaging;

public sealed class OutboxMessagePublisherTests
{
    private sealed record ThingRenamedMessage(Guid ThingId, string Name) : IIntegrationMessage;

    private static readonly DateTimeOffset Now = new(2026, 10, 11, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Publish_StagesARowWithTheMessageNameAndPayload()
    {
        var outbox = new FakeOutboxStore();
        var message = new ThingRenamedMessage(Guid.Parse("8a6b0f8e-61f4-4c55-9d0e-1d1f0c3c0a01"), "New name");

        await new OutboxMessagePublisher(outbox, new FakeTimeProvider(Now)).Publish(message, TestContext.Current.CancellationToken);

        var row = outbox.Rows.ShouldHaveSingleItem();
        row.Message.Type.ShouldBe("ThingRenamedMessage");
        row.Message.OccurredAt.ShouldBe(Now);
        row.Message.Id.ShouldNotBe(Guid.Empty);
        JsonSerializer.Deserialize<ThingRenamedMessage>(row.Message.Payload, JsonSerializerOptions.Web)
            .ShouldBe(message);
    }

    // Publishing happens inside the commit, before it is known whether the change is stored, so
    // the row is all it produces: pending, for the relay to send after the commit.
    [Fact]
    public async Task Publish_StagesNothingOnTheBroker()
    {
        var outbox = new FakeOutboxStore();
        var transport = Substitute.For<IMessageTransport>();

        await new OutboxMessagePublisher(outbox, new FakeTimeProvider(Now))
            .Publish(new ThingRenamedMessage(Guid.Empty, "x"), TestContext.Current.CancellationToken);

        outbox.Rows.ShouldHaveSingleItem().SentAt.ShouldBeNull();
        transport.ReceivedCalls().ShouldBeEmpty();
    }
}
