using Kmg.Lumini.BuildingBlocks.Application.Commands;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Applications;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Domain.Users;
using Kmg.Lumini.Access.Sdk.Users.Commands;

namespace Kmg.Lumini.Access.Application.Users;

/// <summary>
/// Ends a user's membership in an application. The application must exist, the user must
/// have a membership there, and its organization must be one the caller can act on; all
/// three failures answer not-found, so the answer never tells "no membership" from "one you
/// cannot see". No session is touched: each is refused on its own next request.
/// </summary>
internal sealed class RemoveMembership(
    IUserRepository users,
    IApplicationRepository applications,
    ICallerScope callerScope) : ICommandHandler<RemoveUserMembershipCommand>
{
    public async Task Handle(RemoveUserMembershipCommand request, CancellationToken cancellationToken)
    {
        var user = await users.GetByIdAsync(new UserId(request.UserId), cancellationToken)
            ?? throw new NotFoundException($"User '{request.UserId}' was not found.");

        var applicationId = new ApplicationId(request.ApplicationId);
        _ = await applications.GetByIdAsync(applicationId, cancellationToken)
            ?? throw new NotFoundException($"Application '{request.ApplicationId}' was not found.");

        var held = user.Memberships.FirstOrDefault(membership => membership.ApplicationId == applicationId)
            ?? throw new NotFoundException(NoMembership(request));

        await MemberOrganization.EnsureVisibleAsync(callerScope, held.OrganizationId.Value, NoMembership(request), cancellationToken);

        user.RemoveMembership(applicationId);
    }

    private static string NoMembership(RemoveUserMembershipCommand request) =>
        $"User '{request.UserId}' has no membership in application '{request.ApplicationId}'.";
}
