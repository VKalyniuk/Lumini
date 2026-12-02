using Kmg.Lumini.BuildingBlocks.Domain.Events;

namespace Kmg.Lumini.Access.Domain.Users.Events;

/// <summary>Raised when a <see cref="User"/>'s first or last name changes.</summary>
public sealed record UserRenamedDomainEvent(UserId UserId, string FirstName, string? LastName) : IDomainEvent;
