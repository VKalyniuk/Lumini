using Kmg.Lumini.BuildingBlocks.Domain.Events;

namespace Kmg.Lumini.Access.Domain.Applications.Events;

/// <summary>Raised when an <see cref="Application"/> is deleted.</summary>
public sealed record ApplicationDeletedDomainEvent(ApplicationId ApplicationId) : IDomainEvent;
