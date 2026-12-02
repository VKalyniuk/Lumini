namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>A change of the lab's state, as <see cref="UrlSyncPolicy"/> sees it.</summary>
public enum UrlChange
{
    /// <summary>
    /// A settled change: a typed value, a preset, Try this, reset, a toggle, the distribution, a
    /// seed, a step, restart, run to end, a scrubber release.
    /// </summary>
    Settled,

    /// <summary>One update during a drag.</summary>
    Dragging,

    /// <summary>The end of a drag.</summary>
    DragEnded,

    /// <summary>Progress added by playback.</summary>
    PlaybackProgress,

    /// <summary>Playback paused.</summary>
    Paused,

    /// <summary>Playback completed.</summary>
    Completed,
}

/// <summary>
/// When the address bar is written (spec Q-006, Link; ENG-40, DEC-29), by timestamp: once a
/// change has settled. A settled change, a drag end, a pause and a completion are due at once;
/// a drag is due <see cref="DebounceMs"/> after its last update (a true debounce: each update
/// moves the time on); progress added by playback is never due on its own, so while playing
/// the bar is written only on pause, completion or a settled parameter change. Timestamps in
/// (the frame timestamp in milliseconds), decisions out: <see cref="Report"/> each change,
/// and write when <see cref="ShouldWrite"/> says so - once per due change.
/// </summary>
public sealed class UrlSyncPolicy
{
    /// <summary>How long a drag must rest before the address bar follows it.</summary>
    public const double DebounceMs = 300;

    private double? _dueAtMs;

    /// <summary>Whether a write is waiting.</summary>
    public bool IsPending => _dueAtMs is not null;

    /// <summary>Records <paramref name="change"/> at <paramref name="timestampMs"/>.</summary>
    public void Report(UrlChange change, double timestampMs)
    {
        switch (change)
        {
            case UrlChange.Dragging:
                _dueAtMs = timestampMs + DebounceMs;
                break;
            case UrlChange.PlaybackProgress:
                break;
            case UrlChange.Settled:
            case UrlChange.DragEnded:
            case UrlChange.Paused:
            case UrlChange.Completed:
                _dueAtMs = timestampMs;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(change), change, null);
        }
    }

    /// <summary>
    /// Whether to write the address bar at <paramref name="timestampMs"/>: true once when a
    /// reported change is due, then false until the next one.
    /// </summary>
    public bool ShouldWrite(double timestampMs)
    {
        if (_dueAtMs is not { } due || timestampMs < due)
        {
            return false;
        }

        _dueAtMs = null;
        return true;
    }
}
