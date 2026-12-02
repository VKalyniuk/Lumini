namespace Kmg.Lumini.LeadGenSearch.Domain.Searches;

/// <summary>Why a <see cref="Search"/> stopped early (spec LG-005, rules 4 to 8).</summary>
/// <remarks>
/// The values are stored and must stay equal to the Sdk's <c>IncompleteReason</c> by value and name.
/// </remarks>
public enum SearchIncompleteReason
{
    /// <summary>The search did not stop early: it is <see cref="SearchStatus.Completed"/>.</summary>
    None = 0,

    /// <summary>The search's deadline passed.</summary>
    Timeout = 1,

    /// <summary>The source failed or could not be reached.</summary>
    SourceUnavailable = 2,

    /// <summary>The month's allowance of source requests was used up.</summary>
    MonthlyQuotaReached = 3,
}
