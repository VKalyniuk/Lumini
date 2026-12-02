using Kmg.Lumini.Access.Application.PasswordResets.Events;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Users;
using Kmg.Lumini.Access.Domain.Users.Events;
using Kmg.Lumini.Access.Sdk.Messages;
using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Application.Events;
using Kmg.Lumini.BuildingBlocks.Application.Messaging;

namespace Kmg.Lumini.Access.Application.UnitTests.PasswordResets;

public class PublishPasswordResetRequestedTests
{
    private static readonly Guid Root = new("00000000-0000-0000-0000-000000000001");
    private static readonly Guid Acme = new("0a000000-0000-0000-0000-000000000001");

    [Fact]
    public async Task PublishPasswordResetRequested_Always_PublishesTheEventsOrganizationsAncestryNearestFirst()
    {
        var publisher = Substitute.For<IMessagePublisher>();
        var ancestry = Substitute.For<IOrganizationAncestry>();
        ancestry.AncestryOfAsync(Acme, Arg.Any<CancellationToken>()).Returns([Acme, Root]);
        var userId = new UserId(new Guid("c2000000-0000-0000-0000-000000000002"));
        var expiresAt = new DateTimeOffset(2026, 10, 12, 11, 0, 0, TimeSpan.Zero);

        await new PublishPasswordResetRequested(publisher, ancestry).Handle(
            new DomainEventNotification<PasswordResetRequestedDomainEvent>(
                new PasswordResetRequestedDomainEvent(
                    userId, new OrganizationId(Acme), "dana@example.com", "Dana", "raw-token", expiresAt)),
            TestContext.Current.CancellationToken);

        await publisher.Received(1).Publish(
            Arg.Is<PasswordResetRequestedMessage>(message =>
                message.UserId == userId.Value
                && message.Email == "dana@example.com"
                && message.FirstName == "Dana"
                && message.Token == "raw-token"
                && message.ExpiresAt == expiresAt
                && message.OrganizationAncestry!.SequenceEqual(new[] { Acme, Root })),
            Arg.Any<CancellationToken>());
    }
}
