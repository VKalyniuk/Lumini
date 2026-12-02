using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Queries;

namespace Kmg.Lumini.Access.Sdk.Roles.Queries;

/// <summary>Returns the hardcoded catalog of entity types that access can be granted over.</summary>
[RequiresPermission(EntityType.Role, AccessType.Read)]
public class GetEntityTypeAccessesQuery : IQuery<List<EntityTypeAccessDto>>
{
}
