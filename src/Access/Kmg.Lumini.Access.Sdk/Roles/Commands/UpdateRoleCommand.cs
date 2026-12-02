using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Commands;

namespace Kmg.Lumini.Access.Sdk.Roles.Commands;

/// <summary>
/// Renames a role and reconciles its access grants to exactly the supplied set:
/// entity types present are granted (or updated), entity types absent are revoked.
/// </summary>
[RequiresPermission(EntityType.Role, AccessType.Write)]
public class UpdateRoleCommand : IUpdateCommand, IScopedRequest
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    /// <summary>The full desired set of access grants — at most one per entity type.</summary>
    public List<RoleAccessInput> Accesses { get; set; } = [];

    Guid IScopedRequest.TargetId => Id;
}
