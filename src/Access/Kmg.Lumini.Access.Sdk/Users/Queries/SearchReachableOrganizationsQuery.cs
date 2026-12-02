using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Queries;
using Kmg.Lumini.Access.Sdk.Organizations;

namespace Kmg.Lumini.Access.Sdk.Users.Queries;

/// <summary>
/// The organizations within the caller's reach whose name contains <see cref="Search"/>,
/// ignoring case, ordered by level, then name. A blank term answers nothing.
/// </summary>
/// <remarks>
/// <see cref="NoPermissionRequiredAttribute"/> for the reason
/// <see cref="GetReachableOrganizationsQuery"/> gives: reach is navigation, not a grant.
/// </remarks>
[NoPermissionRequired]
public class SearchReachableOrganizationsQuery : IPaginatedQuery<OrganizationSearchHitDto>
{
    public string? Search { get; set; }

    public int Skip { get; set; }

    public int Take { get; set; } = 50;
}
