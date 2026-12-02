using Kmg.Lumini.BuildingBlocks.Domain.Events;
using Kmg.Lumini.LeadGenSearch.Domain.Businesses;

namespace Kmg.Lumini.LeadGenSearch.Domain.Leads;

// The lead's events carry ids and a time only: never its note or any provider content
// (spec LG-008). They stay inside the service; no integration message is published.

/// <summary>Raised when a <see cref="Lead"/> is saved.</summary>
public sealed record LeadCreatedDomainEvent(
    LeadId LeadId,
    Guid OrganizationId,
    BusinessId BusinessId,
    DateTimeOffset OccurredAt) : IDomainEvent;

/// <summary>Raised when a <see cref="Lead"/>'s status or note changes.</summary>
public sealed record LeadTriageChangedDomainEvent(
    LeadId LeadId,
    Guid OrganizationId,
    DateTimeOffset OccurredAt) : IDomainEvent;

/// <summary>Raised when a <see cref="Lead"/> is being deleted.</summary>
public sealed record LeadDeletedDomainEvent(
    LeadId LeadId,
    Guid OrganizationId,
    BusinessId BusinessId,
    DateTimeOffset OccurredAt) : IDomainEvent;
