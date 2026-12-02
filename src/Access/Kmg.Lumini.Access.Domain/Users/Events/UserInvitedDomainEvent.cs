using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.BuildingBlocks.Domain.Events;

namespace Kmg.Lumini.Access.Domain.Users.Events;

/// <summary>
/// Raised when a user is sent an invitation link, first or again. Carries the raw token and
/// what the email greets with, because the invited user may not be stored yet when it is
/// handled: a handler cannot load them.
/// </summary>
/// <remarks>
/// The only place the raw token exists inside Access. Domain events are dispatched during
/// <c>SaveChanges</c> and never stored; the handler that publishes the integration message is
/// what carries the token on.
/// </remarks>
/// <param name="OrganizationId">
/// The organization of the user's first membership: whose email template the message is sent
/// with (spec 027).
/// </param>
/// <param name="Email">The normalized address the link goes to.</param>
/// <param name="Token">The raw token the link carries.</param>
/// <param name="ExpiresAt">The first instant at which the link no longer works.</param>
public sealed record UserInvitedDomainEvent(
    UserId UserId,
    OrganizationId OrganizationId,
    string Email,
    string FirstName,
    string Token,
    DateTimeOffset ExpiresAt) : IDomainEvent;
