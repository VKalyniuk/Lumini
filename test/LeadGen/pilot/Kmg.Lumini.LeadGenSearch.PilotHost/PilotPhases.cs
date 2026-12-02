using System.Globalization;
using Kmg.Lumini.LeadGenSearch.Application.Searches;

namespace Kmg.Lumini.LeadGenSearch.PilotHost;

/// <summary>
/// One phase of a check suite and the search allowances the service runs it under (spec LG-038,
/// Contracts, *Phases and fixed clock*).
/// </summary>
/// <param name="Name">The phase's name, as the AppHost passes it in <c>PilotHost:Phase</c>.</param>
/// <param name="Scenario">The scenario the phase needs.</param>
/// <param name="DailySearchesPerOrganization">The daily allowance of one organization.</param>
/// <param name="MonthlySourceRequests">The monthly allowance of the source.</param>
/// <param name="FixedInstant">
/// The instant the service's <see cref="TimeProvider"/> is fixed at, as a <see cref="FixedUtcClock"/>,
/// or null for the real clock.
/// </param>
/// <param name="Bounds">The bounds of one search the phase sets, or null to leave them as configured (spec LG-040).</param>
internal sealed record PilotPhase(
    string Name,
    PilotScenario Scenario,
    int DailySearchesPerOrganization,
    int MonthlySourceRequests,
    DateTimeOffset? FixedInstant = null,
    SearchBounds? Bounds = null);

/// <summary>
/// The bounds of one search a budgets phase runs under (spec LG-040, R1 and R3): the result and
/// source request caps and the search's deadline.
/// </summary>
internal sealed record SearchBounds(int MaxResults, int MaxSourceRequests, TimeSpan Timeout)
{
    /// <summary>The service's defaults: 60 results, 3 source requests, the two-minute deadline.</summary>
    public static readonly SearchBounds Default = new(60, 3, TimeSpan.FromMinutes(2));
}

/// <summary>
/// The phases this host knows and the two allowance settings a phase owns, with the three bounds of
/// one search for a phase that sets them (spec LG-040), set like the scenario's
/// switches in <see cref="PilotScenarioConfiguration"/>: inherited values are removed, the phase's
/// are set as this process's environment, and what the service resolved is checked once it runs.
/// </summary>
/// <remarks>A run without a phase changes none of these settings.</remarks>
internal static class PilotPhases
{
    public static readonly IReadOnlyList<PilotPhase> Known =
    [
        // R1 on one organization, then R3 on another: a daily ceiling of 3, a source allowance far above it.
        new("quota-daily", PilotScenario.SyntheticEnabled, DailySearchesPerOrganization: 3, MonthlySourceRequests: 900),

        // R2 across two organizations: a source allowance of 3, a daily ceiling far above the phase's demand.
        new("quota-monthly", PilotScenario.SyntheticEnabled, DailySearchesPerOrganization: 50, MonthlySourceRequests: 3),

        // R4: one valid search at a fixed instant each, around a UTC day and a Los Angeles month boundary.
        Boundary("quota-boundary-1", new DateTimeOffset(2026, 1, 31, 23, 59, 59, TimeSpan.Zero)),
        Boundary("quota-boundary-2", new DateTimeOffset(2026, 2, 1, 0, 0, 0, TimeSpan.Zero)),
        Boundary("quota-boundary-3", new DateTimeOffset(2026, 2, 1, 8, 0, 0, TimeSpan.Zero)),

        // Spec LG-040: allowances of each phase's demand, the bounds pinned (budgets-caps keeps its monthly
        // allowance above its highest possible 9 requests, tech-lead 2026-11-09). The pages,
        // duplicates and failure searches (3 + 3 + 2 requests) and the disconnected one (1).
        new("budgets-caps", PilotScenario.SyntheticEnabled, DailySearchesPerOrganization: 4, MonthlySourceRequests: 12,
            Bounds: SearchBounds.Default),

        // One delayed search under a one-second deadline.
        new("budgets-deadline", PilotScenario.SyntheticEnabled, DailySearchesPerOrganization: 1, MonthlySourceRequests: 1,
            Bounds: SearchBounds.Default with { Timeout = TimeSpan.FromSeconds(1) }),

        // Ten sequential and four concurrent three-page searches.
        new("budgets-workload", PilotScenario.SyntheticEnabled, DailySearchesPerOrganization: 14, MonthlySourceRequests: 42,
            Bounds: SearchBounds.Default),
    ];

    // The keys every phase owns, in configuration form.
    private static readonly string[] OwnedKeys =
    [
        SearchOptions.Section + ":" + nameof(SearchOptions.DailySearchesPerOrganization),
        SearchOptions.Section + ":" + nameof(SearchOptions.MonthlySourceRequests),
    ];

    // The keys a phase with bounds owns as well.
    private static readonly string[] BoundsKeys =
    [
        SearchOptions.Section + ":" + nameof(SearchOptions.MaxResults),
        SearchOptions.Section + ":" + nameof(SearchOptions.MaxSourceRequests),
        SearchOptions.Section + ":" + nameof(SearchOptions.Timeout),
    ];

    /// <summary>The known phase named exactly <paramref name="name"/>, or null.</summary>
    public static PilotPhase? Find(string? name) =>
        Known.FirstOrDefault(phase => string.Equals(phase.Name, name, StringComparison.Ordinal));

    /// <summary>Removes the inherited owned keys and sets <paramref name="phase"/>'s allowances and bounds.</summary>
    public static void Apply(PilotPhase phase)
    {
        string[] owned = phase.Bounds is null ? OwnedKeys : [.. OwnedKeys, .. BoundsKeys];
        foreach (var key in Environment.GetEnvironmentVariables().Keys.Cast<object>().Select(key => (string)key).ToList())
        {
            var configurationKey = key.Replace("__", ":", StringComparison.Ordinal);
            if (owned.Contains(configurationKey, StringComparer.OrdinalIgnoreCase))
            {
                Environment.SetEnvironmentVariable(key, null);
            }
        }

        Set(nameof(SearchOptions.DailySearchesPerOrganization), phase.DailySearchesPerOrganization);
        Set(nameof(SearchOptions.MonthlySourceRequests), phase.MonthlySourceRequests);
        if (phase.Bounds is { } bounds)
        {
            Set(nameof(SearchOptions.MaxResults), bounds.MaxResults);
            Set(nameof(SearchOptions.MaxSourceRequests), bounds.MaxSourceRequests);
            Environment.SetEnvironmentVariable(
                $"{SearchOptions.Section}__{nameof(SearchOptions.Timeout)}",
                bounds.Timeout.ToString("c", CultureInfo.InvariantCulture));
        }
    }

    /// <summary>Checks that the running service resolved exactly <paramref name="phase"/>'s allowances and bounds.</summary>
    /// <exception cref="InvalidOperationException">An allowance or a bound differs.</exception>
    public static void Verify(PilotPhase phase, SearchOptions options)
    {
        if (options.DailySearchesPerOrganization != phase.DailySearchesPerOrganization
            || options.MonthlySourceRequests != phase.MonthlySourceRequests)
        {
            throw new InvalidOperationException($"The service did not resolve the search allowances of phase {phase.Name}.");
        }

        if (phase.Bounds is { } bounds
            && (options.MaxResults != bounds.MaxResults
                || options.MaxSourceRequests != bounds.MaxSourceRequests
                || options.Timeout != bounds.Timeout))
        {
            throw new InvalidOperationException($"The service did not resolve the search bounds of phase {phase.Name}.");
        }
    }

    /// <summary>A boundary phase: allowances far above its one search, the clock fixed at <paramref name="instant"/>.</summary>
    private static PilotPhase Boundary(string name, DateTimeOffset instant) =>
        new(name, PilotScenario.SyntheticEnabled, DailySearchesPerOrganization: 50, MonthlySourceRequests: 900, FixedInstant: instant);

    private static void Set(string name, int value) =>
        Environment.SetEnvironmentVariable(
            $"{SearchOptions.Section}__{name}",
            value.ToString(CultureInfo.InvariantCulture));
}
