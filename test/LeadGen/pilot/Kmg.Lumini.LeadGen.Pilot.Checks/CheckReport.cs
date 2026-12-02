using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Kmg.Lumini.LeadGen.Pilot.Checks;

/// <summary>The outcome of one case, spelled as LG-020's report spells it.</summary>
internal static class CaseOutcome
{
    public const string Pass = "Pass";
    public const string Fail = "Fail";
    public const string NotRun = "Not run";
}

/// <summary>
/// What a case observed, as named booleans and counts only (spec LG-036, R5): a value of any other
/// kind cannot be recorded, so no sentinel, token, connection string, row or body reaches a report.
/// </summary>
internal sealed partial class CaseEvidence
{
    private readonly SortedDictionary<string, JsonNode> values = new(StringComparer.Ordinal);

    public CaseEvidence Flag(string name, bool value) => Add(name, JsonValue.Create(value));

    public CaseEvidence Count(string name, long value) => Add(name, JsonValue.Create(value));

    internal JsonObject ToJson() => new(values.Select(pair => KeyValuePair.Create(pair.Key, (JsonNode?)pair.Value.DeepClone())));

    private CaseEvidence Add(string name, JsonNode value)
    {
        // The name is not echoed: it is the one free text evidence carries.
        if (!EvidenceName().IsMatch(name))
        {
            throw new ArgumentException("An evidence name is a camelCase identifier of at most 64 ASCII letters and digits.", nameof(name));
        }

        values[name] = value;
        return this;
    }

    [GeneratedRegex("^[a-z][A-Za-z0-9]{0,63}$", RegexOptions.CultureInvariant)]
    private static partial Regex EvidenceName();
}

/// <summary>The result of one case of a suite.</summary>
/// <param name="Id">One of the suite's case ids.</param>
/// <param name="Outcome">A <see cref="CaseOutcome"/> value.</param>
/// <param name="Evidence">What the case observed.</param>
/// <param name="Reason">Why the outcome is not Pass; empty for a Pass.</param>
internal sealed record CaseResult(string Id, string Outcome, CaseEvidence Evidence, string Reason);

/// <summary>Where the suite ran, from the run's manifest; never a credential or an address.</summary>
internal sealed record ReportEnvironment(string Label, string Scenario, string ContainerRuntime);

/// <summary>
/// The report of one suite invocation (spec LG-036, R5): LG-020's commit, environment, case, outcome
/// and evidence fields, plus the suite and schema version 1. start.ps1 adds what the run's cleanup
/// left outstanding once the fixture is disposed. No report is a pilot authorization.
/// </summary>
/// <remarks>
/// The run of one phase of a multi-phase suite (spec LG-038) reports that phase's cases only, and its
/// name as <c>phase</c>; start.ps1 merges the phases' reports into the suite's.
/// </remarks>
internal sealed record CheckReport(
    CheckSuite Suite,
    Guid RunId,
    string Commit,
    bool WorkingTreeDirty,
    ReportEnvironment Environment,
    DateTimeOffset CapturedAt,
    IReadOnlyList<CaseResult> Cases,
    CheckPhase? Phase = null)
{
    public const int SchemaVersion = 1;

    /// <summary>What replaces a whole text that contains a value the report must not hold.</summary>
    public const string Omitted = "[omitted]";

    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    /// <summary>Pass only when every case of the suite passed; anything else fails the invocation.</summary>
    public string Outcome =>
        Cases.Count > 0 && Cases.All(result => result.Outcome == CaseOutcome.Pass) ? CaseOutcome.Pass : CaseOutcome.Fail;

    public int ExitCode => Outcome == CaseOutcome.Pass ? 0 : 1;

    /// <summary>
    /// The report of <paramref name="suite"/> with one result per case, in the suite's order: a case
    /// without a result is Not run with <paramref name="notRunReason"/>. With a <paramref name="phase"/>,
    /// the cases are that phase's alone.
    /// </summary>
    /// <exception cref="ArgumentException">A result names a case the suite or phase does not have, or one case twice.</exception>
    public static CheckReport For(
        CheckSuite suite,
        Guid runId,
        string commit,
        bool workingTreeDirty,
        ReportEnvironment environment,
        DateTimeOffset capturedAt,
        IEnumerable<CaseResult> results,
        string notRunReason,
        CheckPhase? phase = null)
    {
        var declared = phase?.Cases ?? suite.Cases;
        var byId = new Dictionary<string, CaseResult>(StringComparer.Ordinal);
        foreach (var result in results)
        {
            if (!declared.Contains(result.Id, StringComparer.Ordinal) || !byId.TryAdd(result.Id, result))
            {
                throw new ArgumentException($"A result does not match one case of suite {suite.Name}.", nameof(results));
            }

            if (result.Outcome is not (CaseOutcome.Pass or CaseOutcome.Fail or CaseOutcome.NotRun))
            {
                throw new ArgumentException($"Case {result.Id} has an outcome that is not {CaseOutcome.Pass}, {CaseOutcome.Fail} or {CaseOutcome.NotRun}.", nameof(results));
            }
        }

        var cases = declared
            .Select(id => byId.TryGetValue(id, out var result)
                ? result
                : new CaseResult(id, CaseOutcome.NotRun, new CaseEvidence(), notRunReason))
            .ToList();

        return new CheckReport(suite, runId, commit, workingTreeDirty, environment, capturedAt, cases, phase);
    }

    /// <summary>
    /// The report as JSON. Every text that contains one of <paramref name="sensitive"/> - a sentinel,
    /// token, password or connection string of the run - is replaced whole by <see cref="Omitted"/>,
    /// compared without regard to case, so not even a part of it is written.
    /// </summary>
    public string ToJson(IEnumerable<string> sensitive)
    {
        var values = sensitive.Where(value => !string.IsNullOrWhiteSpace(value)).Distinct(StringComparer.Ordinal).ToList();
        string Safe(string text) =>
            values.Any(value => text.Contains(value, StringComparison.OrdinalIgnoreCase)) ? Omitted : text;

        var report = new JsonObject
        {
            ["schemaVersion"] = SchemaVersion,
            ["suite"] = Safe(Suite.Name),
            ["runId"] = RunId.ToString("D"),
            ["commit"] = Safe(Commit),
            ["workingTreeDirty"] = WorkingTreeDirty,
            ["environment"] = new JsonObject
            {
                ["label"] = Safe(Environment.Label),
                ["scenario"] = Safe(Environment.Scenario),
                ["containerRuntime"] = Safe(Environment.ContainerRuntime),
            },
            ["capturedAt"] = CapturedAt.UtcDateTime.ToString("o", System.Globalization.CultureInfo.InvariantCulture),
            ["outcome"] = Outcome,
            ["cases"] = new JsonArray(Cases.Select(result => (JsonNode?)new JsonObject
            {
                ["id"] = Safe(result.Id),
                ["outcome"] = result.Outcome,
                ["evidence"] = result.Evidence.ToJson(),
                ["reason"] = Safe(result.Reason),
            }).ToArray()),
            ["cleanupOutstanding"] = new JsonArray(),
        };

        if (Phase is not null)
        {
            report.Insert(2, "phase", Safe(Phase.Name));
        }

        return report.ToJsonString(Options);
    }
}
