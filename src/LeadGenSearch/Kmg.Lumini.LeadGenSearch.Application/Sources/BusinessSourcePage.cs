using Kmg.Lumini.LeadGenSearch.Sdk.Searches;

namespace Kmg.Lumini.LeadGenSearch.Application.Sources;

/// <summary>One page a source answered.</summary>
/// <param name="Businesses">
/// The businesses, in the source's order, each ranked by its position on the page; the search
/// ranks them again in its own list.
/// </param>
/// <param name="NextPageToken">The token of the next page, or <c>null</c> when this was the last.</param>
public sealed record BusinessSourcePage(IReadOnlyList<FoundBusinessDto> Businesses, string? NextPageToken);
