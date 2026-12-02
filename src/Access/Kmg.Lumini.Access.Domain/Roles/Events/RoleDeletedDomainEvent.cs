using Kmg.Lumini.BuildingBlocks.Domain.Events;

namespace Kmg.Lumini.Access.Domain.Roles.Events;

public sealed record RoleDeletedDomainEvent(RoleId RoleId) : IDomainEvent;
