using Kmg.Lumini.BuildingBlocks.Domain.Events;

namespace Kmg.Lumini.Access.Domain.Users.Events;

/// <summary>
/// Raised when a new <see cref="User"/> is registered. Where they are is announced by the
/// <see cref="UserJoinedOrganizationDomainEvent"/> raised for their first membership.
/// </summary>
public sealed record UserRegisteredDomainEvent(UserId UserId, string FirstName, string? LastName) : IDomainEvent;
