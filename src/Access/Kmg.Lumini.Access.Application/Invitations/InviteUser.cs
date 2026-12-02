using Kmg.Lumini.BuildingBlocks.Application.Commands;
using Kmg.Lumini.BuildingBlocks.Application.Identity;
using Kmg.Lumini.Access.Application.Applications;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Application.Organizations;
using Kmg.Lumini.Access.Application.Users;
using Kmg.Lumini.Access.Domain.Users;
using Kmg.Lumini.Access.Sdk.Users.Commands;

namespace Kmg.Lumini.Access.Application.Invitations;

/// <summary>
/// Registers a user who will choose their own password: the user, their local identity, their
/// first membership and an invitation whose link lets them choose it. No credential - until
/// the link is followed, nobody can sign in as them, the administrator included. The user is
/// placed exactly as <c>Users/Create</c> places one and given no roles.
/// </summary>
/// <remarks>
/// Only stages; the command pipeline commits the user and the invitation in one unit of work,
/// and the invitation's domain event stages the message in the outbox inside that commit. So the
/// email leaves only for a user that was stored.
/// </remarks>
internal sealed class InviteUser(
    IUserRepository users,
    IInvitationRepository invitations,
    IInvitationTokens tokens,
    InvitationOptions options,
    IOrganizationRepository organizations,
    IApplicationRepository applications,
    ICallerIdentity callerIdentity,
    ICallerScope callerScope,
    IReadDb db,
    TimeProvider clock)
    : ICommandHandler<InviteUserCommand, Guid>
{
    public async Task<Guid> Handle(InviteUserCommand request, CancellationToken cancellationToken)
    {
        var placement = await Registration.PlaceAsync(
            request.OrganizationId, callerIdentity, callerScope, applications, organizations, cancellationToken);

        var now = clock.GetUtcNow();

        // The local identity is (lumini:local, own id), so no subject can clash: only the
        // address can, and it is checked once the domain has normalized it.
        var user = User.RegisterLocal(
            placement.Application,
            placement.OrganizationId,
            placement.Ancestry,
            request.FirstName,
            request.LastName,
            request.Email,
            now);

        await Registration.EnsureEmailIsFreeAsync(db, user, cancellationToken);

        var token = tokens.NewToken();

        await users.AddAsync(user, cancellationToken);
        await invitations.AddAsync(
            Invitation.Issue(
                user.Id,
                user.FirstMembership.OrganizationId,
                user.Email,
                user.FirstName,
                token,
                tokens.Hash(token),
                now,
                options.Lifetime),
            cancellationToken);

        return user.Id.Value;
    }
}
