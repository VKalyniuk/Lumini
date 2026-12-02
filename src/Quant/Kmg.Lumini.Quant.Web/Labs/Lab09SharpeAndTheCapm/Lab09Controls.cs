using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>The kind of control a LAB09 parameter is shown as (spec Q-031, *The panel*).</summary>
public enum Lab09ControlKind
{
    /// <summary>A range slider with an editable field (a real or integer parameter).</summary>
    Slider,

    /// <summary>A checkbox (the raw returns view, as LAB08's views; choice index 1 is checked).</summary>
    Checkbox,
}

/// <summary>
/// LAB09's controls (spec Q-031, *The panel*; questions 11 and 18): a <see cref="ControlSpec"/> per
/// parameter id of <see cref="Lab09.Definition"/>, the kind of control each one is, its static range
/// labels, and the moves of a slider forwarded to <see cref="LabControls"/> through a
/// <see cref="LabControlTable"/> (spec Q-019). The five returns - m_x, s_x, alpha, s_eps and R_f -
/// are stored as fractions (DEC-240) and shown in percent at <see cref="ControlSpec.DisplayScale"/>
/// 100 with the unit "%" (spec Q-044, DEC-396); their steps and pages, decided in percent, are held
/// here in stored units: m_x moves by 0.05 % with a page of 0.5 %, s_x by 0.1 % with a page of 1 %,
/// alpha by 0.05 % with a page of 0.5 %, s_eps by 0.1 % with a page of 1 % and R_f by 0.05 % with a
/// page of 0.25 %. Beta is a plain number, moving by 0.05 with a page of 0.25. n moves on
/// <see cref="PeriodsLadder"/> (a page of 3 rungs). The raw view is a checkbox with a one-step spec,
/// so every parameter id has one. LAB09 has no constraint and no product limit, so a slider never
/// stops short of its static range.
/// </summary>
public static class Lab09Controls
{
    /// <summary>What a stored fraction is multiplied by to show it in percent.</summary>
    public const double PercentScale = 100;

    /// <summary>The unit after a value shown in percent.</summary>
    public const string PercentUnit = "%";

    /// <summary>
    /// The periods ladder, 3..2 000 months (12 rungs; question 11): 3, 6, 12, 24, 36, 60, 120, 240,
    /// 360, 600, 1 200, 2 000. The default 120, every curated size and the 600 that
    /// <c>try-one-year</c> names are rungs.
    /// </summary>
    public static IReadOnlyList<double> PeriodsLadder { get; } =
    [
        3, 6, 12, 24, 36, 60, 120, 240, 360, 600, 1_200, 2_000,
    ];

    private static readonly Dictionary<string, ControlSpec> Specs = new(StringComparer.Ordinal)
    {
        [Lab09.MarketMeanId] = Percent(0.0005, 0.005, 4),
        [Lab09.MarketVolatilityId] = Percent(0.001, 0.01, 3),
        [Lab09.BetaId] = new(0.05, 0.25, 2, null),
        [Lab09.AlphaId] = Percent(0.0005, 0.005, 4),
        [Lab09.IdiosyncraticVolatilityId] = Percent(0.001, 0.01, 3),
        [Lab09.RiskFreeId] = Percent(0.0005, 0.0025, 4),
        [Lab09.PeriodsId] = new(1, 3, 0, PeriodsLadder),
        [Lab09.RawId] = new(1, 1, 0, null),
    };

    // Declared after Specs and the ladder, which it reads when the class initialises.
    private static readonly LabControlTable Table = new(Lab09.Definition, Specs);

    /// <summary>The control spec of parameter <paramref name="id"/>; an unknown id throws.</summary>
    public static ControlSpec Spec(string id) => Table.Spec(id);

    /// <summary>
    /// The kind of control of parameter <paramref name="id"/>: the raw view a checkbox, every
    /// number a slider. An unknown id throws.
    /// </summary>
    public static Lab09ControlKind Kind(string id) =>
        Lab09.Definition.Parameter(id).Kind == ParameterKind.Choice ? Lab09ControlKind.Checkbox : Lab09ControlKind.Slider;

    /// <summary>
    /// The range labels under the slider of <paramref name="id"/>: its static min and max as its
    /// spec shows them, in percent for a percent control ("-2 %", "3 %").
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

    /// <summary>The value a drag of <paramref name="id"/> to slider <paramref name="position"/> gives; see <see cref="LabControls.DragValue"/>.</summary>
    public static double DragValue(string id, double position) => Table.DragValue(id, position);

    // A return stored as a fraction and shown in percent; step, page and decimals in stored units.
    private static ControlSpec Percent(double step, double pageStep, int decimals) =>
        new(step, pageStep, decimals, null, PercentScale, PercentUnit);
}
