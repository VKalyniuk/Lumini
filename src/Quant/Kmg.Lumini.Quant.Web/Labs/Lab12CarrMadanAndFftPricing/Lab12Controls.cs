using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>The kind of control a LAB12 parameter is shown as (spec Q-040, *The panel*).</summary>
public enum Lab12ControlKind
{
    /// <summary>A range slider with an editable field (a real or integer parameter).</summary>
    Slider,

    /// <summary>A segmented control (a choice: the quadrature and the interpolation).</summary>
    Segmented,
}

/// <summary>
/// LAB12's controls (spec Q-040, *The panel*): a <see cref="ControlSpec"/> per parameter id of
/// <see cref="Lab12.Definition"/>, in definition order, the kind of control each one is, its static
/// range labels, and the moves of a slider forwarded to <see cref="LabControls"/> through a
/// <see cref="LabControlTable"/> (spec Q-019). S0 moves by 1 with a page of 10. The rate and sigma
/// are stored as fractions (DEC-366) and shown in percent at <see cref="ControlSpec.DisplayScale"/>
/// 100 with the unit "%" (spec Q-044), their steps and pages held here in stored units: r by 0.1 %
/// with a page of 1 %, sigma by 1 % with a page of 5 % (Q-035's controls). T moves by 0.05 from its
/// minimum 0.05 with a page of 0.25; eta by 0.01 with a page of 0.1; the damping a by 0.1 with a
/// page of 0.5; K* by 0.01 with a page of 0.1, shown as the multiple of S0 it is stored as. The grid
/// exponent n moves on <see cref="GridExponentLadder"/>, the panel showing the grid size
/// <c>N = 2^n</c> of <see cref="GridSizeLadder"/> (its <see cref="ControlSpec.DisplayLadder"/>,
/// DEC-376): the field, the range labels "64" and "65 536" and the screen-reader value show N,
/// typed text is read as N, and the link keeps n; the paths on <see cref="PathsLadder"/>; both
/// with a page of 3 rungs. The quadrature and the interpolation are segmented controls with a
/// one-step spec. LAB12 has no constraint and no product limit, so a slider never stops short of
/// its static range.
/// </summary>
public static class Lab12Controls
{
    /// <summary>What a stored fraction is multiplied by to show it in percent.</summary>
    public const double PercentScale = 100;

    /// <summary>The unit after a value shown in percent.</summary>
    public const string PercentUnit = "%";

    /// <summary>The grid exponent's rungs, n = 6..16: one per grid size of <see cref="GridSizeLadder"/>.</summary>
    public static IReadOnlyList<double> GridExponentLadder { get; } = [6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16];

    /// <summary>The grid sizes the panel shows, <c>N = 2^n</c>: 64, 128, ..., 65 536, rung by rung with <see cref="GridExponentLadder"/>.</summary>
    public static IReadOnlyList<double> GridSizeLadder { get; } =
        [.. GridExponentLadder.Select(n => (double)GridSize((int)n))];

    /// <summary>The paths ladder, 1 000..200 000 (8 rungs): the 1-2-5 ladder from 1 000.</summary>
    public static IReadOnlyList<double> PathsLadder { get; } =
    [
        1_000, 2_000, 5_000, 10_000, 20_000, 50_000, 100_000, 200_000,
    ];

    private static readonly Dictionary<string, ControlSpec> Specs = new(StringComparer.Ordinal)
    {
        [Lab12.SpotId] = new(1, 10, 0, null),
        [Lab12.RateId] = Percent(0.001, 0.01, 3),
        [Lab12.VolatilityId] = Percent(0.01, 0.05, 2),
        [Lab12.MaturityId] = new(0.05, 0.25, 2, null),
        [Lab12.GridExponentId] = new(1, 3, 0, GridExponentLadder, DisplayLadder: GridSizeLadder),
        [Lab12.FrequencyStepId] = new(0.01, 0.1, 2, null),
        [Lab12.DampingId] = new(0.1, 0.5, 1, null),
        [Lab12.QuadratureId] = new(1, 1, 0, null),
        [Lab12.InterpolationId] = new(1, 1, 0, null),
        [Lab12.PathsId] = new(1, 3, 0, PathsLadder),
        [Lab12.IntegrandStrikeId] = new(0.01, 0.1, 2, null),
    };

    // Declared after Specs and the ladders, which it reads when the class initialises.
    private static readonly LabControlTable Table = new(Lab12.Definition, Specs);

    /// <summary>The panel's parameter ids, in definition order: every LAB12 parameter.</summary>
    public static IReadOnlyList<string> PanelParameterIds { get; } = [.. Lab12.Definition.Parameters.Select(p => p.Id)];

    /// <summary>The grid size <c>N = 2^n</c> of grid exponent <paramref name="exponent"/>.</summary>
    public static int GridSize(int exponent)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(exponent);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(exponent, 30);
        return 1 << exponent;
    }

    /// <summary>The control spec of parameter <paramref name="id"/>; an unknown id throws.</summary>
    public static ControlSpec Spec(string id) => Table.Spec(id);

    /// <summary>
    /// The kind of control of parameter <paramref name="id"/>: a choice is segmented, every number a
    /// slider. An unknown id throws.
    /// </summary>
    public static Lab12ControlKind Kind(string id)
    {
        Spec(id);
        return Lab12.Definition.Parameter(id).Kind == ParameterKind.Choice
            ? Lab12ControlKind.Segmented
            : Lab12ControlKind.Slider;
    }

    /// <summary>
    /// The range labels under the slider of <paramref name="id"/>: its static min and max as its
    /// spec shows them, in percent for the rate and sigma ("−2 %", "10 %").
    /// </summary>
    public static (string Min, string Max) RangeLabels(string id) => Table.RangeLabels(id);

    /// <summary>How many positions the slider of <paramref name="id"/> has; see <see cref="LabControls.SliderPositions"/>.</summary>
    public static int SliderPositions(string id) => Table.SliderPositions(id);

    /// <summary>The value at slider position <paramref name="index"/> of <paramref name="id"/>; see <see cref="LabControls.SliderValue"/>.</summary>
    public static double SliderValue(string id, int index) => Table.SliderValue(id, index);

    /// <summary>The slider position of <paramref name="id"/> that shows <paramref name="value"/>; see <see cref="LabControls.PositionOf"/>.</summary>
    public static int PositionOf(string id, double value) => Table.PositionOf(id, value);

    /// <summary>
    /// The value a slider key moves <paramref name="value"/> to, or null for a key the slider does
    /// not handle; see <see cref="LabControls.NextValue"/>.
    /// </summary>
    public static double? NextValue(string id, double value, string key) => Table.NextValue(id, value, key);

    /// <summary>The slider key split into its name and its <c>Repeat+</c> flag; see <see cref="LabControls.SplitRepeat"/>.</summary>
    public static (string Key, bool Repeat) SplitRepeat(string key) => LabControls.SplitRepeat(key);

    /// <summary>Whether a slider key takes the drag path; see <see cref="LabControls.KeyTakesDragPath"/>.</summary>
    public static bool KeyTakesDragPath(ParameterKind kind, bool repeat) =>
        LabControls.KeyTakesDragPath(kind, repeat);

    /// <summary>The option an arrow key moves a segmented control to; see <see cref="LabControls.NextChoice"/>.</summary>
    public static int? NextChoice(int current, int count, string key) =>
        LabControls.NextChoice(current, count, key);

    /// <summary>The value a drag of <paramref name="id"/> to slider <paramref name="position"/> gives; see <see cref="LabControls.DragValue"/>.</summary>
    public static double DragValue(string id, double position) => Table.DragValue(id, position);

    // A rate or volatility stored as a fraction and shown in percent; step, page and decimals in
    // stored units.
    private static ControlSpec Percent(double step, double pageStep, int decimals) =>
        new(step, pageStep, decimals, null, PercentScale, PercentUnit);
}
