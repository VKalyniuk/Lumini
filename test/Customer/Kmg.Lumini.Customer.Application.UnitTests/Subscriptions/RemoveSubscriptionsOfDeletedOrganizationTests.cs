using Kmg.Lumini.Access.Sdk.Messages;
using Kmg.Lumini.Customer.Application.Subscriptions;
using Kmg.Lumini.Customer.Domain.Subscriptions;
using Kmg.Lumini.Customer.Domain.Subscriptions.Events;

namespace Kmg.Lumini.Customer.Application.UnitTests.Subscriptions;

public class RemoveSubscriptionsOfDeletedOrganizationTests
{
    private static readonly Guid Deleted = new("0a000000-0000-0000-0000-0000000000d1");
    private static readonly Guid Other = new("0b000000-0000-0000-0000-0000000000d2");

    // A repository holding these subscriptions, answering by organization as the database would.
    private static ISubscriptionRepository Holding(params Subscription[] subscriptions)
    {
        var repository = Substitute.For<ISubscriptionRepository>();
        repository.ListByOrganizationAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(call => subscriptions.Where(subscription => subscription.OrganizationId == call.Arg<Guid>()).ToList());
        return repository;
    }

    private static Task Handle(ISubscriptionRepository repository, Guid organizationId) =>
        new RemoveSubscriptionsOfDeletedOrganization(repository)
            .Handle(new OrganizationDeletedMessage(organizationId), CancellationToken.None);

    [Fact]
    public async Task Handle_RemovesEverySubscriptionOfTheOrganization()
    {
        var first = Subscription.Create(Deleted, "First");
        var second = Subscription.Create(Deleted, "Second");
        var repository = Holding(first, second);

        await Handle(repository, Deleted);

        repository.Received(1).Remove(first);
        repository.Received(1).Remove(second);
    }

    [Fact]
    public async Task Handle_MarksEachDeletedSoItsEventIsRaised()
    {
        var first = Subscription.Create(Deleted, "First");
        var second = Subscription.Create(Deleted, "Second");

        await Handle(Holding(first, second), Deleted);

        first.DomainEvents.OfType<SubscriptionDeletedDomainEvent>().ShouldHaveSingleItem();
        second.DomainEvents.OfType<SubscriptionDeletedDomainEvent>().ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Handle_LeavesOtherOrganizationsSubscriptions()
    {
        var gone = Subscription.Create(Deleted, "Gone");
        var kept = Subscription.Create(Other, "Kept");
        var repository = Holding(gone, kept);

        await Handle(repository, Deleted);

        repository.DidNotReceive().Remove(kept);
        kept.DomainEvents.OfType<SubscriptionDeletedDomainEvent>().ShouldBeEmpty();
    }

    [Fact]
    public async Task Handle_WithNoSubscriptions_DoesNothing()
    {
        var repository = Holding();

        await Handle(repository, Deleted);

        repository.DidNotReceiveWithAnyArgs().Remove(default!);
    }

    [Fact]
    public async Task Handle_LoadsTheOrganizationsSubscriptionsInOneQuery()
    {
        var repository = Holding(Subscription.Create(Deleted, "First"), Subscription.Create(Deleted, "Second"));

        await Handle(repository, Deleted);

        await repository.Received(1).ListByOrganizationAsync(Deleted, Arg.Any<CancellationToken>());
        await repository.DidNotReceive().GetByIdAsync(Arg.Any<SubscriptionId>(), Arg.Any<CancellationToken>());
    }
}
