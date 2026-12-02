using Kmg.Lumini.BuildingBlocks.Domain.Authorization;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Roles;
using Kmg.Lumini.Access.Domain.Roles.Events;

namespace Kmg.Lumini.Access.Domain.UnitTests.Roles;

public class RoleTests
{
    private static readonly OrganizationId AnyOrganization =
        new(new Guid("00000000-0000-0000-0000-000000000001"));

    [Fact]
    public void Create_SetsOrganizationAndName_WithNoAccesses()
    {
        var role = Role.Create(AnyOrganization, "Auditor");

        role.OrganizationId.ShouldBe(AnyOrganization);
        role.Name.ShouldBe("Auditor");
        role.Accesses.ShouldBeEmpty();
        role.Id.Value.ShouldNotBe(Guid.Empty);
    }

    [Fact]
    public void Create_TrimsSurroundingWhitespace()
    {
        var role = Role.Create(AnyOrganization, "  Auditor  ");

        role.Name.ShouldBe("Auditor");
    }

    [Fact]
    public void Create_RaisesCreatedEvent()
    {
        var role = Role.Create(AnyOrganization, "Auditor");

        var created = role.DomainEvents.OfType<RoleCreatedDomainEvent>().ShouldHaveSingleItem();
        created.RoleId.ShouldBe(role.Id);
        created.OrganizationId.ShouldBe(AnyOrganization);
        created.Name.ShouldBe("Auditor");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_WithEmptyName_Throws(string? name)
    {
        Should.Throw<ArgumentException>(() => Role.Create(AnyOrganization, name!));
    }

    [Fact]
    public void Create_WithNameExceedingMaxLength_Throws()
    {
        var tooLong = new string('a', Role.NameMaxLength + 1);

        Should.Throw<ArgumentException>(() => Role.Create(AnyOrganization, tooLong));
    }

    [Fact]
    public void GrantAccess_AddsAGrant_AndRaisesGrantedEvent()
    {
        var role = Role.Create(AnyOrganization, "Auditor");

        role.GrantAccess(EntityTypeAccess.User, AccessType.Read);

        var grant = role.Accesses.ShouldHaveSingleItem();
        grant.RoleId.ShouldBe(role.Id);
        grant.EntityTypeAccessId.ShouldBe(EntityTypeAccess.User.Id);
        grant.Access.ShouldBe(AccessType.Read);

        var granted = role.DomainEvents.OfType<RoleAccessGrantedDomainEvent>().ShouldHaveSingleItem();
        granted.EntityTypeAccessId.ShouldBe(EntityTypeAccess.User.Id);
        granted.Access.ShouldBe(AccessType.Read);
    }

    [Fact]
    public void GrantAccess_ForSameEntityTypeTwice_KeepsASingleGrantAtTheNewLevel()
    {
        var role = Role.Create(AnyOrganization, "Auditor");

        role.GrantAccess(EntityTypeAccess.User, AccessType.Read);
        role.GrantAccess(EntityTypeAccess.User, AccessType.Write);

        var grant = role.Accesses.ShouldHaveSingleItem();
        grant.Access.ShouldBe(AccessType.Write);
    }

    [Fact]
    public void GrantAccess_WithUnchangedLevel_IsNoOpAndRaisesNoSecondEvent()
    {
        var role = Role.Create(AnyOrganization, "Auditor");
        role.GrantAccess(EntityTypeAccess.User, AccessType.Write);

        role.GrantAccess(EntityTypeAccess.User, AccessType.Write);

        role.Accesses.ShouldHaveSingleItem();
        role.DomainEvents.OfType<RoleAccessGrantedDomainEvent>().Count().ShouldBe(1);
    }

    [Fact]
    public void GrantAccess_WithNullEntityType_Throws()
    {
        var role = Role.Create(AnyOrganization, "Auditor");

        Should.Throw<ArgumentNullException>(() => role.GrantAccess(null!, AccessType.Read));
    }

    [Fact]
    public void RevokeAccess_RemovesTheGrant_AndRaisesRevokedEvent()
    {
        var role = Role.Create(AnyOrganization, "Auditor");
        role.GrantAccess(EntityTypeAccess.User, AccessType.Write);

        role.RevokeAccess(EntityTypeAccess.User);

        role.Accesses.ShouldBeEmpty();
        var revoked = role.DomainEvents.OfType<RoleAccessRevokedDomainEvent>().ShouldHaveSingleItem();
        revoked.EntityTypeAccessId.ShouldBe(EntityTypeAccess.User.Id);
    }

    [Fact]
    public void RevokeAccess_WhenNotGranted_IsNoOp()
    {
        var role = Role.Create(AnyOrganization, "Auditor");

        role.RevokeAccess(EntityTypeAccess.User);

        role.DomainEvents.OfType<RoleAccessRevokedDomainEvent>().ShouldBeEmpty();
    }

    [Fact]
    public void Rename_ChangesTheNameAndRaisesRenamedEvent()
    {
        var role = Role.Create(AnyOrganization, "Auditor");

        role.Rename("Reviewer");

        role.Name.ShouldBe("Reviewer");
        var renamed = role.DomainEvents.OfType<RoleRenamedDomainEvent>().ShouldHaveSingleItem();
        renamed.Name.ShouldBe("Reviewer");
    }

    [Fact]
    public void Rename_WithSameName_IsNoOpAndRaisesNoRenamedEvent()
    {
        var role = Role.Create(AnyOrganization, "Auditor");

        role.Rename("  Auditor  ");

        role.Name.ShouldBe("Auditor");
        role.DomainEvents.OfType<RoleRenamedDomainEvent>().ShouldBeEmpty();
    }

    [Fact]
    public void MarkDeleted_RaisesDeletedEvent()
    {
        var role = Role.Create(AnyOrganization, "Auditor");

        role.MarkDeleted();

        role.DomainEvents.OfType<RoleDeletedDomainEvent>().ShouldHaveSingleItem();
    }
}
