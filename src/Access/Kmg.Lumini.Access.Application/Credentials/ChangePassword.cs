using Kmg.Lumini.BuildingBlocks.Application.Commands;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Users;
using Kmg.Lumini.Access.Sdk.Credentials.Commands;

namespace Kmg.Lumini.Access.Application.Credentials;

/// <summary>
/// Replaces the caller's own password, which is also what clears a forced change.
/// </summary>
/// <remarks>
/// The current password is the authorization here: the command names no user, so the caller
/// can only reach their own row, and knowing the password is what proves they are entitled
/// to replace it. A session that was stolen without the password therefore cannot lock its
/// owner out.
/// </remarks>
internal sealed class ChangePassword(
    CallerCredential caller,
    ILocalCredentialRepository credentials,
    IPasswordHasher hasher,
    PasswordPolicy policy) : ICommandHandler<ChangePasswordCommand>
{
    public async Task Handle(ChangePasswordCommand request, CancellationToken cancellationToken)
    {
        policy.EnsureAcceptable(request.NewPassword, nameof(request.NewPassword));

        var userId = await caller.IdAsync(cancellationToken);

        var credential = await credentials.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("You have no local password to change.");

        // A wrong current password is a refusal, not a not-found: the caller is who they say
        // they are and is simply not allowed to do this.
        if (hasher.Verify(credential.PasswordHash, request.CurrentPassword) == PasswordVerification.Failed)
        {
            throw new ForbiddenException("The current password is incorrect.");
        }

        credential.ChangePassword(hasher.Hash(request.NewPassword));
    }
}
