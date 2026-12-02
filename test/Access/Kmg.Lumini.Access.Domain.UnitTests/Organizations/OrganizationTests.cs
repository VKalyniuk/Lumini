using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Organizations.Events;

namespace Kmg.Lumini.Access.Domain.UnitTests.Organizations;

public class OrganizationTests
{
    [Fact]
    public void CreateRoot_IsPlatformAtLevelOne_WithFixedIdentity()
    {
        var root = Organization.CreateRoot();

        root.Name.ShouldBe(Organization.RootName);
        root.Name.ShouldBe("Platform");
        root.Level.ShouldBe(1);
        root.Id.ShouldBe(Organization.RootId);
        root.IsRoot.ShouldBeTrue();
    }

    [Fact]
    public void CreateRoot_HasOnlyItsSelfReferenceClosureRow()
    {
        var root = Organization.CreateRoot();

        var self = root.Ancestors.ShouldHaveSingleItem();
        self.AncestorId.ShouldBe(root.Id);
        self.DescendantId.ShouldBe(root.Id);
        self.Depth.ShouldBe(0);
    }

    [Fact]
    public void CreateRoot_RaisesCreatedEvent_WithNoParent()
    {
        var root = Organization.CreateRoot();

        var created = root.DomainEvents.OfType<OrganizationCreatedDomainEvent>().ShouldHaveSingleItem();
        created.OrganizationId.ShouldBe(root.Id);
        created.Name.ShouldBe("Platform");
        created.Level.ShouldBe(1);
        created.ParentId.ShouldBeNull();
    }

    [Fact]
    public void CreateChild_SetsNameAndLevelOneBelowTheParent()
    {
        var root = Organization.CreateRoot();

        var child = Organization.CreateChild(root, "Sales");

        child.Name.ShouldBe("Sales");
        child.Level.ShouldBe(2);
        child.Id.ShouldNotBe(root.Id);
        child.IsRoot.ShouldBeFalse();
    }

    [Fact]
    public void CreateChild_TrimsSurroundingWhitespace()
    {
        var root = Organization.CreateRoot();

        var child = Organization.CreateChild(root, "  Marketing  ");

        child.Name.ShouldBe("Marketing");
    }

    [Fact]
    public void CreateChild_BuildsClosureRows_ForSelfAndEachAncestor()
    {
        var root = Organization.CreateRoot();

        var child = Organization.CreateChild(root, "Sales");

        // A depth-0 self row plus a depth-1 row pointing at the root.
        var self = child.Ancestors.Single(row => row.Depth == 0);
        self.AncestorId.ShouldBe(child.Id);
        self.DescendantId.ShouldBe(child.Id);

        var toRoot = child.Ancestors.Single(row => row.Depth == 1);
        toRoot.AncestorId.ShouldBe(root.Id);
        toRoot.DescendantId.ShouldBe(child.Id);

        child.Ancestors.Count.ShouldBe(2);
    }

    [Fact]
    public void CreateChild_AtThirdLevel_HasClosurePathsToParentAndGrandparent()
    {
        var root = Organization.CreateRoot();
        var parent = Organization.CreateChild(root, "Sales");

        var grandchild = Organization.CreateChild(parent, "EMEA");

        grandchild.Level.ShouldBe(3);

        // self(0), parent(1), grandparent/root(2)
        grandchild.Ancestors.Count.ShouldBe(3);
        grandchild.Ancestors.Single(row => row.Depth == 0).AncestorId.ShouldBe(grandchild.Id);
        grandchild.Ancestors.Single(row => row.Depth == 1).AncestorId.ShouldBe(parent.Id);
        grandchild.Ancestors.Single(row => row.Depth == 2).AncestorId.ShouldBe(root.Id);
    }

    [Fact]
    public void CreateChild_RaisesCreatedEvent_WithParentId()
    {
        var root = Organization.CreateRoot();

        var child = Organization.CreateChild(root, "Sales");

        var created = child.DomainEvents.OfType<OrganizationCreatedDomainEvent>().ShouldHaveSingleItem();
        created.OrganizationId.ShouldBe(child.Id);
        created.Level.ShouldBe(2);
        created.ParentId.ShouldBe(root.Id);
    }

    [Fact]
    public void CreateChild_WithNullParent_Throws()
    {
        Should.Throw<ArgumentNullException>(() => Organization.CreateChild(null!, "Sales"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void CreateChild_WithEmptyName_Throws(string? name)
    {
        var root = Organization.CreateRoot();

        Should.Throw<ArgumentException>(() => Organization.CreateChild(root, name!));
    }

    [Fact]
    public void CreateChild_WithNameExceedingMaxLength_Throws()
    {
        var root = Organization.CreateRoot();
        var tooLong = new string('a', Organization.NameMaxLength + 1);

        Should.Throw<ArgumentException>(() => Organization.CreateChild(root, tooLong));
    }

    [Fact]
    public void Rename_ChangesTheNameAndRaisesRenamedEvent()
    {
        var child = Organization.CreateChild(Organization.CreateRoot(), "Sales");

        child.Rename("Revenue");

        child.Name.ShouldBe("Revenue");
        var renamed = child.DomainEvents.OfType<OrganizationRenamedDomainEvent>().ShouldHaveSingleItem();
        renamed.OrganizationId.ShouldBe(child.Id);
        renamed.Name.ShouldBe("Revenue");
    }

    [Fact]
    public void Rename_WithSameName_IsNoOpAndRaisesNoRenamedEvent()
    {
        var child = Organization.CreateChild(Organization.CreateRoot(), "Sales");

        child.Rename("  Sales  ");

        child.Name.ShouldBe("Sales");
        child.DomainEvents.OfType<OrganizationRenamedDomainEvent>().ShouldBeEmpty();
    }

    [Fact]
    public void Rename_WithInvalidName_Throws()
    {
        var child = Organization.CreateChild(Organization.CreateRoot(), "Sales");

        Should.Throw<ArgumentException>(() => child.Rename(" "));
    }

    [Fact]
    public void MarkDeleted_RaisesDeletedEvent()
    {
        var child = Organization.CreateChild(Organization.CreateRoot(), "Sales");

        child.MarkDeleted();

        var deleted = child.DomainEvents.OfType<OrganizationDeletedDomainEvent>().ShouldHaveSingleItem();
        deleted.OrganizationId.ShouldBe(child.Id);
    }
}
