using Kmg.Lumini.BuildingBlocks.Application.Commands;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Credentials;
using Kmg.Lumini.Access.Application.Users;
using Kmg.Lumini.Access.Domain.Users;
using Kmg.Lumini.Access.Sdk.Credentials.Commands;

namespace Kmg.Lumini.Access.Application.Invitations;

/// <summary>
/// Follows an invitation link: the person's own password, a verified address, and a link that
/// never works again - in one unit of work.
/// </summary>
/// <remarks>
/// The token is the only proof, so no caller identity is read. The password is checked before
/// the token is even looked up: a refused password stages nothing, and the link stays usable.
/// Every way a link can be wrong - unknown, used, expired, or sent to an address the user has
/// since left - answers the same not-found, so the answer tells nobody which it was.
///
/// The password is the owner's choice either way: a credential an administrator set meanwhile
/// is replaced and its forced change cleared, because only the person following the link knows
/// the new one. The invitation's token hash is its concurrency token, so an accept that read a
/// link a resend has just replaced fails at commit instead of succeeding with a dead link.
/// </remarks>
internal sealed class AcceptInvitation(
    IInvitationRepository invitations,
    IInvitationTokens tokens,
    IUserRepository users,
    ILocalCredentialRepository credentials,
    IPasswordHasher hasher,
    PasswordPolicy policy,
    TimeProvider clock) : ICommandHandler<AcceptInvitationCommand, Guid>
{
    private const string Invalid = "This invitation link is invalid or has expired.";

    public async Task<Guid> Handle(AcceptInvitationCommand request, CancellationToken cancellationToken)
    {
        policy.EnsureAcceptable(request.Password, nameof(request.Password));

        if (string.IsNullOrWhiteSpace(request.Token))
        {
            throw new NotFoundException(Invalid);
        }

        var now = clock.GetUtcNow();

        var invitation = await invitations.GetByTokenHashAsync(tokens.Hash(request.Token), cancellationToken);
        if (invitation is null || invitation.IsExpired(now))
        {
            throw new NotFoundException(Invalid);
        }

        var user = await users.GetByIdAsync(invitation.Id, cancellationToken);

        // The link proves the address it was sent to, not whatever the user holds now.
        if (user is null || !invitation.IsFor(user.Email))
        {
            throw new NotFoundException(Invalid);
        }

        var hash = hasher.Hash(request.Password);
        var credential = await credentials.GetByIdAsync(user.Id, cancellationToken);
        if (credential is null)
        {
            await credentials.AddAsync(LocalCredential.Choose(user.Id, hash), cancellationToken);
        }
        else
        {
            credential.ChangePassword(hash);
        }

        // A password with no local identity behind it verifies and resolves to nobody.
        user.EnsureLocalIdentity();
        user.VerifyEmail(now);
        invitations.Remove(invitation);

        return user.Id.Value;
    }
}
