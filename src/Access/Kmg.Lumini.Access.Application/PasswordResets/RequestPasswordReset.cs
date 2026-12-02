using Kmg.Lumini.BuildingBlocks.Application.Caching;
using Kmg.Lumini.BuildingBlocks.Application.Commands;
using Kmg.Lumini.Access.Application.Invitations;
using Kmg.Lumini.Access.Application.Users;
using Kmg.Lumini.Access.Domain.Users;
using Kmg.Lumini.Access.Sdk.Credentials.Commands;

namespace Kmg.Lumini.Access.Application.PasswordResets;

/// <summary>
/// Issues a password-reset link to a verified address whose user signs in locally, and does
/// nothing, the same way, for every other address.
/// </summary>
/// <remarks>
/// Only an empty or over-long address is refused, by <see cref="User.NormalizeEmail"/>, because
/// that says nothing about anybody. An unknown address, an unverified one, a user with no local
/// identity and a throttled address all return normally and store nothing, so the answer does not
/// tell who has an account. The response time is not equalized: an eligible address costs one
/// more insert (spec 025, OQ4).
///
/// A user has at most one pending reset, so asking again reissues it and the older link stops
/// working. The reset's domain event stages the message in the outbox inside the commit, so the
/// email leaves only for a reset that was stored.
/// </remarks>
internal sealed class RequestPasswordReset(
    IUserRepository users,
    IPasswordResetRepository resets,
    IInvitationTokens tokens,
    PasswordResetOptions options,
    ICacheService cache,
    TimeProvider clock) : ICommandHandler<RequestPasswordResetCommand>
{
    public async Task Handle(RequestPasswordResetCommand request, CancellationToken cancellationToken)
    {
        // Normalized by the domain's own rule, so the lookup and the stored address agree.
        var email = User.NormalizeEmail(request.Email);
        var now = clock.GetUtcNow();

        if (!await PasswordResetThrottle.TryCountAsync(cache, email, now, cancellationToken))
        {
            return;
        }

        var user = await users.GetByEmailAsync(email, cancellationToken);

        // A verified address is one that provably reaches its owner; a user with no local
        // identity has no Lumini password to reset.
        if (user is null || user.EmailVerifiedAt is null || !user.HasLocalIdentity)
        {
            return;
        }

        var token = tokens.NewToken();
        var hash = tokens.Hash(token);

        // The email's template follows the user's first membership (spec 027).
        var organizationId = user.FirstMembership.OrganizationId;

        var reset = await resets.GetByIdAsync(user.Id, cancellationToken);
        if (reset is null)
        {
            await resets.AddAsync(
                PasswordReset.Issue(user.Id, organizationId, user.Email, user.FirstName, token, hash, now, options.Lifetime),
                cancellationToken);
            return;
        }

        reset.Reissue(organizationId, user.Email, user.FirstName, token, hash, now, options.Lifetime);
    }
}
