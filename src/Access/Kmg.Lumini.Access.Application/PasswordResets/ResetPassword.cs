using Kmg.Lumini.BuildingBlocks.Application.Commands;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Credentials;
using Kmg.Lumini.Access.Application.Invitations;
using Kmg.Lumini.Access.Application.Users;
using Kmg.Lumini.Access.Domain.Users;
using Kmg.Lumini.Access.Sdk.Credentials.Commands;

namespace Kmg.Lumini.Access.Application.PasswordResets;

/// <summary>
/// Follows a password-reset link: the owner's own new password, and a link that never works
/// again - in one unit of work.
/// </summary>
/// <remarks>
/// The token is the only proof, so no caller identity is read. The password is checked before
/// the token is even looked up: a refused password stages nothing, and the link stays usable.
///
/// The conditions a link was issued under are checked again, because the account may have moved
/// since: the address must still be the one the link went to, still verified, and the user must
/// still sign in locally. Every way a link can be wrong answers the same not-found, so the answer
/// tells nobody which it was. Unlike an invitation, a reset never adds a local identity back: a
/// local sign-in removed since the request stays removed.
///
/// The password is the owner's choice either way: a credential an administrator set meanwhile is
/// replaced and its forced change cleared. The reset's token hash is its concurrency token, so a
/// completion that read a link a newer request has just replaced fails at commit.
/// </remarks>
internal sealed class ResetPassword(
    IPasswordResetRepository resets,
    IInvitationTokens tokens,
    IUserRepository users,
    ILocalCredentialRepository credentials,
    IPasswordHasher hasher,
    PasswordPolicy policy,
    TimeProvider clock) : ICommandHandler<ResetPasswordCommand, Guid>
{
    private const string Invalid = "This password-reset link is invalid or has expired.";

    public async Task<Guid> Handle(ResetPasswordCommand request, CancellationToken cancellationToken)
    {
        policy.EnsureAcceptable(request.Password, nameof(request.Password));

        if (string.IsNullOrWhiteSpace(request.Token))
        {
            throw new NotFoundException(Invalid);
        }

        var now = clock.GetUtcNow();

        var reset = await resets.GetByTokenHashAsync(tokens.Hash(request.Token), cancellationToken);
        if (reset is null || reset.IsExpired(now))
        {
            throw new NotFoundException(Invalid);
        }

        var user = await users.GetByIdAsync(reset.Id, cancellationToken);

        // The link proves the address it was sent to, and only while that address is verified
        // and the user still has a Lumini password to reset.
        if (user is null || !reset.IsFor(user.Email) || user.EmailVerifiedAt is null || !user.HasLocalIdentity)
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

        resets.Remove(reset);

        return user.Id.Value;
    }
}
