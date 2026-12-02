using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Queries;

namespace Kmg.Lumini.LeadGenSearch.Sdk.Leads.Queries;

/// <summary>
/// The Leads list page: the leads of the caller's active organization itself, not of the
/// organizations below it, in one <see cref="SortOrder"/>, optionally only those in one
/// <see cref="Status"/>.
/// </summary>
/// <remarks>
/// It takes no organization: a parameter naming another one would be a reach-wide list by
/// another route.
/// </remarks>
[RequiresPermission(EntityType.Lead, AccessType.Read)]
public class GetLeadsQuery : IPaginatedQuery<LeadSummaryDto>
{
    public int Skip { get; set; }

    public int Take { get; set; } = 50;

    /// <summary>Only leads in this status, or <c>null</c> for every status.</summary>
    public LeadStatus? Status { get; set; }

    /// <summary>
    /// Only the leads whose saved source place id is exactly this reference, compared
    /// case-sensitively after surrounding whitespace is trimmed; <c>null</c> or blank for
    /// every reference. It is a literal reference, not a substring, pattern or name search.
    /// </summary>
    public string? SourcePlaceId { get; set; }

    /// <summary>
    /// The order the page is cut from, then by id; the newest saved first unless named.
    /// </summary>
    public LeadSortOrder SortOrder { get; set; } = LeadSortOrder.CreatedNewest;
}
