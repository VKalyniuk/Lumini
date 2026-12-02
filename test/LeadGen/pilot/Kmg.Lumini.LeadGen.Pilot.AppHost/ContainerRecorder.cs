using Aspire.Hosting.ApplicationModel;
using Microsoft.Extensions.Hosting;

namespace Kmg.Lumini.LeadGen.Pilot.AppHost;

/// <summary>
/// Records the id of every container the run starts in <c>containers.json</c>, so cleanup.ps1 can
/// match a leftover by id as well as by name and label before it deletes it (spec LG-020, R10).
/// </summary>
internal sealed class ContainerRecorder(PilotRun run, ResourceNotificationService notifications) : BackgroundService
{
    public const string FileName = "containers.json";

    /// <summary>The snapshot property the container's runtime id is published under.</summary>
    private const string ContainerIdProperty = "container.id";

    private readonly Dictionary<string, string> recorded = new(StringComparer.Ordinal);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await foreach (var update in notifications.WatchAsync(stoppingToken))
            {
                if (update.Resource is not ContainerResource)
                {
                    continue;
                }

                var id = update.Snapshot.Properties
                    .FirstOrDefault(property => property.Name == ContainerIdProperty)?.Value as string;

                if (string.IsNullOrEmpty(id)
                    || (recorded.TryGetValue(update.Resource.Name, out var known) && known == id))
                {
                    continue;
                }

                recorded[update.Resource.Name] = id;
                RunFiles.Write(run, FileName, new
                {
                    runId = run.RunId,
                    containers = recorded
                        .OrderBy(pair => pair.Key, StringComparer.Ordinal)
                        .Select(pair => new { resource = pair.Key, name = run.ContainerName(pair.Key), id = pair.Value }),
                });
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // The run is stopping; what was recorded stays for cleanup.ps1.
        }
    }
}
