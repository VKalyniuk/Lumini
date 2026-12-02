using Kmg.Lumini.BuildingBlocks.Application.Commands;
using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Application.Users;
using Kmg.Lumini.Access.Domain.Users;
using Kmg.Lumini.Access.Sdk.Credentials.Commands;

namespace Kmg.Lumini.Access.Application.Credentials;

/// <summary>
/// Replaces the address the caller signs in with, gated on their current password.
/// </summary>
/// <remarks>
/// The same gate as a password change, for the same reason: this changes what somebody
/// types to sign in, so a session alone must not be enough to move an account's handle
/// somewhere its owner cannot follow.
///
/// Sessions are untouched - they are keyed by person, not by handle - and so are identities,
/// roles and grants.
/// </remarks>
internal sealed class ChangeEmail(
    CallerCredential caller,
    IUserRepository users,
    ILocalCredentialRepository credentials,
    IPasswordHasher hasher,
    IReadDb db) : ICommandHandler<ChangeEmailCommand>
{
    public async Task Handle(ChangeEmailCommand request, CancellationToken cancellationToken)
    {
        var userId = await caller.IdAsync(cancellationToken);

        // No local password means no way to prove this is the owner rather than a session:
        // somebody who signs in through an external provider changes their address there.
        var credential = await credentials.GetByIdAsync(userId, cancellationToken)
            ?? throw new ForbiddenException("Changing your address requires your current password.");

        if (hasher.Verify(credential.PasswordHash, request.CurrentPassword) == PasswordVerification.Failed)
        {
            throw new ForbiddenException("The current password is incorrect.");
        }

        var user = await users.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException($"User '{userId.Value}' was not found.");

        // Normalized by the domain's rule before the lookup, so "Alice@..." does not slip
        // past a check for "alice@..." and straight into the unique index.
        var normalized = User.NormalizeEmail(request.NewEmail);

        if (normalized != user.Email)
        {
            var taken = await db.Users
                .Where(held => held.Email == normalized && held.Id != userId.Value)
                .AnyAsync(cancellationToken);

            if (taken)
            {
                throw new BusinessRuleException($"Email '{normalized}' is already registered to a user.");
            }
        }

        user.ChangeEmail(normalized);
    }
}
