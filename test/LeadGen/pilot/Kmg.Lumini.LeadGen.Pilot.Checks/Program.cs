using System.Data.Common;
using System.Runtime.InteropServices;
using System.Text.Json;
using Kmg.Lumini.LeadGen.Pilot.Checks;

// The opt-in check suites of the LeadGen pilot fixture (spec LG-036, R4 and R5). Launched by the
// pilot AppHost as an executable resource of one run, never by hand and never by a test pipeline:
// it selects its suite, checks the run's handover, waits for the run's fixture, runs the suite's
// cases and writes checks.json into the run directory, from which start.ps1 writes the report.
//
// Exit codes: 0 when every case passed, 1 when a case did not pass or the run failed under it, 2 when
// the suite or the handover was refused before anything ran.
//
// A multi-phase suite (spec LG-038) runs one phase per run, named by PilotChecks__Phase: only that
// phase's cases run, and checks.json names the phase.
var selection = CheckSuites.Select(
    Environment.GetEnvironmentVariable($"{ChecksSettings.Section}__Suite"),
    Environment.GetEnvironmentVariable($"{ChecksSettings.Section}__Phase"));
if (selection.Refused)
{
    await Console.Error.WriteLineAsync($"Pilot checks: {selection.Refusal}");
    return 2;
}

var suite = selection.Suite!;

ChecksSettings settings;
try
{
    settings = ChecksSettings.Read(suite, Environment.GetEnvironmentVariable, selection.Phase);
}
catch (Exception exception) when (exception is InvalidOperationException or IOException or JsonException)
{
    await Console.Error.WriteLineAsync($"Pilot checks: the run handover was refused: {exception.Message}");
    return 2;
}

// The run stops the runner as it stops every resource; the suite is cancelled and the report of what
// ran is still written.
using var stopping = new CancellationTokenSource();
using var interrupt = PosixSignalRegistration.Create(PosixSignal.SIGINT, Stop);
using var terminate = PosixSignalRegistration.Create(PosixSignal.SIGTERM, Stop);

// What no report may hold: the run's private connection settings, and whatever a suite adds.
var sensitive = new List<string> { settings.LeadGenSearchConnection };
var connection = new DbConnectionStringBuilder { ConnectionString = settings.LeadGenSearchConnection };
if (connection.TryGetValue("Password", out var password) && password is string secret)
{
    sensitive.Add(secret);
}

IReadOnlyList<CaseResult> results = [];
string notRunReason;
try
{
    await WaitForFixtureAsync(settings, stopping.Token);
    if (SuiteRunners.TryGetValue(suite.Name, out var runner))
    {
        results = await runner(settings, sensitive, stopping.Token);
        notRunReason = "The suite ended before the case ran.";
    }
    else
    {
        notRunReason = "The suite has no executable scenario on this commit.";
    }
}
catch (OperationCanceledException) when (stopping.IsCancellationRequested)
{
    notRunReason = "The run was stopped before the case completed.";
}
catch (Exception exception)
{
    notRunReason = $"Setup failure: {exception.Message}";
}

var report = CheckReport.For(
    suite,
    settings.RunId,
    settings.Commit,
    settings.WorkingTreeDirty,
    settings.Environment,
    TimeProvider.System.GetUtcNow(),
    results,
    notRunReason,
    selection.Phase);

var path = settings.FilePath(ChecksSettings.ReportFile);
var temporary = path + ".tmp";
await File.WriteAllTextAsync(temporary, report.ToJson(sensitive));
File.Move(temporary, path, overwrite: true);

var ofPhase = selection.Phase is { } phase ? $", phase {phase.Name}" : string.Empty;
Console.WriteLine($"Pilot checks: suite {suite.Name}{ofPhase} of run {settings.RunId:D}: {report.Outcome}.");
return report.ExitCode;

void Stop(PosixSignalContext context)
{
    context.Cancel = true;
    stopping.Cancel();
}

// The fixture is ready once the AppHost has written the run's fixture.json; the AppHost stops the
// whole run, this runner included, when the fixture cannot be set up.
static async Task WaitForFixtureAsync(ChecksSettings settings, CancellationToken cancellationToken)
{
    using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
    timeout.CancelAfter(FixtureTimeout);
    var path = settings.FilePath(ChecksSettings.FixtureFile);

    try
    {
        while (!File.Exists(path))
        {
            await Task.Delay(TimeSpan.FromSeconds(2), timeout.Token);
        }
    }
    catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
    {
        throw new InvalidOperationException($"The run's {ChecksSettings.FixtureFile} did not appear within {FixtureTimeout.TotalMinutes} minutes.");
    }

    using var fixture = JsonDocument.Parse(await File.ReadAllTextAsync(path, cancellationToken));
    if (!fixture.RootElement.TryGetProperty("runId", out var runId)
        || !string.Equals(runId.GetString(), settings.RunId.ToString("D"), StringComparison.OrdinalIgnoreCase))
    {
        throw new InvalidOperationException($"{ChecksSettings.FixtureFile} does not belong to run {settings.RunId:D}.");
    }
}

/// <summary>The runner's process-level settings and the suites it can execute.</summary>
internal partial class Program
{
    /// <summary>The longest the runner waits for the fixture: the AppHost's own wait for the BFFs, and its setup.</summary>
    private static readonly TimeSpan FixtureTimeout = TimeSpan.FromMinutes(15);

    /// <summary>
    /// The executable scenario of each known suite, by name. A selected suite without one reports
    /// every case Not run and fails, never passes.
    /// </summary>
    private static readonly Dictionary<string, Func<ChecksSettings, ICollection<string>, CancellationToken, Task<IReadOnlyList<CaseResult>>>> SuiteRunners =
        new(StringComparer.Ordinal)
        {
            ["retention"] = RetentionSuite.RunAsync,
            ["authorization"] = AuthorizationChecks.RunAsync,
            ["quota"] = QuotaChecks.RunAsync,
            ["cleanup"] = OrganizationCleanupChecks.RunAsync,
            ["budgets"] = SearchBudgetChecks.RunAsync,
        };
}
