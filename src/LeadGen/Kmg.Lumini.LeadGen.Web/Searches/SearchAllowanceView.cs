using System.Globalization;
using Kmg.Lumini.LeadGen.Web.Auth;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches;

namespace Kmg.Lumini.LeadGen.Web.Searches;

/// <summary>
/// The words and decisions of the New search form's allowance panel, kept here so they are tested
/// (spec LG-017, R1, R3-R5, R7).
/// </summary>
/// <remarks>
/// An allowance is a snapshot: it reserves nothing and promises no admission, so it never decides
/// whether Run search is offered - the caller's grants and the source capabilities do, and the
/// service still decides each run. Reserved attempts include failed and interrupted runs, so they
/// are never called completed searches. Every instant is shown in UTC with an explicit label; no
/// quota period is worked out in browser time, and no count is ever substituted for one that is
/// not known.
/// </remarks>
public static class SearchAllowanceView
{
    public const string Heading = "Search allowance";

    public const string RefreshLabel = "Refresh allowance";

    public const string Loading = "Loading search allowance...";

    /// <summary>The read failed: no count is shown, and none is assumed.</summary>
    public const string Unavailable = "Allowance unavailable. Usage is unknown; refresh to try again.";

    /// <summary>What a snapshot is, and is not.</summary>
    public const string SnapshotNote = "Snapshot only; availability is checked when you run.";

    /// <summary>What a reserved attempt counts.</summary>
    public const string ReservedNote =
        "Reserved attempts include searches that failed or were interrupted, not only completed ones.";

    /// <summary>The polite announcement of a refresh that answered with a snapshot.</summary>
    public const string Refreshed = "Search allowance refreshed.";

    public const string ReservedLabel = "Reserved attempts";

    public const string RemainingLabel = "Remaining";

    public const string DailyResetLabel = "Daily reset";

    public const string CapturedLabel = "Snapshot taken";

    public const string PerRunLabel = "Each run";

    public const string SourceLabel = "Source availability";

    /// <summary>
    /// Whether the panel is shown, and its allowance read, for a caller with these grants on
    /// <paramref name="relativePath"/>: only the New search form, including a rerun's prefill,
    /// opened by a caller it admits. A caller sent elsewhere is never read for.
    /// </summary>
    public static bool ShowsAllowance(string relativePath, ProductGrants grants)
    {
        ArgumentNullException.ThrowIfNull(grants);

        return string.Equals(SearchNavigation.PathOf(relativePath), SearchNavigation.New, StringComparison.OrdinalIgnoreCase)
            && SearchNavigation.RedirectFor(relativePath, grants) is null;
    }

    /// <summary>
    /// Whether Run search is offered: by the caller's Write grant and the source capabilities
    /// only. A snapshot, however positive or exhausted, changes neither way.
    /// </summary>
    public static bool RunOffered(bool canWrite, bool capabilitiesAllowRun, SearchAllowanceDto? snapshot) =>
        canWrite && capabilitiesAllowRun;

    /// <summary>The snapshot's values under their labels, instants in UTC.</summary>
    public static IReadOnlyList<SearchField> Fields(SearchAllowanceDto snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        return
        [
            new(ReservedLabel, Invariant($"{snapshot.DailyReserved} of {snapshot.DailyLimit}")),
            new(RemainingLabel, Invariant($"{snapshot.DailyRemaining}")),
            new(DailyResetLabel, Utc(snapshot.DailyResetsAt)),
            new(CapturedLabel, Utc(snapshot.CapturedAt)),
            new(PerRunLabel, PerRun(snapshot)),
            new(SourceLabel, Source(snapshot.SourceState))
        ];
    }

    /// <summary>
    /// The textual warnings a snapshot calls for, in order: the daily allowance, then the shared
    /// source. Used-up usage names its reset; a disabled configuration never promises one. None
    /// says a run will or will not be admitted.
    /// </summary>
    public static IReadOnlyList<string> Warnings(SearchAllowanceDto snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        var warnings = new List<string>();

        if (snapshot.DailyLimit <= 0)
        {
            warnings.Add("Daily searches are disabled for this organization by configuration. A run is still decided when you submit it.");
        }
        else if (snapshot.DailyRemaining <= 0)
        {
            warnings.Add($"Today's search allowance appears used up. The daily count resets at {Utc(snapshot.DailyResetsAt)}. A run is still decided when you submit it.");
        }

        switch (snapshot.SourceState)
        {
            case SourceAllowanceState.Exhausted:
                warnings.Add($"The source's monthly allowance appears used up. It resets at {Utc(snapshot.SourceResetsAt)}. A run is still decided when you submit it.");
                break;
            case SourceAllowanceState.Disabled:
                warnings.Add("Source requests are disabled by configuration. A run is still decided when you submit it.");
                break;
        }

        return warnings;
    }

    /// <summary>The source's coarse state in words; never a count.</summary>
    public static string Source(SourceAllowanceState state) => state switch
    {
        SourceAllowanceState.Available => "Available",
        SourceAllowanceState.Exhausted => "Used up for this month",
        SourceAllowanceState.Disabled => "Disabled",
        _ => "Unknown"
    };

    /// <summary>An instant as UTC, labelled as such, whatever the browser's zone.</summary>
    public static string Utc(DateTimeOffset instant) =>
        instant.UtcDateTime.ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture);

    private static string PerRun(SearchAllowanceDto snapshot) => Invariant(
        $"Up to {snapshot.MaxResults} results, {snapshot.MaxSourceRequests} source requests and {snapshot.Timeout.TotalSeconds:0} seconds");

    private static string Invariant(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}
