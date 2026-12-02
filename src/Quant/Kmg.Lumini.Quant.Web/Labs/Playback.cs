namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>The state of a lab's playback (ENG-04, UX-20..24).</summary>
public enum PlaybackState
{
    /// <summary>At progress 0, not started.</summary>
    Ready,

    /// <summary>Advancing with every frame.</summary>
    Playing,

    /// <summary>Stopped short of the end.</summary>
    Paused,

    /// <summary>At the end: progress equals the sample size.</summary>
    Completed,

    /// <summary>A computation failed; progress and the last valid view are kept.</summary>
    Failed,
}

/// <summary>
/// A lab's playback (spec Q-006, Playback; ENG-04, UX-20..24, DEC-27): the state, the speed, and
/// the progress between 0 and <see cref="Max"/> (the sample size). Time comes in as the frame
/// timestamp in milliseconds (the <c>requestAnimationFrame</c> timestamp from <c>Frame</c>); there
/// is no clock. <see cref="Advance"/> carries fractional units across frames, so 1x at 250 units
/// per second adds exactly 250 a second at any frame rate, and caps the time between two frames
/// at <see cref="MaxFrameMs"/> (one frame's worth at the slowest frame rate the page budgets for),
/// so a background tab or a stall does not jump ahead on its return. A manual move - step, seek,
/// restart, run to end - also leaves <see cref="PlaybackState.Failed"/>; Play does not.
/// </summary>
public sealed class Playback
{
    /// <summary>The longest time between two frames <see cref="Advance"/> counts: 50 ms (20 frames per second).</summary>
    public const double MaxFrameMs = 50;

    /// <summary>During playback the readouts and the playback bar text update at most every 100 ms (10 per second).</summary>
    public const double ReadoutIntervalMs = 100;

    /// <summary>Under reduced motion the stage, strip, scrubber and readouts redraw at most every 500 ms during playback (DEC-30).</summary>
    public const double ReducedMotionIntervalMs = 500;

    // Rounding slack, so a carry of 0.9999999999 after many frames counts as a whole unit.
    private const double CarryTolerance = 1e-9;

    private double? _lastTimestampMs;
    private double _carry;
    private double _speed = 1;

    /// <summary>A playback at progress 0, <see cref="PlaybackState.Ready"/>, at 1x, with <paramref name="max"/> units.</summary>
    public Playback(int max)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(max);
        Max = max;
    }

    /// <summary>The nine speeds, 0.25x to 64x (DEC-27).</summary>
    public static IReadOnlyList<double> Speeds { get; } = [0.25, 0.5, 1, 2, 4, 8, 16, 32, 64];

    /// <summary>The state.</summary>
    public PlaybackState State { get; private set; } = PlaybackState.Ready;

    /// <summary>The progress: units drawn so far, 0 to <see cref="Max"/>.</summary>
    public int Progress { get; private set; }

    /// <summary>The last unit count: the sample size.</summary>
    public int Max { get; private set; }

    /// <summary>The reason code of the last <see cref="Fail"/>, while <see cref="PlaybackState.Failed"/>.</summary>
    public string? FailureReason { get; private set; }

    /// <summary>The speed, one of <see cref="Speeds"/>; another value throws. A change keeps the carried fraction.</summary>
    public double Speed
    {
        get => _speed;
        set
        {
            if (!Speeds.Contains(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "The speed must be one of the nine stops.");
            }

            _speed = value;
        }
    }

    /// <summary>
    /// Whether a throttled redraw is due at <paramref name="nowMs"/>: never drawn yet, or at least
    /// <paramref name="intervalMs"/> since <paramref name="lastMs"/> (see <see cref="ReadoutIntervalMs"/>
    /// and <see cref="ReducedMotionIntervalMs"/>).
    /// </summary>
    public static bool IsDue(double? lastMs, double nowMs, double intervalMs) =>
        lastMs is not { } last || nowMs - last >= intervalMs;

    /// <summary>
    /// Advances a playing playback to frame <paramref name="timestampMs"/> at
    /// <paramref name="unitsPerSecond"/> (at 1x) times <see cref="Speed"/>, up to
    /// <paramref name="max"/>, and returns the units added. The first frame after Play only
    /// records its timestamp. At <paramref name="max"/> the state is
    /// <see cref="PlaybackState.Completed"/>. In any other state nothing moves and 0 is returned.
    /// A <paramref name="max"/> different from <see cref="Max"/> is applied first, as
    /// <see cref="ClampTo"/>.
    /// </summary>
    public int Advance(double timestampMs, double unitsPerSecond, int max)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(unitsPerSecond);
        if (max != Max)
        {
            ClampTo(max);
        }

        if (State != PlaybackState.Playing)
        {
            _lastTimestampMs = null;
            return 0;
        }

        if (_lastTimestampMs is not { } last)
        {
            _lastTimestampMs = timestampMs;
            return 0;
        }

        _lastTimestampMs = timestampMs;
        var elapsed = Math.Clamp(timestampMs - last, 0, MaxFrameMs);
        _carry += elapsed * unitsPerSecond * _speed / 1000;
        var units = (int)Math.Floor(_carry + CarryTolerance);
        _carry = Math.Max(0, _carry - units);

        units = Math.Min(units, Max - Progress);
        Progress += units;
        if (Progress >= Max)
        {
            Complete();
        }

        return units;
    }

    /// <summary>Starts playing from <see cref="PlaybackState.Ready"/> or <see cref="PlaybackState.Paused"/>; true when it did.</summary>
    public bool Play()
    {
        if (State is not (PlaybackState.Ready or PlaybackState.Paused) || Progress >= Max)
        {
            return false;
        }

        State = PlaybackState.Playing;
        ResetTiming();
        return true;
    }

    /// <summary>Pauses a playing playback at once (UX-24); true when it did.</summary>
    public bool Pause()
    {
        if (State != PlaybackState.Playing)
        {
            return false;
        }

        State = PlaybackState.Paused;
        ResetTiming();
        return true;
    }

    /// <summary>Adds one unit and pauses (or completes at the end); false at the end.</summary>
    public bool Step()
    {
        if (Progress >= Max)
        {
            return false;
        }

        Progress++;
        SettleAfterMove(playing: false);
        return true;
    }

    /// <summary>Back to progress 0 and <see cref="PlaybackState.Ready"/>; the speed is kept.</summary>
    public void Restart()
    {
        Progress = 0;
        State = PlaybackState.Ready;
        FailureReason = null;
        ResetTiming();
    }

    /// <summary>Jumps to <see cref="Max"/>, <see cref="PlaybackState.Completed"/>.</summary>
    public void RunToEnd()
    {
        Progress = Max;
        Complete();
    }

    /// <summary>
    /// Sets the progress to <paramref name="progress"/>, clamped to 0..<see cref="Max"/> (the
    /// scrubber, ENG-03). A playing playback keeps playing from there; otherwise the state
    /// follows the progress: <see cref="PlaybackState.Completed"/> at the end,
    /// <see cref="PlaybackState.Ready"/> at 0, <see cref="PlaybackState.Paused"/> between.
    /// </summary>
    public void Seek(int progress)
    {
        Progress = Math.Clamp(progress, 0, Max);
        SettleAfterMove(playing: State == PlaybackState.Playing);
    }

    /// <summary>
    /// Applies a new sample size (ENG-13): the progress is clamped to <paramref name="max"/>;
    /// at the end the state is <see cref="PlaybackState.Completed"/>, and a completed playback
    /// that is no longer at the end is <see cref="PlaybackState.Paused"/>. A failed one stays failed.
    /// </summary>
    public void ClampTo(int max)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(max);
        Max = max;
        Progress = Math.Min(Progress, max);
        if (State == PlaybackState.Failed)
        {
            return;
        }

        if (Progress >= Max)
        {
            Complete();
        }
        else if (State == PlaybackState.Completed)
        {
            State = PlaybackState.Paused;
        }
    }

    /// <summary>
    /// Pins a state without progress at its end (spec Q-032, rule 5): <see cref="Max"/> and
    /// <see cref="Progress"/> are <paramref name="max"/>, the state is
    /// <see cref="PlaybackState.Completed"/>, the failure reason is cleared and the timing reset.
    /// A move by the session, like <see cref="Seek"/>, so it also leaves
    /// <see cref="PlaybackState.Failed"/>.
    /// </summary>
    public void Pin(int max)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(max);
        Max = max;
        Progress = max;
        Complete();
    }

    /// <summary>A computation failed (ENG-04): <see cref="PlaybackState.Failed"/>, the progress kept.</summary>
    public void Fail(string reasonCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reasonCode);
        State = PlaybackState.Failed;
        FailureReason = reasonCode;
        ResetTiming();
    }

    private void SettleAfterMove(bool playing)
    {
        FailureReason = null;
        ResetTiming();
        if (Progress >= Max)
        {
            Complete();
        }
        else if (playing)
        {
            State = PlaybackState.Playing;
        }
        else
        {
            State = Progress == 0 ? PlaybackState.Ready : PlaybackState.Paused;
        }
    }

    private void Complete()
    {
        State = PlaybackState.Completed;
        FailureReason = null;
        ResetTiming();
    }

    private void ResetTiming()
    {
        _lastTimestampMs = null;
        _carry = 0;
    }
}
