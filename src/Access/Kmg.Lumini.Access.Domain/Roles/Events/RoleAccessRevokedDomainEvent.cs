using Kmg.Lumini.BuildingBlocks.Domain.Events;

namespace Kmg.Lumini.Access.Domain.Roles.Events;

/// <summary>Raised when a role's access over an entity type is revoked.</summary>
public sealed record RoleAccessRevokedDomainEvent(RoleId RoleId, int EntityTypeAccessId) : IDomainEvent;
