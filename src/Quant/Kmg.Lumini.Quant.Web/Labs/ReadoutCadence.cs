namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// What <see cref="ReadoutCadence"/> needs to know about one frame: its timestamp in milliseconds
/// (the <c>requestAnimationFrame</c> timestamp), whether the stage drew in it, whether the shown
/// snapshot is provisional (a prefix of the target, spec Q-009 rule 9), whether a continuous move
/// is under way (a Model or bins drag, or a held <c>Repeat+</c> key), whether playback is playing,
/// and whether the visitor prefers reduced motion.
/// </summary>
public readonly record struct ReadoutFrame(
    double TimestampMs,
    bool Drew,
    bool Provisional,
    bool ContinuousMove,
    bool Playing,
    bool ReducedMotion);

/// <summary>
/// What to do with the readouts in one frame: <see cref="Refresh"/> renders the readouts (the full
/// card and the phone strip) and the playback bar's text from the session's shown snapshot;
/// <see cref="Announce"/> reports their values to the live region. Announce is only ever true with
/// Refresh.
/// </summary>
public readonly record struct ReadoutDecision(bool Refresh, bool Announce);

/// <summary>
/// When the readouts and the playback bar's text refresh, and when they are announced (spec Q-009,
/// rule 15; Q-006 playback; DEC-30, DEC-44, DEC-45). Timestamps in, decisions out, no clock: call
/// <see cref="Decide"/> once per frame.
/// <list type="bullet">
/// <item>A frame the stage drew leaves the readouts stale; nothing refreshes without a reason.</item>
/// <item>During a continuous move they refresh at most every <see cref="Playback.ReadoutIntervalMs"/>,
/// in every motion mode, and are not announced (the live region gets final values only).</item>
/// <item>On release (the first frame no longer in a continuous move) they wait for the first
/// complete frame - until then the provisional readouts stay and nothing is announced - and then
/// refresh and announce at once, not delayed by any cadence.</item>
/// <item>Otherwise, while playing they refresh at most every <see cref="Playback.ReadoutIntervalMs"/>;
/// under reduced motion while playing they follow the stage's own throttled redraws
/// (<see cref="Playback.ReducedMotionIntervalMs"/>); when not playing, at once. A provisional
/// frame outside a continuous move never refreshes them.</item>
/// </list>
/// </summary>
public sealed class ReadoutCadence
{
    private double? _lastRefreshMs;
    private bool _stale;
    private bool _wasMoving;
    private bool _released;

    /// <summary>Whether a refresh is still owed: the readouts are stale, or a release waits for its complete frame.</summary>
    public bool IsPending => _stale || _released;

    /// <summary>
    /// Marks the readouts stale without a draw, so the next eligible frame refreshes them (for one,
    /// a change that must show even though the stage did not draw).
    /// </summary>
    public void Invalidate() => _stale = true;

    /// <summary>Decides what to do with the readouts in <paramref name="frame"/>.</summary>
    public ReadoutDecision Decide(ReadoutFrame frame)
    {
        if (frame.Drew)
        {
            _stale = true;
        }

        if (frame.ContinuousMove)
        {
            _wasMoving = true;
            _released = false;
            return _stale && Playback.IsDue(_lastRefreshMs, frame.TimestampMs, Playback.ReadoutIntervalMs)
                ? Refreshed(frame.TimestampMs, announce: false)
                : default;
        }

        if (_wasMoving)
        {
            // The move ended: its last values are shown once more and announced, even when the
            // move's last refresh already showed them.
            _wasMoving = false;
            _released = true;
        }

        if (frame.Provisional)
        {
            return default;
        }

        if (_released)
        {
            _released = false;
            return Refreshed(frame.TimestampMs, announce: true);
        }

        if (!_stale)
        {
            return default;
        }

        var due = !frame.Playing
            || frame.ReducedMotion
            || Playback.IsDue(_lastRefreshMs, frame.TimestampMs, Playback.ReadoutIntervalMs);
        return due ? Refreshed(frame.TimestampMs, announce: true) : default;
    }

    private ReadoutDecision Refreshed(double timestampMs, bool announce)
    {
        _stale = false;
        _lastRefreshMs = timestampMs;
        return new ReadoutDecision(Refresh: true, Announce: announce);
    }
}
