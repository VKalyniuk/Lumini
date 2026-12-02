using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Queries;
using Kmg.Lumini.Access.Sdk.Organizations;

namespace Kmg.Lumini.Access.Sdk.Users.Queries;

/// <summary>
/// One level of the caller's reach, one page at a time: with no <see cref="ParentId"/>, the
/// root of reach - the caller's membership organization in the application they entered -
/// ordered by level, then name; with one, that organization's direct children, ordered by
/// name.
/// </summary>
/// <remarks>
/// <see cref="NoPermissionRequiredAttribute"/> for the reason
/// <see cref="GetReachableOrganizationsQuery"/> gives: reach is navigation, not a grant. A
/// parent outside reach, or one that does not exist, answers not-found.
/// </remarks>
[NoPermissionRequired]
public class GetReachableOrganizationChildrenQuery : IPaginatedQuery<OrganizationNodeDto>
{
    public Guid? ParentId { get; set; }

    /// <summary>
    /// An organization the page must reach down to. When it is among those listed, the page is
    /// extended from <see cref="Skip"/> until it holds it, however far down it sorts, so a client
    /// revealing a path never has to page through siblings to find the next step. When it is not
    /// among them it is ignored, which says nothing about whether it exists.
    /// </summary>
    public Guid? Include { get; set; }

    public int Skip { get; set; }

    public int Take { get; set; } = 50;
}
