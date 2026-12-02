using System.Text.Json;

namespace Kmg.Lumini.LeadGen.Pilot.Checks;

/// <summary>What the pilot host's call observer recorded for one test call (spec LG-038, Contracts).</summary>
/// <param name="CallId">The call id the synthetic query carried.</param>
/// <param name="SourceCalls">How many source invocations of the call began.</param>
/// <param name="CancellationAcknowledged">Whether one of them ended by acknowledging cancellation.</param>
/// <param name="Settled">Whether every one that began has ended.</param>
internal sealed record ObservedCall(Guid CallId, int SourceCalls, bool CancellationAcknowledged, bool Settled);

/// <summary>An accepted observer summary, or why it was refused; the refusal is fixed text, never a value.</summary>
/// <param name="PeakWorkingSetBytes">
/// The pilot host's peak working set when the summary was written, a diagnostic only (spec LG-040,
/// R4), or null when the summary carries none.
/// </param>
internal sealed record ObserverAcceptance(IReadOnlyDictionary<Guid, ObservedCall>? Calls, string? Refusal, long? PeakWorkingSetBytes = null)
{
    public bool Accepted => Calls is not null;

    /// <summary>The source invocations of every call in the summary.</summary>
    public long TotalSourceCalls => Calls?.Values.Sum(call => (long)call.SourceCalls) ?? 0;

    public static ObserverAcceptance Refuse(string reason) => new(null, reason);
}

/// <summary>
/// The acceptance of the pilot host's <c>observer.json</c> (spec LG-038, R5 and Contracts): only a
/// summary of this run and phase, with schema version 1, every call id present and unique, every
/// call settled and every call the case needs present is accepted. Anything else is refused, and a
/// case that reads a refused summary fails; the summary never reaches a report, only counts do.
/// </summary>
internal static class ObserverSummary
{
    public const string FileName = "observer.json";

    public const int SchemaVersion = 1;

    /// <summary>Accepts <paramref name="json"/> as the summary of <paramref name="runId"/>'s <paramref name="phase"/>.</summary>
    /// <param name="json">The summary as read, or null when the file is missing.</param>
    /// <param name="runId">The run the summary must name.</param>
    /// <param name="phase">The phase the summary must name.</param>
    /// <param name="required">The call ids the summary must hold.</param>
    public static ObserverAcceptance Accept(string? json, Guid runId, string phase, IReadOnlyCollection<Guid> required)
    {
        if (json is null)
        {
            return ObserverAcceptance.Refuse("The observer summary is missing.");
        }

        JsonElement root;
        try
        {
            root = JsonSerializer.Deserialize<JsonElement>(json);
        }
        catch (JsonException)
        {
            return ObserverAcceptance.Refuse("The observer summary is not JSON.");
        }

        if (root.ValueKind != JsonValueKind.Object
            || !root.TryGetProperty("schemaVersion", out var version)
            || version.ValueKind != JsonValueKind.Number
            || !version.TryGetInt32(out var schemaVersion)
            || schemaVersion != SchemaVersion)
        {
            return ObserverAcceptance.Refuse("The observer summary is not of schema version 1.");
        }

        if (!root.TryGetProperty("runId", out var run)
            || run.ValueKind != JsonValueKind.String
            || !Guid.TryParseExact(run.GetString(), "D", out var recordedRun)
            || recordedRun != runId)
        {
            return ObserverAcceptance.Refuse("The observer summary does not belong to this run.");
        }

        if (!root.TryGetProperty("phase", out var recordedPhase)
            || recordedPhase.ValueKind != JsonValueKind.String
            || !string.Equals(recordedPhase.GetString(), phase, StringComparison.Ordinal))
        {
            return ObserverAcceptance.Refuse("The observer summary does not belong to this phase.");
        }

        if (!root.TryGetProperty("calls", out var entries) || entries.ValueKind != JsonValueKind.Array)
        {
            return ObserverAcceptance.Refuse("The observer summary has no calls.");
        }

        var calls = new Dictionary<Guid, ObservedCall>();
        foreach (var entry in entries.EnumerateArray())
        {
            if (entry.ValueKind != JsonValueKind.Object
                || !entry.TryGetProperty("callId", out var id)
                || id.ValueKind != JsonValueKind.String
                || !Guid.TryParseExact(id.GetString(), "D", out var callId)
                || callId == Guid.Empty)
            {
                return ObserverAcceptance.Refuse("An observed call has no call id.");
            }

            if (!entry.TryGetProperty("sourceCalls", out var count)
                || count.ValueKind != JsonValueKind.Number
                || !count.TryGetInt32(out var sourceCalls)
                || sourceCalls < 1
                || !entry.TryGetProperty("cancellationAcknowledged", out var cancelled)
                || cancelled.ValueKind is not (JsonValueKind.True or JsonValueKind.False)
                || !entry.TryGetProperty("settled", out var settled)
                || settled.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
            {
                return ObserverAcceptance.Refuse("An observed call is incomplete.");
            }

            if (settled.ValueKind != JsonValueKind.True)
            {
                return ObserverAcceptance.Refuse("An observed call is not settled.");
            }

            if (!calls.TryAdd(callId, new ObservedCall(callId, sourceCalls, cancelled.ValueKind == JsonValueKind.True, Settled: true)))
            {
                return ObserverAcceptance.Refuse("A call id is observed twice.");
            }
        }

        var peak = root.TryGetProperty("peakWorkingSetBytes", out var peakValue)
            && peakValue.ValueKind == JsonValueKind.Number
            && peakValue.TryGetInt64(out var bytes)
            && bytes >= 0
                ? bytes
                : (long?)null;

        return required.All(calls.ContainsKey)
            ? new ObserverAcceptance(calls, null, peak)
            : ObserverAcceptance.Refuse("A call the case needs is missing from the observer summary.");
    }

    /// <summary>
    /// Whether <paramref name="json"/>, a summary of <paramref name="runId"/>'s <paramref name="phase"/>,
    /// lists <paramref name="callId"/>: a source invocation of it has begun (spec LG-040, R2). Settled
    /// or not; it is never an acceptance of the summary, which only <see cref="Accept"/> gives.
    /// </summary>
    public static bool Begun(string? json, Guid runId, string phase, Guid callId)
    {
        if (json is null)
        {
            return false;
        }

        JsonElement root;
        try
        {
            root = JsonSerializer.Deserialize<JsonElement>(json);
        }
        catch (JsonException)
        {
            return false;
        }

        return root.ValueKind == JsonValueKind.Object
            && root.TryGetProperty("runId", out var run)
            && run.ValueKind == JsonValueKind.String
            && Guid.TryParseExact(run.GetString(), "D", out var recordedRun)
            && recordedRun == runId
            && root.TryGetProperty("phase", out var recordedPhase)
            && recordedPhase.ValueKind == JsonValueKind.String
            && string.Equals(recordedPhase.GetString(), phase, StringComparison.Ordinal)
            && root.TryGetProperty("calls", out var entries)
            && entries.ValueKind == JsonValueKind.Array
            && entries.EnumerateArray().Any(entry =>
                entry.ValueKind == JsonValueKind.Object
                && entry.TryGetProperty("callId", out var id)
                && id.ValueKind == JsonValueKind.String
                && Guid.TryParseExact(id.GetString(), "D", out var recorded)
                && recorded == callId);
    }
}
