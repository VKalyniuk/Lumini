using Kmg.Lumini.BuildingBlocks.Domain.Events;

namespace Kmg.Lumini.Access.Domain.Applications.Events;

/// <summary>Raised when an <see cref="Application"/> is renamed.</summary>
public sealed record ApplicationRenamedDomainEvent(ApplicationId ApplicationId, string Name) : IDomainEvent;
