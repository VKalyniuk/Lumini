using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>The kind of control a LAB04 parameter is shown as (spec Q-017, Contracts).</summary>
public enum Lab04ControlKind
{
    /// <summary>A range slider with an editable field (a real or integer parameter).</summary>
    Slider,

    /// <summary>A segmented control, a radio group (the method).</summary>
    Segmented,
}

/// <summary>
/// LAB04's controls (spec Q-017, Contracts and rule 4; DEC-88): a <see cref="ControlSpec"/> per
/// parameter id of <see cref="Lab04.Definition"/>, the kind of control each one is, its static
/// range labels, and the moves of a slider forwarded to <see cref="LabControls"/> through a
/// <see cref="LabControlTable"/> (spec Q-019). mu and sigma
/// move as LAB03's; <c>n</c> moves on <see cref="ObservationsLadder"/>, <c>conf</c> on
/// <see cref="ConfidenceLadder"/> and <c>reps</c> on <see cref="ReplicatesLadder"/>. LAB04 has no
/// constraint and no product limit, so no move stops short of the static range. The method gets a
/// one-step spec too, so every parameter id has one.
/// </summary>
public static class Lab04Controls
{
    /// <summary>
    /// The observations ladder, 2..200 (41 rungs): every integer 2..30, then 35, 40, 45, 50, 60, 70,
    /// 80, 90, 100, 120, 150, 200. The N* probes' sizes (50, 100, 200) are rungs.
    /// </summary>
    public static IReadOnlyList<double> ObservationsLadder { get; } =
    [
        .. Enumerable.Range(2, 29).Select(n => (double)n),
        35, 40, 45, 50, 60, 70, 80, 90, 100, 120, 150, 200,
    ];

    /// <summary>
    /// The confidence ladder, 0.50..0.999 (68 rungs; DEC-88): 0.50..0.90 by 0.01, 0.905..0.99 by
    /// 0.005, 0.991..0.999 by 0.001 - more travel near 0.99. Each rung is the double nearest its
    /// literal, rounded per segment, because <see cref="LabControls.DragValue"/> returns the rung
    /// unrounded and an accumulated 0.9500000000000001 would reach the field and the link.
    /// </summary>
    public static IReadOnlyList<double> ConfidenceLadder { get; } =
    [
        .. Enumerable.Range(0, 41).Select(i => Math.Round(0.50 + (i * 0.01), 2)),
        .. Enumerable.Range(0, 18).Select(i => Math.Round(0.905 + (i * 0.005), 3)),
        .. Enumerable.Range(0, 9).Select(i => Math.Round(0.991 + (i * 0.001), 3)),
    ];

    /// <summary>The replicates ladder, 1..2 000 (11 rungs): LAB01's 1-2-5 ladder up to 2 000.</summary>
    public static IReadOnlyList<double> ReplicatesLadder { get; } =
    [
        1, 2, 5, 10, 20, 50, 100, 200, 500, 1_000, 2_000,
    ];

    private static readonly Dictionary<string, ControlSpec> Specs = new(StringComparer.Ordinal)
    {
        [Lab04.MuId] = new(0.1, 1, 1, null),
        [Lab04.SigmaId] = new(0.05, 0.5, 2, null),
        [Lab04.ObservationsId] = new(1, 5, 0, ObservationsLadder),
        [Lab04.ConfidenceId] = new(1, 5, 3, ConfidenceLadder),
        [Lab04.MethodId] = new(1, 1, 0, null),
        [Lab04.ReplicatesId] = new(1, 3, 0, ReplicatesLadder),
    };

    private static readonly LabControlTable Table = new(Lab04.Definition, Specs);

    /// <summary>The control spec of parameter <paramref name="id"/>; an unknown id throws.</summary>
    public static ControlSpec Spec(string id) => Table.Spec(id);

    /// <summary>
    /// The kind of control of parameter <paramref name="id"/>: the method a segmented control,
    /// every number a slider. An unknown id throws.
    /// </summary>
    public static Lab04ControlKind Kind(string id) =>
        Lab04.Definition.Parameter(id).Kind == ParameterKind.Choice ? Lab04ControlKind.Segmented : Lab04ControlKind.Slider;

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

    /// <summary>The option an arrow key moves a segmented control to; see <see cref="LabControls.NextChoice"/>.</summary>
    public static int? NextChoice(int current, int count, string key) =>
        LabControls.NextChoice(current, count, key);

    /// <summary>The value a drag of <paramref name="id"/> to slider <paramref name="position"/> gives; see <see cref="LabControls.DragValue"/>.</summary>
    public static double DragValue(string id, double position) => Table.DragValue(id, position);
}
