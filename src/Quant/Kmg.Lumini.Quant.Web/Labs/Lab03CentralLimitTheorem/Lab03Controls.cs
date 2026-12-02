using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>The kind of control a LAB03 parameter is shown as (spec Q-014, Contracts).</summary>
public enum Lab03ControlKind
{
    /// <summary>A range slider with an editable field (a real or integer parameter).</summary>
    Slider,

    /// <summary>A segmented control, a radio group (the distribution, what the histogram shows).</summary>
    Segmented,
}

/// <summary>
/// LAB03's controls (spec Q-014, Contracts and rule 4): a <see cref="ControlSpec"/> per parameter
/// id of <see cref="Lab03.Definition"/>, the kind of control each one is, its static range labels,
/// and the moves of a slider forwarded to <see cref="LabControls"/> through a
/// <see cref="LabControlTable"/> (spec Q-019). The catalogue rows move as
/// LAB01's; <c>n</c> moves on <see cref="ObservationsLadder"/> (every integer up to 50, so a drag
/// from 1 to 50 passes each one) and <c>reps</c> on <see cref="ReplicatesLadder"/>. The slider
/// ranges stay static; a move above <see cref="LabDefinition.EffectiveMax"/> (the product limit
/// <c>n x R</c>) stops at it through <see cref="ProductStop"/>. Choice parameters get a one-step
/// spec too, so every parameter id has one.
/// </summary>
public static class Lab03Controls
{
    /// <summary>
    /// The observations ladder, 1..500 (62 rungs): every integer 1..50, then 60, 70, 80, 90, 100,
    /// 120, 150, 200, 250, 300, 400, 500. The maximum the product limit gives at each
    /// <see cref="ReplicatesLadder"/> rung of 4 000 or more (500, 400, 200, 100) is a rung.
    /// </summary>
    public static IReadOnlyList<double> ObservationsLadder { get; } =
    [
        .. Enumerable.Range(1, 50).Select(n => (double)n),
        60, 70, 80, 90, 100, 120, 150, 200, 250, 300, 400, 500,
    ];

    /// <summary>
    /// The replicates ladder, 1..20 000 (15 rungs): LAB01's 1-2-5 ladder with 4 000 - the default
    /// and the product limit's maximum at <c>n = 500</c> - as a rung.
    /// </summary>
    public static IReadOnlyList<double> ReplicatesLadder { get; } =
    [
        1, 2, 5, 10, 20, 50, 100, 200, 500, 1_000, 2_000, 4_000, 5_000, 10_000, 20_000,
    ];

    private static readonly Dictionary<string, ControlSpec> Specs = new(StringComparer.Ordinal)
    {
        [Lab03.DistributionId] = new(1, 1, 0, null),
        [Lab03.MuId] = new(0.1, 1, 1, null),
        [Lab03.SigmaId] = new(0.05, 0.5, 2, null),
        [Lab03.AId] = new(0.1, 1, 1, null),
        [Lab03.BId] = new(0.1, 1, 1, null),
        [Lab03.ExponentialRateId] = new(0.05, 0.5, 2, null),
        [Lab03.TrialsId] = new(1, 10, 0, null),
        [Lab03.ProbabilityId] = new(0.01, 0.1, 2, null),
        [Lab03.PoissonRateId] = new(0.1, 1, 1, null),
        [Lab03.ObservationsId] = new(1, 5, 0, ObservationsLadder),
        [Lab03.ReplicatesId] = new(1, 3, 0, ReplicatesLadder),
        [Lab03.ShowId] = new(1, 1, 0, null),
    };

    private static readonly LabControlTable Table = new(Lab03.Definition, Specs);

    /// <summary>The control spec of parameter <paramref name="id"/>; an unknown id throws.</summary>
    public static ControlSpec Spec(string id) => Table.Spec(id);

    /// <summary>
    /// The kind of control of parameter <paramref name="id"/>: every choice (the distribution,
    /// <c>show</c>) a segmented control, every number a slider. An unknown id throws.
    /// </summary>
    public static Lab03ControlKind Kind(string id) =>
        Lab03.Definition.Parameter(id).Kind == ParameterKind.Choice ? Lab03ControlKind.Segmented : Lab03ControlKind.Slider;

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
    /// not handle; see <see cref="LabControls.NextValue"/>. Neither the Uniform stop nor the
    /// product stop is applied here: see <see cref="UniformStop"/> and <see cref="ProductStop"/>
    /// (End returns the static maximum).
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
    /// The Uniform stop (UX-15, DEC-29) for a key or drag on <paramref name="id"/>, one end of a
    /// <see cref="Constraint"/> of LAB03 (<c>a</c> or <c>b</c>); see
    /// <see cref="LabControls.UniformStop"/>. A parameter outside every constraint is returned
    /// unchanged.
    /// </summary>
    public static ControlStop UniformStop(string id, double current, double proposed, double other) =>
        Table.UniformStop(id, current, proposed, other);

    /// <summary>
    /// The largest value <paramref name="id"/> may take with the other parameters as in
    /// <paramref name="values"/> (R4): <see cref="LabDefinition.EffectiveMax"/> of
    /// <see cref="Lab03.Definition"/>, so <c>n</c> at most <c>floor(2 000 000 / R)</c> and
    /// <c>reps</c> at most <c>floor(2 000 000 / n)</c>, each within its static range.
    /// </summary>
    public static double EffectiveMax(string id, ParameterValues values) =>
        Lab03.Definition.EffectiveMax(id, values);

    /// <summary>
    /// The product stop (UX-15; spec Q-014, rule 4) for a key or drag on <paramref name="id"/>
    /// from <paramref name="current"/> towards <paramref name="proposed"/>, with the other
    /// parameters as in <paramref name="values"/>; see <see cref="LabControls.ProductStop"/> over
    /// <see cref="EffectiveMax"/>. A parameter outside the product limit is returned unchanged,
    /// since its effective maximum is its static one.
    /// </summary>
    public static ControlStop ProductStop(string id, double current, double proposed, ParameterValues values) =>
        Table.ProductStop(id, current, proposed, values);
}
