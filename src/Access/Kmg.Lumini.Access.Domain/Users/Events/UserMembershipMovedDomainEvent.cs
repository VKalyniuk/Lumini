using Kmg.Lumini.BuildingBlocks.Domain.Events;
using Kmg.Lumini.Access.Domain.Organizations;

namespace Kmg.Lumini.Access.Domain.Users.Events;

/// <summary>
/// Raised when a user's membership in an application moves to another organization. The
/// roles that did not come along are announced one by one with
/// <see cref="RoleRemovedFromUserDomainEvent"/>.
/// </summary>
public sealed record UserMembershipMovedDomainEvent(
    UserId UserId,
    ApplicationId ApplicationId,
    OrganizationId From,
    OrganizationId To) : IDomainEvent;
