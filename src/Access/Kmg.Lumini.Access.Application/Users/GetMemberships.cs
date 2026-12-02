using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.Access.Application.Authorization;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Sdk.Users;
using Kmg.Lumini.Access.Sdk.Users.Queries;

namespace Kmg.Lumini.Access.Application.Users;

/// <summary>
/// Fetches a user's memberships in every application, in organizations within the caller's
/// reach, ordered by application name.
/// A membership elsewhere is left out rather than shown, because removing it would be
/// answered as not-found: the list shows what the caller can act on.
/// </summary>
internal sealed class GetMemberships(IReadDb db, ICallerScope callerScope)
    : IQueryHandler<GetUserMembershipsQuery, List<UserMembershipDto>>
{
    public async Task<List<UserMembershipDto>> Handle(GetUserMembershipsQuery request, CancellationToken cancellationToken)
    {
        var visible = await callerScope.ReachableOrganizationsAsync(cancellationToken);

        var page = await db.UserMemberships
            .Where(membership => membership.UserId == request.UserId && visible.Contains(membership.OrganizationId))
            .Join(
                db.Organizations,
                membership => membership.OrganizationId,
                organization => organization.Id,
                (membership, organization) => new { membership, OrganizationName = organization.Name })
            .Join(
                db.Applications,
                joined => joined.membership.ApplicationId,
                application => application.Id,
                (joined, application) => new { joined.membership, joined.OrganizationName, ApplicationName = application.Name })
            // A user has at most one membership per application, so the name orders them fully
            // but for two applications sharing a name.
            .OrderBy(joined => joined.ApplicationName)
            .ThenBy(joined => joined.membership.ApplicationId)
            .Select(joined => new UserMembershipDto(
                joined.membership.ApplicationId,
                joined.ApplicationName,
                joined.membership.OrganizationId,
                joined.OrganizationName))
            .ToPaginatedListAsync(skip: 0, take: int.MaxValue, cancellationToken);

        return page.Items.ToList();
    }
}
