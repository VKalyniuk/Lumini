using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Application.Identity;
using Kmg.Lumini.BuildingBlocks.Domain.Authorization;

namespace Kmg.Lumini.BuildingBlocks.Application.UnitTests.Authorization;

// The org claim is a request, not a fact: honoured only while it is within reach of the
// membership as the cached context has it now.
public class CallerContextTests
{
    private const int User = 2;

    private static readonly Guid Dana = new("0d000000-0000-0000-0000-000000000001");
    private static readonly Guid Platform = new("a2000000-0000-0000-0000-000000000001");
    private static readonly Guid Acme = new("0a000000-0000-0000-0000-000000000001");
    private static readonly Guid AcmeNetherlands = new("0a000000-0000-0000-0000-000000000002");
    private static readonly Guid AcmeBelgium = new("0a000000-0000-0000-0000-000000000003");
    private static readonly Guid Elsewhere = new("0b000000-0000-0000-0000-000000000001");

    private static CallerContext Context(Guid? membership, Guid? claim = null, params Grant[] grants) =>
        Context(membership, claim, Substitute.For<IOrganizationAncestry>(), Platform, grants);

    private static CallerContext Context(
        Guid? membership,
        Guid? claim,
        IOrganizationAncestry ancestry,
        Guid? application,
        params Grant[] grants)
    {
        var identity = Substitute.For<ICallerIdentity>();
        identity.Current.Returns(new Caller("issuer", "dana", application, claim));

        var provider = Substitute.For<IUserContextProvider>();
        provider.GetAsync(Arg.Any<CancellationToken>()).Returns(new UserContext(Dana, application, membership, grants));

        // Acme NL and Acme BE are siblings under Acme; Elsewhere is its own root.
        ancestry.AncestryOfAsync(Acme, Arg.Any<CancellationToken>()).Returns([Acme]);
        ancestry.AncestryOfAsync(AcmeNetherlands, Arg.Any<CancellationToken>()).Returns([AcmeNetherlands, Acme]);
        ancestry.AncestryOfAsync(AcmeBelgium, Arg.Any<CancellationToken>()).Returns([AcmeBelgium, Acme]);
        ancestry.AncestryOfAsync(Elsewhere, Arg.Any<CancellationToken>()).Returns([Elsewhere]);

        return new CallerContext(identity, provider, ancestry);
    }

    [Fact]
    public async Task ActiveOrganizationAsync_WhenTheClaimIsWithinReach_IsTheClaim()
    {
        var active = await Context(Acme, claim: AcmeNetherlands).ActiveOrganizationAsync(TestContext.Current.CancellationToken);

        active.ShouldBe(AcmeNetherlands);
    }

    [Fact]
    public async Task ActiveOrganizationAsync_WhenTheClaimIsOutOfReach_IsTheMembershipOrganization()
    {
        var active = await Context(Acme, claim: Elsewhere).ActiveOrganizationAsync(TestContext.Current.CancellationToken);

        active.ShouldBe(Acme);
    }

    [Fact]
    public async Task ActiveOrganizationAsync_WithNoMembership_IsNull()
    {
        var active = await Context(membership: null, claim: AcmeNetherlands).ActiveOrganizationAsync(TestContext.Current.CancellationToken);

        active.ShouldBeNull();
    }

    [Fact]
    public async Task PermissionsAsync_WithNoMembership_IsNone()
    {
        var permissions = await Context(membership: null, grants: new Grant(User, AccessType.Write))
            .PermissionsAsync(TestContext.Current.CancellationToken);

        permissions.ShouldBeSameAs(EffectivePermissions.None);
    }

    [Fact]
    public async Task PermissionsAsync_WithAMembership_IsScopedAtItWithTheContextsGrants()
    {
        var permissions = await Context(AcmeNetherlands, grants: new Grant(User, AccessType.Write))
            .PermissionsAsync(TestContext.Current.CancellationToken);

        permissions.Scope.ShouldBe(AcmeNetherlands);
        permissions.Grants[User].ShouldBe(AccessType.Write);
        permissions.Allows(User, AccessType.Write, [Acme]).ShouldBeFalse();
    }

    [Fact]
    public async Task PermissionsAsync_WhenStandingAtTheMembership_IgnoresRolesDefinedBelowIt()
    {
        var permissions = await Context(Acme, grants: new Grant(User, AccessType.Write, AcmeNetherlands))
            .PermissionsAsync(TestContext.Current.CancellationToken);

        permissions.Grants.ShouldBeEmpty();
    }

    [Fact]
    public async Task PermissionsAsync_WhenSwitchedBelowARolesOrganization_CountsThatRole()
    {
        var permissions = await Context(Acme, claim: AcmeNetherlands, grants: new Grant(User, AccessType.Write, AcmeNetherlands))
            .PermissionsAsync(TestContext.Current.CancellationToken);

        permissions.Grants[User].ShouldBe(AccessType.Write);
    }

    [Fact]
    public async Task PermissionsAsync_WithNoActiveOrganization_IsNone()
    {
        // A membership, but a request that names no application: nowhere to stand.
        var permissions = await Context(Acme, null, Substitute.For<IOrganizationAncestry>(), application: null,
                new Grant(User, AccessType.Write, Acme))
            .PermissionsAsync(TestContext.Current.CancellationToken);

        permissions.ShouldBeSameAs(EffectivePermissions.None);
    }

    [Fact]
    public async Task PermissionsAsync_UsesTheActiveOrganizationsAncestry()
    {
        var ancestry = Substitute.For<IOrganizationAncestry>();
        var context = Context(Acme, AcmeNetherlands, ancestry, Platform, new Grant(User, AccessType.Write, Acme));

        var permissions = await context.PermissionsAsync(TestContext.Current.CancellationToken);

        permissions.Grants[User].ShouldBe(AccessType.Write);
        await ancestry.Received().AncestryOfAsync(AcmeNetherlands, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task PermissionsAsync_WhenSwitchedBelowTheMembership_StillReachesTheWholeMembershipSubtree()
    {
        // Standing at Acme NL with a role from Acme, the membership's: Acme and the sibling
        // Acme BE are still within the rights' scope.
        var permissions = await Context(Acme, claim: AcmeNetherlands, grants: new Grant(User, AccessType.Write, Acme))
            .PermissionsAsync(TestContext.Current.CancellationToken);

        permissions.Scope.ShouldBe(Acme);
        permissions.Allows(User, AccessType.Write, [Acme]).ShouldBeTrue();
        permissions.Allows(User, AccessType.Write, [AcmeBelgium, Acme]).ShouldBeTrue();
    }
}
