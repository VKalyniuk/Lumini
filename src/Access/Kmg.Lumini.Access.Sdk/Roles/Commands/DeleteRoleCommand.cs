using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Commands;

namespace Kmg.Lumini.Access.Sdk.Roles.Commands;

/// <summary>Deletes an existing role.</summary>
[RequiresPermission(EntityType.Role, AccessType.Write)]
public class DeleteRoleCommand : ICommand, IScopedRequest
{
    public Guid Id { get; set; }

    Guid IScopedRequest.TargetId => Id;
}
