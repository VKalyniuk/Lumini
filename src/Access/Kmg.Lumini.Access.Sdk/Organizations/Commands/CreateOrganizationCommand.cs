using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Commands;

namespace Kmg.Lumini.Access.Sdk.Organizations.Commands;

/// <summary>
/// Creates a new organization under an existing parent. Returns the new
/// organization's id. The root ("Platform") is seeded and not created this way.
/// </summary>
[RequiresPermission(EntityType.Organization, AccessType.Write)]
public class CreateOrganizationCommand : ICreateCommand, IOrganizationScopedRequest
{
    /// <summary>
    /// The organization the new one is created under, or <c>null</c> for the caller's active
    /// organization.
    /// </summary>
    public Guid? ParentId { get; set; }

    public string Name { get; set; } = string.Empty;

    Guid? IOrganizationScopedRequest.TargetOrganizationId => ParentId;
}
