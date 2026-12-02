using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Sdk.Users;
using Kmg.Lumini.Access.Sdk.Users.Queries;

namespace Kmg.Lumini.Access.Application.Users;

/// <summary>
/// The applications whose organization is on the named organization's path to the root,
/// ordered by name: a membership must be at or below its application's organization.
/// </summary>
/// <remarks>
/// The gate has already checked <c>User</c> <c>Write</c> over the named organization, so it is
/// within the caller's reach; the applications above it need not be.
/// </remarks>
internal sealed class GetMembershipApplications(IReadDb db)
    : IQueryHandler<GetMembershipApplicationsQuery, List<MembershipApplicationDto>>
{
    public async Task<List<MembershipApplicationDto>> Handle(
        GetMembershipApplicationsQuery request,
        CancellationToken cancellationToken)
    {
        var target = request.OrganizationId;

        if (!await db.Organizations.Where(organization => organization.Id == target).AnyAsync(cancellationToken))
        {
            throw new NotFoundException($"Organization '{target}' was not found.");
        }

        var line = db.OrganizationClosures
            .Where(closure => closure.DescendantId == target)
            .Select(closure => closure.AncestorId);

        var page = await db.Applications
            .Where(application => line.Contains(application.OrganizationId))
            .OrderBy(application => application.Name)
            .ThenBy(application => application.Id)
            .Select(application => new MembershipApplicationDto(application.Id, application.Name))
            .ToPaginatedListAsync(skip: 0, take: int.MaxValue, cancellationToken);

        return page.Items.ToList();
    }
}
