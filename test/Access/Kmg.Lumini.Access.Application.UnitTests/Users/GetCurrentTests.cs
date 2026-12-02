using Kmg.Lumini.BuildingBlocks.Application.Identity;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.Access.Application.Applications.ReadModels;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Application.Organizations.ReadModels;
using Kmg.Lumini.Access.Application.Roles.ReadModels;
using Kmg.Lumini.Access.Application.Users;
using Kmg.Lumini.Access.Application.Users.ReadModels;
using Kmg.Lumini.Access.Domain.Users;
using Kmg.Lumini.Access.Sdk.Users.Queries;

namespace Kmg.Lumini.Access.Application.UnitTests.Users;

// This is the query the client asks on every page load to know who it is talking to, so
// the two ways it can fail have to stay distinguishable: nobody is signed in, versus
// somebody is signed in and the service has never heard of them.
public class GetCurrentTests
{
    private static readonly Guid Acme = new("0a000000-0000-0000-0000-000000000001");
    private static readonly Guid DanaId = new("0d000000-0000-0000-0000-000000000001");
    private static readonly Guid AuditorId = new("0e000000-0000-0000-0000-000000000001");
    private static readonly Guid AcmeNetherlands = new("0a000000-0000-0000-0000-000000000002");
    private static readonly Guid Elsewhere = new("0b000000-0000-0000-0000-000000000001");
    private static readonly Guid PlatformApp = new("a2000000-0000-0000-0000-000000000001");
    private static readonly Guid BillingApp = new("a2000000-0000-0000-0000-0000000000b1");

    // The scope is the real one: what the client is told has to be what the gate decides.
    private static GetCurrent Handler(ICallerIdentity identity, IReadDb db) =>
        new(identity, db, TestDoubles.SharedGate.Scope(identity, db));

    private static UserMembershipReadModel Member(Guid organization, Guid? application = null) =>
        new() { UserId = DanaId, ApplicationId = application ?? PlatformApp, OrganizationId = organization };

    private static ICallerIdentity Caller(Caller? caller)
    {
        var identity = Substitute.For<ICallerIdentity>();
        identity.Current.Returns(caller);

        return identity;
    }

    private static IReadDb ReadDb(
        UserIdentityReadModel[]? identities = null,
        UserRoleReadModel[]? assignments = null,
        RoleReadModel[]? roles = null,
        RoleAccessReadModel[]? accesses = null,
        UserMembershipReadModel[]? memberships = null)
    {
        var db = Substitute.For<IReadDb>();
        db.UserMemberships.Returns((memberships ?? []).AsQueryable());
        db.Organizations.Returns(new[]
        {
            new OrganizationReadModel { Id = Acme, Name = "Acme", Level = 1 },
            new OrganizationReadModel { Id = AcmeNetherlands, Name = "Acme Netherlands", Level = 2 },
            new OrganizationReadModel { Id = Elsewhere, Name = "Elsewhere", Level = 1 }
        }.AsQueryable());
        db.OrganizationClosures.Returns(new[]
        {
            new OrganizationClosureReadModel { AncestorId = Acme, DescendantId = Acme, Depth = 0 },
            new OrganizationClosureReadModel { AncestorId = AcmeNetherlands, DescendantId = AcmeNetherlands, Depth = 0 },
            new OrganizationClosureReadModel { AncestorId = Acme, DescendantId = AcmeNetherlands, Depth = 1 },
            new OrganizationClosureReadModel { AncestorId = Elsewhere, DescendantId = Elsewhere, Depth = 0 }
        }.AsQueryable());
        db.Users.Returns(new[]
        {
            new UserReadModel { Id = DanaId, FirstName = "Dana", LastName = "Scully" }
        }.AsQueryable());
        db.Applications.Returns(new[]
        {
            new ApplicationReadModel { Id = PlatformApp, OrganizationId = Acme, Name = "Platform" },
            new ApplicationReadModel { Id = BillingApp, OrganizationId = Acme, Name = "Billing" }
        }.AsQueryable());
        db.UserIdentities.Returns((identities ?? []).AsQueryable());
        db.UserRoles.Returns((assignments ?? []).AsQueryable());
        db.Roles.Returns((roles ?? []).AsQueryable());
        db.RoleAccesses.Returns((accesses ?? []).AsQueryable());

        return db;
    }

    private static UserIdentityReadModel Identity(string issuer, string subject) =>
        new() { UserId = DanaId, Issuer = issuer, Subject = subject };

    [Fact]
    public async Task GetCurrentUser_WhenCallerHasNoIdentity_Refuses()
    {
        var handler = Handler(Caller(null), ReadDb());

        await Should.ThrowAsync<NotAuthenticatedException>(
            () => handler.Handle(new GetCurrentUserQuery(), CancellationToken.None));
    }

    [Fact]
    public async Task GetCurrentUser_Always_ReturnsFirstAndLastName()
    {
        var handler = Handler(
            Caller(new Caller(UserIdentity.LocalIssuer, "dana", PlatformApp)),
            ReadDb(identities: [Identity(UserIdentity.LocalIssuer, "dana")], memberships: [Member(Acme)]));

        var current = await handler.Handle(new GetCurrentUserQuery(), CancellationToken.None);

        current.FirstName.ShouldBe("Dana");
        current.LastName.ShouldBe("Scully");
    }

    [Fact]
    public async Task GetCurrentUser_WhenIdentityMapsToNoUser_ThrowsNotFound()
    {
        // Authenticated, but the service has never heard of them. Distinct from the refusal
        // above: signing in again would not help.
        var handler = Handler(
            Caller(new Caller(UserIdentity.LocalIssuer, "nobody")),
            ReadDb(identities: []));

        await Should.ThrowAsync<NotFoundException>(
            () => handler.Handle(new GetCurrentUserQuery(), CancellationToken.None));
    }

    [Fact]
    public async Task GetCurrentUser_WhenIdentityMapsToUser_ReturnsRolesAndEffectiveGrants()
    {
        // Two roles granting the same entity type at different levels. The flat answer has
        // to be Write — the client must not have to work the ladder out itself.
        var reader = new RoleReadModel { Id = AuditorId, OrganizationId = Acme, Name = "Auditor" };
        var writer = new RoleReadModel { Id = Guid.NewGuid(), OrganizationId = Acme, Name = "Operator" };
        var handler = Handler(
            Caller(new Caller(UserIdentity.LocalIssuer, "dana", PlatformApp)),
            ReadDb(
                identities: [Identity(UserIdentity.LocalIssuer, "dana")],
                memberships: [Member(Acme)],
                assignments:
                [
                    new UserRoleReadModel { UserId = DanaId, ApplicationId = PlatformApp, RoleId = reader.Id },
                    new UserRoleReadModel { UserId = DanaId, ApplicationId = PlatformApp, RoleId = writer.Id }
                ],
                roles: [reader, writer],
                accesses:
                [
                    new RoleAccessReadModel { RoleId = reader.Id, EntityTypeAccessId = 2, Access = AccessType.Read },
                    new RoleAccessReadModel { RoleId = writer.Id, EntityTypeAccessId = 2, Access = AccessType.Write },
                    new RoleAccessReadModel { RoleId = writer.Id, EntityTypeAccessId = 4, Access = AccessType.Read }
                ]));

        var current = await handler.Handle(new GetCurrentUserQuery(), CancellationToken.None);

        current.Id.ShouldBe(DanaId);
        current.Roles.Count.ShouldBe(2);

        current.EffectiveAccesses.Count.ShouldBe(2);
        var user = current.EffectiveAccesses.Single(access => access.EntityTypeAccessId == 2);
        user.Access.ShouldBe(AccessType.Write);
        user.EntityTypeAccessName.ShouldBe("User");
        current.EffectiveAccesses.Single(access => access.EntityTypeAccessId == 4).Access.ShouldBe(AccessType.Read);
    }

    [Fact]
    public async Task GetCurrentUser_WhenCallerUsesASecondProvider_ResolvesTheSameUser()
    {
        // The whole reason identities are a table and not a column: the same person arriving
        // through Google is the same user, with the same roles.
        var handler = Handler(
            Caller(new Caller("accounts.google.com", "1089")),
            ReadDb(identities:
            [
                Identity(UserIdentity.LocalIssuer, "dana"),
                Identity("accounts.google.com", "1089")
            ]));

        var current = await handler.Handle(new GetCurrentUserQuery(), CancellationToken.None);

        current.Id.ShouldBe(DanaId);
    }

    [Fact]
    public async Task GetCurrentUser_WhenAnotherUserHoldsTheSameSubjectFromAnotherIssuer_DoesNotMatch()
    {
        // The issuer is half the key. Matching on subject alone would let one provider's
        // identifier impersonate another provider's.
        var handler = Handler(
            Caller(new Caller("accounts.google.com", "dana")),
            ReadDb(identities: [Identity(UserIdentity.LocalIssuer, "dana")]));

        await Should.ThrowAsync<NotFoundException>(
            () => handler.Handle(new GetCurrentUserQuery(), CancellationToken.None));
    }

    [Fact]
    public async Task GetCurrentUser_WhenAMember_ReturnsTheActiveOrganizationAndMemberships()
    {
        var handler = Handler(
            Caller(new Caller(UserIdentity.LocalIssuer, "dana", PlatformApp, AcmeNetherlands)),
            ReadDb(
                identities: [Identity(UserIdentity.LocalIssuer, "dana")],
                memberships: [Member(Acme)]));

        var current = await handler.Handle(new GetCurrentUserQuery(), CancellationToken.None);

        current.ActiveOrganizationId.ShouldBe(AcmeNetherlands);
        var acme = current.Memberships.ShouldHaveSingleItem();
        acme.OrganizationId.ShouldBe(Acme);
        acme.OrganizationName.ShouldBe("Acme");
        acme.ApplicationId.ShouldBe(PlatformApp);
    }

    [Fact]
    public async Task GetCurrentUser_Memberships_CarryTheApplicationName()
    {
        var handler = Handler(
            Caller(new Caller(UserIdentity.LocalIssuer, "dana", PlatformApp)),
            ReadDb(
                identities: [Identity(UserIdentity.LocalIssuer, "dana")],
                memberships: [Member(Acme)]));

        var current = await handler.Handle(new GetCurrentUserQuery(), CancellationToken.None);

        current.Memberships.ShouldHaveSingleItem().ApplicationName.ShouldBe("Platform");
    }

    // Memberships in other applications are not the entered application's business.
    [Fact]
    public async Task Handle_WithAMembership_ReturnsAtMostOneMembership()
    {
        var handler = Handler(
            Caller(new Caller(UserIdentity.LocalIssuer, "dana", PlatformApp)),
            ReadDb(
                identities: [Identity(UserIdentity.LocalIssuer, "dana")],
                memberships: [Member(Acme), Member(Elsewhere, BillingApp)]));

        var current = await handler.Handle(new GetCurrentUserQuery(), CancellationToken.None);

        current.Memberships.ShouldHaveSingleItem().OrganizationId.ShouldBe(Acme);
    }

    [Fact]
    public async Task GetCurrentUser_WithNoMembership_ReturnsNoActiveOrganization()
    {
        // Still answered: this is how the client learns why every other request is refused.
        var handler = Handler(
            Caller(new Caller(UserIdentity.LocalIssuer, "dana", PlatformApp)),
            ReadDb(identities: [Identity(UserIdentity.LocalIssuer, "dana")]));

        var current = await handler.Handle(new GetCurrentUserQuery(), CancellationToken.None);

        current.ActiveOrganizationId.ShouldBeNull();
        current.Memberships.ShouldBeEmpty();
    }

    [Fact]
    public async Task GetCurrentUser_WhenTheClaimIsOutOfReach_ReturnsTheDefault()
    {
        var handler = Handler(
            Caller(new Caller(UserIdentity.LocalIssuer, "dana", PlatformApp, Elsewhere)),
            ReadDb(
                identities: [Identity(UserIdentity.LocalIssuer, "dana")],
                memberships: [Member(Acme)]));

        var current = await handler.Handle(new GetCurrentUserQuery(), CancellationToken.None);

        current.ActiveOrganizationId.ShouldBe(Acme);
    }

    [Fact]
    public async Task GetCurrentUser_WhenAMember_ReturnsTheActiveOrganizationsName()
    {
        // The active organization is a descendant of the membership, not a membership itself:
        // its name cannot be read off the memberships.
        var handler = Handler(
            Caller(new Caller(UserIdentity.LocalIssuer, "dana", PlatformApp, AcmeNetherlands)),
            ReadDb(
                identities: [Identity(UserIdentity.LocalIssuer, "dana")],
                memberships: [Member(Acme)]));

        var current = await handler.Handle(new GetCurrentUserQuery(), CancellationToken.None);

        current.ActiveOrganizationName.ShouldBe("Acme Netherlands");
    }

    [Fact]
    public async Task GetCurrentUser_WithNoMembership_ReturnsNoActiveOrganizationName()
    {
        var handler = Handler(
            Caller(new Caller(UserIdentity.LocalIssuer, "dana", PlatformApp)),
            ReadDb(identities: [Identity(UserIdentity.LocalIssuer, "dana")]));

        var current = await handler.Handle(new GetCurrentUserQuery(), CancellationToken.None);

        current.ActiveOrganizationName.ShouldBeNull();
    }

    // No application entered: nowhere to stand, so nothing the roles would apply to.
    [Fact]
    public async Task Handle_WithNoApplication_ReturnsNoRolesAccessesOrMemberships()
    {
        var role = new RoleReadModel { Id = AuditorId, OrganizationId = Acme, Name = "Auditor" };
        var handler = Handler(
            Caller(new Caller(UserIdentity.LocalIssuer, "dana")),
            ReadDb(
                identities: [Identity(UserIdentity.LocalIssuer, "dana")],
                memberships: [Member(Acme)],
                assignments: [new UserRoleReadModel { UserId = DanaId, ApplicationId = PlatformApp, RoleId = role.Id }],
                roles: [role],
                accesses: [new RoleAccessReadModel { RoleId = role.Id, EntityTypeAccessId = 2, Access = AccessType.Read }]));

        var current = await handler.Handle(new GetCurrentUserQuery(), CancellationToken.None);

        current.Roles.ShouldBeEmpty();
        current.EffectiveAccesses.ShouldBeEmpty();
        current.Memberships.ShouldBeEmpty();
        current.ActiveOrganizationId.ShouldBeNull();
    }

    [Fact]
    public async Task Handle_WithRolesOnTwoApplications_ReturnsOnlyTheEnteredApplications()
    {
        var billingApp = BillingApp;
        var auditor = new RoleReadModel { Id = AuditorId, OrganizationId = Acme, Name = "Auditor" };
        var operatorRole = new RoleReadModel { Id = Guid.NewGuid(), OrganizationId = Acme, Name = "Operator" };
        var handler = Handler(
            Caller(new Caller(UserIdentity.LocalIssuer, "dana", PlatformApp)),
            ReadDb(
                identities: [Identity(UserIdentity.LocalIssuer, "dana")],
                memberships: [Member(Acme), Member(Acme, billingApp)],
                assignments:
                [
                    new UserRoleReadModel { UserId = DanaId, ApplicationId = PlatformApp, RoleId = auditor.Id },
                    new UserRoleReadModel { UserId = DanaId, ApplicationId = billingApp, RoleId = operatorRole.Id }
                ],
                roles: [auditor, operatorRole],
                accesses:
                [
                    new RoleAccessReadModel { RoleId = auditor.Id, EntityTypeAccessId = 2, Access = AccessType.Read },
                    new RoleAccessReadModel { RoleId = operatorRole.Id, EntityTypeAccessId = 4, Access = AccessType.Write }
                ]));

        var current = await handler.Handle(new GetCurrentUserQuery(), CancellationToken.None);

        current.Roles.ShouldHaveSingleItem().Name.ShouldBe("Auditor");
        current.EffectiveAccesses.ShouldHaveSingleItem().EntityTypeAccessId.ShouldBe(2);
    }

    // Dana is a member at Acme and holds the Auditor of Acme and the Clerk of Acme NL, below it.
    private static IReadDb StandingAboveTheClerk()
    {
        var auditor = new RoleReadModel { Id = AuditorId, OrganizationId = Acme, Name = "Auditor" };
        var clerk = new RoleReadModel
        {
            Id = new Guid("0e000000-0000-0000-0000-000000000003"), OrganizationId = AcmeNetherlands, Name = "Clerk"
        };

        return ReadDb(
            identities: [Identity(UserIdentity.LocalIssuer, "dana")],
            memberships: [Member(Acme)],
            assignments:
            [
                new UserRoleReadModel { UserId = DanaId, ApplicationId = PlatformApp, RoleId = auditor.Id },
                new UserRoleReadModel { UserId = DanaId, ApplicationId = PlatformApp, RoleId = clerk.Id }
            ],
            roles: [auditor, clerk],
            accesses:
            [
                new RoleAccessReadModel { RoleId = auditor.Id, EntityTypeAccessId = 2, Access = AccessType.Read },
                new RoleAccessReadModel { RoleId = clerk.Id, EntityTypeAccessId = 1, Access = AccessType.Write }
            ]);
    }

    [Fact]
    public async Task GetCurrentUser_WhenStandingAboveARolesOrganization_LeavesItsGrantsOutOfEffectiveAccesses()
    {
        var handler = Handler(Caller(new Caller(UserIdentity.LocalIssuer, "dana", PlatformApp)), StandingAboveTheClerk());

        var current = await handler.Handle(new GetCurrentUserQuery(), TestContext.Current.CancellationToken);

        current.EffectiveAccesses.Select(access => access.EntityTypeAccessId).ShouldBe([2]);
    }

    [Fact]
    public async Task GetCurrentUser_WhenStandingAboveARolesOrganization_StillListsTheRole()
    {
        // A user's roles are facts about the user: listed wherever they stand.
        var handler = Handler(Caller(new Caller(UserIdentity.LocalIssuer, "dana", PlatformApp)), StandingAboveTheClerk());

        var current = await handler.Handle(new GetCurrentUserQuery(), TestContext.Current.CancellationToken);

        current.Roles.Select(role => role.Name).Order().ShouldBe(["Auditor", "Clerk"]);
    }
}
