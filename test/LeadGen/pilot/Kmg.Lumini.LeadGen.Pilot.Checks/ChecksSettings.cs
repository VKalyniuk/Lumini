using System.Data.Common;
using System.Net;
using System.Text.Json;

namespace Kmg.Lumini.LeadGen.Pilot.Checks;

/// <summary>
/// The run a suite checks, as the pilot AppHost hands it over in the process environment (spec
/// LG-036, R4 and Domain): the run directory its manifest identifies, the run's BFFs on loopback and
/// the private connection to the run's own LeadGenSearch database. Nothing has a default, and an
/// address that is not the run's own is refused before any check runs.
/// </summary>
internal sealed record ChecksSettings(
    CheckSuite Suite,
    Guid RunId,
    string RunDirectory,
    Uri PlatformBff,
    Uri LeadGenBff,
    string LeadGenSearchConnection,
    string Commit,
    bool WorkingTreeDirty,
    ReportEnvironment Environment,
    CheckPhase? Phase = null)
{
    public const string Section = "PilotChecks";

    /// <summary>The connection the AppHost references the run's LeadGenSearch database under.</summary>
    public const string LeadGenSearchConnectionName = "leadgensearch";

    public const string ManifestFile = "manifest.json";

    public const string FixtureFile = "fixture.json";

    /// <summary>What the runner writes into the run directory; start.ps1 turns it into the run's report.</summary>
    public const string ReportFile = "checks.json";

    public string FilePath(string name) => Path.Combine(RunDirectory, name);

    /// <summary>
    /// Reads and checks the handover of <paramref name="suite"/>'s run, the run of <paramref name="phase"/>
    /// for a multi-phase suite (spec LG-038).
    /// </summary>
    /// <exception cref="InvalidOperationException">A value is missing, inconsistent or not the run's own; the message names it, never its value.</exception>
    public static ChecksSettings Read(CheckSuite suite, Func<string, string?> environment, CheckPhase? phase = null)
    {
        string Required(string name) =>
            environment(name) is { Length: > 0 } value
                ? value
                : throw new InvalidOperationException($"{name} is not set.");

        if (!Guid.TryParseExact(Required($"{Section}__RunId"), "D", out var runId) || runId == Guid.Empty)
        {
            throw new InvalidOperationException($"{Section}__RunId must be a non-empty GUID.");
        }

        var runDirectory = Required($"{Section}__RunDirectory");
        if (!Path.IsPathFullyQualified(runDirectory)
            || !string.Equals(Path.GetFileName(Path.TrimEndingDirectorySeparator(runDirectory)), runId.ToString("D"), StringComparison.OrdinalIgnoreCase)
            || !Directory.Exists(runDirectory))
        {
            throw new InvalidOperationException($"{Section}__RunDirectory must be the existing directory of run {runId:D}.");
        }

        var platformBff = Loopback($"{Section}__PlatformBff", Required($"{Section}__PlatformBff"));
        var leadGenBff = Loopback($"{Section}__LeadGenBff", Required($"{Section}__LeadGenBff"));

        var connectionName = $"ConnectionStrings__{LeadGenSearchConnectionName}";
        var connection = Required(connectionName);
        if (!LoopbackDatabase(connection))
        {
            throw new InvalidOperationException($"{connectionName} must name a database host on loopback.");
        }

        var directory = Path.GetFullPath(runDirectory);
        var manifest = ReadManifest(directory, runId, suite, phase);

        return new ChecksSettings(
            suite,
            runId,
            directory,
            platformBff,
            leadGenBff,
            connection,
            manifest.Commit,
            manifest.WorkingTreeDirty,
            manifest.Environment,
            phase);
    }

    private static Uri Loopback(string name, string value)
    {
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri)
            || uri.Scheme != Uri.UriSchemeHttp
            || !IsLoopback(uri.Host))
        {
            throw new InvalidOperationException($"{name} must be an http address on loopback.");
        }

        return uri;
    }

    private static bool LoopbackDatabase(string connection)
    {
        var builder = new DbConnectionStringBuilder();
        try
        {
            builder.ConnectionString = connection;
        }
        catch (ArgumentException)
        {
            return false;
        }

        return builder.TryGetValue("Host", out var host) && host is string name && IsLoopback(name);
    }

    private static bool IsLoopback(string host) =>
        string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase)
        || (IPAddress.TryParse(host.Trim('[', ']'), out var address) && IPAddress.IsLoopback(address));

    /// <summary>
    /// The manifest start.ps1 wrote must name this run, its scenario and this suite, so the runner
    /// never checks a database or service of another run. The run of a phase is a child run whose
    /// manifest records that phase; any other run's records none.
    /// </summary>
    private static (string Commit, bool WorkingTreeDirty, ReportEnvironment Environment) ReadManifest(string runDirectory, Guid runId, CheckSuite suite, CheckPhase? phase)
    {
        var path = Path.Combine(runDirectory, ManifestFile);
        if (!File.Exists(path))
        {
            throw new InvalidOperationException($"The run directory has no {ManifestFile}.");
        }

        using var manifest = JsonDocument.Parse(File.ReadAllText(path));
        var root = manifest.RootElement;

        string Text(string property) =>
            root.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String && value.GetString() is { Length: > 0 } text
                ? text
                : throw new InvalidOperationException($"{ManifestFile} has no {property}.");

        if (!string.Equals(Text("runId"), runId.ToString("D"), StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"{ManifestFile} does not belong to run {runId:D}.");
        }

        if (!string.Equals(Text("checkSuite"), suite.Name, StringComparison.Ordinal)
            || !string.Equals(Text("scenario"), suite.Scenario, StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"{ManifestFile} does not record suite {suite.Name} in scenario {suite.Scenario}.");
        }

        var recordedPhase = root.TryGetProperty("phase", out var recordedValue) && recordedValue.ValueKind == JsonValueKind.String
            ? recordedValue.GetString()
            : null;
        if (!string.Equals(recordedPhase, phase?.Name, StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"{ManifestFile} does not record the phase this run executes.");
        }

        var dirty = root.TryGetProperty("workingTreeDirty", out var recorded) && recorded.ValueKind == JsonValueKind.True;
        return (Text("commit"), dirty, new ReportEnvironment(Text("environment"), suite.Scenario, Text("containerRuntime")));
    }
}
