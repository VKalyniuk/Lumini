using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// LAB06's controls (spec Q-022, *The panel* and rule 4; DEC-144): a <see cref="ControlSpec"/> per
/// parameter id of <see cref="Lab06.Definition"/>, its static range labels, and the moves of a
/// slider forwarded to <see cref="LabControls"/> through a <see cref="LabControlTable"/> (spec
/// Q-019). Every LAB06 parameter is a slider: p moves on a 0.01 grid with a 0.1 page, K on
/// <see cref="StepsLadder"/> and M on <see cref="PathsLadder"/>, each a page of 5 rungs. The slider
/// ranges stay static; a move above <see cref="LabDefinition.EffectiveMax"/> (the product limit
/// <c>K x M</c>, R4) stops on the largest rung at or below it through <see cref="ProductStop"/>.
/// </summary>
public static class Lab06Controls
{
    /// <summary>
    /// The steps ladder, 1..10 000 (53 rungs; DEC-144): every integer 1..20, then 25, 30, 40, 50,
    /// 60, 70, 80, 90, 100, 120, 150, 200, 250, 300, 400, 500, 600, 700, 800, 900, 1 000, 1 200,
    /// 1 500, 2 000, 2 500, 3 000, 4 000, 5 000, 6 000, 7 000, 8 000, 9 000, 10 000. The default
    /// 500, the N* probes' sizes (200, 500, 1 000, 2 000, 4 000) and the curated sizes are rungs.
    /// </summary>
    public static IReadOnlyList<double> StepsLadder { get; } =
    [
        .. Enumerable.Range(1, 20).Select(k => (double)k),
        25, 30, 40, 50, 60, 70, 80, 90, 100, 120, 150, 200, 250, 300, 400, 500, 600, 700, 800, 900,
        1_000, 1_200, 1_500, 2_000, 2_500, 3_000, 4_000, 5_000, 6_000, 7_000, 8_000, 9_000, 10_000,
    ];

    /// <summary>
    /// The paths ladder, 1..5 000 (37 rungs; DEC-144): every integer 1..10, then 20, 30, 40, 50,
    /// 60, 70, 80, 90, 100, 120, 150, 200, 250, 300, 400, 500, 600, 700, 800, 1 000, 1 200, 1 500,
    /// 2 000, 2 500, 3 000, 4 000, 5 000. The default 200 and the curated sizes are rungs (DEC-151).
    /// </summary>
    public static IReadOnlyList<double> PathsLadder { get; } =
    [
        .. Enumerable.Range(1, 10).Select(m => (double)m),
        20, 30, 40, 50, 60, 70, 80, 90, 100, 120, 150, 200, 250, 300, 400, 500, 600, 700, 800,
        1_000, 1_200, 1_500, 2_000, 2_500, 3_000, 4_000, 5_000,
    ];

    private static readonly Dictionary<string, ControlSpec> Specs = new(StringComparer.Ordinal)
    {
        [Lab06.UpProbabilityId] = new(0.01, 0.1, 2, null),
        [Lab06.StepsId] = new(1, 5, 0, StepsLadder),
        [Lab06.PathsId] = new(1, 5, 0, PathsLadder),
    };

    // Declared after Specs and the ladders, which it reads when the class initialises.
    private static readonly LabControlTable Table = new(Lab06.Definition, Specs);

    /// <summary>The control spec of parameter <paramref name="id"/>; an unknown id throws.</summary>
    public static ControlSpec Spec(string id) => Table.Spec(id);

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

    /// <summary>The value a drag of <paramref name="id"/> to slider <paramref name="position"/> gives; see <see cref="LabControls.DragValue"/>.</summary>
    public static double DragValue(string id, double position) => Table.DragValue(id, position);

    /// <summary>
    /// The largest value <paramref name="id"/> may take with the other parameters as in
    /// <paramref name="values"/> (R4): <see cref="LabDefinition.EffectiveMax"/> of
    /// <see cref="Lab06.Definition"/>, so K at most <c>floor(5 000 000 / M)</c> and M at most
    /// <c>floor(5 000 000 / K)</c>, each within its static range.
    /// </summary>
    public static double EffectiveMax(string id, ParameterValues values) =>
        Lab06.Definition.EffectiveMax(id, values);

    /// <summary>
    /// The product stop (UX-15; spec Q-022, rule 4, R4) for a key or drag on <paramref name="id"/>
    /// from <paramref name="current"/> towards <paramref name="proposed"/>, with the other
    /// parameters as in <paramref name="values"/>; see <see cref="LabControls.ProductStop"/> over
    /// <see cref="EffectiveMax"/>: it lands on the largest rung at or below the effective maximum
    /// (at M 600 the K stop is 8 000, below the limit's 8 333). p, outside the product limit, is
    /// returned unchanged.
    /// </summary>
    public static ControlStop ProductStop(string id, double current, double proposed, ParameterValues values) =>
        Table.ProductStop(id, current, proposed, values);
}
