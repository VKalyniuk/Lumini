using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.BuildingBlocks.Sdk.Models;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Sdk.Users;
using Kmg.Lumini.Access.Sdk.Users.Queries;

namespace Kmg.Lumini.Access.Application.Users;

/// <summary>
/// The Users list page: the users who are members of the caller's active organization
/// itself, in any application - not of the organizations below it. Each user is listed once,
/// however many of their memberships are there.
/// </summary>
/// <remarks>
/// The active organization always lies within the caller's reach, so this only ever narrows
/// what the caller sees. With no active organization the page is empty; the gate refuses
/// such a caller before this runs, so that is a guard rather than a path.
/// </remarks>
internal sealed class Get(IReadDb db, ICallerScope scope) : IPaginatedQueryHandler<GetUsersQuery, UserDto>
{
    public async Task<PaginatedList<UserDto>> Handle(GetUsersQuery request, CancellationToken cancellationToken)
    {
        var active = (await scope.ActiveOrganizationAsync(cancellationToken))?.Value;

        var members = db.UserMemberships
            .Where(membership => active != null && membership.OrganizationId == active)
            .Select(membership => membership.UserId);

        // The first name leads because it is always there, so the order needs no rule for a
        // missing last name; the id keeps equal names paging stably.
        return await db.Users
            .Where(user => members.Contains(user.Id))
            .OrderBy(user => user.FirstName)
            .ThenBy(user => user.LastName)
            .ThenBy(user => user.Id)
            .Select(user => new UserDto(
                user.Id,
                user.FirstName,
                user.LastName,
                user.Email,
                user.EmailVerifiedAt != null,
                db.Invitations
                    .Where(invitation => invitation.UserId == user.Id)
                    .Select(invitation => (DateTimeOffset?)invitation.ExpiresAt)
                    .FirstOrDefault()))
            .ToPaginatedListAsync(request.Skip, request.Take, cancellationToken);
    }
}
