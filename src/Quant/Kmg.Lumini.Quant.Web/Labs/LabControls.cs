using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// The moves of a lab's controls (spec Q-006, Parameters and controls; spec Q-011, Lab-generic
/// types): over a <see cref="ControlSpec"/> and the parameter's range
/// (<paramref name="min"/>..<paramref name="max"/> where a move needs it), a key
/// (<see cref="NextValue"/>), a drag (<see cref="DragValue"/>), a segmented control
/// (<see cref="NextChoice"/>), the slider positions and a constraint stop
/// (<see cref="UniformStop"/>). A lab's own controls class holds its table of specs and forwards
/// here.
/// </summary>
public static class LabControls
{
    // Tolerance for "is this value on the grid": a quotient within it of a whole number is one.
    private const double GridTolerance = 1e-9;

    /// <summary>How many positions a slider has: rungs, or grid values from <paramref name="min"/> to <paramref name="max"/>.</summary>
    public static int SliderPositions(ControlSpec spec, double min, double max)
    {
        ArgumentNullException.ThrowIfNull(spec);
        if (spec.Ladder is { } ladder)
        {
            return ladder.Count;
        }

        return (int)Math.Round((max - min) / spec.Step) + 1;
    }

    /// <summary>
    /// The value at slider position <paramref name="index"/>: the rung for a ladder, else
    /// <c>min + index * step</c> rounded to the spec's decimals, so 0.1 * 3 is 0.3, never
    /// 0.30000000000000004. The index is clamped to the slider.
    /// </summary>
    public static double SliderValue(ControlSpec spec, double min, double max, int index)
    {
        ArgumentNullException.ThrowIfNull(spec);
        index = Math.Clamp(index, 0, SliderPositions(spec, min, max) - 1);
        if (spec.Ladder is { } ladder)
        {
            return ladder[index];
        }

        return Math.Clamp(Math.Round(min + (index * spec.Step), spec.Decimals), min, max);
    }

    /// <summary>
    /// The slider position that shows <paramref name="value"/>: for a ladder the index of the
    /// largest rung not above it (an off-grid value carries its true value in
    /// <c>aria-valuetext</c>); otherwise the value itself is the position, so this is the
    /// nearest grid index.
    /// </summary>
    public static int PositionOf(ControlSpec spec, double min, double max, double value)
    {
        ArgumentNullException.ThrowIfNull(spec);
        if (spec.Ladder is { } ladder)
        {
            var index = 0;
            for (var i = 0; i < ladder.Count; i++)
            {
                if (ladder[i] <= value + GridTolerance)
                {
                    index = i;
                }
            }

            return index;
        }

        return Math.Clamp((int)Math.Round((value - min) / spec.Step), 0, SliderPositions(spec, min, max) - 1);
    }

    /// <summary>
    /// The value a slider key moves <paramref name="value"/> to, or null for a key the slider does
    /// not handle (Tab and every other key pass through). Keys are <c>KeyboardEvent.key</c> names:
    /// ArrowUp and ArrowRight move up, ArrowDown and ArrowLeft down, by one step; PageUp and
    /// PageDown by one page step; Home and End go to <paramref name="min"/> and
    /// <paramref name="max"/>. From an off-grid value a move goes to the next grid value in its
    /// direction and counts as the first step of it. The result is clamped to the range and
    /// rounded to the spec's decimals. A constraint stop is not applied here: see
    /// <see cref="UniformStop"/>.
    /// </summary>
    public static double? NextValue(ControlSpec spec, double min, double max, double value, string key)
    {
        ArgumentNullException.ThrowIfNull(spec);
        ArgumentNullException.ThrowIfNull(key);
        var (direction, page) = key switch
        {
            "ArrowUp" or "ArrowRight" => (1, false),
            "ArrowDown" or "ArrowLeft" => (-1, false),
            "PageUp" => (1, true),
            "PageDown" => (-1, true),
            "Home" or "End" => (0, false),
            _ => (int.MinValue, false),
        };

        if (direction == int.MinValue)
        {
            return null;
        }

        if (key == "Home")
        {
            return min;
        }

        if (key == "End")
        {
            return max;
        }

        var delta = page ? spec.PageStep : spec.Step;
        if (spec.Ladder is { } ladder)
        {
            return LadderMove(ladder, value, direction, (int)Math.Round(delta));
        }

        // The grid value reached by moving delta and snapping back towards the start: on the grid
        // that is value + delta, off the grid the first grid value past value, then whole steps.
        var quotient = (value + (direction * delta)) / spec.Step;
        var snapped = direction > 0
            ? Math.Floor(quotient + GridTolerance)
            : Math.Ceiling(quotient - GridTolerance);
        return Math.Clamp(Math.Round(snapped * spec.Step, spec.Decimals), min, max);
    }

    /// <summary>
    /// The slider key <paramref name="key"/> split into its <c>KeyboardEvent.key</c> name and
    /// whether it carries the <c>Repeat+</c> prefix (<c>KeyboardEvent.repeat</c>, a held key; spec
    /// Q-009, rule 23), parsed as <see cref="ShortcutPolicy"/> does: <c>Repeat+ArrowUp</c> is
    /// (<c>ArrowUp</c>, true), <c>ArrowUp</c> is (<c>ArrowUp</c>, false).
    /// </summary>
    public static (string Key, bool Repeat) SplitRepeat(string key)
    {
        ArgumentNullException.ThrowIfNull(key);
        const string prefix = "Repeat+";
        return key.StartsWith(prefix, StringComparison.Ordinal)
            ? (key[prefix.Length..], true)
            : (key, false);
    }

    /// <summary>
    /// Whether a slider key on a parameter of <paramref name="kind"/> takes the drag path (spec
    /// Q-009, rule 23): only a repeat (<paramref name="repeat"/>, a held key) on a range slider
    /// does. On a segmented control (a <see cref="ParameterKind.Choice"/>) the repeat flag is
    /// ignored and every press is discrete.
    /// </summary>
    public static bool KeyTakesDragPath(ParameterKind kind, bool repeat) =>
        repeat && kind != ParameterKind.Choice;

    /// <summary>
    /// The option an arrow key moves a segmented control (a radio group of
    /// <paramref name="count"/> options, <paramref name="current"/> checked) to, or null for a key
    /// the group does not handle: ArrowRight and ArrowDown go to the next option, ArrowLeft and
    /// ArrowUp to the previous one, wrapping at the ends as a radio group does. Every other key -
    /// Home and End included, which stay playback shortcuts on a radio (DEC-31) - passes through.
    /// </summary>
    public static int? NextChoice(int current, int count, string key)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);
        var direction = key switch
        {
            "ArrowRight" or "ArrowDown" => 1,
            "ArrowLeft" or "ArrowUp" => -1,
            _ => 0,
        };

        if (direction == 0)
        {
            return null;
        }

        var start = Math.Clamp(current, 0, count - 1);
        return (start + direction + count) % count;
    }

    /// <summary>
    /// The value a drag to slider <paramref name="position"/> gives: snapped to the step (for a
    /// ladder, <paramref name="position"/> is the rung index and snaps to the nearest rung),
    /// clamped to the range and rounded to the spec's decimals.
    /// </summary>
    public static double DragValue(ControlSpec spec, double min, double max, double position)
    {
        ArgumentNullException.ThrowIfNull(spec);
        if (spec.Ladder is { } ladder)
        {
            var index = (int)Math.Clamp(Math.Round(position, MidpointRounding.AwayFromZero), 0, ladder.Count - 1);
            return ladder[index];
        }

        var snapped = Math.Round(position / spec.Step, MidpointRounding.AwayFromZero) * spec.Step;
        return Math.Clamp(Math.Round(snapped, spec.Decimals), min, max);
    }

    /// <summary>
    /// The constraint stop (UX-15, DEC-29) for a key or drag on one end of
    /// <paramref name="constraint"/> (its lower end when <paramref name="isLower"/>), moving from
    /// <paramref name="current"/> towards <paramref name="proposed"/> while the other end holds
    /// <paramref name="other"/>. When <paramref name="proposed"/> keeps the constraint's gap it is
    /// returned unchanged. Otherwise the move stops at the closest grid value of
    /// <paramref name="spec"/> that keeps the gap, between <paramref name="current"/> and
    /// <paramref name="proposed"/>; when there is none it stays at <paramref name="current"/>.
    /// Either way <see cref="ControlStop.AtLimit"/> is true.
    /// </summary>
    public static ControlStop UniformStop(
        ControlSpec spec, Constraint constraint, bool isLower, double current, double proposed, double other)
    {
        ArgumentNullException.ThrowIfNull(spec);
        ArgumentNullException.ThrowIfNull(constraint);
        bool Holds(double v) => isLower ? constraint.Holds(v, other) : constraint.Holds(other, v);
        if (Holds(proposed))
        {
            return new ControlStop(proposed, false);
        }

        double limit;
        if (isLower)
        {
            // The largest grid value a with other - a >= gap.
            var bound = (other - constraint.MinGap + Constraint.Tolerance) / spec.Step;
            limit = Math.Round(Math.Floor(bound + GridTolerance) * spec.Step, spec.Decimals);
        }
        else
        {
            // The smallest grid value b with b - other >= gap.
            var bound = (other + constraint.MinGap - Constraint.Tolerance) / spec.Step;
            limit = Math.Round(Math.Ceiling(bound - GridTolerance) * spec.Step, spec.Decimals);
        }

        var low = Math.Min(current, proposed);
        var high = Math.Max(current, proposed);
        var between = limit > low && limit < high;
        return new ControlStop(between && Holds(limit) ? limit : current, true);
    }

    /// <summary>
    /// The product stop (UX-15; spec Q-014) for a key or drag on a parameter whose allowed maximum
    /// <paramref name="effectiveMax"/> depends on other parameters (a product cap), moving from
    /// <paramref name="current"/> towards <paramref name="proposed"/>. When
    /// <paramref name="proposed"/> is at or below <paramref name="effectiveMax"/> it is returned
    /// unchanged. Otherwise the move stops at the largest rung (or, without a ladder, grid value)
    /// of <paramref name="spec"/> at or below <paramref name="effectiveMax"/> that lies strictly
    /// between <paramref name="current"/> and <paramref name="proposed"/>; when there is none it
    /// stays at <paramref name="current"/>. Either way <see cref="ControlStop.AtLimit"/> is true.
    /// Home and End go through it too, since <see cref="NextValue"/> returns the static maximum.
    /// </summary>
    public static ControlStop ProductStop(ControlSpec spec, double current, double proposed, double effectiveMax)
    {
        ArgumentNullException.ThrowIfNull(spec);
        if (proposed <= effectiveMax + GridTolerance)
        {
            return new ControlStop(proposed, false);
        }

        // The largest grid value at or below effectiveMax; any grid value between current and
        // proposed that keeps the cap is at most this one, so it is the stop when it lies between.
        double? limit = null;
        if (spec.Ladder is { } ladder)
        {
            foreach (var rung in ladder)
            {
                if (rung <= effectiveMax + GridTolerance && (limit is null || rung > limit))
                {
                    limit = rung;
                }
            }
        }
        else
        {
            var bound = effectiveMax / spec.Step;
            limit = Math.Round(Math.Floor(bound + GridTolerance) * spec.Step, spec.Decimals);
        }

        var low = Math.Min(current, proposed);
        var high = Math.Max(current, proposed);
        var between = limit is { } l && l > low + GridTolerance && l < high - GridTolerance;
        return new ControlStop(between ? limit!.Value : current, true);
    }

    /// <summary>
    /// The rung a ladder move of <paramref name="rungs"/> rungs in <paramref name="direction"/>
    /// reaches from <paramref name="value"/>: the first rung strictly past the value is the first
    /// rung of the move, clamped to the ladder's ends.
    /// </summary>
    public static double LadderMove(IReadOnlyList<double> ladder, double value, int direction, int rungs)
    {
        ArgumentNullException.ThrowIfNull(ladder);
        int index;
        if (direction > 0)
        {
            index = ladder.Count - 1;
            for (var i = 0; i < ladder.Count; i++)
            {
                if (ladder[i] > value + GridTolerance)
                {
                    index = Math.Min(i + rungs - 1, ladder.Count - 1);
                    return ladder[index];
                }
            }
        }
        else
        {
            index = 0;
            for (var i = ladder.Count - 1; i >= 0; i--)
            {
                if (ladder[i] < value - GridTolerance)
                {
                    index = Math.Max(i - rungs + 1, 0);
                    return ladder[index];
                }
            }
        }

        return ladder[index];
    }
}
