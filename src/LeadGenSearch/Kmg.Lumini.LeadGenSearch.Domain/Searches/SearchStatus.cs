namespace Kmg.Lumini.LeadGenSearch.Domain.Searches;

/// <summary>How a <see cref="Search"/> ended (spec LG-005, rule 4).</summary>
/// <remarks>
/// The values are stored and must stay equal to the Sdk's <c>SearchStatus</c> by value and name.
/// </remarks>
public enum SearchStatus
{
    /// <summary>Every planned page was fetched, including a search that found nothing or stopped at a cap.</summary>
    Completed = 0,

    /// <summary>The search stopped early after finding some results.</summary>
    Partial = 1,

    /// <summary>The search stopped early without finding any result.</summary>
    Failed = 2,
}
