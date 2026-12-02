using Kmg.Lumini.BuildingBlocks.Domain.Events;

namespace Kmg.Lumini.Access.Domain.Organizations.Events;

/// <summary>Raised when an <see cref="Organization"/> is renamed.</summary>
public sealed record OrganizationRenamedDomainEvent(OrganizationId OrganizationId, string Name) : IDomainEvent;
