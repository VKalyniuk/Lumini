using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>The kind of control a LAB07 parameter is shown as (spec Q-024, Contracts).</summary>
public enum Lab07ControlKind
{
    /// <summary>A range slider with an editable field (an integer parameter).</summary>
    Slider,

    /// <summary>A segmented control, a radio group (the estimator).</summary>
    Segmented,
}

/// <summary>
/// LAB07's controls (spec Q-024, *Plain C# types* and rule 4; DEC-167): a <see cref="ControlSpec"/>
/// per parameter id of <see cref="Lab07.Definition"/>, the kind of control each one is, its static
/// range labels, and the moves of a slider forwarded to <see cref="LabControls"/> through a
/// <see cref="LabControlTable"/> (spec Q-019). <c>n</c> moves on <see cref="PointsLadder"/> and
/// <c>reps</c> on <see cref="ReplicatesLadder"/>, each a page of 3 rungs (a decade); the estimator
/// is a two-way segmented control with a one-step spec, so every parameter id has one. The slider
/// ranges stay static; a move above <see cref="LabDefinition.EffectiveMax"/> (the product limit
/// <c>N x R</c>, R5) stops at it through <see cref="ProductStop"/>.
/// </summary>
public static class Lab07Controls
{
    /// <summary>
    /// The points ladder, 1..1 000 000 (19 rungs): the 1-2-5 ladder. The default 20 000, the
    /// curated sizes, the N* probes' sizes (100 000, 200 000, 500 000, 1 000 000 and their
    /// <c>n</c> 100, 200, 500, 1 000) and the product limit's maximum at each
    /// <see cref="ReplicatesLadder"/> rung of 5 or more (1 000 000, 500 000, 250 000 stops on
    /// 200 000, 100 000, 50 000, 25 000 stops on 20 000, 10 000, 5 000) are rungs or stop on one.
    /// </summary>
    public static IReadOnlyList<double> PointsLadder { get; } =
    [
        1, 2, 5, 10, 20, 50, 100, 200, 500, 1_000, 2_000, 5_000, 10_000, 20_000, 50_000, 100_000, 200_000, 500_000,
        1_000_000,
    ];

    /// <summary>
    /// The replicates ladder, 1..1 000 (10 rungs): the 1-2-5 ladder. The default 5 and the curated
    /// sizes are rungs.
    /// </summary>
    public static IReadOnlyList<double> ReplicatesLadder { get; } =
    [
        1, 2, 5, 10, 20, 50, 100, 200, 500, 1_000,
    ];

    private static readonly Dictionary<string, ControlSpec> Specs = new(StringComparer.Ordinal)
    {
        [Lab07.PointsId] = new(1, 3, 0, PointsLadder),
        [Lab07.EstimatorId] = new(1, 1, 0, null),
        [Lab07.ReplicatesId] = new(1, 3, 0, ReplicatesLadder),
    };

    // Declared after Specs and the ladders, which it reads when the class initialises.
    private static readonly LabControlTable Table = new(Lab07.Definition, Specs);

    /// <summary>The control spec of parameter <paramref name="id"/>; an unknown id throws.</summary>
    public static ControlSpec Spec(string id) => Table.Spec(id);

    /// <summary>
    /// The kind of control of parameter <paramref name="id"/>: the estimator a segmented control,
    /// both sizes sliders. An unknown id throws.
    /// </summary>
    public static Lab07ControlKind Kind(string id) =>
        Lab07.Definition.Parameter(id).Kind == ParameterKind.Choice ? Lab07ControlKind.Segmented : Lab07ControlKind.Slider;

    /// <summary>
    /// The range labels under the slider of <paramref name="id"/>: its static min and max, in the
    /// plain number format. They never follow the product limit (rule 4).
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
    /// not handle; see <see cref="LabControls.NextValue"/>. The product stop is not applied here:
    /// see <see cref="ProductStop"/> (End returns the static maximum).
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

    /// <summary>
    /// The largest value <paramref name="id"/> may take with the other parameters as in
    /// <paramref name="values"/> (R5): <see cref="LabDefinition.EffectiveMax"/> of
    /// <see cref="Lab07.Definition"/>, so <c>n</c> at most <c>floor(5 000 000 / R)</c> and
    /// <c>reps</c> at most <c>floor(5 000 000 / N)</c>, each within its static range.
    /// </summary>
    public static double EffectiveMax(string id, ParameterValues values) =>
        Lab07.Definition.EffectiveMax(id, values);

    /// <summary>
    /// The product stop (UX-15; spec Q-024, rule 4, R5) for a key or drag on <paramref name="id"/>
    /// from <paramref name="current"/> towards <paramref name="proposed"/>, with the other
    /// parameters as in <paramref name="values"/>; see <see cref="LabControls.ProductStop"/> over
    /// <see cref="EffectiveMax"/>: it lands on the largest rung at or below the effective maximum
    /// (at R 200 the N stop is 20 000, below the limit's 25 000). The estimator, outside the
    /// product limit, is returned unchanged.
    /// </summary>
    public static ControlStop ProductStop(string id, double current, double proposed, ParameterValues values) =>
        Table.ProductStop(id, current, proposed, values);
}
