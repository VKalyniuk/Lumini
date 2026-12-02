using System.Runtime.InteropServices;
using Microsoft.Extensions.Configuration;

namespace Kmg.Lumini.LeadGenSearch.PilotHost;

/// <summary>
/// Runs the pilot host in the foreground until it is interrupted or terminated, then disposes the
/// service (spec LG-020, Contracts). Launched by the pilot AppHost as <c>leadgensearchapi</c>.
/// </summary>
/// <remarks>
/// Exit codes: 0 after a clean stop, 1 when the service failed to start or its composition did not
/// check out, 2 when the <c>PilotHost</c> settings are missing or invalid.
/// </remarks>
internal static class PilotHostProgram
{
    public static async Task<int> Main(string[] args)
    {
        PilotHostSettings settings;
        try
        {
            settings = PilotHostSettings.Read(
                new ConfigurationBuilder().AddEnvironmentVariables().AddCommandLine(args).Build());
        }
        catch (InvalidOperationException exception)
        {
            await Console.Error.WriteLineAsync($"PilotHost: {exception.Message}");
            return 2;
        }

        // Every process of a run is in the fixture environment; the factory sets it on the host too.
        Environment.SetEnvironmentVariable("DOTNET_ENVIRONMENT", PilotHostSettings.EnvironmentName);
        Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", PilotHostSettings.EnvironmentName);
        PilotScenarioConfiguration.Apply(settings.Scenario);
        if (settings.PhaseRun is { } phaseRun)
        {
            PilotPhases.Apply(phaseRun.Phase);
        }

        using var stop = new CancellationTokenSource();
        using var interrupt = PosixSignalRegistration.Create(PosixSignal.SIGINT, context => Stop(context, stop));
        using var terminate = PosixSignalRegistration.Create(PosixSignal.SIGTERM, context => Stop(context, stop));

        IPilotHost? host = null;
        try
        {
            host = PilotFactory.Create(settings);
            host.Start();
            var phase = settings.PhaseRun is { } run ? $", phase {run.Phase.Name}" : string.Empty;
            Console.WriteLine($"PilotHost: LeadGenSearch listening on {host.Address} ({settings.Scenario} scenario{phase}).");

            await Task.Delay(Timeout.InfiniteTimeSpan, stop.Token).ContinueWith(_ => { }, TaskScheduler.Default);
            return 0;
        }
        catch (Exception exception)
        {
            await Console.Error.WriteLineAsync($"PilotHost: the service did not start: {exception.Message}");
            return 1;
        }
        finally
        {
            if (host is not null)
            {
                await host.DisposeAsync();
            }
        }
    }

    /// <summary>Turns a signal into an orderly stop, so the service is disposed before the process ends.</summary>
    private static void Stop(PosixSignalContext context, CancellationTokenSource stop)
    {
        context.Cancel = true;
        stop.Cancel();
    }
}
