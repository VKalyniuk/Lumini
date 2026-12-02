using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Commands;

namespace Kmg.Lumini.Access.Sdk.Organizations.Commands;

/// <summary>Deletes an existing organization. The root and any non-leaf node are rejected.</summary>
[RequiresPermission(EntityType.Organization, AccessType.Write)]
public class DeleteOrganizationCommand : ICommand, IScopedRequest
{
    public Guid Id { get; set; }

    Guid IScopedRequest.TargetId => Id;
}
