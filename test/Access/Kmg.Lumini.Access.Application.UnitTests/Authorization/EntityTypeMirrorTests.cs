using Kmg.Lumini.Access.Domain.Roles;
using SdkEntityType = Kmg.Lumini.BuildingBlocks.Sdk.Authorization.EntityType;

namespace Kmg.Lumini.Access.Application.UnitTests.Authorization;

// The contract enum mirrors the domain's hardcoded catalog so a request can name an entity
// type without reaching into the domain. A mirror free to drift from what it mirrors is
// worse than no mirror: here the drift would decide who gets in.
public class EntityTypeMirrorTests
{
    [Fact]
    public void EntityType_InBuildingBlocksSdk_MatchesTheDomainCatalogByIdAndName()
    {
        var catalog = EntityTypeAccess.All.ToDictionary(entityType => entityType.Id, entityType => entityType.Name);
        var mirror = Enum.GetValues<SdkEntityType>().ToDictionary(value => (int)value, value => value.ToString());

        mirror.ShouldBe(catalog, ignoreOrder: true);
    }

    [Fact]
    public void EntityTypeMirror_Lead_MatchesDomainIdAndName()
    {
        ((int)SdkEntityType.Lead).ShouldBe(EntityTypeAccess.Lead.Id);
        SdkEntityType.Lead.ToString().ShouldBe(EntityTypeAccess.Lead.Name);
    }
}
