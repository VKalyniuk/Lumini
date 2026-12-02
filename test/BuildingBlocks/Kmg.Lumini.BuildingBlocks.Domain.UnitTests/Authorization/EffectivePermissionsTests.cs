using Kmg.Lumini.BuildingBlocks.Domain.Authorization;

namespace Kmg.Lumini.BuildingBlocks.Domain.UnitTests.Authorization;

// Every permission decision on the platform ends here. The two halves are tested apart on
// purpose: a bug that mixes them up — granting the right level in the wrong branch of the
// tree — is the one that looks like the system working.
public class EffectivePermissionsTests
{
    private const int Organization = 1;
    private const int User = 2;
    private const int Application = 3;
    private const int Role = 4;

    private static readonly Guid Acme = new("0a000000-0000-0000-0000-000000000001");
    private static readonly Guid AcmeNetherlands = new("0a000000-0000-0000-0000-000000000002");
    private static readonly Guid Elsewhere = new("0b000000-0000-0000-0000-000000000001");

    // The target's own organization plus everything above it, as the closure table stores it.
    private static Guid[] Ancestry(params Guid[] organizations) => organizations;

    [Fact]
    public void Allows_WithWriteAndReadRequired_IsTrue()
    {
        // The ladder: holding Write is holding Read. Nothing holds Write but Write.
        var permissions = EffectivePermissions.From(Acme, [(Role, AccessType.Write)]);

        permissions.Allows(Role, AccessType.Read, Ancestry(Acme)).ShouldBeTrue();
        permissions.Allows(Role, AccessType.Write, Ancestry(Acme)).ShouldBeTrue();
    }

    [Fact]
    public void Allows_WithReadAndWriteRequired_IsFalse()
    {
        var permissions = EffectivePermissions.From(Acme, [(Role, AccessType.Read)]);

        permissions.Allows(Role, AccessType.Write, Ancestry(Acme)).ShouldBeFalse();
    }

    [Fact]
    public void Allows_WhenScopeIsOnTheTargetsAncestry_IsTrue()
    {
        // Acme NL sits under Acme, so its ancestry carries Acme and the grant reaches it; the
        // granted organization itself is on its own ancestry by the self row.
        var permissions = EffectivePermissions.From(Acme, [(User, AccessType.Write)]);

        permissions.Allows(User, AccessType.Write, Ancestry(Acme)).ShouldBeTrue();
        permissions.Allows(User, AccessType.Write, Ancestry(AcmeNetherlands, Acme)).ShouldBeTrue();
    }

    [Fact]
    public void Allows_WhenScopeIsNotOnTheTargetsAncestry_IsFalse()
    {
        // The level is held; the branch is not. Holding Write over users must not mean
        // holding it over every user on the platform.
        var permissions = EffectivePermissions.From(Acme, [(User, AccessType.Write)]);

        permissions.Allows(User, AccessType.Write, Ancestry(Elsewhere)).ShouldBeFalse();
    }

    // Somebody with no membership where the request is for stands nowhere.
    [Fact]
    public void Allows_WithNoScope_IsFalse()
    {
        var none = EffectivePermissions.None;

        none.Scope.ShouldBeNull();
        none.Grants.ShouldBeEmpty();
        none.Allows(User, AccessType.Read, Ancestry(Acme)).ShouldBeFalse();
        none.Allows(User, AccessType.Read, Ancestry(AcmeNetherlands, Acme)).ShouldBeFalse();
    }

    [Fact]
    public void Allows_WithEmptyAncestry_IsFalse()
    {
        // An unknown target has no ancestry, and no scope reaches nothing.
        var permissions = EffectivePermissions.From(Acme, [(User, AccessType.Write)]);

        permissions.Allows(User, AccessType.Read, []).ShouldBeFalse();
    }

    [Fact]
    public void From_WithTwoGrantsForOneEntityType_KeepsTheHigher()
    {
        var permissions = EffectivePermissions.From(Acme, [(User, AccessType.Write), (User, AccessType.Read)]);

        permissions.Grants[User].ShouldBe(AccessType.Write);
    }

    [Fact]
    public void From_WithNoGrants_GrantsNothing()
    {
        var permissions = EffectivePermissions.From(Acme, []);

        permissions.Grants.ShouldBeEmpty();
        permissions.Allows(User, AccessType.Read, Ancestry(Acme)).ShouldBeFalse();
    }

    [Fact]
    public void From_AcrossSeveralEntityTypes_UnionsThem()
    {
        var permissions = EffectivePermissions.From(Acme, [(Organization, AccessType.Read), (Application, AccessType.Write)]);

        permissions.Grants.Count.ShouldBe(2);
        permissions.Grants[Organization].ShouldBe(AccessType.Read);
        permissions.Grants[Application].ShouldBe(AccessType.Write);
        permissions.Allows(User, AccessType.Read, Ancestry(Acme)).ShouldBeFalse();
    }

    [Fact]
    public void Covers_WithAGrantNotHeld_IsFalse()
    {
        var permissions = EffectivePermissions.From(Acme, [(User, AccessType.Write)]);

        permissions.Covers([(Role, AccessType.Read)]).ShouldBeFalse();
    }

    [Fact]
    public void Covers_WhenAGrantNamesAnUnknownEntityType_IsFalse()
    {
        // An unknown grant cannot be compared against anything, and what cannot be compared
        // cannot be approved. It is never held, because the loader dropped it.
        var permissions = EffectivePermissions.From(Acme, [(User, AccessType.Write)]);

        permissions.Covers([(9999, AccessType.Read)]).ShouldBeFalse();
    }

    [Fact]
    public void Covers_WithALowerGrantThanHeld_IsTrue()
    {
        var permissions = EffectivePermissions.From(Acme, [(User, AccessType.Write), (Role, AccessType.Read)]);

        permissions.Covers([(User, AccessType.Read), (Role, AccessType.Read)]).ShouldBeTrue();
    }

    [Fact]
    public void Covers_WhenAGrantExceedsTheCallersLevel_IsFalse()
    {
        // Reading users does not entitle you to hand out writing them.
        var permissions = EffectivePermissions.From(Acme, [(User, AccessType.Read)]);

        permissions.Covers([(User, AccessType.Write)]).ShouldBeFalse();
    }

    [Fact]
    public void Covers_WithNoScope_IsFalseEvenForNoGrants()
    {
        EffectivePermissions.None.Covers([]).ShouldBeFalse();
    }

    [Fact]
    public void Covers_WithScopeAndNoGrants_IsTrue()
    {
        EffectivePermissions.From(Acme, []).Covers([]).ShouldBeTrue();
    }

    [Fact]
    public void OwnScope_WithNoScope_IsEmpty()
    {
        EffectivePermissions.None.OwnScope.ShouldBeEmpty();
        EffectivePermissions.From(Acme, []).OwnScope.ShouldBe([Acme]);
    }
}
