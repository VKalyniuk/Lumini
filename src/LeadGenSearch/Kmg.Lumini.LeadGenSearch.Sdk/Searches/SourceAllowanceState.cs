namespace Kmg.Lumini.LeadGenSearch.Sdk.Searches;

/// <summary>
/// The coarse state of the source allowance all organizations share (spec LG-016, rule 4). It
/// can change because of other organizations' searches, and carries none of their counts.
/// </summary>
public enum SourceAllowanceState
{
    /// <summary>The source's monthly allowance has units left.</summary>
    Available = 0,

    /// <summary>The source's monthly allowance is used up until its next reset.</summary>
    Exhausted = 1,

    /// <summary>The configured monthly allowance is 0 or less, so no source request is allowed.</summary>
    Disabled = 2,
}
