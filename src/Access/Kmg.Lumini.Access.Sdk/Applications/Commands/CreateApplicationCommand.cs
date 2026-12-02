using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Commands;

namespace Kmg.Lumini.Access.Sdk.Applications.Commands;

/// <summary>
/// Creates an application of a hardcoded type inside an organization. Returns the new
/// application's id.
/// </summary>
[RequiresPermission(EntityType.Application, AccessType.Write)]
public class CreateApplicationCommand : ICreateCommand, IOrganizationScopedRequest
{
    /// <summary>
    /// The organization the application is created in, or <c>null</c> for the caller's active
    /// organization.
    /// </summary>
    public Guid? OrganizationId { get; set; }

    public Guid TypeId { get; set; }

    public string Name { get; set; } = string.Empty;

    /// <summary>Application-specific configuration as a JSON document. Optional.</summary>
    public string? Settings { get; set; }

    Guid? IOrganizationScopedRequest.TargetOrganizationId => OrganizationId;
}
