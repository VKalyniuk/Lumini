using Kmg.Lumini.BuildingBlocks.Domain.Events;

namespace Kmg.Lumini.Access.Domain.Users.Events;

/// <summary>
/// Raised whenever a <see cref="LocalCredential"/>'s password is replaced, by its owner or
/// by somebody else. What makes an administrator issuing a password an auditable act rather
/// than a silent one.
/// </summary>
/// <remarks>
/// An in-process notification inside Access, published through MediatR during
/// <c>SaveChanges</c> like <c>UserRegisteredDomainEvent</c>. It cannot reach the BFF, which
/// is a separate process with no bus between them: ending sessions is the BFF's own job,
/// done where it handles the call.
/// </remarks>
/// <param name="ChangedByTheOwner">
/// Whether the person whose password it is chose it. False for an administrative set and for
/// the configured value the seeded administrator starts with.
/// </param>
public sealed record PasswordChangedDomainEvent(UserId UserId, bool ChangedByTheOwner) : IDomainEvent;
