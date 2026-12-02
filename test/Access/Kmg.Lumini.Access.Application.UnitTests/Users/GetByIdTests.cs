using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Application.UnitTests.TestDoubles;
using Kmg.Lumini.Access.Application.Users;
using Kmg.Lumini.Access.Application.Users.ReadModels;
using Kmg.Lumini.Access.Sdk.Users.Queries;

namespace Kmg.Lumini.Access.Application.UnitTests.Users;

// The user detail page's read. The read context is substituted with in-memory IQueryables, so
// these cover the handler's rule; the EF translation is exercised by the integration tier.
public class GetByIdTests
{
    // Acme -> Acme NL; Globex and Initech beside it. The caller stands in Acme.
    private static readonly Guid Acme = new("0a000000-0000-0000-0000-000000000001");
    private static readonly Guid AcmeNetherlands = new("0a000000-0000-0000-0000-000000000002");
    private static readonly Guid Globex = new("0b000000-0000-0000-0000-000000000001");
    private static readonly Guid Initech = new("0c000000-0000-0000-0000-000000000001");
    private static readonly Guid PlatformApp = new("a2000000-0000-0000-0000-000000000001");
    private static readonly Guid BillingApp = new("a2000000-0000-0000-0000-000000000002");
    private static readonly Guid DanaId = new("0d000000-0000-0000-0000-000000000001");

    private static readonly UserReadModel Dana =
        new() { Id = DanaId, FirstName = "Dana", LastName = "Scully", Email = "dana@example.com" };

    private static GetById Handler(ICallerScope scope, params UserMembershipReadModel[] memberships) =>
        Handler(scope, Dana, [], memberships);

    private static GetById Handler(
        ICallerScope scope,
        UserReadModel user,
        InvitationReadModel[] invitations,
        params UserMembershipReadModel[] memberships)
    {
        var db = Substitute.For<IReadDb>();
        db.Users.Returns(new[] { user }.AsQueryable());
        db.UserMemberships.Returns(memberships.AsQueryable());
        db.Invitations.Returns(invitations.AsQueryable());

        return new GetById(db, scope);
    }

    // A caller who reaches Acme and what lies below it.
    private static ICallerScope ReachingAcme() => CallerScopes.Seeing(Acme, AcmeNetherlands);

    private static UserMembershipReadModel Member(Guid organization, Guid? application = null) =>
        new() { UserId = DanaId, ApplicationId = application ?? PlatformApp, OrganizationId = organization };

    private static GetUserByIdQuery Query(Guid? id = null) => new() { Id = id ?? DanaId };

    [Fact]
    public async Task GetUserById_WithAMembershipInTheCallersReach_ReturnsTheUser()
    {
        var handler = Handler(ReachingAcme(), Member(Acme));

        var user = await handler.Handle(Query(), CancellationToken.None);

        user.ShouldNotBeNull().Id.ShouldBe(DanaId);
    }

    // Not a list page: the active-organization filter of the Users list does not apply.
    [Fact]
    public async Task GetUserById_WithAMembershipInADescendantOfTheActiveOrganization_ReturnsTheUser()
    {
        var handler = Handler(ReachingAcme(), Member(AcmeNetherlands));

        var user = await handler.Handle(Query(), CancellationToken.None);

        user.ShouldNotBeNull().Id.ShouldBe(DanaId);
    }

    [Fact]
    public async Task GetUserById_WithAMembershipReachableThroughAnotherOfTheCallersMemberships_ReturnsTheUser()
    {
        // The caller stands in Acme, and also reaches Initech through a membership of their own there.
        var handler = Handler(CallerScopes.Seeing(Acme, AcmeNetherlands, Initech), Member(Initech));

        var user = await handler.Handle(Query(), CancellationToken.None);

        user.ShouldNotBeNull().Id.ShouldBe(DanaId);
    }

    [Fact]
    public async Task GetUserById_WithAReachableMembershipInAnotherApplication_ReturnsTheUser()
    {
        var handler = Handler(ReachingAcme(), Member(Acme, BillingApp));

        var user = await handler.Handle(Query(), CancellationToken.None);

        user.ShouldNotBeNull().Id.ShouldBe(DanaId);
    }

    [Fact]
    public async Task GetUserById_WithOneMembershipInReachAndAnotherOutside_ReturnsTheUser()
    {
        var handler = Handler(ReachingAcme(), Member(Globex, BillingApp), Member(Acme));

        var user = await handler.Handle(Query(), CancellationToken.None);

        user.ShouldNotBeNull().Id.ShouldBe(DanaId);
    }

    [Fact]
    public async Task GetUserById_WithEveryMembershipOutsideTheCallersReach_ReturnsNull()
    {
        var handler = Handler(ReachingAcme(), Member(Globex), Member(Initech, BillingApp));

        var user = await handler.Handle(Query(), CancellationToken.None);

        user.ShouldBeNull();
    }

    [Fact]
    public async Task GetUserById_ForAnUnknownUser_ReturnsNull()
    {
        var handler = Handler(ReachingAcme(), Member(Acme));

        var user = await handler.Handle(Query(new Guid("0d000000-0000-0000-0000-000000000009")), CancellationToken.None);

        user.ShouldBeNull();
    }

    [Fact]
    public async Task GetUserById_Always_ReturnsFirstNameLastNameAndEmail()
    {
        var handler = Handler(ReachingAcme(), Member(Acme));

        var user = await handler.Handle(Query(), CancellationToken.None);

        user.ShouldNotBeNull();
        user.FirstName.ShouldBe("Dana");
        user.LastName.ShouldBe("Scully");
        user.Email.ShouldBe("dana@example.com");
    }

    [Fact]
    public async Task GetUserById_PendingInvitation_ReturnsInvitationExpiry()
    {
        var expiresAt = new DateTimeOffset(2026, 10, 19, 10, 0, 0, TimeSpan.Zero);
        var handler = Handler(
            ReachingAcme(), Dana, [new InvitationReadModel { UserId = DanaId, ExpiresAt = expiresAt }], Member(Acme));

        var user = await handler.Handle(Query(), CancellationToken.None);

        user.ShouldNotBeNull().InvitationExpiresAt.ShouldBe(expiresAt);
    }

    [Fact]
    public async Task GetUserById_NoInvitation_ReturnsNullExpiry()
    {
        var user = await Handler(ReachingAcme(), Member(Acme)).Handle(Query(), CancellationToken.None);

        user.ShouldNotBeNull().InvitationExpiresAt.ShouldBeNull();
        user.EmailVerified.ShouldBeFalse();
    }

    [Fact]
    public async Task GetUserById_VerifiedUser_ReturnsEmailVerified()
    {
        var verified = new UserReadModel
        {
            Id = DanaId,
            FirstName = "Dana",
            Email = "dana@example.com",
            EmailVerifiedAt = new DateTimeOffset(2026, 10, 1, 9, 0, 0, TimeSpan.Zero)
        };

        var user = await Handler(ReachingAcme(), verified, [], Member(Acme)).Handle(Query(), CancellationToken.None);

        user.ShouldNotBeNull().EmailVerified.ShouldBeTrue();
    }
}
