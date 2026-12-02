using System.Text.Json;
using Kmg.Lumini.Access.Application.Invitations.Events;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Users;
using Kmg.Lumini.Access.Domain.Users.Events;
using Kmg.Lumini.Access.Sdk.Messages;
using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Application.Events;
using Kmg.Lumini.BuildingBlocks.Application.Messaging;

namespace Kmg.Lumini.Access.Application.UnitTests.Invitations;

// The message carries what the email needs, the recipient's organization path included: it picks
// the email's template (spec 027), and Notifications has no way to look the tree up itself.
public class PublishUserInvitedTests
{
    private static readonly Guid Root = new("00000000-0000-0000-0000-000000000001");
    private static readonly Guid Acme = new("0a000000-0000-0000-0000-000000000001");
    private static readonly Guid AcmeNetherlands = new("0a000000-0000-0000-0000-000000000002");

    private static readonly UserId DanaId = new(new Guid("c2000000-0000-0000-0000-000000000002"));
    private static readonly DateTimeOffset ExpiresAt = new(2026, 10, 19, 10, 0, 0, TimeSpan.Zero);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static IOrganizationAncestry Ancestry()
    {
        var ancestry = Substitute.For<IOrganizationAncestry>();
        ancestry.AncestryOfAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(Array.Empty<Guid>());
        ancestry.AncestryOfAsync(AcmeNetherlands, Arg.Any<CancellationToken>()).Returns([AcmeNetherlands, Acme, Root]);
        return ancestry;
    }

    private static Task Publish(IMessagePublisher publisher, Guid organization) =>
        new PublishUserInvited(publisher, Ancestry()).Handle(
            new DomainEventNotification<UserInvitedDomainEvent>(
                new UserInvitedDomainEvent(
                    DanaId, new OrganizationId(organization), "dana@example.com", "Dana", "raw-token", ExpiresAt)),
            Token);

    [Fact]
    public async Task PublishUserInvited_Always_PublishesTheEventsOrganizationsAncestryNearestFirst()
    {
        var publisher = Substitute.For<IMessagePublisher>();

        await Publish(publisher, AcmeNetherlands);

        await publisher.Received(1).Publish(
            Arg.Is<UserInvitedMessage>(message =>
                message.UserId == DanaId.Value
                && message.Email == "dana@example.com"
                && message.FirstName == "Dana"
                && message.Token == "raw-token"
                && message.ExpiresAt == ExpiresAt
                && message.OrganizationAncestry!.SequenceEqual(new[] { AcmeNetherlands, Acme, Root })),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task PublishUserInvited_UnknownOrganization_PublishesNoAncestry()
    {
        // Deleted between the command and its commit: the email falls back to the root's text.
        var publisher = Substitute.For<IMessagePublisher>();

        await Publish(publisher, new Guid("0f000000-0000-0000-0000-000000000001"));

        await publisher.Received(1).Publish(
            Arg.Is<UserInvitedMessage>(message => message.OrganizationAncestry == null),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public void UserInvitedMessage_WithoutAncestry_DeserializesWithNone()
    {
        // A message published before spec 027 has no such field. The bus reads messages with the
        // web defaults (MessageSerializer); the missing parameter must come back as its default.
        const string json =
            """{"userId":"c2000000-0000-0000-0000-000000000002","email":"dana@example.com","firstName":"Dana","token":"raw-token","expiresAt":"2026-10-19T10:00:00+00:00"}""";

        var message = JsonSerializer.Deserialize<UserInvitedMessage>(json, new JsonSerializerOptions(JsonSerializerDefaults.Web));

        message.ShouldNotBeNull();
        message.Email.ShouldBe("dana@example.com");
        message.OrganizationAncestry.ShouldBeNull();
    }
}
