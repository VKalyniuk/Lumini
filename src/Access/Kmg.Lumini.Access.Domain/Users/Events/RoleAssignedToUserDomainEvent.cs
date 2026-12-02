using Kmg.Lumini.BuildingBlocks.Domain.Events;
using Kmg.Lumini.Access.Domain.Roles;

namespace Kmg.Lumini.Access.Domain.Users.Events;

/// <summary>Raised when a role is assigned to a <see cref="User"/>.</summary>
public sealed record RoleAssignedToUserDomainEvent(UserId UserId, ApplicationId ApplicationId, RoleId RoleId) : IDomainEvent;
