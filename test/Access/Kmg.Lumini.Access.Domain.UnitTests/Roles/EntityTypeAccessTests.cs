using Kmg.Lumini.Access.Domain.Roles;

namespace Kmg.Lumini.Access.Domain.UnitTests.Roles;

public class EntityTypeAccessTests
{
    [Fact]
    public void All_ContainsTheEightHardcodedTypesWithStableIds()
    {
        EntityTypeAccess.All.Select(entityType => (entityType.Id, entityType.Name))
            .ShouldBe(
            [
                (1, "Organization"),
                (2, "User"),
                (3, "Application"),
                (4, "Role"),
                (5, "Subscription"),
                (6, "EmailTemplate"),
                (7, "Search"),
                (8, "Lead")
            ]);
    }

    [Theory]
    [InlineData(1, "Organization")]
    [InlineData(2, "User")]
    [InlineData(3, "Application")]
    [InlineData(4, "Role")]
    [InlineData(5, "Subscription")]
    [InlineData(6, "EmailTemplate")]
    [InlineData(7, "Search")]
    [InlineData(8, "Lead")]
    public void FromId_WithKnownId_ReturnsTheType(int id, string name)
    {
        var entityType = EntityTypeAccess.FromId(id);

        entityType.ShouldNotBeNull();
        entityType.Id.ShouldBe(id);
        entityType.Name.ShouldBe(name);
    }

    [Fact]
    public void EntityTypeAccess_All_ContainsEmailTemplate()
    {
        EntityTypeAccess.All.ShouldContain(EntityTypeAccess.EmailTemplate);
        EntityTypeAccess.EmailTemplate.Id.ShouldBe(6);
    }

    [Fact]
    public void QuantTypes_EveryEntry_IsInTheCatalog()
    {
        EntityTypeAccess.QuantTypes.ShouldNotBeNull();
        EntityTypeAccess.QuantTypes.ShouldAllBe(entityType => EntityTypeAccess.All.Contains(entityType));
    }

    [Fact]
    public void LeadGenTypes_EveryEntry_IsInTheCatalog()
    {
        EntityTypeAccess.LeadGenTypes.ShouldNotBeNull();
        EntityTypeAccess.LeadGenTypes.ShouldAllBe(entityType => EntityTypeAccess.All.Contains(entityType));
    }

    [Fact]
    public void LeadGenTypes_ContainsSearch()
    {
        EntityTypeAccess.LeadGenTypes.ShouldContain(EntityTypeAccess.Search);
        EntityTypeAccess.Search.Id.ShouldBe(7);
    }

    [Fact]
    public void EntityTypeAccess_Lead_IsIdEightInAllAndLeadGenTypes()
    {
        EntityTypeAccess.Lead.Id.ShouldBe(8);
        EntityTypeAccess.Lead.Name.ShouldBe("Lead");
        EntityTypeAccess.FromId(8).ShouldBe(EntityTypeAccess.Lead);
        EntityTypeAccess.All.ShouldContain(EntityTypeAccess.Lead);
        EntityTypeAccess.LeadGenTypes.ShouldContain(EntityTypeAccess.Lead);
        EntityTypeAccess.QuantTypes.ShouldNotContain(EntityTypeAccess.Lead);
    }

    [Fact]
    public void FromId_WithUnknownId_ReturnsNull()
    {
        EntityTypeAccess.FromId(999).ShouldBeNull();
    }

    [Fact]
    public void Equality_IsByIdOnly()
    {
        EntityTypeAccess.FromId(1).ShouldBe(EntityTypeAccess.Organization);
    }
}
