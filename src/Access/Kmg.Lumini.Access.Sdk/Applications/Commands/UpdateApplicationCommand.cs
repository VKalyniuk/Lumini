using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Commands;

namespace Kmg.Lumini.Access.Sdk.Applications.Commands;

/// <summary>Updates an application's name and settings.</summary>
[RequiresPermission(EntityType.Application, AccessType.Write)]
public class UpdateApplicationCommand : IUpdateCommand, IScopedRequest
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    /// <summary>Application-specific configuration as a JSON document. Optional.</summary>
    public string? Settings { get; set; }

    Guid IScopedRequest.TargetId => Id;
}
