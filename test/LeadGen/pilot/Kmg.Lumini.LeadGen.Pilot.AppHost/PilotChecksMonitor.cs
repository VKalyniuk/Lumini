using Aspire.Hosting.ApplicationModel;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Kmg.Lumini.LeadGen.Pilot.AppHost;

/// <summary>
/// Ends a check run once its runner has (spec LG-036, R4): the fixture is started and disposed once
/// per phase - a single-phase suite once per invocation, a multi-phase suite once per child run
/// (spec LG-038) - so when the check runner reaches a terminal state the AppHost stops every
/// resource, and a runner that did not exit 0 makes the AppHost exit nonzero.
/// </summary>
internal sealed class PilotChecksMonitor(
    PilotRun run,
    PilotOutcome outcome,
    ResourceNotificationService notifications,
    IHostApplicationLifetime lifetime,
    ILogger<PilotChecksMonitor> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            var finished = await notifications.WaitForResourceAsync(
                PilotRun.Checks,
                update => KnownResourceStates.TerminalStates.Contains(update.Snapshot.State?.Text),
                stoppingToken);

            var exitCode = finished.Snapshot.ExitCode;
            if (exitCode != 0)
            {
                logger.LogCritical(
                    "Pilot run {RunId}: check suite {Suite} ended {State} with exit code {ExitCode}.",
                    run.RunId,
                    run.CheckSuite,
                    finished.Snapshot.State?.Text,
                    exitCode);
                outcome.Failed = true;
            }
            else
            {
                logger.LogInformation("Pilot run {RunId}: check suite {Suite} passed; stopping the run.", run.RunId, run.CheckSuite);
            }

            lifetime.StopApplication();
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // The run was stopped before its checks ended; the runner writes what it ran.
        }
    }
}
