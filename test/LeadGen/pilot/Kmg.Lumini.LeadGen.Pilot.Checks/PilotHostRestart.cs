using System.Text.Json;

namespace Kmg.Lumini.LeadGen.Pilot.Checks;

/// <summary>How a restart request of the pilot host ended, as the runner observed it; safe to report.</summary>
internal enum RestartOutcome
{
    /// <summary>The AppHost answered Ready for this run and request.</summary>
    Ready,

    /// <summary>The AppHost answered Failed for this run and request.</summary>
    Failed,

    /// <summary>No reply came within the timeout.</summary>
    Missing,

    /// <summary>A reply came that is not this run's answer to this request, or is not one at all.</summary>
    Foreign,
}

/// <summary>
/// The runner's side of the private restart channel of a cleanup run (spec LG-039, Contracts): a
/// request file in the run directory's <c>control</c> folder, which the run's own AppHost alone
/// watches, answered by a reply file there. The request names the run, itself and the one operation
/// the channel knows - never a resource, path or process - so the AppHost restarts only the pilot
/// host it recorded.
/// </summary>
internal static class PilotHostRestart
{
    /// <summary>The folder of the run directory the AppHost watches; created by the AppHost.</summary>
    public const string ControlDirectory = "control";

    public const string Operation = "restartPilotHost";

    public const int SchemaVersion = 1;

    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(100);

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// Asks the run's AppHost to restart the pilot host and waits at most <paramref name="timeout"/>
    /// for its reply. The request is written to <c>{requestId}.request.tmp</c> and renamed to
    /// <c>.request.json</c>, so the AppHost never reads half of it.
    /// </summary>
    /// <exception cref="InvalidOperationException">The run has no control folder: its AppHost does not watch one.</exception>
    public static async Task<RestartOutcome> RequestAsync(ChecksSettings settings, TimeSpan timeout, CancellationToken cancellationToken)
    {
        var directory = settings.FilePath(ControlDirectory);
        if (!Directory.Exists(directory))
        {
            throw new InvalidOperationException($"The run has no {ControlDirectory} folder.");
        }

        var requestId = Guid.NewGuid();
        var request = Path.Combine(directory, $"{requestId:D}.request.json");
        await File.WriteAllTextAsync(request + ".tmp", JsonSerializer.Serialize(new
        {
            schemaVersion = SchemaVersion,
            runId = settings.RunId,
            requestId,
            operation = Operation,
        }, Json), cancellationToken);
        File.Move(request + ".tmp", request);

        var reply = Path.Combine(directory, $"{requestId:D}.reply.json");
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(timeout);
        try
        {
            while (!File.Exists(reply))
            {
                await Task.Delay(PollInterval, deadline.Token);
            }

            return Judge(await File.ReadAllTextAsync(reply, deadline.Token), settings.RunId, requestId);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return RestartOutcome.Missing;
        }
    }

    /// <summary>A reply's outcome, when it is this run's answer to this request; Foreign otherwise.</summary>
    public static RestartOutcome Judge(string reply, Guid runId, Guid requestId)
    {
        try
        {
            using var document = JsonDocument.Parse(reply);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty("schemaVersion", out var version) || version.ValueKind != JsonValueKind.Number || version.GetInt32() != SchemaVersion
                || !root.TryGetProperty("runId", out var run) || run.ValueKind != JsonValueKind.String || !run.TryGetGuid(out var replyRun) || replyRun != runId
                || !root.TryGetProperty("requestId", out var request) || request.ValueKind != JsonValueKind.String || !request.TryGetGuid(out var replyRequest) || replyRequest != requestId
                || !root.TryGetProperty("outcome", out var outcome) || outcome.ValueKind != JsonValueKind.String)
            {
                return RestartOutcome.Foreign;
            }

            return outcome.GetString() switch
            {
                "Ready" => RestartOutcome.Ready,
                "Failed" => RestartOutcome.Failed,
                _ => RestartOutcome.Foreign,
            };
        }
        catch (Exception exception) when (exception is JsonException or FormatException or InvalidOperationException)
        {
            return RestartOutcome.Foreign;
        }
    }
}
