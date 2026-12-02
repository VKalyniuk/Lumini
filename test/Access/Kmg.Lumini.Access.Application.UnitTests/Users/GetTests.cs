using Kmg.Lumini.Access.Application.UnitTests.TestDoubles;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Application.Users;
using Kmg.Lumini.Access.Application.Users.ReadModels;
using Kmg.Lumini.Access.Sdk.Users.Queries;

namespace Kmg.Lumini.Access.Application.UnitTests.Users;

// The GetUsers handler composes IReadDb.Users (ordering, projection,
// pagination via ToPaginatedListAsync). The read context is substituted with an
// in-memory IQueryable, so these cover the handler's query shaping; the EF
// translation is exercised by the integration tier.
public class GetTests
{
    // Acme -> Acme NL; Globex beside it. The caller stands in Acme.
    private static readonly Guid Acme = new("0a000000-0000-0000-0000-000000000001");
    private static readonly Guid AcmeNetherlands = new("0a000000-0000-0000-0000-000000000002");
    private static readonly Guid Globex = new("0b000000-0000-0000-0000-000000000001");
    private static readonly Guid PlatformApp = new("a2000000-0000-0000-0000-000000000001");
    private static readonly Guid BillingApp = new("a2000000-0000-0000-0000-000000000002");

    // Every user given is a member of the Platform at Acme, the active organization.
    private static Get CreateHandler(params UserReadModel[] users) =>
        Handler(users, users.Select(user => Membership(user, Acme)).ToArray());

    private static Get Handler(
        UserReadModel[] users,
        UserMembershipReadModel[] memberships,
        ICallerScope? scope = null,
        params InvitationReadModel[] invitations)
    {
        var context = Substitute.For<IReadDb>();
        context.Users.Returns(users.AsQueryable());
        context.UserMemberships.Returns(memberships.AsQueryable());
        context.Invitations.Returns(invitations.AsQueryable());
        return new Get(context, scope ?? CallerScopes.Seeing(Acme, AcmeNetherlands));
    }

    private static UserReadModel User(string firstName, string? lastName = null, Guid? id = null) =>
        new() { Id = id ?? Guid.NewGuid(), FirstName = firstName, LastName = lastName };

    private static UserMembershipReadModel Membership(UserReadModel user, Guid organization, Guid? application = null) =>
        new() { UserId = user.Id, ApplicationId = application ?? PlatformApp, OrganizationId = organization };

    // The first name leads because it is always there; the last name breaks a tie, and the
    // id keeps equal names apart.
    [Fact]
    public async Task GetUsers_Always_ReturnsFirstAndLastNameOrderedByFirstNameThenLastName()
    {
        var first = new Guid("11111111-1111-1111-1111-111111111111");
        var second = new Guid("22222222-2222-2222-2222-222222222222");
        var handler = CreateHandler(
            User("Bob", "Brown"),
            User("Alice", "Smith", second),
            User("Alice", "Johnson"),
            User("Alice", "Smith", first));

        var result = await handler.Handle(new GetUsersQuery(), CancellationToken.None);

        result.Items.Select(user => (user.FirstName, user.LastName)).ShouldBe(
        [
            ("Alice", "Johnson"),
            ("Alice", "Smith"),
            ("Alice", "Smith"),
            ("Bob", "Brown")
        ]);
        result.Items.Where(user => user.LastName == "Smith").Select(user => user.Id).ShouldBe([first, second]);
        result.TotalCount.ShouldBe(4);
        result.Skip.ShouldBe(0);
        result.Take.ShouldBe(50);
    }

    [Fact]
    public async Task Handle_AppliesSkipAndTake_ReturningOnlyThatWindow()
    {
        var handler = CreateHandler(User("Alice"), User("Bob"), User("Charlie"), User("Diana"));

        var result = await handler.Handle(new GetUsersQuery { Skip = 1, Take = 2 }, CancellationToken.None);

        result.Items.Select(user => user.FirstName).ShouldBe(["Bob", "Charlie"]);
        result.Skip.ShouldBe(1);
        result.Take.ShouldBe(2);
        result.TotalCount.ShouldBe(4);
    }

    [Fact]
    public async Task Handle_WhenSkipExceedsCount_ReturnsEmptyPageButFullTotalCount()
    {
        var handler = CreateHandler(User("Alice"), User("Bob"));

        var result = await handler.Handle(new GetUsersQuery { Skip = 5, Take = 10 }, CancellationToken.None);

        result.Items.ShouldBeEmpty();
        result.TotalCount.ShouldBe(2);
    }

    [Fact]
    public async Task Handle_WithMembersOfTheActiveOrganization_ReturnsOnlyThem()
    {
        var alice = User("Alice");
        var bob = User("Bob");
        var handler = Handler([alice, bob], [Membership(alice, Acme), Membership(bob, Globex)]);

        var result = await handler.Handle(new GetUsersQuery(), CancellationToken.None);

        result.Items.ShouldHaveSingleItem().Id.ShouldBe(alice.Id);
    }

    // Membership in any application counts: the page is about the organization's people.
    [Fact]
    public async Task Handle_WithAMembershipThereInAnotherApplication_IncludesTheUser()
    {
        var otto = User("Otto");
        var handler = Handler([otto], [Membership(otto, Globex), Membership(otto, Acme, BillingApp)]);

        var result = await handler.Handle(new GetUsersQuery(), CancellationToken.None);

        result.Items.ShouldHaveSingleItem().Id.ShouldBe(otto.Id);
    }

    [Fact]
    public async Task Handle_WithMembersOfDescendants_ExcludesThem()
    {
        var alice = User("Alice");
        var nora = User("Nora");
        var handler = Handler([alice, nora], [Membership(alice, Acme), Membership(nora, AcmeNetherlands)]);

        var result = await handler.Handle(new GetUsersQuery(), CancellationToken.None);

        result.Items.Select(user => user.FirstName).ShouldBe(["Alice"]);
    }

    [Fact]
    public async Task Handle_WithMembersElsewhere_CountsOnlyTheActiveOrganizations()
    {
        var alice = User("Alice");
        var bob = User("Bob");
        var nora = User("Nora");
        var handler = Handler(
            [alice, bob, nora],
            [Membership(alice, Acme), Membership(bob, Acme), Membership(nora, AcmeNetherlands)]);

        var result = await handler.Handle(new GetUsersQuery { Take = 1 }, CancellationToken.None);

        result.Items.ShouldHaveSingleItem();
        result.TotalCount.ShouldBe(2);
    }

    [Fact]
    public async Task Handle_WithTwoMatchingMemberships_ListsTheUserOnce()
    {
        var alice = User("Alice");
        var handler = Handler([alice], [Membership(alice, Acme), Membership(alice, Acme, BillingApp)]);

        var result = await handler.Handle(new GetUsersQuery(), CancellationToken.None);

        result.Items.ShouldHaveSingleItem();
        result.TotalCount.ShouldBe(1);
    }

    [Fact]
    public async Task Handle_WhenTheCallerHasNoActiveOrganization_ReturnsAnEmptyPage()
    {
        var alice = User("Alice");
        var scope = CallerScopes.Seeing(Acme);
        scope.ActiveOrganizationAsync(Arg.Any<CancellationToken>()).Returns((Kmg.Lumini.Access.Domain.Organizations.OrganizationId?)null);
        var handler = Handler([alice], [Membership(alice, Acme)], scope);

        var result = await handler.Handle(new GetUsersQuery(), CancellationToken.None);

        result.Items.ShouldBeEmpty();
        result.TotalCount.ShouldBe(0);
    }

    [Fact]
    public async Task GetUsers_PendingInvitation_ReturnsVerificationAndInvitationExpiry()
    {
        var expiresAt = new DateTimeOffset(2026, 10, 19, 10, 0, 0, TimeSpan.Zero);
        var invited = User("Dana");
        var verified = new UserReadModel
        {
            Id = Guid.NewGuid(),
            FirstName = "Fox",
            EmailVerifiedAt = new DateTimeOffset(2026, 10, 1, 9, 0, 0, TimeSpan.Zero)
        };
        var handler = Handler(
            [invited, verified],
            [Membership(invited, Acme), Membership(verified, Acme)],
            invitations: new InvitationReadModel { UserId = invited.Id, ExpiresAt = expiresAt });

        var result = await handler.Handle(new GetUsersQuery(), CancellationToken.None);

        var dana = result.Items.Single(user => user.Id == invited.Id);
        dana.EmailVerified.ShouldBeFalse();
        dana.InvitationExpiresAt.ShouldBe(expiresAt);

        var fox = result.Items.Single(user => user.Id == verified.Id);
        fox.EmailVerified.ShouldBeTrue();
        fox.InvitationExpiresAt.ShouldBeNull();
    }
}
