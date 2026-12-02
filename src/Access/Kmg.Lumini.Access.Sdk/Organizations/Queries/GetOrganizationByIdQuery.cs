using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Queries;

namespace Kmg.Lumini.Access.Sdk.Organizations.Queries;

/// <summary>Fetches a single organization by id, or null when it does not exist.</summary>
[RequiresPermission(EntityType.Organization, AccessType.Read)]
public class GetOrganizationByIdQuery : IQuery<OrganizationDto?>, IScopedRequest
{
    public Guid Id { get; set; }

    Guid IScopedRequest.TargetId => Id;
}
