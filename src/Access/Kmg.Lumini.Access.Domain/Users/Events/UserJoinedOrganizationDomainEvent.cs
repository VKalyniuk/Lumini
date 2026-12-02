using Kmg.Lumini.BuildingBlocks.Domain.Events;
using Kmg.Lumini.Access.Domain.Organizations;

namespace Kmg.Lumini.Access.Domain.Users.Events;

/// <summary>Raised when a user becomes a member of an organization in an application.</summary>
public sealed record UserJoinedOrganizationDomainEvent(UserId UserId, ApplicationId ApplicationId, OrganizationId OrganizationId)
    : IDomainEvent;
