namespace Kmg.Lumini.LeadGenSearch.Sdk.Searches;

/// <summary>How a search run ended.</summary>
/// <remarks>Mirrors the LeadGenSearch domain's own status.</remarks>
public enum SearchStatus
{
    /// <summary>Every planned page was fetched, or a cap stopped the run.</summary>
    Completed = 0,

    /// <summary>The run stopped early with some results; its incomplete reason says why.</summary>
    Partial = 1,

    /// <summary>The run stopped early with no result; its incomplete reason says why.</summary>
    Failed = 2,
}
