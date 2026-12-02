using System.Text.Json;
using Aspire.Hosting.ApplicationModel;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Kmg.Lumini.LeadGen.Pilot.AppHost;

/// <summary>The pilot host resource this run recorded; the only resource the restart channel restarts.</summary>
internal sealed record PilotHostResource(IResource Resource);

/// <summary>
/// The AppHost's side of the private restart channel of a cleanup run (spec LG-039, Contracts). It
/// watches only the <c>control</c> folder of its own run directory for <c>{requestId}.request.json</c>,
/// accepts a request only when it is schema version 1, names this run, repeats the file's request id
/// and asks for <c>restartPilotHost</c> - nothing else, so no caller picks a resource, path or
/// process - and handles each request id once, one at a time. It restarts the pilot host it recorded
/// through the orchestrator's own lifecycle, waits for it to be healthy, and answers with
/// <c>{requestId}.reply.json</c>, written atomically, holding the run, the request and
/// <c>Ready</c> or <c>Failed</c> - never a credential or a raw error. Stopping the run stops the watch;
/// cleanup.ps1 removes the folder with the run's other removable paths.
/// </summary>
internal sealed class PilotHostRestartChannel(
    PilotRun run,
    PilotHostResource pilotHost,
    ResourceCommandService commands,
    ResourceNotificationService notifications,
    ILogger<PilotHostRestartChannel> logger) : BackgroundService
{
    private const string RequestSuffix = ".request.json";

    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(100);

    /// <summary>The longest the pilot host may take to be healthy again after a restart.</summary>
    private static readonly TimeSpan ReadyTimeout = TimeSpan.FromSeconds(30);

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private static readonly string[] RequestProperties = ["schemaVersion", "runId", "requestId", "operation"];

    private readonly HashSet<Guid> handled = [];

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var directory = run.FilePath(PilotRun.ControlDirectory);
        Directory.CreateDirectory(directory);

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                foreach (var path in Directory.EnumerateFiles(directory, "*" + RequestSuffix).Order(StringComparer.Ordinal))
                {
                    var name = Path.GetFileName(path);
                    if (!Guid.TryParseExact(name[..^RequestSuffix.Length], "D", out var requestId) || !handled.Add(requestId))
                    {
                        continue;
                    }

                    var ready = Accepted(path, requestId) && await RestartAsync(stoppingToken);
                    Reply(directory, requestId, ready ? "Ready" : "Failed");
                }

                await Task.Delay(PollInterval, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // The run is stopping; the channel stops with it.
        }
    }

    /// <summary>Whether the request at <paramref name="path"/> is this run's restart request <paramref name="requestId"/>, and nothing more.</summary>
    private bool Accepted(string path, Guid requestId)
    {
        try
        {
            using var request = JsonDocument.Parse(File.ReadAllText(path));
            var root = request.RootElement;
            return root.ValueKind == JsonValueKind.Object
                && root.EnumerateObject().All(property => RequestProperties.Contains(property.Name, StringComparer.Ordinal))
                && root.TryGetProperty("schemaVersion", out var version) && version.ValueKind == JsonValueKind.Number && version.GetInt32() == 1
                && root.TryGetProperty("runId", out var runId) && runId.ValueKind == JsonValueKind.String
                && runId.TryGetGuid(out var requestRun) && requestRun == run.RunId
                && root.TryGetProperty("requestId", out var id) && id.ValueKind == JsonValueKind.String
                && id.TryGetGuid(out var requestIdValue) && requestIdValue == requestId
                && root.TryGetProperty("operation", out var operation) && operation.ValueKind == JsonValueKind.String
                && operation.GetString() == "restartPilotHost";
        }
        catch (Exception exception) when (exception is IOException or JsonException or FormatException or InvalidOperationException)
        {
            return false;
        }
    }

    /// <summary>Restarts the recorded pilot host through the orchestrator and waits for it to be healthy.</summary>
    private async Task<bool> RestartAsync(CancellationToken stoppingToken)
    {
        var name = pilotHost.Resource.Name;
        logger.LogInformation("Pilot run {RunId}: restarting {Resource} on request of the check runner.", run.RunId, name);

        var result = await commands.ExecuteCommandAsync(pilotHost.Resource, KnownResourceCommands.RestartCommand, stoppingToken);
        if (!result.Success)
        {
            logger.LogWarning("Pilot run {RunId}: the restart of {Resource} was not accepted.", run.RunId, name);
            return false;
        }

        using var ready = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        ready.CancelAfter(ReadyTimeout);
        try
        {
            await notifications.WaitForResourceHealthyAsync(name, ready.Token);
            return true;
        }
        catch (OperationCanceledException) when (!stoppingToken.IsCancellationRequested)
        {
            logger.LogWarning("Pilot run {RunId}: {Resource} was not healthy within {Timeout} after its restart.", run.RunId, name, ReadyTimeout);
            return false;
        }
    }

    /// <summary>Writes the reply to <paramref name="requestId"/> through a temporary file, so the runner never reads half of it.</summary>
    private void Reply(string directory, Guid requestId, string outcome)
    {
        var path = Path.Combine(directory, $"{requestId:D}.reply.json");
        var temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(new
        {
            schemaVersion = 1,
            runId = run.RunId,
            requestId,
            outcome,
        }, Json));
        File.Move(temporary, path, overwrite: true);
    }
}
