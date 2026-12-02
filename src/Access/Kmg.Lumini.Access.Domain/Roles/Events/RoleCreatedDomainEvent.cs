using Kmg.Lumini.BuildingBlocks.Domain.Events;
using Kmg.Lumini.Access.Domain.Organizations;

namespace Kmg.Lumini.Access.Domain.Roles.Events;

public sealed record RoleCreatedDomainEvent(RoleId RoleId, OrganizationId OrganizationId, string Name) : IDomainEvent;
