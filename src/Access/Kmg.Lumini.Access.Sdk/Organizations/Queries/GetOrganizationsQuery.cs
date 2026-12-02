using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Queries;

namespace Kmg.Lumini.Access.Sdk.Organizations.Queries;

/// <summary>
/// The Organizations list page, one level at a time: with no <see cref="ParentId"/>, the direct
/// children of the caller's active organization; with one, that organization's direct
/// children. Ordered by name, then id.
/// </summary>
/// <remarks>
/// A parent outside the caller's reach, or one that does not exist, answers not-found.
/// </remarks>
[RequiresPermission(EntityType.Organization, AccessType.Read)]
public class GetOrganizationsQuery : IPaginatedQuery<OrganizationNodeDto>
{
    public Guid? ParentId { get; set; }

    public int Skip { get; set; }

    public int Take { get; set; } = 50;
}
