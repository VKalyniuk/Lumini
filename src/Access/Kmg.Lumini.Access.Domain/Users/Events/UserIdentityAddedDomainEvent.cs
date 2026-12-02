using Kmg.Lumini.BuildingBlocks.Domain.Events;

namespace Kmg.Lumini.Access.Domain.Users.Events;

/// <summary>Raised when an identity is attached to a <see cref="User"/>.</summary>
public sealed record UserIdentityAddedDomainEvent(UserId UserId, string Issuer, string Subject) : IDomainEvent;
