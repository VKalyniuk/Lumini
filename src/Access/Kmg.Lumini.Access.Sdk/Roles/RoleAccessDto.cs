using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;

namespace Kmg.Lumini.Access.Sdk.Roles;

/// <summary>
/// A single access grant on a role: an <see cref="Access"/> level over the entity type
/// identified by <paramref name="EntityTypeAccessId"/>. <paramref name="EntityTypeAccessName"/>
/// is resolved from the hardcoded catalog for display.
/// </summary>
public record RoleAccessDto(int EntityTypeAccessId, string EntityTypeAccessName, AccessType Access);
