using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Application.Identity;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Application.Organizations.ReadModels;
using Kmg.Lumini.Access.Application.Users;
using Kmg.Lumini.Access.Application.Users.ReadModels;
using Kmg.Lumini.Access.Domain.Users;
using Kmg.Lumini.Access.Sdk.Users.Queries;

namespace Kmg.Lumini.Access.Application.UnitTests.Users;

// What a user may switch to, and therefore what a switcher may offer. Reach is navigation,
// not a grant: it answers whatever the user holds, and it names nothing outside reach.
public class GetReachableOrganizationsTests
{
    // Platform -> Acme -> Acme NL; Platform -> Globex. Dana is owned by Globex.
    private static readonly Guid Platform = new("00000000-0000-0000-0000-000000000001");
    private static readonly Guid Acme = new("0a000000-0000-0000-0000-000000000001");
    private static readonly Guid AcmeNetherlands = new("0a000000-0000-0000-0000-000000000002");
    private static readonly Guid Globex = new("0b000000-0000-0000-0000-000000000001");
    private static readonly Guid DanaId = new("0d000000-0000-0000-0000-000000000001");
    private static readonly Guid PlatformApp = new("a2000000-0000-0000-0000-000000000001");
    private static readonly Guid BillingApp = new("a2000000-0000-0000-0000-000000000002");

    private static UserMembershipReadModel Member(Guid organization, Guid? application = null) =>
        new() { UserId = DanaId, ApplicationId = application ?? PlatformApp, OrganizationId = organization };

    private static IReadDb Tree(params UserMembershipReadModel[] memberships)
    {
        var db = Substitute.For<IReadDb>();
        db.Users.Returns(new[] { new UserReadModel { Id = DanaId, FirstName = "Dana" } }.AsQueryable());
        db.UserIdentities.Returns(new[]
        {
            new UserIdentityReadModel { UserId = DanaId, Issuer = UserIdentity.LocalIssuer, Subject = "dana" }
        }.AsQueryable());
        db.UserMemberships.Returns(memberships.AsQueryable());
        db.UserRoles.Returns(Array.Empty<UserRoleReadModel>().AsQueryable());
        db.RoleAccesses.Returns(Array.Empty<Kmg.Lumini.Access.Application.Roles.ReadModels.RoleAccessReadModel>().AsQueryable());
        db.Organizations.Returns(new[]
        {
            new OrganizationReadModel { Id = Platform, Name = "Platform", Level = 1 },
            new OrganizationReadModel { Id = Acme, Name = "Acme", Level = 2 },
            new OrganizationReadModel { Id = Globex, Name = "Globex", Level = 2 },
            new OrganizationReadModel { Id = AcmeNetherlands, Name = "Acme Netherlands", Level = 3 }
        }.AsQueryable());
        db.OrganizationClosures.Returns(new[]
        {
            new OrganizationClosureReadModel { AncestorId = Platform, DescendantId = Platform, Depth = 0 },
            new OrganizationClosureReadModel { AncestorId = Acme, DescendantId = Acme, Depth = 0 },
            new OrganizationClosureReadModel { AncestorId = Platform, DescendantId = Acme, Depth = 1 },
            new OrganizationClosureReadModel { AncestorId = AcmeNetherlands, DescendantId = AcmeNetherlands, Depth = 0 },
            new OrganizationClosureReadModel { AncestorId = Acme, DescendantId = AcmeNetherlands, Depth = 1 },
            new OrganizationClosureReadModel { AncestorId = Platform, DescendantId = AcmeNetherlands, Depth = 2 },
            new OrganizationClosureReadModel { AncestorId = Globex, DescendantId = Globex, Depth = 0 },
            new OrganizationClosureReadModel { AncestorId = Platform, DescendantId = Globex, Depth = 1 }
        }.AsQueryable());

        return db;
    }

    private static CallerScope Scope(IReadDb db)
    {
        var identity = Substitute.For<ICallerIdentity>();
        identity.Current.Returns(new Caller(UserIdentity.LocalIssuer, "dana", PlatformApp));

        return TestDoubles.SharedGate.Scope(identity, db);
    }

    private static RequestAuthorizer Authorizer(IReadDb db)
    {
        var identity = Substitute.For<ICallerIdentity>();
        identity.Current.Returns(new Caller(UserIdentity.LocalIssuer, "dana", PlatformApp));

        return TestDoubles.SharedGate.Authorizer(identity, db);
    }

    private static Task<List<Kmg.Lumini.Access.Sdk.Organizations.OrganizationDto>> Reachable(IReadDb db) =>
        Reachable(db, Scope(db));

    private static async Task<List<Kmg.Lumini.Access.Sdk.Organizations.OrganizationDto>> Reachable(IReadDb db, ICallerScope scope)
    {
        var page = await new GetReachableOrganizations(db, scope)
            .Handle(new GetReachableOrganizationsQuery(), CancellationToken.None);

        return page.Items.ToList();
    }

    [Fact]
    public async Task GetReachableOrganizations_ReturnsEveryMembershipsSubtree()
    {
        // Several roots of reach, as the handler still allows for: a double, since the domain
        // gives a user one membership per application.
        var db = Tree();
        var reachable = await Reachable(db, ReachFixture.Reaching(db, Acme, Globex));

        reachable.Select(organization => organization.Name).ShouldBe(["Acme", "Globex", "Acme Netherlands"]);
    }

    [Fact]
    public async Task GetReachableOrganizations_ExcludesOrganizationsReachedOnlyInAnotherApplication()
    {
        var reachable = await Reachable(Tree(Member(Acme), Member(Globex, BillingApp)));

        reachable.Select(organization => organization.Id).ShouldBe([Acme, AcmeNetherlands]);
    }

    [Fact]
    public async Task GetReachableOrganizations_IncludesAMembershipOutsideTheCallersOwnSubtree()
    {
        // Dana is owned by Globex and cannot see Acme; a membership there reaches it anyway.
        var reachable = await Reachable(Tree(Member(Acme)));

        reachable.ShouldContain(organization => organization.Id == Acme);
    }

    [Fact]
    public async Task GetReachableOrganizations_WhenTheParentIsOutOfReach_ReturnsNoParent()
    {
        var reachable = await Reachable(Tree(Member(Acme)));

        reachable.Single(organization => organization.Id == Acme).ParentId.ShouldBeNull();
        reachable.Single(organization => organization.Id == AcmeNetherlands).ParentId.ShouldBe(Acme);
    }

    [Fact]
    public async Task GetReachableOrganizations_WithNoGrants_StillAnswers()
    {
        // Dana holds no role at all. The gate lets the query through, and the handler answers.
        var db = Tree(Member(Acme));
        var authorizer = Authorizer(db);

        await Should.NotThrowAsync(() => authorizer.AuthorizeAsync(new GetReachableOrganizationsQuery()));
        (await Reachable(db)).ShouldNotBeEmpty();
    }

    [Fact]
    public async Task GetReachableOrganizations_WithNoMembership_ReturnsEmpty()
    {
        (await Reachable(Tree())).ShouldBeEmpty();
    }
}
