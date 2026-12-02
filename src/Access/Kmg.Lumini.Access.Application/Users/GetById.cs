using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Sdk.Users;
using Kmg.Lumini.Access.Sdk.Users.Queries;

namespace Kmg.Lumini.Access.Application.Users;

/// <summary>
/// Fetches a single user by id, or null when they do not exist or have no membership, in any
/// application, within the caller's reach.
/// </summary>
/// <remarks>
/// The gate already admits a caller only through such a membership; the handler applies the
/// same rule itself, as <c>Roles/GetById</c> does, so it stays right without the gate in
/// front. Out of reach answers not-found, never which memberships the user holds elsewhere.
/// </remarks>
internal sealed class GetById(IReadDb db, ICallerScope scope) : IQueryHandler<GetUserByIdQuery, UserDto?>
{
    public async Task<UserDto?> Handle(GetUserByIdQuery request, CancellationToken cancellationToken)
    {
        var visible = await scope.ReachableOrganizationsAsync(cancellationToken);

        var reachable = db.UserMemberships
            .Where(membership => membership.UserId == request.Id && visible.Contains(membership.OrganizationId))
            .Select(membership => membership.UserId);

        // The paginated helper (take 1) keeps this provider-agnostic across a real EF context
        // and an in-memory IQueryable in unit tests.
        var page = await db.Users
            .Where(user => user.Id == request.Id && reachable.Contains(user.Id))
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
            .ToPaginatedListAsync(skip: 0, take: 1, cancellationToken);

        return page.Items.FirstOrDefault();
    }
}
