using Kmg.Lumini.BuildingBlocks.Domain.Events;

namespace Kmg.Lumini.Access.Domain.Applications.Events;

/// <summary>Raised when an <see cref="Application"/>'s settings document changes.</summary>
public sealed record ApplicationSettingsChangedDomainEvent(ApplicationId ApplicationId, string Settings) : IDomainEvent;
