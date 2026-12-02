using Kmg.Lumini.BuildingBlocks.Domain.Events;

namespace Kmg.Lumini.Access.Domain.Users.Events;

/// <summary>Raised when an identity is detached from a <see cref="User"/>.</summary>
public sealed record UserIdentityRemovedDomainEvent(UserId UserId, string Issuer, string Subject) : IDomainEvent;
