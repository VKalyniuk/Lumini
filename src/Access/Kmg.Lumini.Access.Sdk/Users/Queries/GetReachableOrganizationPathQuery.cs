using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Queries;
using Kmg.Lumini.Access.Sdk.Organizations;

namespace Kmg.Lumini.Access.Sdk.Users.Queries;

/// <summary>
/// The path inside the caller's reach down to one reached organization: from the root of reach
/// that holds it, top-down, ending with the organization itself. What a client expands to
/// reveal where somebody stands.
/// </summary>
/// <remarks>
/// <see cref="NoPermissionRequiredAttribute"/> for the reason
/// <see cref="GetReachableOrganizationsQuery"/> gives. The path stops at the edge of reach, so it
/// names no organization outside it; an organization outside reach, or one that does not exist,
/// answers not-found.
/// </remarks>
[NoPermissionRequired]
public class GetReachableOrganizationPathQuery : IQuery<List<OrganizationNodeDto>>
{
    public Guid OrganizationId { get; set; }
}
