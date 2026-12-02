using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Queries;

namespace Kmg.Lumini.Access.Sdk.Applications.Queries;

/// <summary>Fetches a single application by id, or null when it does not exist.</summary>
[RequiresPermission(EntityType.Application, AccessType.Read)]
public class GetApplicationByIdQuery : IQuery<ApplicationDto?>, IScopedRequest
{
    public Guid Id { get; set; }

    Guid IScopedRequest.TargetId => Id;
}
