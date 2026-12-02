using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Queries;

namespace Kmg.Lumini.Access.Sdk.Applications.Queries;

/// <summary>Returns the application types an application can be created with; single-instance types are left out.</summary>
[RequiresPermission(EntityType.Application, AccessType.Read)]
public class GetApplicationTypesQuery : IQuery<List<ApplicationTypeDto>>
{
}
