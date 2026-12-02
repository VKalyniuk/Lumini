using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// LAB05's controls (spec Q-020, Contracts and rule 4; DEC-119): a <see cref="ControlSpec"/> per
/// parameter id of <see cref="Lab05.Definition"/>, its static range labels, and the moves of a
/// slider forwarded to <see cref="LabControls"/> through a <see cref="LabControlTable"/> (spec
/// Q-019). Every LAB05 parameter is a slider: mu0 and mu move on a 0.05 grid, sigma by 0.05 with a
/// 0.5 page, <c>n</c> on <see cref="ObservationsLadder"/> (LAB03's), <c>alpha</c> on
/// <see cref="AlphaLadder"/>, <c>reps</c> on <see cref="ReplicatesLadder"/> and the family size m by
/// 1 with a page of 10. The slider ranges stay static; a move above
/// <see cref="LabDefinition.EffectiveMax"/> (the product limit <c>n x R</c>, R5) stops at it through
/// <see cref="ProductStop"/>.
/// </summary>
public static class Lab05Controls
{
    /// <summary>
    /// The observations ladder, 1..500 (62 rungs): LAB03's, every integer 1..50, then 60, 70, 80,
    /// 90, 100, 120, 150, 200, 250, 300, 400, 500. The N* probes' sizes (10, 20, 50, 100, 200) and
    /// the product limit's maximum at each <see cref="ReplicatesLadder"/> rung of 4 000 or more
    /// (500, 400, 200) are rungs.
    /// </summary>
    public static IReadOnlyList<double> ObservationsLadder { get; } = Lab03Controls.ObservationsLadder;

    /// <summary>
    /// The significance-level ladder, 0.001..0.5 (44 rungs; DEC-119): 0.001..0.009 by 0.001,
    /// 0.010..0.100 by 0.005, 0.11..0.20 by 0.01, 0.25..0.50 by 0.05. Each rung is the double
    /// nearest its literal, rounded per segment, because <see cref="LabControls.DragValue"/>
    /// returns the rung unrounded and an accumulated 0.015000000000000001 would reach the field
    /// and the link.
    /// </summary>
    public static IReadOnlyList<double> AlphaLadder { get; } =
    [
        .. Enumerable.Range(0, 9).Select(i => Math.Round(0.001 + (i * 0.001), 3)),
        .. Enumerable.Range(0, 19).Select(i => Math.Round(0.010 + (i * 0.005), 3)),
        .. Enumerable.Range(0, 10).Select(i => Math.Round(0.11 + (i * 0.01), 2)),
        .. Enumerable.Range(0, 6).Select(i => Math.Round(0.25 + (i * 0.05), 2)),
    ];

    /// <summary>
    /// The replicates ladder, 1..10 000 (14 rungs; DEC-119): LAB01's 1-2-5 ladder with 4 000 - the
    /// product limit's maximum at <c>n = 500</c> - as a rung, up to 10 000.
    /// </summary>
    public static IReadOnlyList<double> ReplicatesLadder { get; } =
    [
        1, 2, 5, 10, 20, 50, 100, 200, 500, 1_000, 2_000, 4_000, 5_000, 10_000,
    ];

    private static readonly Dictionary<string, ControlSpec> Specs = new(StringComparer.Ordinal)
    {
        [Lab05.Mu0Id] = new(0.05, 0.5, 2, null),
        [Lab05.MuId] = new(0.05, 0.5, 2, null),
        [Lab05.SigmaId] = new(0.05, 0.5, 2, null),
        [Lab05.ObservationsId] = new(1, 5, 0, ObservationsLadder),
        [Lab05.AlphaId] = new(1, 5, 3, AlphaLadder),
        [Lab05.ReplicatesId] = new(1, 3, 0, ReplicatesLadder),
        [Lab05.FamilySizeId] = new(1, 10, 0, null),
    };

    // Declared after Specs and the ladders, which it reads when the class initialises.
    private static readonly LabControlTable Table = new(Lab05.Definition, Specs);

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
    /// <paramref name="values"/> (R5): <see cref="LabDefinition.EffectiveMax"/> of
    /// <see cref="Lab05.Definition"/>, so <c>n</c> at most <c>floor(2 000 000 / R)</c> and
    /// <c>reps</c> at most <c>floor(2 000 000 / n)</c>, each within its static range.
    /// </summary>
    public static double EffectiveMax(string id, ParameterValues values) =>
        Lab05.Definition.EffectiveMax(id, values);

    /// <summary>
    /// The product stop (UX-15; spec Q-020, rule 4, R5) for a key or drag on <paramref name="id"/>
    /// from <paramref name="current"/> towards <paramref name="proposed"/>, with the other
    /// parameters as in <paramref name="values"/>; see <see cref="LabControls.ProductStop"/> over
    /// <see cref="EffectiveMax"/>. A parameter outside the product limit is returned unchanged,
    /// since its effective maximum is its static one.
    /// </summary>
    public static ControlStop ProductStop(string id, double current, double proposed, ParameterValues values) =>
        Table.ProductStop(id, current, proposed, values);
}
