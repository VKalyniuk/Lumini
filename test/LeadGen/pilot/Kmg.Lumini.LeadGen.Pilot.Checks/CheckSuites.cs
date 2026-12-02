namespace Kmg.Lumini.LeadGen.Pilot.Checks;

/// <summary>One phase of a multi-phase suite: one complete run of its own (spec LG-038, Contracts).</summary>
/// <param name="Name">The phase's name, as start.ps1 passes it in <c>LuminiPilot__Phase</c>.</param>
/// <param name="Cases">The case ids the phase declares, in report order.</param>
internal sealed record CheckPhase(string Name, IReadOnlyList<string> Cases);

/// <summary>A check suite: its name, the pilot scenario its fixture runs in and the ids of its cases.</summary>
/// <param name="Name">The name start.ps1 is given as <c>-CheckSuite</c>.</param>
/// <param name="Scenario">The pilot host's scenario the suite needs.</param>
/// <param name="Cases">The suite's case ids, in report order; each is safe to write to a report.</param>
/// <param name="Phases">
/// The suite's phases, in run order, or none for a single-phase suite, which runs all its cases in one
/// run (spec LG-038, Contracts).
/// </param>
internal sealed record CheckSuite(string Name, string Scenario, IReadOnlyList<string> Cases, IReadOnlyList<CheckPhase> Phases)
{
    public CheckSuite(string name, string scenario, IReadOnlyList<string> cases)
        : this(name, scenario, cases, [])
    {
    }

    /// <summary>A multi-phase suite, whose cases are its phases' cases in phase order, each once.</summary>
    public static CheckSuite Phased(string name, string scenario, IReadOnlyList<CheckPhase> phases) =>
        new(name, scenario, phases.SelectMany(phase => phase.Cases).Distinct(StringComparer.Ordinal).ToList(), phases);
}

/// <summary>
/// The suite a run executes and, for a multi-phase suite, its phase; or why none is executed.
/// </summary>
internal sealed record SuiteSelection(CheckSuite? Suite, string? Refusal, CheckPhase? Phase = null)
{
    public bool Refused => Suite is null;

    /// <summary>The cases this run executes: its phase's, or the whole suite's.</summary>
    public IReadOnlyList<string> Cases => Phase?.Cases ?? Suite?.Cases ?? [];
}

/// <summary>
/// The suites the runner knows (spec LG-036, R4; spec LG-037, R5; spec LG-038, R5; spec LG-039, R5; spec LG-040, R5). A name selects a suite only by an exact, ordinal
/// match: an unknown, empty or differently spelled name refuses the run, never runs less. So does a phase:
/// a multi-phase suite runs only with one of its phases, a single-phase suite only without one.
/// </summary>
internal static class CheckSuites
{
    public static readonly IReadOnlyList<CheckSuite> Known =
    [
        new(
            "retention",
            "synthetic-enabled",
            [
                "Retention_LiveResponseSentinels_ArePresent",
                "Retention_ComposedWrites_ContainOnlyReferencesAndUserTriage",
                "Retention_ReopenedEntities_DoNotRestoreLiveContent",
                "Retention_MissingFixtureOrCleanupFailure_ExitsNonzero",
            ]),
        new(
            "authorization",
            "synthetic-enabled",
            [
                AuthorizationChecks.ListCase,
                AuthorizationChecks.DetailCase,
                AuthorizationChecks.BearerCase,
                AuthorizationChecks.MutationCase,
                AuthorizationChecks.RouteCase,
                AuthorizationChecks.SignedOutCase,
            ]),

        // Spec LG-039: one fixture, so a single-phase suite on the path retention and authorization take.
        new(
            "cleanup",
            "synthetic-enabled",
            [
                OrganizationCleanupChecks.OrderCase,
                OrganizationCleanupChecks.ResultsCase,
                OrganizationCleanupChecks.OtherCase,
                OrganizationCleanupChecks.UsageCase,
                OrganizationCleanupChecks.RestartCase,
                OrganizationCleanupChecks.TimeoutCase,
            ]),

        // Spec LG-038: one fresh fixture per phase; each boundary phase runs the boundary case alone.
        // start.ps1 lists the same phases and cases, and fails a phase whose report lists others.
        CheckSuite.Phased(
            "quota",
            "synthetic-enabled",
            [
                new(QuotaChecks.DailyPhase,
                [
                    QuotaChecks.DailyCase,
                    QuotaChecks.FailedSourceCase,
                    QuotaChecks.AllowanceCase,
                ]),
                new(QuotaChecks.MonthlyPhase, [QuotaChecks.MonthlyCase]),
                .. QuotaChecks.BoundaryPhases.Select(boundary => new CheckPhase(boundary.Phase, [QuotaChecks.BoundaryCase])),
            ]),

        // Spec LG-040: one fresh fixture per phase - the caps scenarios, the one-second deadline, the
        // workload - each ending with the provider evidence case. start.ps1 lists the same phases and cases.
        CheckSuite.Phased(
            "budgets",
            "synthetic-enabled",
            [
                new(SearchBudgetChecks.CapsPhase,
                [
                    SearchBudgetChecks.PagesCase,
                    SearchBudgetChecks.DuplicatesCase,
                    SearchBudgetChecks.DeadlineCase,
                    SearchBudgetChecks.ProviderCase,
                ]),
                new(SearchBudgetChecks.DeadlinePhase, [SearchBudgetChecks.DeadlineCase, SearchBudgetChecks.ProviderCase]),
                new(SearchBudgetChecks.WorkloadPhase, [SearchBudgetChecks.WorkloadCase, SearchBudgetChecks.ProviderCase]),
            ]),
    ];

    public static SuiteSelection Select(string? name, string? phase = null)
    {
        var suite = Known.FirstOrDefault(known => string.Equals(known.Name, name, StringComparison.Ordinal));
        if (suite is null)
        {
            return new SuiteSelection(null, $"Unknown check suite; the known suites are: {string.Join(", ", Known.Select(known => known.Name))}.");
        }

        if (suite.Phases.Count == 0)
        {
            return phase is null
                ? new SuiteSelection(suite, null)
                : new SuiteSelection(null, $"Check suite {suite.Name} has no phases; a run of it names none.");
        }

        var selected = suite.Phases.FirstOrDefault(known => string.Equals(known.Name, phase, StringComparison.Ordinal));
        return selected is not null
            ? new SuiteSelection(suite, null, selected)
            : new SuiteSelection(null, $"Check suite {suite.Name} runs one of its phases: {string.Join(", ", suite.Phases.Select(known => known.Name))}.");
    }
}
