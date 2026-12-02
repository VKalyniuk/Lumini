using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Commands;

namespace Kmg.Lumini.Access.Sdk.Organizations.Commands;

/// <summary>Renames an existing organization.</summary>
[RequiresPermission(EntityType.Organization, AccessType.Write)]
public class UpdateOrganizationCommand : IUpdateCommand, IScopedRequest
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    Guid IScopedRequest.TargetId => Id;
}
