using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Customer.Application.Database;
using Kmg.Lumini.Customer.Application.Subscriptions;
using Kmg.Lumini.Customer.Application.Subscriptions.ReadModels;
using Kmg.Lumini.Customer.Domain.Subscriptions;
using Kmg.Lumini.Customer.Domain.Subscriptions.Events;
using Kmg.Lumini.Customer.Sdk.Subscriptions.Commands;
using Kmg.Lumini.Customer.Sdk.Subscriptions.Queries;

namespace Kmg.Lumini.Customer.Application.UnitTests.Subscriptions;

public class SubscriptionHandlersTests
{
    private static readonly Guid Acme = new("0a000000-0000-0000-0000-000000000001");
    private static readonly Guid AcmeNetherlands = new("0a000000-0000-0000-0000-000000000002");
    private static readonly Guid Globex = new("0b000000-0000-0000-0000-000000000001");
    private static readonly Guid Unknown = new("0f000000-0000-0000-0000-000000000001");

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static ICallerContext StandingIn(Guid? active)
    {
        var context = Substitute.For<ICallerContext>();
        context.ActiveOrganizationAsync(Arg.Any<CancellationToken>()).Returns(active);
        return context;
    }

    private static ISubscriptionRepository Holding(Subscription? subscription = null)
    {
        var repository = Substitute.For<ISubscriptionRepository>();
        if (subscription is not null)
        {
            repository.GetByIdAsync(subscription.Id, Arg.Any<CancellationToken>()).Returns(subscription);
        }

        return repository;
    }

    private static IReadDb Db(params SubscriptionReadModel[] rows)
    {
        var db = Substitute.For<IReadDb>();
        db.Subscriptions.Returns(rows.AsQueryable());
        return db;
    }

    private static SubscriptionReadModel Row(string id, Guid organization, string name) =>
        new() { Id = new Guid(id), OrganizationId = organization, Name = name };

    private static Subscription Staged(ISubscriptionRepository repository) =>
        (Subscription)repository.ReceivedCalls()
            .Single(call => call.GetMethodInfo().Name == nameof(ISubscriptionRepository.AddAsync))
            .GetArguments()[0]!;

    [Fact]
    public async Task Create_WithAnOrganization_StagesTheSubscriptionThere()
    {
        var repository = Holding();

        await new Create(repository, StandingIn(Acme))
            .Handle(new CreateSubscriptionCommand { OrganizationId = Globex, Name = "Gold" }, Token);

        var staged = Staged(repository);
        staged.OrganizationId.ShouldBe(Globex);
        staged.Name.ShouldBe("Gold");
    }

    [Fact]
    public async Task Create_WithNoOrganization_StagesItInTheActiveOrganization()
    {
        var repository = Holding();

        await new Create(repository, StandingIn(Acme))
            .Handle(new CreateSubscriptionCommand { Name = "Gold" }, Token);

        Staged(repository).OrganizationId.ShouldBe(Acme);
    }

    [Fact]
    public async Task Create_WithNoOrganizationAndNoActiveOrganization_IsForbiddenAndStagesNothing()
    {
        var repository = Holding();

        await Should.ThrowAsync<ForbiddenException>(() => new Create(repository, StandingIn(null))
            .Handle(new CreateSubscriptionCommand { Name = "Gold" }, Token));

        await repository.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
    }

    [Fact]
    public async Task Create_ReturnsTheNewId()
    {
        var repository = Holding();

        var id = await new Create(repository, StandingIn(Acme))
            .Handle(new CreateSubscriptionCommand { Name = "Gold" }, Token);

        id.ShouldBe(Staged(repository).Id.Value);
    }

    [Fact]
    public async Task Update_RenamesTheSubscription()
    {
        var subscription = Subscription.Create(Acme, "Gold");

        await new Update(Holding(subscription))
            .Handle(new UpdateSubscriptionCommand { Id = subscription.Id.Value, Name = "Platinum" }, Token);

        subscription.Name.ShouldBe("Platinum");
    }

    [Fact]
    public async Task Update_WithUnknownId_ThrowsNotFound()
    {
        await Should.ThrowAsync<NotFoundException>(() => new Update(Holding())
            .Handle(new UpdateSubscriptionCommand { Id = Unknown, Name = "Platinum" }, Token));
    }

    [Fact]
    public async Task Delete_RemovesTheSubscription()
    {
        var subscription = Subscription.Create(Acme, "Gold");
        var repository = Holding(subscription);

        await new Delete(repository).Handle(new DeleteSubscriptionCommand { Id = subscription.Id.Value }, Token);

        repository.Received(1).Remove(subscription);
        subscription.DomainEvents.OfType<SubscriptionDeletedDomainEvent>().ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Delete_WithUnknownId_ThrowsNotFound()
    {
        await Should.ThrowAsync<NotFoundException>(() => new Delete(Holding())
            .Handle(new DeleteSubscriptionCommand { Id = Unknown }, Token));
    }

    [Fact]
    public async Task Get_ReturnsOnlyTheActiveOrganizationsSubscriptions()
    {
        var db = Db(
            Row("51000000-0000-0000-0000-000000000001", Acme, "Gold"),
            Row("51000000-0000-0000-0000-000000000002", Globex, "Silver"));

        var page = await new Get(db, StandingIn(Acme)).Handle(new GetSubscriptionsQuery(), Token);

        page.Items.ShouldHaveSingleItem().Name.ShouldBe("Gold");
    }

    [Fact]
    public async Task Get_ExcludesSubscriptionsOfDescendantOrganizations()
    {
        // The list page follows the active organization itself, not its subtree.
        var db = Db(
            Row("51000000-0000-0000-0000-000000000001", Acme, "Gold"),
            Row("51000000-0000-0000-0000-000000000002", AcmeNetherlands, "Silver"));

        var page = await new Get(db, StandingIn(Acme)).Handle(new GetSubscriptionsQuery(), Token);

        page.Items.Select(item => item.Name).ShouldBe(["Gold"]);
    }

    [Fact]
    public async Task Get_OrdersByNameThenId()
    {
        var db = Db(
            Row("51000000-0000-0000-0000-000000000003", Acme, "Silver"),
            Row("51000000-0000-0000-0000-000000000002", Acme, "Gold"),
            Row("51000000-0000-0000-0000-000000000001", Acme, "Gold"));

        var page = await new Get(db, StandingIn(Acme)).Handle(new GetSubscriptionsQuery(), Token);

        page.Items.Select(item => item.Id).ShouldBe(
        [
            new Guid("51000000-0000-0000-0000-000000000001"),
            new Guid("51000000-0000-0000-0000-000000000002"),
            new Guid("51000000-0000-0000-0000-000000000003")
        ]);
    }

    [Fact]
    public async Task Get_PagesBySkipAndTakeAndCountsTheSameSet()
    {
        var db = Db(
            Row("51000000-0000-0000-0000-000000000001", Acme, "A"),
            Row("51000000-0000-0000-0000-000000000002", Acme, "B"),
            Row("51000000-0000-0000-0000-000000000003", Acme, "C"),
            Row("51000000-0000-0000-0000-000000000004", Globex, "D"));

        var page = await new Get(db, StandingIn(Acme)).Handle(new GetSubscriptionsQuery { Skip = 1, Take = 1 }, Token);

        page.Items.ShouldHaveSingleItem().Name.ShouldBe("B");
        page.TotalCount.ShouldBe(3);
    }

    [Fact]
    public async Task Get_WithNoActiveOrganization_ReturnsAnEmptyPage()
    {
        var db = Db(Row("51000000-0000-0000-0000-000000000001", Acme, "Gold"));

        var page = await new Get(db, StandingIn(null)).Handle(new GetSubscriptionsQuery(), Token);

        page.Items.ShouldBeEmpty();
        page.TotalCount.ShouldBe(0);
    }

    [Fact]
    public async Task GetById_ReturnsTheSubscription()
    {
        var db = Db(Row("51000000-0000-0000-0000-000000000001", AcmeNetherlands, "Gold"));

        var subscription = await new GetById(db)
            .Handle(new GetSubscriptionByIdQuery { Id = new Guid("51000000-0000-0000-0000-000000000001") }, Token);

        subscription.ShouldNotBeNull();
        subscription.OrganizationId.ShouldBe(AcmeNetherlands);
        subscription.Name.ShouldBe("Gold");
    }

    [Fact]
    public async Task GetById_WithUnknownId_ReturnsNull()
    {
        var subscription = await new GetById(Db()).Handle(new GetSubscriptionByIdQuery { Id = Unknown }, Token);

        subscription.ShouldBeNull();
    }
}
