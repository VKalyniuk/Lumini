using Microsoft.Extensions.Configuration;

namespace Kmg.Lumini.LeadGenSearch.PilotHost;

/// <summary>Which source capabilities a pilot run exercises (spec LG-020, Contracts).</summary>
internal enum PilotScenario
{
    /// <summary>Every source capability off: the disabled-source fallback.</summary>
    Baseline,

    /// <summary>Search, local transforms and social discovery on, served by the scripted ports only.</summary>
    SyntheticEnabled,
}

/// <summary>
/// The phase of a check suite this host runs, the run it belongs to and where its call observer
/// writes (spec LG-038, Contracts).
/// </summary>
/// <param name="Phase">The phase.</param>
/// <param name="RunId">The run the phase belongs to; the observer's summary carries it.</param>
/// <param name="ObserverFile">The observer's summary, <see cref="PilotCallObserver.FileName"/> in that run's directory.</param>
internal sealed record PilotPhaseRun(PilotPhase Phase, Guid RunId, string ObserverFile);

/// <summary>
/// What the pilot host is told by whoever launches it, from the <c>PilotHost</c> section of its
/// environment and command line. Nothing has a default: a missing or invalid value stops the host.
/// </summary>
/// <param name="Port">The loopback port the launching resource assigned; the host listens on 127.0.0.1 only.</param>
/// <param name="Scenario">The scenario of the run.</param>
/// <param name="PhaseRun">The check suite phase of the run, or null for a run without one (spec LG-038).</param>
internal sealed record PilotHostSettings(int Port, PilotScenario Scenario, PilotPhaseRun? PhaseRun = null)
{
    public const string Section = "PilotHost";

    /// <summary>The environment every process of a pilot run runs in, the factory included.</summary>
    public const string EnvironmentName = "PilotVerification";

    public const string BaselineName = "baseline";

    public const string SyntheticEnabledName = "synthetic-enabled";

    /// <summary>The only address the host listens on.</summary>
    public Uri Address => new($"http://127.0.0.1:{Port}/");

    /// <summary>
    /// Reads and checks <c>PilotHost:Port</c> and <c>PilotHost:Scenario</c>, and, when
    /// <c>PilotHost:Phase</c> is set, <c>PilotHost:RunId</c> and <c>PilotHost:ObserverFile</c> too.
    /// </summary>
    /// <exception cref="InvalidOperationException">A value is missing or invalid; the message names the setting.</exception>
    public static PilotHostSettings Read(IConfiguration configuration)
    {
        var section = configuration.GetSection(Section);

        var portText = section["Port"];
        if (!int.TryParse(portText, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var port)
            || port is < 1 or > 65535)
        {
            throw new InvalidOperationException(
                $"{Section}:Port must be the loopback port the resource assigned, from 1 to 65535.");
        }

        var scenario = section["Scenario"] switch
        {
            BaselineName => PilotScenario.Baseline,
            SyntheticEnabledName => PilotScenario.SyntheticEnabled,
            _ => throw new InvalidOperationException(
                $"{Section}:Scenario must be '{BaselineName}' or '{SyntheticEnabledName}'."),
        };

        return new PilotHostSettings(port, scenario, ReadPhaseRun(section, scenario));
    }

    /// <summary>The phase run, or null when no phase is set; a phase needs its run and observer file.</summary>
    private static PilotPhaseRun? ReadPhaseRun(IConfigurationSection section, PilotScenario scenario)
    {
        var name = section["Phase"];
        if (name is null)
        {
            return null;
        }

        var phase = PilotPhases.Find(name)
            ?? throw new InvalidOperationException(
                $"{Section}:Phase must be one of: {string.Join(", ", PilotPhases.Known.Select(known => known.Name))}.");
        if (phase.Scenario != scenario)
        {
            throw new InvalidOperationException($"{Section}:Phase {phase.Name} runs in another scenario.");
        }

        if (!Guid.TryParseExact(section["RunId"], "D", out var runId) || runId == Guid.Empty)
        {
            throw new InvalidOperationException($"{Section}:RunId must be a non-empty GUID when a phase is set.");
        }

        // The observer writes into the run's own directory only, never a path of the launcher's choosing.
        var observerFile = section["ObserverFile"];
        var directory = Path.IsPathFullyQualified(observerFile ?? string.Empty) ? Path.GetDirectoryName(observerFile) : null;
        if (directory is null
            || !string.Equals(Path.GetFileName(observerFile), PilotCallObserver.FileName, StringComparison.Ordinal)
            || !string.Equals(Path.GetFileName(directory), runId.ToString("D"), StringComparison.OrdinalIgnoreCase)
            || !Directory.Exists(directory))
        {
            throw new InvalidOperationException(
                $"{Section}:ObserverFile must be {PilotCallObserver.FileName} in the existing directory of run {runId:D}.");
        }

        return new PilotPhaseRun(phase, runId, Path.GetFullPath(observerFile!));
    }
}
