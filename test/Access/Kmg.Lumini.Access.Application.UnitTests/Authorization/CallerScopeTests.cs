using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Application.Identity;
using Kmg.Lumini.BuildingBlocks.Domain.Authorization;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Application.Organizations.ReadModels;
using Kmg.Lumini.Access.Application.Users.ReadModels;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Users;

namespace Kmg.Lumini.Access.Application.UnitTests.Authorization;

// The org claim is what the BFF says the session stands in. It is a request: honoured only
// while the caller reaches it through a membership in the application they entered, so a
// membership removed since cannot keep a session standing where the person no longer belongs.
public class CallerScopeTests
{
    private static readonly Guid Acme = new("0a000000-0000-0000-0000-000000000001");
    private static readonly Guid AcmeNetherlands = new("0a000000-0000-0000-0000-000000000002");
    private static readonly Guid Elsewhere = new("0b000000-0000-0000-0000-000000000001");
    private static readonly Guid DanaId = new("0d000000-0000-0000-0000-000000000001");
    private static readonly Guid PlatformApp = new("a2000000-0000-0000-0000-000000000001");
    private static readonly Guid BillingApp = new("a2000000-0000-0000-0000-000000000002");

    private static readonly Guid AuditorId = new("0e000000-0000-0000-0000-000000000001");
    private static readonly Guid OperatorId = new("0e000000-0000-0000-0000-000000000002");
    private static readonly Guid ClerkId = new("0e000000-0000-0000-0000-000000000003");

    private static CallerScope Scope(Caller caller, params UserMembershipReadModel[] memberships)
    {
        var identity = Substitute.For<ICallerIdentity>();
        identity.Current.Returns(caller);

        var db = Substitute.For<IReadDb>();
        db.Users.Returns(new[] { new UserReadModel { Id = DanaId, FirstName = "Dana" } }.AsQueryable());
        db.UserIdentities.Returns(new[]
        {
            new UserIdentityReadModel { UserId = DanaId, Issuer = UserIdentity.LocalIssuer, Subject = "dana" }
        }.AsQueryable());
        db.UserMemberships.Returns(memberships.AsQueryable());

        // An Auditor role defined in Acme, granting User Read, held by Dana.
        // A Clerk role defined in Acme NL, below Acme, granting Organization Read, held by Dana too.
        // And an Operator role defined in Acme granting Role Write, held on her Billing membership only.
        db.UserRoles.Returns(new[]
        {
            new UserRoleReadModel { UserId = DanaId, ApplicationId = PlatformApp, RoleId = AuditorId },
            new UserRoleReadModel { UserId = DanaId, ApplicationId = PlatformApp, RoleId = ClerkId },
            new UserRoleReadModel { UserId = DanaId, ApplicationId = BillingApp, RoleId = OperatorId }
        }.AsQueryable());
        db.Roles.Returns(new[]
        {
            new Kmg.Lumini.Access.Application.Roles.ReadModels.RoleReadModel { Id = AuditorId, OrganizationId = Acme, Name = "Auditor" },
            new Kmg.Lumini.Access.Application.Roles.ReadModels.RoleReadModel { Id = ClerkId, OrganizationId = AcmeNetherlands, Name = "Clerk" },
            new Kmg.Lumini.Access.Application.Roles.ReadModels.RoleReadModel { Id = OperatorId, OrganizationId = Acme, Name = "Operator" }
        }.AsQueryable());
        db.RoleAccesses.Returns(new[]
        {
            new Kmg.Lumini.Access.Application.Roles.ReadModels.RoleAccessReadModel
            {
                RoleId = AuditorId, EntityTypeAccessId = 2, Access = Kmg.Lumini.BuildingBlocks.Sdk.Authorization.AccessType.Read
            },
            new Kmg.Lumini.Access.Application.Roles.ReadModels.RoleAccessReadModel
            {
                RoleId = ClerkId, EntityTypeAccessId = 1, Access = Kmg.Lumini.BuildingBlocks.Sdk.Authorization.AccessType.Read
            },
            new Kmg.Lumini.Access.Application.Roles.ReadModels.RoleAccessReadModel
            {
                RoleId = OperatorId, EntityTypeAccessId = 4, Access = Kmg.Lumini.BuildingBlocks.Sdk.Authorization.AccessType.Write
            }
        }.AsQueryable());

        // Acme NL sits under Acme; Elsewhere is its own root.
        db.OrganizationClosures.Returns(new[]
        {
            new OrganizationClosureReadModel { AncestorId = Acme, DescendantId = Acme, Depth = 0 },
            new OrganizationClosureReadModel { AncestorId = AcmeNetherlands, DescendantId = AcmeNetherlands, Depth = 0 },
            new OrganizationClosureReadModel { AncestorId = Acme, DescendantId = AcmeNetherlands, Depth = 1 },
            new OrganizationClosureReadModel { AncestorId = Elsewhere, DescendantId = Elsewhere, Depth = 0 }
        }.AsQueryable());

        return TestDoubles.SharedGate.Scope(identity, db);
    }

    private static Caller Dana(Guid? application = null, Guid? organization = null) =>
        new(UserIdentity.LocalIssuer, "dana", application ?? PlatformApp, organization);

    private static UserMembershipReadModel Member(Guid organization, Guid? application = null) =>
        new() { UserId = DanaId, ApplicationId = application ?? PlatformApp, OrganizationId = organization };

    [Fact]
    public async Task CallerScope_ActiveOrganization_WhenTheClaimIsWithinReach_IsTheClaim()
    {
        // A descendant of a membership, not a membership itself: reach runs down the tree.
        var scope = Scope(Dana(organization: AcmeNetherlands), Member(Acme));

        (await scope.ActiveOrganizationAsync()).ShouldBe(new OrganizationId(AcmeNetherlands));
    }

    [Fact]
    public async Task CallerScope_ActiveOrganization_WhenTheClaimIsOutOfReach_IsTheMembershipOrganization()
    {
        var scope = Scope(Dana(organization: Elsewhere), Member(Acme));

        (await scope.ActiveOrganizationAsync()).ShouldBe(new OrganizationId(Acme));
    }

    [Fact]
    public async Task CallerScope_ActiveOrganization_WhenThereIsNoClaim_IsTheMembershipOrganization()
    {
        var scope = Scope(Dana(), Member(Acme));

        (await scope.ActiveOrganizationAsync()).ShouldBe(new OrganizationId(Acme));
    }

    [Fact]
    public async Task CallerScope_ActiveOrganization_WhenCallerHasNoApplication_IsNull()
    {
        var scope = Scope(Dana() with { ApplicationId = null }, Member(Acme));

        (await scope.ActiveOrganizationAsync()).ShouldBeNull();
    }

    [Fact]
    public async Task CallerScope_ActiveOrganization_OnlyReadsTheCallersApplication()
    {
        // A member of Elsewhere in Billing, of Acme in the Platform: entering the Platform
        // and asking for Elsewhere reaches nothing, and entering Billing lands in Elsewhere.
        var memberships = new[] { Member(Acme), Member(Elsewhere, BillingApp) };

        (await Scope(Dana(organization: Elsewhere), memberships).ActiveOrganizationAsync())
            .ShouldBe(new OrganizationId(Acme));
        (await Scope(Dana(BillingApp), memberships).ActiveOrganizationAsync())
            .ShouldBe(new OrganizationId(Elsewhere));
    }

    // The role was defined in Acme, above the membership: where it was defined decides
    // nothing, the membership decides where it applies.
    [Fact]
    public async Task PermissionsAsync_WithARoleFromAnAncestor_ScopesAtTheMembershipOrganization()
    {
        var permissions = await Scope(Dana(), Member(AcmeNetherlands)).PermissionsAsync();

        permissions.Scope.ShouldBe(AcmeNetherlands);
        permissions.Grants.ShouldContainKey(Kmg.Lumini.Access.Domain.Roles.EntityTypeAccess.User.Id);
        permissions.Allows(
                Kmg.Lumini.Access.Domain.Roles.EntityTypeAccess.User.Id,
                Kmg.Lumini.BuildingBlocks.Domain.Authorization.AccessType.Read,
                [Acme])
            .ShouldBeFalse();
    }

    [Fact]
    public async Task PermissionsAsync_WithNoMembershipInTheApplication_HoldsNothing()
    {
        var permissions = await Scope(Dana(), Member(Acme, BillingApp)).PermissionsAsync();

        permissions.ShouldBeSameAs(Kmg.Lumini.BuildingBlocks.Domain.Authorization.EffectivePermissions.None);
    }

    [Fact]
    public async Task PermissionsAsync_WithNoApplication_HoldsNothing()
    {
        var permissions = await Scope(Dana() with { ApplicationId = null }, Member(Acme)).PermissionsAsync();

        permissions.ShouldBeSameAs(Kmg.Lumini.BuildingBlocks.Domain.Authorization.EffectivePermissions.None);
    }

    [Fact]
    public async Task ReachableOrganizationsAsync_WithOneMembership_IsItsSubtree()
    {
        var reachable = await Scope(Dana(), Member(Acme), Member(Elsewhere, BillingApp)).ReachableOrganizationsAsync();

        reachable.ToList().ShouldBe([Acme, AcmeNetherlands], ignoreOrder: true);
    }

    [Fact]
    public async Task ReachableOrganizationsAsync_UsesTheMembershipOrganizationFromTheContext()
    {
        // The membership comes from the cached context: the scope reads the closure table for
        // the subtree, and never user_memberships for who the caller is.
        var db = Substitute.For<IReadDb>();
        db.OrganizationClosures.Returns(new[]
        {
            new OrganizationClosureReadModel { AncestorId = Acme, DescendantId = Acme, Depth = 0 },
            new OrganizationClosureReadModel { AncestorId = AcmeNetherlands, DescendantId = AcmeNetherlands, Depth = 0 },
            new OrganizationClosureReadModel { AncestorId = Acme, DescendantId = AcmeNetherlands, Depth = 1 }
        }.AsQueryable());
        var context = Substitute.For<IUserContextProvider>();
        context.GetAsync(Arg.Any<CancellationToken>())
            .Returns(new UserContext(DanaId, PlatformApp, AcmeNetherlands, []));

        var scope = new CallerScope(
            Substitute.For<ICallerContext>(), context, db);
        var reachable = await scope.ReachableOrganizationsAsync(TestContext.Current.CancellationToken);

        reachable.ToList().ShouldBe([AcmeNetherlands]);
        _ = db.DidNotReceive().UserMemberships;
    }

    [Fact]
    public async Task ReachableOrganizationsAsync_WithNoApplication_IsEmpty()
    {
        var reachable = await Scope(Dana() with { ApplicationId = null }, Member(Acme)).ReachableOrganizationsAsync();

        reachable.ShouldBeEmpty();
    }

    [Fact]
    public async Task PermissionsAsync_WithRolesOnTwoApplications_CountsOnlyTheRequestsApplication()
    {
        var memberships = new[] { Member(Acme), Member(Acme, BillingApp) };

        var inPlatform = await Scope(Dana(), memberships).PermissionsAsync();
        var inBilling = await Scope(Dana(BillingApp), memberships).PermissionsAsync();

        inPlatform.Grants.Keys.ShouldBe([Kmg.Lumini.Access.Domain.Roles.EntityTypeAccess.User.Id]);
        inBilling.Grants.Keys.ShouldBe([Kmg.Lumini.Access.Domain.Roles.EntityTypeAccess.Role.Id]);
    }

    [Fact]
    public async Task PermissionsAsync_StandingAboveARolesOrganization_IgnoresItsGrants()
    {
        // Standing in Acme, her membership: the Clerk of Acme NL, below it, counts for nothing.
        var permissions = await Scope(Dana(), Member(Acme)).PermissionsAsync(TestContext.Current.CancellationToken);

        permissions.Grants.Keys.ShouldBe([Kmg.Lumini.Access.Domain.Roles.EntityTypeAccess.User.Id]);
    }

    [Fact]
    public async Task PermissionsAsync_SwitchedToARolesOrganization_CountsItsGrants()
    {
        // Switched down to Acme NL: the Clerk counts, and the Auditor of Acme above still does.
        var permissions = await Scope(Dana(organization: AcmeNetherlands), Member(Acme))
            .PermissionsAsync(TestContext.Current.CancellationToken);

        permissions.Scope.ShouldBe(Acme);
        permissions.Grants.Keys.OrderBy(id => id).ShouldBe([
            Kmg.Lumini.Access.Domain.Roles.EntityTypeAccess.Organization.Id,
            Kmg.Lumini.Access.Domain.Roles.EntityTypeAccess.User.Id]);
    }
}
