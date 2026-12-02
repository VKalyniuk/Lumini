using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Queries;

namespace Kmg.Lumini.LeadGenSearch.Sdk.Searches.Queries;

/// <summary>
/// The Searches list page: the searches of the caller's active organization itself, not of the
/// organizations below it, newest first, optionally narrowed by <see cref="Status"/> and
/// <see cref="Text"/>, which combine.
/// </summary>
/// <remarks>
/// It takes no organization: a parameter naming another one would be a reach-wide list by
/// another route.
/// </remarks>
[RequiresPermission(EntityType.Search, AccessType.Read)]
public class GetSearchesQuery : IPaginatedQuery<SearchSummaryDto>
{
    /// <summary>The longest <see cref="Text"/>, trimmed, a caller may filter by.</summary>
    public const int MaxTextLength = 200;

    public int Skip { get; set; }

    public int Take { get; set; } = 50;

    /// <summary>Only searches that ended in this status, or <c>null</c> for every status.</summary>
    public SearchStatus? Status { get; set; }

    /// <summary>
    /// Only searches whose query or location contains this text, as a literal case-insensitive
    /// substring once trimmed; <c>null</c> or blank for no text filter. At most
    /// <see cref="MaxTextLength"/> characters once trimmed.
    /// </summary>
    public string? Text { get; set; }
}
