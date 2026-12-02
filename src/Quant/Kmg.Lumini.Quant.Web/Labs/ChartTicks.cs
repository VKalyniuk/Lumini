using System.Globalization;
using Kmg.Lumini.Quant.Web.Formatting;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// The tick values of a chart axis (spec Q-006, the SVG prerender): "nice" values - a step of 1, 2
/// or 5 times a power of ten - inside a range, about <c>target</c> of them. Plain C#, so the server
/// prerender and the browser place the same ticks.
/// </summary>
public static class ChartTicks
{
    // A value within this many steps past an end still counts as inside it.
    private const double EndTolerance = 1e-9;

    // An end with a tick within this share of the axis length needs no added label (DS-20).
    private const double EndNearShare = 0.05;

    // The significant digits of an added end label on a real axis (DEC-202).
    private const int EndLabelDigits = 3;

    // Below this magnitude an added end label is in E notation (DEC-57).
    private const double ExponentialBelow = 1e-4;

    // The headroom above a fitted top's content (spec Q-045, A3): LAB01's, as every lab's.
    private const double Headroom = Lab01ChartModel.Headroom;

    // A fitted top's tick target, and the share of the next tick its content must span (DEC-399).
    private const int FittedTarget = 5;
    private const double FittedShare = 0.8;

    /// <summary>
    /// The multiples of a nice step inside <c>[min, max]</c>, ascending, each rounded to the step's
    /// decimals so 0.1 * 3 is 0.3. The step is at least <paramref name="minStep"/> (1 for a
    /// discrete axis, whose values are whole). An empty or non-finite range has no ticks.
    /// </summary>
    public static IReadOnlyList<double> For(double min, double max, int target = 6, double minStep = 0)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(target, 1);
        if (!double.IsFinite(min) || !double.IsFinite(max) || max <= min)
        {
            return [];
        }

        var step = NiceStepFor(min, max, target, minStep);
        var decimals = Math.Max(0, (int)-Math.Floor(Math.Log10(step) + EndTolerance));
        var first = (long)Math.Ceiling((min / step) - EndTolerance);
        var last = (long)Math.Floor((max / step) + EndTolerance);
        var ticks = new List<double>((int)Math.Max(0, last - first + 1));
        for (var i = first; i <= last; i++)
        {
            var value = Math.Round(i * step, decimals);
            ticks.Add(value == 0 ? 0 : value);
        }

        return ticks;
    }

    /// <summary>
    /// The step <see cref="For"/> uses for the same arguments (spec Q-027): a nice step of about
    /// <c>(max - min) / target</c>, at least <paramref name="minStep"/>. NaN for an empty or
    /// non-finite range. No stage-module mirror: the ranges reach the canvas in the geometry header.
    /// </summary>
    public static double NiceStepFor(double min, double max, int target = 6, double minStep = 0)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(target, 1);
        if (!double.IsFinite(min) || !double.IsFinite(max) || max <= min)
        {
            return double.NaN;
        }

        var step = NiceStep((max - min) / target);
        if (minStep > 0 && step < minStep)
        {
            step = NiceStep(minStep);
        }

        return step;
    }

    /// <summary>
    /// A y axis top fitted to its content (spec Q-045, A3, DEC-399): <c>top</c> =
    /// <see cref="Lab01ChartModel.Headroom"/> times <paramref name="contentMax"/>; with
    /// <c>step</c> the nice step of <c>[0, top]</c> at a target of 5 (at least 1 on a count axis,
    /// <paramref name="count"/>), the next multiple of <c>step</c> at or above <c>top</c> when the
    /// content spans at least 80 % of it, else <c>top</c> rounded up to a multiple of
    /// <c>step / 10</c> (of 1 on a count axis), rounded to that unit's decimals as
    /// <see cref="For"/> rounds a tick. Never below <c>top</c>; 1 when the content is 0 or less.
    /// No stage-module mirror: every kind reads its y maximum from the geometry header.
    /// </summary>
    public static double FittedMax(double contentMax, bool count = false)
    {
        if (!(contentMax > 0))
        {
            return 1;
        }

        var top = Headroom * contentMax;
        var step = NiceStepFor(0, top, FittedTarget, count ? 1 : 0);
        if (!double.IsFinite(step))
        {
            return top;
        }

        var next = RoundUp(top, step);
        if (contentMax >= FittedShare * next * (1 - EndTolerance))
        {
            return next;
        }

        return RoundUp(top, count ? 1 : step / 10);
    }

    /// <summary>
    /// A fitted top held during a run (spec Q-045, A3b, DEC-399): <paramref name="held"/> while it is
    /// finite and positive and <paramref name="contentMax"/> stays within
    /// <c>[0.8 held, held / Headroom]</c>, else <see cref="FittedMax"/> of the content afresh. A
    /// NaN <paramref name="held"/> is no held top.
    /// </summary>
    public static double HeldMax(double held, double contentMax, bool count = false)
    {
        if (double.IsFinite(held) && held > 0
            && contentMax >= FittedShare * held * (1 - EndTolerance)
            && contentMax <= held / Headroom * (1 + EndTolerance))
        {
            return held;
        }

        return FittedMax(contentMax, count);
    }

    /// <summary>
    /// <paramref name="ticks"/> with both axis ends labelled (spec Q-027, DS-20): the exact
    /// <paramref name="min"/> first when no tick lies within 5 % of the axis length of it, the exact
    /// <paramref name="max"/> last likewise, so ascending ticks stay ascending. On a log axis
    /// (<paramref name="log"/>) lengths and distances are in log10. An empty or non-finite range (on
    /// a log axis also a non-positive one) returns <paramref name="ticks"/> unchanged. The stage
    /// module mirrors this as <c>withEnds</c> (wwwroot/js/lab-stage/core.js).
    /// </summary>
    public static IReadOnlyList<double> WithEnds(IReadOnlyList<double> ticks, double min, double max, bool log = false)
    {
        ArgumentNullException.ThrowIfNull(ticks);
        if (!double.IsFinite(min) || !double.IsFinite(max) || max <= min || (log && min <= 0))
        {
            return ticks;
        }

        double Axis(double value) => log ? Math.Log10(value) : value;
        var low = Axis(min);
        var high = Axis(max);
        var near = EndNearShare * (high - low) * (1 + EndTolerance);
        bool Labelled(double end) =>
            ticks.Any(t => double.IsFinite(t) && (!log || t > 0) && Math.Abs(Axis(t) - end) <= near);

        var result = new List<double>(ticks.Count + 2);
        if (!Labelled(low))
        {
            result.Add(min);
        }

        result.AddRange(ticks);
        if (!Labelled(high))
        {
            result.Add(max);
        }

        return result;
    }

    /// <summary>
    /// The ticks of a log axis (spec Q-027, DEC-197): the powers of ten inside <c>[min, max]</c>;
    /// when fewer than two lie inside, also 2 and 5 times a power of ten inside, ascending. An
    /// empty, non-finite or non-positive range has no ticks. The stage module mirrors this as
    /// <c>logTicks</c> (wwwroot/js/lab-stage/core.js).
    /// </summary>
    public static IReadOnlyList<double> LogTicks(double min, double max)
    {
        if (!double.IsFinite(min) || !double.IsFinite(max) || min <= 0 || max <= min)
        {
            return [];
        }

        var low = Math.Log10(min) - EndTolerance;
        var high = Math.Log10(max) + EndTolerance;
        var lastDecade = (int)Math.Floor(high);
        int[] multiples = lastDecade - (int)Math.Ceiling(low) + 1 >= 2 ? [1] : [1, 2, 5];

        var ticks = new List<double>();
        for (var e = (int)Math.Floor(low); e <= lastDecade; e++)
        {
            foreach (var m in multiples)
            {
                var value = Power(m, e);
                var at = Math.Log10(value);
                if (at >= low && at <= high)
                {
                    ticks.Add(value);
                }
            }
        }

        return ticks;
    }

    /// <summary>
    /// The tick labels that stay beside added end labels (spec Q-027, DS-20), as ascending indices
    /// of <paramref name="positions"/>: every index, except that the regular label next to an added
    /// end (index 1 for <paramref name="addedLow"/>, the one before the last for
    /// <paramref name="addedHigh"/>) is dropped when the two fail <see cref="Thin"/>'s clearance
    /// test on centres kept inside <c>[0, length]</c> by half a label width. An added end is never
    /// dropped. <see cref="Thin"/> then runs on the kept labels. The stage module mirrors this as
    /// <c>clearEnds</c> (wwwroot/js/lab-stage/core.js).
    /// </summary>
    public static IReadOnlyList<int> ClearEnds(
        IReadOnlyList<double> positions,
        IReadOnlyList<double> labelWidths,
        double length,
        double gap,
        bool addedLow,
        bool addedHigh)
    {
        ArgumentNullException.ThrowIfNull(positions);
        ArgumentNullException.ThrowIfNull(labelWidths);
        if (positions.Count != labelWidths.Count)
        {
            throw new ArgumentException("One width per position.", nameof(labelWidths));
        }

        var count = positions.Count;
        var last = count - 1;
        var centres = new double[count];
        for (var i = 0; i < count; i++)
        {
            var half = labelWidths[i] / 2;
            centres[i] = length > 0 ? Math.Min(Math.Max(positions[i], half), Math.Max(half, length - half)) : positions[i];
        }

        bool Clear(int a, int b) =>
            centres[b] - centres[a] >= ((labelWidths[a] + labelWidths[b]) / 2) + gap - EndTolerance;

        bool Added(int i) => (addedLow && i == 0) || (addedHigh && i == last);

        var dropLow = addedLow && count >= 2 && !Added(1) && !Clear(0, 1);
        var dropHigh = addedHigh && count >= 2 && !Added(last - 1) && !Clear(last - 1, last);
        return Enumerable.Range(0, count)
            .Where(i => !(dropLow && i == 1) && !(dropHigh && i == last - 1))
            .ToArray();
    }

    /// <summary>
    /// The text of an added end label (spec Q-027, DEC-202). On a count axis
    /// (<paramref name="count"/>, the observations k) the exact integer as
    /// <see cref="NumberFormat.Plain(double)"/> writes it, grouped as the readouts ("12 345"). On a
    /// real axis the value rounded to nearest at 3 significant digits, trailing zeros dropped,
    /// through <see cref="NumberFormat.Plain(double)"/> ("0.0153", "1.46", "3.2"); when its
    /// magnitude after rounding is below 1e-4, E notation with at most 3 significant digits, the
    /// exponent's minus U+2212 (DEC-57: "8.91e-5" with that minus). The stage module mirrors this as <c>endLabel</c>
    /// (wwwroot/js/lab-stage/core.js).
    /// </summary>
    public static string EndLabel(double value, bool count)
    {
        if (count || !double.IsFinite(value))
        {
            return NumberFormat.Plain(value);
        }

        var rounded = double.Parse(
            value.ToString("G" + EndLabelDigits, CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
        if (rounded == 0 || Math.Abs(rounded) >= ExponentialBelow)
        {
            return NumberFormat.Plain(rounded);
        }

        // "d.ddE-005": the mantissa without trailing zeros, the exponent without leading zeros.
        var text = rounded.ToString("E" + (EndLabelDigits - 1), CultureInfo.InvariantCulture);
        var at = text.IndexOf('E', StringComparison.Ordinal);
        var mantissa = text[..at].TrimEnd('0').TrimEnd('.').Replace('-', NumberFormat.Minus);
        var exponent = int.Parse(text[(at + 1)..], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
        return mantissa + "e" + (exponent < 0 ? NumberFormat.Minus.ToString() : string.Empty)
            + Math.Abs(exponent).ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// The tick labels that stay visible on an axis too short for all of them (DEC-40: chart text
    /// is thinned, never shrunk), as ascending indices. Labels are centred on
    /// <paramref name="positions"/> (ascending, from the axis start, in any unit) with their
    /// extents along the axis in <paramref name="labelWidths"/> (the row height for a y-axis);
    /// a centre is first kept inside <c>[0, length]</c> by its half width, as the canvas clamps
    /// an edge label. Two visible labels never come closer than <paramref name="gap"/>. The rule:
    /// the smallest stride k such that the labels 0, k, 2k, ... and the last do not overlap; if
    /// the last collides with the stride's final pick, that pick goes, never the last. The first
    /// and the last are always kept (a single tick too); axis titles are never thinned. The stage
    /// module mirrors this as <c>thin</c> (wwwroot/js/lab-stage/core.js).
    /// </summary>
    public static IReadOnlyList<int> Thin(
        IReadOnlyList<double> positions, IReadOnlyList<double> labelWidths, double length, double gap)
    {
        ArgumentNullException.ThrowIfNull(positions);
        ArgumentNullException.ThrowIfNull(labelWidths);
        if (positions.Count != labelWidths.Count)
        {
            throw new ArgumentException("One width per position.", nameof(labelWidths));
        }

        var count = positions.Count;
        if (count <= 2)
        {
            return Enumerable.Range(0, count).ToArray();
        }

        var centres = new double[count];
        for (var i = 0; i < count; i++)
        {
            var half = labelWidths[i] / 2;
            centres[i] = length > 0 ? Math.Min(Math.Max(positions[i], half), Math.Max(half, length - half)) : positions[i];
        }

        bool Clear(int a, int b) =>
            centres[b] - centres[a] >= ((labelWidths[a] + labelWidths[b]) / 2) + gap - EndTolerance;

        var last = count - 1;
        for (var stride = 1; stride <= last; stride++)
        {
            var picks = new List<int>();
            for (var i = 0; i < last; i += stride)
            {
                picks.Add(i);
            }

            var fits = true;
            for (var p = 1; p < picks.Count && fits; p++)
            {
                fits = Clear(picks[p - 1], picks[p]);
            }

            if (!fits)
            {
                continue;
            }

            // The last is always kept: a final pick it collides with goes, unless it is the first.
            while (picks.Count > 1 && !Clear(picks[^1], last))
            {
                picks.RemoveAt(picks.Count - 1);
            }

            picks.Add(last);
            return picks;
        }

        return [0, last];
    }

    /// <summary>
    /// End labels kept apart (spec Q-017, *End labels apart*): <paramref name="positions"/> (in any
    /// order, from the axis start) moved as little as needed so that, in ascending order, each is at
    /// least <paramref name="minGap"/> after the previous and all lie inside <c>[0, length]</c>;
    /// returned in the input order. The labels are taken in ascending position (ties in input
    /// order), each first clamped into <c>[0, length]</c>; one pass down raises each to at least the
    /// previous plus <paramref name="minGap"/>; the last is capped at <paramref name="length"/> and
    /// one pass up lowers each to at most the next minus <paramref name="minGap"/>; a final clamp
    /// into <c>[0, length]</c> covers a set that cannot fit. The stage module mirrors this as
    /// <c>spread</c> (wwwroot/js/lab-stage/core.js).
    /// </summary>
    public static IReadOnlyList<double> Spread(IReadOnlyList<double> positions, double length, double minGap)
    {
        ArgumentNullException.ThrowIfNull(positions);
        var count = positions.Count;
        var order = Enumerable.Range(0, count).OrderBy(i => positions[i]).ToArray();
        var values = new double[count];
        for (var s = 0; s < count; s++)
        {
            values[s] = Math.Clamp(positions[order[s]], 0, Math.Max(0, length));
        }

        for (var s = 1; s < count; s++)
        {
            values[s] = Math.Max(values[s], values[s - 1] + minGap);
        }

        if (count > 0)
        {
            values[count - 1] = Math.Min(values[count - 1], length);
        }

        for (var s = count - 2; s >= 0; s--)
        {
            values[s] = Math.Min(values[s], values[s + 1] - minGap);
        }

        var result = new double[count];
        for (var s = 0; s < count; s++)
        {
            result[order[s]] = Math.Clamp(values[s], 0, Math.Max(0, length));
        }

        return result;
    }

    // The smallest multiple of unit at or above value, rounded to the unit's decimals as For rounds
    // a tick, never below value.
    private static double RoundUp(double value, double unit)
    {
        var decimals = Math.Max(0, (int)-Math.Floor(Math.Log10(unit) + EndTolerance));
        var rounded = Math.Round(Math.Ceiling((value / unit) - EndTolerance) * unit, decimals);
        return Math.Max(rounded, value);
    }

    // m times 10^e as the nearest double: a division for a negative e, so 5e-3 is 0.005 exactly.
    private static double Power(int m, int e) => e >= 0 ? m * Math.Pow(10, e) : m / Math.Pow(10, -e);

    // The smallest of 1, 2, 5, 10 times a power of ten that is at least raw.
    private static double NiceStep(double raw)
    {
        var magnitude = Math.Pow(10, Math.Floor(Math.Log10(raw)));
        var normalised = raw / magnitude;
        var nice = normalised <= 1 + EndTolerance ? 1
            : normalised <= 2 + EndTolerance ? 2
            : normalised <= 5 + EndTolerance ? 5
            : 10;
        return nice * magnitude;
    }
}
