using Kmg.Lumini.BuildingBlocks.Domain.Events;

namespace Kmg.Lumini.Access.Domain.Organizations.Events;

/// <summary>Raised when an <see cref="Organization"/> is deleted.</summary>
public sealed record OrganizationDeletedDomainEvent(OrganizationId OrganizationId) : IDomainEvent;
