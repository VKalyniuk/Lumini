using System.Collections;
using System.Text.Json;
using Microsoft.Extensions.Configuration;

namespace Kmg.Lumini.LeadGen.Pilot.AppHost;

/// <summary>
/// The run the AppHost composes, as start.ps1 hands it over in the <c>LuminiPilot</c> section of
/// the environment (spec LG-020, Contracts). Nothing has a default: a missing or inconsistent value
/// stops the AppHost before any resource starts.
/// </summary>
/// <param name="RunId">The run's unique id, which names and labels everything the run owns.</param>
/// <param name="Scenario">The pilot host's scenario, <c>baseline</c> or <c>synthetic-enabled</c>.</param>
/// <param name="RunDirectory">The run's ignored directory, holding the manifest and the published BFFs.</param>
/// <param name="CheckSuite">The check suite the run executes and then stops after (spec LG-036, R4), or none.</param>
/// <param name="Phase">
/// The phase of a multi-phase check suite the run executes, as one child run of start.ps1 (spec LG-038,
/// Contracts), or none for a single-phase suite or a run without a suite.
/// </param>
internal sealed record PilotRun(Guid RunId, string Scenario, string RunDirectory, string? CheckSuite, string? Phase = null)
{
    public const string Section = "LuminiPilot";

    /// <summary>The environment every process of a run runs in.</summary>
    public const string EnvironmentName = "PilotVerification";

    /// <summary>The label key every container of a run carries, with the run id as its value.</summary>
    public const string RunLabel = "lumini.pilot.run";

    /// <summary>The label key naming which resource of the run a container is.</summary>
    public const string ResourceLabel = "lumini.pilot.resource";

    public const string ManifestFile = "manifest.json";

    /// <summary>The Platform BFF's resource name, which is also its publish directory's.</summary>
    public const string PlatformBff = "platformbff";

    public const string PlatformBffAssembly = "Kmg.Lumini.Platform.Bff.dll";

    /// <summary>The LeadGen BFF's resource name, which is also its publish directory's.</summary>
    public const string LeadGenBff = "leadgenbff";

    public const string LeadGenBffAssembly = "Kmg.Lumini.LeadGen.Bff.dll";

    /// <summary>The check runner's resource name, which is also its publish directory's.</summary>
    public const string Checks = "pilotchecks";

    public const string ChecksAssembly = "Kmg.Lumini.LeadGen.Pilot.Checks.dll";

    private static readonly string[] Scenarios = ["baseline", "synthetic-enabled"];

    /// <summary>The check suite whose run restarts its pilot host through the control folder (spec LG-039, R4).</summary>
    public const string RestartingSuite = "cleanup";

    /// <summary>The folder of the run directory that holds the private restart channel's files (spec LG-039).</summary>
    public const string ControlDirectory = "control";

    /// <summary>The pilot host's call observer summary in the run directory (spec LG-038, R5).</summary>
    public const string ObserverFile = "observer.json";

    /// <summary>
    /// The check suites start.ps1 accepts, each with the scenario its fixture runs in and its phases, in
    /// run order; a suite without phases is single-phase (spec LG-038, Contracts).
    /// </summary>
    private static readonly Dictionary<string, (string Scenario, string[] Phases)> CheckSuites = new(StringComparer.Ordinal)
    {
        ["retention"] = ("synthetic-enabled", []),
        ["authorization"] = ("synthetic-enabled", []),
        ["cleanup"] = ("synthetic-enabled", []),
        ["quota"] = ("synthetic-enabled", ["quota-daily", "quota-monthly", "quota-boundary-1", "quota-boundary-2", "quota-boundary-3"]),
        ["budgets"] = ("synthetic-enabled", ["budgets-caps", "budgets-deadline", "budgets-workload"]),
    };

    /// <summary>
    /// Application settings no process of a run may inherit, in configuration form: each is
    /// supplied by this AppHost alone, or not at all (spec LG-020, Contracts).
    /// </summary>
    private static readonly string[] InheritedPrefixes =
    [
        "ConnectionStrings:",
        "Services:",
        "CallerToken:",
        "Places:",
        "PlatformAdministrator:",
        "PilotHost:",
        "SourceUsage:",
        "SocialDiscovery:",
        "PasswordPolicy:",
        "Bff:",
        "ReverseProxy:",
        "Lumini:",
        "PilotChecks:",
    ];

    /// <summary>The run's short prefix, carried by the name of every entity the fixture creates.</summary>
    public string Prefix => $"pilot-{RunId:N}"[..14];

    /// <summary>The container name of the run's <paramref name="resource"/>, as start.ps1 recorded it.</summary>
    public string ContainerName(string resource) => $"lumini-pilot-{RunId:D}-{resource}";

    /// <summary>Where start.ps1 published the BFF <paramref name="resource"/>.</summary>
    public string PublishDirectory(string resource) => Path.Combine(RunDirectory, "publish", resource);

    public string FilePath(string name) => Path.Combine(RunDirectory, name);

    /// <summary>Reads and checks the run, and that nothing the run supplies was inherited.</summary>
    /// <exception cref="InvalidOperationException">A value is missing or inconsistent; the message names it.</exception>
    public static PilotRun Read(IConfiguration configuration, IDictionary environment)
    {
        var section = configuration.GetSection(Section);

        if (!Guid.TryParseExact(section["RunId"], "D", out var runId) || runId == Guid.Empty)
        {
            throw new InvalidOperationException($"{Section}:RunId must be a non-empty GUID.");
        }

        var scenario = section["Scenario"];
        if (scenario is null || !Scenarios.Contains(scenario, StringComparer.Ordinal))
        {
            throw new InvalidOperationException($"{Section}:Scenario must be one of {string.Join(", ", Scenarios)}.");
        }

        var runDirectory = section["RunDirectory"];
        if (string.IsNullOrEmpty(runDirectory)
            || !Path.IsPathFullyQualified(runDirectory)
            || !string.Equals(Path.GetFileName(Path.TrimEndingDirectorySeparator(runDirectory)), runId.ToString("D"), StringComparison.OrdinalIgnoreCase)
            || !Directory.Exists(runDirectory))
        {
            throw new InvalidOperationException($"{Section}:RunDirectory must be the existing directory of run {runId:D}.");
        }

        var checkSuite = section["CheckSuite"];
        if (checkSuite is not null
            && (!CheckSuites.TryGetValue(checkSuite, out var suite) || suite.Scenario != scenario))
        {
            throw new InvalidOperationException(
                $"{Section}:CheckSuite must be one of {string.Join(", ", CheckSuites.Keys)}, in the scenario that suite runs in.");
        }

        // A multi-phase suite runs one of its phases per run; any other run names no phase.
        var phase = section["Phase"];
        var phases = checkSuite is not null ? CheckSuites[checkSuite].Phases : [];
        if (phases.Length == 0 ? phase is not null : phase is null || !phases.Contains(phase, StringComparer.Ordinal))
        {
            throw new InvalidOperationException(
                phases.Length == 0
                    ? $"{Section}:Phase must not be set for a run without a multi-phase check suite."
                    : $"{Section}:Phase must be one of {string.Join(", ", phases)} for check suite {checkSuite}.");
        }

        var run = new PilotRun(runId, scenario, Path.GetFullPath(runDirectory), checkSuite, phase);
        run.CheckManifest();
        run.CheckPublished(PlatformBff, PlatformBffAssembly);
        run.CheckPublished(LeadGenBff, LeadGenBffAssembly);
        if (checkSuite is not null)
        {
            run.CheckPublished(Checks, ChecksAssembly);
        }
        CheckNothingInherited(environment);
        return run;
    }

    private void CheckPublished(string resource, string entryAssembly)
    {
        if (!File.Exists(Path.Combine(PublishDirectory(resource), entryAssembly)))
        {
            throw new InvalidOperationException($"{resource} was not published to {PublishDirectory(resource)}.");
        }
    }

    /// <summary>
    /// The manifest start.ps1 wrote must name this run, so the AppHost never writes into another's, and
    /// record its phase: a child run's manifest names the phase and its parent run, any other none.
    /// </summary>
    private void CheckManifest()
    {
        var path = FilePath(ManifestFile);
        if (!File.Exists(path))
        {
            throw new InvalidOperationException($"The run directory has no {ManifestFile}.");
        }

        using var manifest = JsonDocument.Parse(File.ReadAllText(path));
        var root = manifest.RootElement;
        if (!root.TryGetProperty("runId", out var recorded)
            || !string.Equals(recorded.GetString(), RunId.ToString("D"), StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"{ManifestFile} does not belong to run {RunId:D}.");
        }

        string? Text(string property) =>
            root.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

        var hasParent = Guid.TryParseExact(Text("parentRunId"), "D", out var parent) && parent != Guid.Empty && parent != RunId;
        if (!string.Equals(Text("phase"), Phase, StringComparison.Ordinal) || hasParent != (Phase is not null))
        {
            throw new InvalidOperationException($"{ManifestFile} does not record the phase of run {RunId:D}.");
        }
    }

    /// <summary>
    /// start.ps1 removes these before it starts the AppHost; one still present means the AppHost was
    /// started some other way, and its children would inherit it.
    /// </summary>
    private static void CheckNothingInherited(IDictionary environment)
    {
        var inherited = environment.Keys
            .Cast<object>()
            .Select(key => (string)key)
            .Where(key => InheritedPrefixes.Any(prefix =>
                key.Replace("__", ":", StringComparison.Ordinal).StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (inherited.Count > 0)
        {
            throw new InvalidOperationException(
                $"Inherited application settings must be removed before a run starts: {string.Join(", ", inherited)}.");
        }
    }
}
