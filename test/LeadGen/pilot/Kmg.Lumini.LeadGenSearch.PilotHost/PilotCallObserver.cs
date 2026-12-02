using System.Diagnostics;
using System.Text.Json;

namespace Kmg.Lumini.LeadGenSearch.PilotHost;

/// <summary>
/// Counts the scripted source's calls per test call, for the check runner of a phase run (spec
/// LG-038, R5 and Contracts). Private to this host: the runner reads its summary from the run's own
/// directory, never from an HTTP endpoint, and no production DTO or header carries a call id.
/// </summary>
/// <remarks>
/// <para>
/// A test call is one request whose synthetic query carries a call id; the scripted source
/// reports every source invocation of it through <see cref="ObserveAsync{T}"/>. Per call it records
/// how many source invocations began, whether one of them ended by acknowledging cancellation, and
/// whether every one that began has ended (settled).
/// </para>
/// <para>
/// The summary <c>{schemaVersion, runId, phase, peakWorkingSetBytes, calls:[{callId, sourceCalls,
/// cancellationAcknowledged, settled}]}</c> is rewritten after every change, through a temporary
/// file, so a reader sees a whole one, and it is complete before the source call's request goes on.
/// It holds no query, location or business. Without a phase run nothing is written.
/// </para>
/// </remarks>
internal sealed class PilotCallObserver(PilotPhaseRun? phaseRun)
{
    public const string FileName = "observer.json";

    public const int SchemaVersion = 1;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    private readonly Lock gate = new();

    // In order of first observation, so the summary lists calls as they began.
    private readonly List<CallState> calls = [];

    /// <summary>Writes the summary with no calls yet, so a missing file always means a run that never observed.</summary>
    public void Publish()
    {
        lock (gate)
        {
            Write();
        }
    }

    /// <summary>Runs one source invocation of <paramref name="callId"/> and records it.</summary>
    public async Task<T> ObserveAsync<T>(Guid callId, Func<Task<T>> invocation, CancellationToken cancellationToken)
    {
        CallState call;
        lock (gate)
        {
            call = calls.Find(known => known.CallId == callId) ?? Add(callId);
            call.SourceCalls++;
            call.InFlight++;
            Write();
        }

        var cancelled = false;
        try
        {
            return await invocation();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            cancelled = true;
            throw;
        }
        finally
        {
            lock (gate)
            {
                call.InFlight--;
                call.CancellationAcknowledged |= cancelled;
                Write();
            }
        }
    }

    private CallState Add(Guid callId)
    {
        var call = new CallState(callId);
        calls.Add(call);
        return call;
    }

    private void Write()
    {
        if (phaseRun is null)
        {
            return;
        }

        // The service process's peak working set so far, a diagnostic the budgets suite reports
        // (spec LG-040, R4); a reader that does not need it ignores it.
        long peakWorkingSet;
        using (var process = Process.GetCurrentProcess())
        {
            peakWorkingSet = process.PeakWorkingSet64;
        }

        var summary = new
        {
            schemaVersion = SchemaVersion,
            runId = phaseRun.RunId.ToString("D"),
            phase = phaseRun.Phase.Name,
            peakWorkingSetBytes = peakWorkingSet,
            calls = calls.Select(call => new
            {
                callId = call.CallId.ToString("D"),
                sourceCalls = call.SourceCalls,
                cancellationAcknowledged = call.CancellationAcknowledged,
                settled = call.InFlight == 0,
            }),
        };

        var temporary = phaseRun.ObserverFile + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(summary, Json));
        File.Move(temporary, phaseRun.ObserverFile, overwrite: true);
    }

    private sealed class CallState(Guid callId)
    {
        public Guid CallId { get; } = callId;

        public int SourceCalls { get; set; }

        public int InFlight { get; set; }

        public bool CancellationAcknowledged { get; set; }
    }
}
