using Kmg.Lumini.BuildingBlocks.Application.Commands;
using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.Users;
using Kmg.Lumini.Access.Domain.Users;
using Kmg.Lumini.Access.Sdk.Credentials.Commands;

namespace Kmg.Lumini.Access.Application.Credentials;

/// <summary>
/// Sets somebody else's password: how a new user gets a first one, and the only recovery
/// path while nothing verifies an address.
/// </summary>
/// <remarks>
/// <c>User</c> / <c>Write</c> is decided before the handler runs, but the gate admits a user
/// through any one of their memberships, and a password opens all of them. So the handler
/// also requires every membership the user holds, in every application, to lie within the
/// caller's reach, and answers not-found otherwise - without it, an administrator low in one
/// application could set the password of somebody who administers another from its root.
/// The rest is what the handler owes: the password is marked as somebody else's choice, so
/// its owner has to replace it before doing anything else, and the user is given a local
/// identity if they had none, so the credential they have just been handed can actually
/// resolve at the seam.
/// </remarks>
internal sealed class SetInitialPassword(
    IUserRepository users,
    ILocalCredentialRepository credentials,
    IPasswordHasher hasher,
    PasswordPolicy policy,
    ICallerScope callerScope) : ICommandHandler<SetInitialPasswordCommand>
{
    public async Task Handle(SetInitialPasswordCommand request, CancellationToken cancellationToken)
    {
        policy.EnsureAcceptable(request.Password, nameof(request.Password));

        var userId = new UserId(request.UserId);

        var user = await users.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException($"User '{request.UserId}' was not found.");

        // The whole account, so every membership: answered like an unknown user, so the
        // refusal does not say where else the user is.
        var reachable = await callerScope.ReachableOrganizationsAsync(cancellationToken);
        foreach (var membership in user.Memberships)
        {
            var organizationId = membership.OrganizationId.Value;
            if (!await reachable.Where(id => id == organizationId).AnyAsync(cancellationToken))
            {
                throw new NotFoundException($"User '{request.UserId}' was not found.");
            }
        }

        // A password with no local identity behind it verifies and resolves to nobody.
        user.EnsureLocalIdentity();

        var hash = hasher.Hash(request.Password);
        var credential = await credentials.GetByIdAsync(userId, cancellationToken);

        if (credential is null)
        {
            await credentials.AddAsync(LocalCredential.Issue(userId, hash), cancellationToken);
            return;
        }

        credential.SetPassword(hash);
    }
}
