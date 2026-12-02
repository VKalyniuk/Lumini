using Kmg.Lumini.BuildingBlocks.Domain.Events;

namespace Kmg.Lumini.Access.Domain.Roles.Events;

public sealed record RoleRenamedDomainEvent(RoleId RoleId, string Name) : IDomainEvent;
