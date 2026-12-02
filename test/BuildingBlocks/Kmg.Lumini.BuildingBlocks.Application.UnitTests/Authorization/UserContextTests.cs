using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Domain.Authorization;

namespace Kmg.Lumini.BuildingBlocks.Application.UnitTests.Authorization;

// Which roles count follows where the caller stands: a role defined at the active organization
// or above it counts, one defined below it or in another branch does not. Where the counted
// roles apply does not move - always the membership's subtree.
public class UserContextTests
{
    private const int User = 2;
    private const int Role = 4;

    private static readonly Guid Dana = new("0d000000-0000-0000-0000-000000000001");
    private static readonly Guid Platform = new("a2000000-0000-0000-0000-000000000001");

    // Root above Acme; Acme NL and Acme BE are siblings under Acme.
    private static readonly Guid Root = new("00000000-0000-0000-0000-000000000001");
    private static readonly Guid Acme = new("0a000000-0000-0000-0000-000000000001");
    private static readonly Guid AcmeNetherlands = new("0a000000-0000-0000-0000-000000000002");
    private static readonly Guid AcmeBelgium = new("0a000000-0000-0000-0000-000000000003");

    private static readonly Guid[] AtAcme = [Acme, Root];
    private static readonly Guid[] AtAcmeNetherlands = [AcmeNetherlands, Acme, Root];

    private static UserContext MemberOfAcme(params Grant[] grants) => new(Dana, Platform, Acme, grants);

    [Fact]
    public void Permissions_WithTwoGrantsForOneEntityType_KeepsTheHigher()
    {
        // Two roles granting one entity type arrive as two grants; the context keeps them as
        // stored and the ladder decides.
        var context = MemberOfAcme(
            new Grant(User, AccessType.Read, Acme), new Grant(User, AccessType.Write, Acme), new Grant(Role, AccessType.Read, Acme));

        var permissions = context.Permissions(AtAcme);

        permissions.Scope.ShouldBe(Acme);
        permissions.Grants[User].ShouldBe(AccessType.Write);
        permissions.Grants[Role].ShouldBe(AccessType.Read);
    }

    [Fact]
    public void Permissions_RoleAtTheActiveOrganization_CountsItsGrants()
    {
        var permissions = MemberOfAcme(new Grant(User, AccessType.Write, AcmeNetherlands)).Permissions(AtAcmeNetherlands);

        permissions.Grants[User].ShouldBe(AccessType.Write);
    }

    [Fact]
    public void Permissions_RoleAboveTheActiveOrganization_CountsItsGrants()
    {
        var permissions = MemberOfAcme(new Grant(User, AccessType.Write, Acme)).Permissions(AtAcmeNetherlands);

        permissions.Grants[User].ShouldBe(AccessType.Write);
    }

    [Fact]
    public void Permissions_RoleAtThePlatformRoot_CountsItsGrants()
    {
        var permissions = MemberOfAcme(new Grant(User, AccessType.Write, Root)).Permissions(AtAcmeNetherlands);

        permissions.Grants[User].ShouldBe(AccessType.Write);
    }

    [Fact]
    public void Permissions_RoleBelowTheActiveOrganization_IgnoresItsGrants()
    {
        var permissions = MemberOfAcme(new Grant(User, AccessType.Write, AcmeNetherlands)).Permissions(AtAcme);

        permissions.Grants.ShouldBeEmpty();
        permissions.Allows(User, AccessType.Read, [AcmeNetherlands, Acme, Root]).ShouldBeFalse();
    }

    [Fact]
    public void Permissions_RoleInAnotherBranch_IgnoresItsGrants()
    {
        var permissions = MemberOfAcme(new Grant(User, AccessType.Write, AcmeBelgium)).Permissions(AtAcmeNetherlands);

        permissions.Grants.ShouldBeEmpty();
    }

    [Fact]
    public void Permissions_SameEntityTypeFromCountedAndIgnoredRoles_TakesOnlyTheCountedLevel()
    {
        // Write comes from a role below where the caller stands, Read from one above it.
        var context = MemberOfAcme(
            new Grant(User, AccessType.Write, AcmeNetherlands), new Grant(User, AccessType.Read, Acme));

        var permissions = context.Permissions(AtAcme);

        permissions.Grants[User].ShouldBe(AccessType.Read);
    }

    [Fact]
    public void Permissions_WithAnEmptyActiveAncestry_HoldsNoGrants()
    {
        var permissions = MemberOfAcme(new Grant(User, AccessType.Write, Acme)).Permissions([]);

        permissions.Grants.ShouldBeEmpty();
    }

    [Fact]
    public void Permissions_GrantWithNoRoleOrganization_CountsWhereverTheCallerStands()
    {
        // Written before grants said where their role was defined: counts as every grant did then.
        var context = MemberOfAcme(new Grant(User, AccessType.Write));

        context.Permissions(AtAcme).Grants[User].ShouldBe(AccessType.Write);
        context.Permissions([]).Grants[User].ShouldBe(AccessType.Write);
    }

    [Fact]
    public void Permissions_WithNoMembership_IsNone()
    {
        var context = new UserContext(Dana, Platform, null, [new Grant(User, AccessType.Write, Acme)]);

        context.Permissions(AtAcme).ShouldBeSameAs(EffectivePermissions.None);
    }

    [Fact]
    public void Permissions_WithCountedGrants_IsScopedAtTheMembershipOrganization()
    {
        // Standing at Acme NL with a role from Acme: the scope stays Acme, so its sibling Acme BE
        // and Acme itself are still reached.
        var permissions = MemberOfAcme(new Grant(User, AccessType.Write, Acme)).Permissions(AtAcmeNetherlands);

        permissions.Scope.ShouldBe(Acme);
        permissions.Allows(User, AccessType.Write, [Acme, Root]).ShouldBeTrue();
        permissions.Allows(User, AccessType.Write, [AcmeBelgium, Acme, Root]).ShouldBeTrue();
    }
}
