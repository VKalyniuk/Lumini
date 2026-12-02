using Kmg.Lumini.BuildingBlocks.Domain.Authorization;
using Kmg.Lumini.BuildingBlocks.Domain.Events;

namespace Kmg.Lumini.Access.Domain.Roles.Events;

/// <summary>
/// Raised when a role is granted an access level over an entity type, or the level of
/// an existing grant changes.
/// </summary>
public sealed record RoleAccessGrantedDomainEvent(RoleId RoleId, int EntityTypeAccessId, AccessType Access) : IDomainEvent;
