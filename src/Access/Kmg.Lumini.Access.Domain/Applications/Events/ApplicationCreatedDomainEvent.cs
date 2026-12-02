using Kmg.Lumini.BuildingBlocks.Domain.Events;
using Kmg.Lumini.Access.Domain.Organizations;

namespace Kmg.Lumini.Access.Domain.Applications.Events;

/// <summary>Raised when an <see cref="Application"/> is created in an organization.</summary>
public sealed record ApplicationCreatedDomainEvent(
    ApplicationId ApplicationId,
    OrganizationId OrganizationId,
    Guid TypeId,
    string Name) : IDomainEvent;
