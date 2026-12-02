using Kmg.Lumini.BuildingBlocks.Domain.Events;
using Kmg.Lumini.Access.Domain.Organizations;

namespace Kmg.Lumini.Access.Domain.Users.Events;

/// <summary>Raised when a user stops being a member of an organization in an application.</summary>
public sealed record UserLeftOrganizationDomainEvent(UserId UserId, ApplicationId ApplicationId, OrganizationId OrganizationId)
    : IDomainEvent;
