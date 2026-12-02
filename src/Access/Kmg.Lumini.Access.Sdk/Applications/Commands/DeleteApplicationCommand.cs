using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Commands;

namespace Kmg.Lumini.Access.Sdk.Applications.Commands;

/// <summary>Deletes an application.</summary>
[RequiresPermission(EntityType.Application, AccessType.Write)]
public class DeleteApplicationCommand : ICommand, IScopedRequest
{
    public Guid Id { get; set; }

    Guid IScopedRequest.TargetId => Id;
}
