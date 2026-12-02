using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// LAB01's controls (spec Q-006, Parameters and controls; UX-10..16, A11Y-02): a
/// <see cref="ControlSpec"/> per parameter id, the 1-2-5 ladder of the sample size, the nine
/// playback speeds, and the moves of a slider - a key (<see cref="NextValue"/>), a drag
/// (<see cref="DragValue"/>) and the Uniform stop (<see cref="UniformStop"/>). Ranges come from
/// <see cref="Lab01.Definition"/>. Choice parameters get a one-step spec too, so every parameter
/// id has one. The moves forward to <see cref="LabControls"/> (spec Q-011) through a
/// <see cref="LabControlTable"/> (spec Q-019).
/// </summary>
public static class Lab01Controls
{
    /// <summary>The sample-size ladder: 1, 2, 5, 10, ..., 50 000, 100 000 (16 rungs).</summary>
    public static IReadOnlyList<double> SampleSizeLadder { get; } =
    [
        1, 2, 5, 10, 20, 50, 100, 200, 500, 1_000, 2_000, 5_000, 10_000, 20_000, 50_000, 100_000,
    ];

    /// <summary>The nine playback speeds, 0.25x to 64x (DEC-27); the same list as <see cref="Playback.Speeds"/>.</summary>
    public static IReadOnlyList<double> SpeedLadder => Playback.Speeds;

    private static readonly Dictionary<string, ControlSpec> Specs = new(StringComparer.Ordinal)
    {
        [Lab01.DistributionId] = new(1, 1, 0, null),
        [Lab01.MuId] = new(0.1, 1, 1, null),
        [Lab01.SigmaId] = new(0.05, 0.5, 2, null),
        [Lab01.AId] = new(0.1, 1, 1, null),
        [Lab01.BId] = new(0.1, 1, 1, null),
        [Lab01.ExponentialRateId] = new(0.05, 0.5, 2, null),
        [Lab01.TrialsId] = new(1, 10, 0, null),
        [Lab01.ProbabilityId] = new(0.01, 0.1, 2, null),
        [Lab01.PoissonRateId] = new(0.1, 1, 1, null),
        [Lab01.SampleSizeId] = new(1, 3, 0, SampleSizeLadder),
        [Lab01.BinsId] = new(1, 10, 0, null),
        [Lab01.YAxisId] = new(1, 1, 0, null),
    };

    private static readonly LabControlTable Table = new(Lab01.Definition, Specs);

    /// <summary>The control spec of parameter <paramref name="id"/>; an unknown id throws.</summary>
    public static ControlSpec Spec(string id) => Table.Spec(id);

    /// <summary>How many positions the slider of <paramref name="id"/> has: rungs, or grid values from min to max.</summary>
    public static int SliderPositions(string id) => Table.SliderPositions(id);

    /// <summary>
    /// The value at slider position <paramref name="index"/> of <paramref name="id"/>; see
    /// <see cref="LabControls.SliderValue"/>.
    /// </summary>
    public static double SliderValue(string id, int index) => Table.SliderValue(id, index);

    /// <summary>
    /// The slider position of <paramref name="id"/> that shows <paramref name="value"/>; see
    /// <see cref="LabControls.PositionOf"/>.
    /// </summary>
    public static int PositionOf(string id, double value) => Table.PositionOf(id, value);

    /// <summary>
    /// The value a slider key moves <paramref name="value"/> to, or null for a key the slider does
    /// not handle; see <see cref="LabControls.NextValue"/>. From an off-grid value a move goes to
    /// the next grid value in its direction: <c>mu</c> 0.37 goes up to 0.4 and down to 0.3, Page
    /// Up to 1.3; <c>n</c> 3 000 goes up to 5 000 and down to 2 000, Page Up to 20 000. The
    /// Uniform stop is not applied here: see <see cref="UniformStop"/>.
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

    /// <summary>
    /// The value a drag of <paramref name="id"/> to slider <paramref name="position"/> gives; see
    /// <see cref="LabControls.DragValue"/>.
    /// </summary>
    public static double DragValue(string id, double position) => Table.DragValue(id, position);

    /// <summary>
    /// The Uniform stop (UX-15, DEC-29) for a key or drag on <paramref name="id"/>, one end of a
    /// <see cref="Constraint"/> of LAB01 (<c>a</c> or <c>b</c>), moving from
    /// <paramref name="current"/> towards <paramref name="proposed"/> while the other end holds
    /// <paramref name="other"/>; see <see cref="LabControlTable.UniformStop"/>. A parameter outside
    /// every constraint is returned unchanged.
    /// </summary>
    public static ControlStop UniformStop(string id, double current, double proposed, double other) =>
        Table.UniformStop(id, current, proposed, other);
}
