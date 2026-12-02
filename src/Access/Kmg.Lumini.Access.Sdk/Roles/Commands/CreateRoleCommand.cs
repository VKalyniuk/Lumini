using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Commands;

namespace Kmg.Lumini.Access.Sdk.Roles.Commands;

/// <summary>
/// Creates a role inside an organization with an initial set of access grants. Returns
/// the new role's id.
/// </summary>
[RequiresPermission(EntityType.Role, AccessType.Write)]
public class CreateRoleCommand : ICreateCommand, IOrganizationScopedRequest
{
    /// <summary>
    /// The organization the role is created in, or <c>null</c> for the caller's active
    /// organization.
    /// </summary>
    public Guid? OrganizationId { get; set; }

    public string Name { get; set; } = string.Empty;

    /// <summary>The role's access grants — at most one per entity type.</summary>
    public List<RoleAccessInput> Accesses { get; set; } = [];

    Guid? IOrganizationScopedRequest.TargetOrganizationId => OrganizationId;
}
