using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>The kind of control a LAB08 parameter is shown as (spec Q-029, *The panel*).</summary>
public enum Lab08ControlKind
{
    /// <summary>A range slider with an editable field (a real or integer parameter).</summary>
    Slider,

    /// <summary>A checkbox (the GBM overlay and the increments, as LAB02's band; choice index 1 is checked).</summary>
    Checkbox,
}

/// <summary>
/// LAB08's controls (spec Q-029, *The panel*; DEC-221, LAB08-3): a <see cref="ControlSpec"/> per
/// parameter id of <see cref="Lab08.Definition"/>, the kind of control each one is, its static range
/// labels, and the moves of a slider forwarded to <see cref="LabControls"/> through a
/// <see cref="LabControlTable"/> (spec Q-019). S0 moves by 1 with a page of 10, sigma by 0.5 with a
/// page of 5, nu by 1 with a page of 10 and T by 0.1 with a page of 0.5; K moves on
/// <see cref="StepsLadder"/> (a page of 3 rungs) and M on <see cref="PathsLadder"/>, LAB06's (a page
/// of 5 rungs, as LAB06's). The two views are checkboxes with a one-step spec, so every parameter id
/// has one. LAB08 has no constraint and no product limit, so a slider never stops short of its
/// static range.
/// </summary>
public static class Lab08Controls
{
    /// <summary>
    /// The steps ladder, 10..1 000 (18 rungs; DEC-221): 10, 20, 25, 40, 50, 75, 100, 125, 150, 200,
    /// 250, 300, 400, 500, 600, 750, 800, 1 000. The default 250, the curated sizes and the N*
    /// probes' sizes (250, 500) are rungs.
    /// </summary>
    public static IReadOnlyList<double> StepsLadder { get; } =
    [
        10, 20, 25, 40, 50, 75, 100, 125, 150, 200, 250, 300, 400, 500, 600, 750, 800, 1_000,
    ];

    /// <summary>
    /// The paths ladder, 1..5 000: LAB06's (<see cref="Lab06Controls.PathsLadder"/>). The default
    /// 400, the curated sizes and the N* probes' sizes (400, 1 000) are rungs.
    /// </summary>
    public static IReadOnlyList<double> PathsLadder => Lab06Controls.PathsLadder;

    private static readonly Dictionary<string, ControlSpec> Specs = new(StringComparer.Ordinal)
    {
        [Lab08.InitialPriceId] = new(1, 10, 0, null),
        [Lab08.VolatilityId] = new(0.5, 5, 1, null),
        [Lab08.DriftId] = new(1, 10, 0, null),
        [Lab08.HorizonId] = new(0.1, 0.5, 1, null),
        [Lab08.StepsId] = new(1, 3, 0, StepsLadder),
        [Lab08.PathsId] = new(1, 5, 0, PathsLadder),
        [Lab08.GbmId] = new(1, 1, 0, null),
        [Lab08.IncrementsId] = new(1, 1, 0, null),
    };

    // Declared after Specs and the ladders, which it reads when the class initialises.
    private static readonly LabControlTable Table = new(Lab08.Definition, Specs);

    /// <summary>The control spec of parameter <paramref name="id"/>; an unknown id throws.</summary>
    public static ControlSpec Spec(string id) => Table.Spec(id);

    /// <summary>
    /// The kind of control of parameter <paramref name="id"/>: both views checkboxes, every number
    /// a slider. An unknown id throws.
    /// </summary>
    public static Lab08ControlKind Kind(string id) =>
        Lab08.Definition.Parameter(id).Kind == ParameterKind.Choice ? Lab08ControlKind.Checkbox : Lab08ControlKind.Slider;

    /// <summary>
    /// The range labels under the slider of <paramref name="id"/>: its static min and max, in the
    /// plain number format.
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
}
