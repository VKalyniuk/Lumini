namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>Why a readout's value changed, as <see cref="ReadoutTween"/> sees it.</summary>
public enum ReadoutChange
{
    /// <summary>
    /// A discrete change: a typed value, a preset, Try this, reset, a toggle, the distribution, a
    /// new seed, a step, restart, run to end, a scrubber release.
    /// </summary>
    Discrete,

    /// <summary>An update during a drag.</summary>
    Drag,

    /// <summary>Progress added by playback.</summary>
    Playback,
}

/// <summary>
/// One numeric readout rolling to a new value (spec Q-006, Readouts; UX-12): on a
/// <see cref="ReadoutChange.Discrete"/> change it rolls from the value shown to the target over
/// <see cref="DurationMs"/> with an ease-out cubic; a drag, playback, reduced motion, and a change
/// between undefined (null or NaN) and a number show the target at once. Time comes in as the
/// frame timestamp in milliseconds. Every intermediate is formatted like the target by the caller;
/// the text alternative and the live region use <see cref="Target"/>, never an intermediate.
/// </summary>
public sealed class ReadoutTween
{
    /// <summary>The roll's length.</summary>
    public const double DurationMs = 200;

    private double? _from;
    private double _startMs;
    private bool _rolling;

    /// <summary>A readout showing <paramref name="initial"/> (null: undefined).</summary>
    public ReadoutTween(double? initial = null) => Target = Normalize(initial);

    /// <summary>The final value; null when undefined.</summary>
    public double? Target { get; private set; }

    /// <summary>Sets the target <paramref name="target"/> at <paramref name="timestampMs"/>.</summary>
    public void Set(double? target, double timestampMs, ReadoutChange change, bool reducedMotion)
    {
        target = Normalize(target);
        var shown = ValueAt(timestampMs);
        Target = target;
        _rolling = change == ReadoutChange.Discrete
            && !reducedMotion
            && shown is { } from
            && target is { } to
            && from != to;
        if (_rolling)
        {
            _from = shown;
            _startMs = timestampMs;
        }
    }

    /// <summary>The value to show at <paramref name="timestampMs"/>; null when undefined.</summary>
    public double? ValueAt(double timestampMs)
    {
        if (!IsRolling(timestampMs) || _from is not { } from || Target is not { } to)
        {
            return Target;
        }

        var t = Math.Clamp((timestampMs - _startMs) / DurationMs, 0, 1);
        var eased = 1 - Math.Pow(1 - t, 3);
        return from + ((to - from) * eased);
    }

    /// <summary>Whether a roll is still under way at <paramref name="timestampMs"/>, so the caller asks for another frame.</summary>
    public bool IsRolling(double timestampMs) => _rolling && timestampMs - _startMs < DurationMs;

    private static double? Normalize(double? value) => value is { } v && double.IsNaN(v) ? null : value;
}
