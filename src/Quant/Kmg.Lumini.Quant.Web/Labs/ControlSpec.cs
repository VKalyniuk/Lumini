using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// How a parameter's control moves (spec Q-006, Parameters and controls). Without a
/// <see cref="Ladder"/> the grid is the multiples of <see cref="Step"/>, an arrow key moves one
/// <see cref="Step"/> and a Page key one <see cref="PageStep"/>. With a <see cref="Ladder"/> the
/// slider position is the rung index, the grid is the rungs, and <see cref="Step"/> and
/// <see cref="PageStep"/> count rungs. A slider value is rounded to <see cref="Decimals"/>.
/// <see cref="Step"/>, <see cref="PageStep"/> and <see cref="Decimals"/> are in stored units.
/// <para>
/// The display scale (spec Q-044; DEC-396): a control shows a stored value times
/// <see cref="DisplayScale"/>, followed by <see cref="DisplayUnit"/> when one is set, so a rate
/// stored as 0.006 shows "0.6 %" at scale 100. The field, the screen-reader value, the allowed
/// range, the range labels and the refusals are in display units; the link and the engine keep the
/// stored value. At scale 1 with no unit every member is the plain number format.
/// </para>
/// <para>
/// The display ladder (spec Q-040, DEC-376): a ladder control may show each rung as another value,
/// <see cref="DisplayLadder"/>'s at the same index, so LAB12's grid exponent n = 12 shows its grid
/// size 4 096. Typed text is then read as a shown value and must be one of its rungs; any other
/// value does not parse. The display scale does not apply to it.
/// </para>
/// </summary>
public sealed record ControlSpec(
    double Step,
    double PageStep,
    int Decimals,
    IReadOnlyList<double>? Ladder,
    double DisplayScale = 1,
    string? DisplayUnit = null,
    IReadOnlyList<double>? DisplayLadder = null)
{
    private const double MinScale = 1e-6;
    private const double MaxScale = 1e6;

    // Outside this magnitude a decimal loses the value or throws, so the scaling uses double maths.
    private const double MinDecimalMagnitude = 1e-20;
    private const double MaxDecimalMagnitude = 1e20;

    private const char NoBreakSpace = NumberFormat.ProseGroupSeparator;

    private readonly double _displayScale = ValidScale(DisplayScale);
    private readonly string? _displayUnit = ValidUnit(DisplayUnit);
    private readonly IReadOnlyList<double>? _displayLadder = ValidDisplayLadder(DisplayLadder, Ladder);

    /// <summary>
    /// What a stored value is multiplied by to show it (100 for a fraction shown in percent); 1 by
    /// default. Finite and within [1e-6, 1e6], or the init accessor throws, so <c>with</c> cannot
    /// bypass the check.
    /// </summary>
    public double DisplayScale
    {
        get => _displayScale;
        init => _displayScale = ValidScale(value);
    }

    /// <summary>The unit written after a shown value ("%"), or null for none; never empty.</summary>
    public string? DisplayUnit
    {
        get => _displayUnit;
        init => _displayUnit = ValidUnit(value);
    }

    /// <summary>
    /// The value each rung of <see cref="Ladder"/> shows, rung by rung, or null to show the rungs
    /// themselves. Set only with a ladder of the same length, or the accessor throws.
    /// </summary>
    public IReadOnlyList<double>? DisplayLadder
    {
        get => _displayLadder;
        init => _displayLadder = ValidDisplayLadder(value, Ladder);
    }

    /// <summary>
    /// The display value of <paramref name="stored"/>: times <see cref="DisplayScale"/>, unrounded;
    /// with a <see cref="DisplayLadder"/> the shown value of its rung, or NaN off the ladder.
    /// </summary>
    public double ToDisplay(double stored) =>
        _displayLadder is null ? Scaled(stored, multiply: true) : Rung(Ladder!, _displayLadder, stored);

    /// <summary>
    /// The stored value of <paramref name="display"/>: divided by <see cref="DisplayScale"/>,
    /// unsnapped; with a <see cref="DisplayLadder"/> the rung that shows it, or NaN for a value no
    /// rung shows.
    /// </summary>
    public double FromDisplay(double display) =>
        _displayLadder is null ? Scaled(display, multiply: false) : Rung(_displayLadder, Ladder!, display);

    /// <summary>
    /// <paramref name="stored"/> as a control shows it: the plain number format of its display
    /// value, then a no-break space and <see cref="DisplayUnit"/> when one is set ("-2 %").
    /// </summary>
    public string DisplayText(double stored) => NumberFormat.Plain(ToDisplay(stored)) + UnitSuffix;

    /// <summary>
    /// <paramref name="text"/> without one trailing <see cref="DisplayUnit"/> and the spaces around
    /// it ("0.6 %" gives "0.6"); unchanged when there is no unit or it does not end with one. Null
    /// gives the empty text.
    /// </summary>
    public string StripDisplayUnit(string? text)
    {
        if (text is null)
        {
            return string.Empty;
        }

        if (_displayUnit is null)
        {
            return text;
        }

        var trimmed = text.TrimEnd();
        return trimmed.EndsWith(_displayUnit, StringComparison.Ordinal)
            ? trimmed[..^_displayUnit.Length].TrimEnd()
            : text;
    }

    /// <summary>
    /// Reads typed text in display units (DEC-396): one trailing <see cref="DisplayUnit"/> is
    /// stripped (<see cref="StripDisplayUnit"/>), the rest is read by
    /// <see cref="NumberFormat.TryParse"/> and <paramref name="stored"/> is its
    /// <see cref="FromDisplay"/>, unsnapped. Any other unit text fails, and with a
    /// <see cref="DisplayLadder"/> so does a value no rung shows.
    /// </summary>
    public bool TryParseDisplay(string? text, out double stored)
    {
        stored = 0;
        if (!NumberFormat.TryParse(StripDisplayUnit(text), out var display))
        {
            return false;
        }

        stored = FromDisplay(display);
        return !double.IsNaN(stored);
    }

    /// <summary>
    /// <see cref="LabText.NumberMessage"/> of <paramref name="text"/> over the display values of
    /// <paramref name="min"/> and <paramref name="max"/>, both stored, and <see cref="DisplayUnit"/>.
    /// </summary>
    public string NumberMessage(LabText text, string symbol, double min, double max)
    {
        ArgumentNullException.ThrowIfNull(text);
        return text.NumberMessage(symbol, ToDisplay(min), ToDisplay(max), _displayUnit);
    }

    /// <summary>
    /// <see cref="LabText.RangeMessage"/> of <paramref name="text"/> over the display values of
    /// <paramref name="min"/> and <paramref name="max"/>, both stored, and <see cref="DisplayUnit"/>.
    /// </summary>
    public string RangeMessage(LabText text, string symbol, double min, double max)
    {
        ArgumentNullException.ThrowIfNull(text);
        return text.RangeMessage(symbol, ToDisplay(min), ToDisplay(max), _displayUnit);
    }

    private string UnitSuffix => _displayUnit is null ? string.Empty : NoBreakSpace + _displayUnit;

    // Exact decimal scaling (spec Q-044, rule 2): new decimal(double) rounds to 15 significant
    // digits, so 0.006 x 100 is 0.6 and 0.6 / 100 is 0.006. A non-finite argument, or a nonzero one
    // outside the decimal-safe magnitude, uses double maths instead.
    private double Scaled(double value, bool multiply)
    {
        if (_displayScale == 1)
        {
            return value;
        }

        var magnitude = Math.Abs(value);
        if (!double.IsFinite(value) || (value != 0 && (magnitude < MinDecimalMagnitude || magnitude > MaxDecimalMagnitude)))
        {
            return multiply ? value * _displayScale : value / _displayScale;
        }

        var scale = new decimal(_displayScale);
        return multiply
            ? (double)(new decimal(value) * scale)
            : (double)(new decimal(value) / scale);
    }

    private static double ValidScale(double scale) =>
        double.IsFinite(scale) && scale >= MinScale && scale <= MaxScale
            ? scale
            : throw new ArgumentOutOfRangeException(
                nameof(DisplayScale), scale, $"A display scale must be finite and within [{MinScale}, {MaxScale}].");

    // The value of to at the index where from holds value; NaN when it holds none.
    private static double Rung(IReadOnlyList<double> from, IReadOnlyList<double> to, double value)
    {
        for (var i = 0; i < from.Count; i++)
        {
            if (from[i].Equals(value))
            {
                return to[i];
            }
        }

        return double.NaN;
    }

    private static IReadOnlyList<double>? ValidDisplayLadder(IReadOnlyList<double>? displayLadder, IReadOnlyList<double>? ladder) =>
        displayLadder is not null && (ladder is null || ladder.Count != displayLadder.Count)
            ? throw new ArgumentException("A display ladder needs a ladder of the same length.", nameof(DisplayLadder))
            : displayLadder;

    private static string? ValidUnit(string? unit) =>
        unit is not null && unit.Length == 0
            ? throw new ArgumentException("A display unit must not be empty; use null for none.", nameof(DisplayUnit))
            : unit;
}

/// <summary>
/// A control value after a constraint stop: <see cref="Value"/> is what the control takes, and
/// <see cref="AtLimit"/> is true when the constraint stopped the move short of what was asked,
/// which the control shows as a short boundary cue (UX-15).
/// </summary>
public readonly record struct ControlStop(double Value, bool AtLimit);
