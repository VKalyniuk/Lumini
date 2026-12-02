using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>The kind of control a LAB14 parameter is shown as (spec Q-066, *The panel and readouts*).</summary>
public enum Lab14ControlKind
{
    /// <summary>A range slider with an editable field (a real or integer parameter).</summary>
    Slider,

    /// <summary>A checkbox (the extra point and the two views; choice index 1, <see cref="Lab14.On"/>, is checked).</summary>
    Checkbox,
}

/// <summary>
/// LAB14's controls (spec Q-066, *Page and island* and the copy's *Panel*): a
/// <see cref="ControlSpec"/> per parameter id of <see cref="Lab14.Definition"/>, the kind of control
/// each one is, whether it is shown, its static range labels, and the moves of a slider forwarded
/// to <see cref="LabControls"/> through a <see cref="LabControlTable"/> (spec Q-019). b0 moves by 0.1
/// with a page of 1; b1, s and h by 0.05 with a page of 0.25; c0 by 0.05 with a page of 0.5; c1 by
/// 0.01 with a page of 0.1; x_o and y_o by 0.1 with a page of 1 - the steps of c0, c1, x_o and y_o
/// are also the canvas drag's resolution; n on <see cref="PointsLadder"/> (a page of 3 rungs). The
/// extra point and the two views are checkboxes with a one-step spec, so every parameter id has
/// one. LAB14 has no constraint and no product limit, so a slider never stops short of its static
/// range.
/// </summary>
public static class Lab14Controls
{
    /// <summary>
    /// The points ladder, 3..1 000 (10 rungs): 3, 5, 10, 20, 30, 50, 100, 200, 500, 1 000. The
    /// default 50 and the 5 and 30 that <c>try-few</c> and <c>try-no-slope</c> name are rungs.
    /// </summary>
    public static IReadOnlyList<double> PointsLadder { get; } =
    [
        3, 5, 10, 20, 30, 50, 100, 200, 500, 1_000,
    ];

    private static readonly Dictionary<string, ControlSpec> Specs = new(StringComparer.Ordinal)
    {
        [Lab14.InterceptId] = new(0.1, 1, 1, null),
        [Lab14.SlopeId] = new(0.05, 0.25, 2, null),
        [Lab14.NoiseId] = new(0.05, 0.25, 2, null),
        [Lab14.HeteroskedasticityId] = new(0.05, 0.25, 2, null),
        [Lab14.PointsId] = new(1, 3, 0, PointsLadder),
        [Lab14.TrialInterceptId] = new(0.05, 0.5, 2, null),
        [Lab14.TrialSlopeId] = new(0.01, 0.1, 2, null),
        [Lab14.ExtraId] = new(1, 1, 0, null),
        [Lab14.ExtraXId] = new(0.1, 1, 1, null),
        [Lab14.ExtraYId] = new(0.1, 1, 1, null),
        [Lab14.SquaresId] = new(1, 1, 0, null),
        [Lab14.ReverseId] = new(1, 1, 0, null),
    };

    // Declared after Specs and the ladder, which it reads when the class initialises.
    private static readonly LabControlTable Table = new(Lab14.Definition, Specs);

    /// <summary>The control spec of parameter <paramref name="id"/>; an unknown id throws.</summary>
    public static ControlSpec Spec(string id) => Table.Spec(id);

    /// <summary>
    /// The kind of control of parameter <paramref name="id"/>: the extra point and the two views
    /// checkboxes, every number a slider. An unknown id throws.
    /// </summary>
    public static Lab14ControlKind Kind(string id)
    {
        Spec(id);
        return Lab14.Definition.Parameter(id).Kind == ParameterKind.Choice ? Lab14ControlKind.Checkbox : Lab14ControlKind.Slider;
    }

    /// <summary>
    /// Whether the control of parameter <paramref name="id"/> is shown for <paramref name="values"/>:
    /// the extra point's sliders x_o and y_o only while the extra point is on (<c>extra=on</c>),
    /// every other control always (<see cref="LabDefinition.Applies"/>). An unknown id throws.
    /// </summary>
    public static bool IsShown(string id, ParameterValues values)
    {
        ArgumentNullException.ThrowIfNull(values);
        Spec(id);
        return Lab14.Definition.Applies(id, values);
    }

    /// <summary>The range labels under the slider of <paramref name="id"/>: its static min and max, in the plain number format.</summary>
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
}
