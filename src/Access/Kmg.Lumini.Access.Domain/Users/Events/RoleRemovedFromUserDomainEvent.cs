using Kmg.Lumini.BuildingBlocks.Domain.Events;
using Kmg.Lumini.Access.Domain.Roles;

namespace Kmg.Lumini.Access.Domain.Users.Events;

/// <summary>Raised when a role is taken away from a <see cref="User"/>.</summary>
public sealed record RoleRemovedFromUserDomainEvent(UserId UserId, ApplicationId ApplicationId, RoleId RoleId) : IDomainEvent;
