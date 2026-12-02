using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Queries;
using Kmg.Lumini.Access.Sdk.Organizations;

namespace Kmg.Lumini.Access.Sdk.Users.Queries;

/// <summary>
/// Every organization within the caller's reach in the application they entered: the subtree
/// of their membership there. Exactly the set <c>SetActiveOrganizationCommand</c>
/// accepts, so a client can offer only what will be taken.
/// </summary>
/// <remarks>
/// <see cref="NoPermissionRequiredAttribute"/> is not an oversight. Reach is what a user may
/// see of the tree - the id, name and level of what they can switch to - whatever their
/// grants; it is navigation, not a grant, and nothing else about those organizations becomes
/// readable through it. A parent outside reach is answered as no parent, so the answer names
/// no organization outside reach.
/// </remarks>
[NoPermissionRequired]
public class GetReachableOrganizationsQuery : IPaginatedQuery<OrganizationDto>
{
    public int Skip { get; set; }

    public int Take { get; set; } = 50;
}
