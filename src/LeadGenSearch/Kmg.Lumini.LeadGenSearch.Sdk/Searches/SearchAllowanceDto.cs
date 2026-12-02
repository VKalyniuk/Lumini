namespace Kmg.Lumini.LeadGenSearch.Sdk.Searches;

/// <summary>
/// The configured search allowance of the active organization at one instant (spec LG-016,
/// rules 3 to 6). Advisory only: it promises no admission, and a concurrent search may make it
/// stale at once; a submitted run is still decided by its own permission, capability and
/// reservation checks.
/// </summary>
public record SearchAllowanceDto
{
    /// <summary>The active organization the snapshot belongs to.</summary>
    public Guid OrganizationId { get; init; }

    /// <summary>The one instant every value below was computed from.</summary>
    public DateTimeOffset CapturedAt { get; init; }

    /// <summary>The searches the organization may run on one UTC day; 0 when disabled.</summary>
    public int DailyLimit { get; init; }

    /// <summary>The searches already reserved today, which may exceed a lowered limit.</summary>
    public int DailyReserved { get; init; }

    /// <summary>The searches left today, never below 0.</summary>
    public int DailyRemaining { get; init; }

    /// <summary>The next 00:00 UTC, when the daily count starts again.</summary>
    public DateTimeOffset DailyResetsAt { get; init; }

    /// <summary>Whether the shared source allowance has units left; no count is shown.</summary>
    public SourceAllowanceState SourceState { get; init; }

    /// <summary>The start of the next month in the source's own zone, when its allowance resets.</summary>
    public DateTimeOffset SourceResetsAt { get; init; }

    /// <summary>The most results one search keeps.</summary>
    public int MaxResults { get; init; }

    /// <summary>The most requests one search makes to its source.</summary>
    public int MaxSourceRequests { get; init; }

    /// <summary>The one deadline of a search, over all its source requests.</summary>
    public TimeSpan Timeout { get; init; }
}
