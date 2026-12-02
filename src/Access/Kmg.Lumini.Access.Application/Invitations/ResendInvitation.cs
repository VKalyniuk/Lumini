using Kmg.Lumini.BuildingBlocks.Application.Commands;
using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.Users;
using Kmg.Lumini.Access.Domain.Users;
using Kmg.Lumini.Access.Sdk.Users.Commands;

namespace Kmg.Lumini.Access.Application.Invitations;

/// <summary>
/// Sends a user a new invitation link in place of any earlier one, or their first.
/// </summary>
/// <remarks>
/// <c>User</c> / <c>Write</c> is decided before the handler runs, but the gate admits a user
/// through any one of their memberships, and an invitation opens all of them - whoever follows
/// it chooses the account's password. So, as for <see cref="Credentials.SetInitialPassword"/>,
/// every membership must lie within the caller's reach, and the refusal answers like an unknown
/// user. Reach is checked before anything else, so a refusal says nothing about the user's
/// state.
/// </remarks>
internal sealed class ResendInvitation(
    IUserRepository users,
    IInvitationRepository invitations,
    IInvitationTokens tokens,
    InvitationOptions options,
    ICallerScope callerScope,
    TimeProvider clock) : ICommandHandler<ResendInvitationCommand>
{
    public async Task Handle(ResendInvitationCommand request, CancellationToken cancellationToken)
    {
        var userId = new UserId(request.UserId);

        var user = await users.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException($"User '{request.UserId}' was not found.");

        var reachable = await callerScope.ReachableOrganizationsAsync(cancellationToken);
        foreach (var membership in user.Memberships)
        {
            var organizationId = membership.OrganizationId.Value;
            if (!await reachable.Where(id => id == organizationId).AnyAsync(cancellationToken))
            {
                throw new NotFoundException($"User '{request.UserId}' was not found.");
            }
        }

        if (user.EmailVerifiedAt is not null)
        {
            throw new BusinessRuleException("This user has already accepted an invitation; their address is verified.");
        }

        if (!user.HasLocalIdentity)
        {
            throw new BusinessRuleException("This user signs in through another provider and cannot be sent an invitation.");
        }

        var now = clock.GetUtcNow();
        var token = tokens.NewToken();
        var hash = tokens.Hash(token);

        // The email's template follows the user's first membership, where the invitation was
        // issued (spec 027).
        var templateOrganization = user.FirstMembership.OrganizationId;

        var invitation = await invitations.GetByIdAsync(userId, cancellationToken);
        if (invitation is null)
        {
            await invitations.AddAsync(
                Invitation.Issue(userId, templateOrganization, user.Email, user.FirstName, token, hash, now, options.Lifetime),
                cancellationToken);
            return;
        }

        invitation.Reissue(templateOrganization, user.Email, user.FirstName, token, hash, now, options.Lifetime);
    }
}
