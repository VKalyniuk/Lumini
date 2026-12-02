namespace Kmg.Lumini.LeadGenSearch.Sdk.Searches;

/// <summary>Why a search run stopped early; <see cref="None"/> for a completed one.</summary>
/// <remarks>Mirrors the LeadGenSearch domain's own reason.</remarks>
public enum IncompleteReason
{
    None = 0,

    /// <summary>The run's deadline passed.</summary>
    Timeout = 1,

    /// <summary>The business source failed or could not be reached.</summary>
    SourceUnavailable = 2,

    /// <summary>The source's monthly request ceiling was reached.</summary>
    MonthlyQuotaReached = 3,
}
