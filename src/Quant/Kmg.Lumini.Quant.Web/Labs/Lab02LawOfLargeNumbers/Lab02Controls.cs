using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Parameters;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>The kind of control a LAB02 parameter is shown as (spec Q-011, Parameters and controls).</summary>
public enum Lab02ControlKind
{
    /// <summary>A range slider with an editable field (a real or integer parameter).</summary>
    Slider,

    /// <summary>A segmented control, a radio group (the distribution, the x-axis).</summary>
    Segmented,

    /// <summary>A checkbox (the band, choice index 0 is checked).</summary>
    Checkbox,
}

/// <summary>
/// LAB02's controls (spec Q-011, Parameters and controls; DEC-48, DEC-50): a
/// <see cref="ControlSpec"/> per parameter id of <see cref="Lab02.Definition"/>, the kind of
/// control each one is, its range labels, whether the band can be selected, and the moves of a
/// slider forwarded to <see cref="LabControls"/> through a <see cref="LabControlTable"/> (spec
/// Q-019). The catalogue rows move as LAB01's; the Cauchy
/// location <c>x0</c> moves as <c>mu</c> and the scale <c>gamma</c> as <c>sigma</c>; <c>n</c> is
/// LAB01's 1-2-5 ladder; <c>seqs</c> moves by 1, a Page key by 5. Choice parameters get a
/// one-step spec too, so every parameter id has one.
/// </summary>
public static class Lab02Controls
{
    /// <summary>The observations ladder: LAB01's sample-size ladder, 1, 2, 5, ..., 100 000 (16 rungs).</summary>
    public static IReadOnlyList<double> ObservationsLadder => Lab01Controls.SampleSizeLadder;

    private static readonly Dictionary<string, ControlSpec> Specs = new(StringComparer.Ordinal)
    {
        [Lab02.DistributionId] = new(1, 1, 0, null),
        [Lab02.MuId] = new(0.1, 1, 1, null),
        [Lab02.SigmaId] = new(0.05, 0.5, 2, null),
        [Lab02.AId] = new(0.1, 1, 1, null),
        [Lab02.BId] = new(0.1, 1, 1, null),
        [Lab02.ExponentialRateId] = new(0.05, 0.5, 2, null),
        [Lab02.TrialsId] = new(1, 10, 0, null),
        [Lab02.ProbabilityId] = new(0.01, 0.1, 2, null),
        [Lab02.PoissonRateId] = new(0.1, 1, 1, null),
        [Lab02.CauchyLocationId] = new(0.1, 1, 1, null),
        [Lab02.CauchyScaleId] = new(0.05, 0.5, 2, null),
        [Lab02.ObservationsId] = new(1, 3, 0, ObservationsLadder),
        [Lab02.SequencesId] = new(1, 5, 0, null),
        [Lab02.XAxisId] = new(1, 1, 0, null),
        [Lab02.BandId] = new(1, 1, 0, null),
    };

    private static readonly LabControlTable Table = new(Lab02.Definition, Specs);

    /// <summary>The control spec of parameter <paramref name="id"/>; an unknown id throws.</summary>
    public static ControlSpec Spec(string id) => Table.Spec(id);

    /// <summary>
    /// The kind of control of parameter <paramref name="id"/>: the band is a checkbox, every other
    /// choice a segmented control, every number a slider. An unknown id throws.
    /// </summary>
    public static Lab02ControlKind Kind(string id)
    {
        var parameter = Lab02.Definition.Parameter(id);
        if (string.Equals(id, Lab02.BandId, StringComparison.Ordinal))
        {
            return Lab02ControlKind.Checkbox;
        }

        return parameter.Kind == ParameterKind.Choice ? Lab02ControlKind.Segmented : Lab02ControlKind.Slider;
    }

    /// <summary>The range labels under the slider of <paramref name="id"/>: its min and max, in the plain number format.</summary>
    public static (string Min, string Max) RangeLabels(string id) => Table.RangeLabels(id);

    /// <summary>
    /// Whether the band checkbox can be selected under distribution choice index
    /// <paramref name="distribution"/>, and why not: it is selectable wherever the band applies
    /// (every distribution but Cauchy); under Cauchy it is shown but not selectable, with
    /// <see cref="Lab02Text.BandUnavailable"/>.
    /// </summary>
    public static (bool Selectable, string? Reason) Band(int distribution, Lab02Text lab02)
    {
        ArgumentNullException.ThrowIfNull(lab02);
        var applies = Lab02.Definition.Parameter(Lab02.BandId).AppliesWhen is not { } when
            || when.ChoiceIndexes.Contains(distribution);
        return applies ? (true, null) : (false, lab02.BandUnavailable);
    }

    /// <summary>How many positions the slider of <paramref name="id"/> has; see <see cref="LabControls.SliderPositions"/>.</summary>
    public static int SliderPositions(string id) => Table.SliderPositions(id);

    /// <summary>The value at slider position <paramref name="index"/> of <paramref name="id"/>; see <see cref="LabControls.SliderValue"/>.</summary>
    public static double SliderValue(string id, int index) => Table.SliderValue(id, index);

    /// <summary>The slider position of <paramref name="id"/> that shows <paramref name="value"/>; see <see cref="LabControls.PositionOf"/>.</summary>
    public static int PositionOf(string id, double value) => Table.PositionOf(id, value);

    /// <summary>
    /// The value a slider key moves <paramref name="value"/> to, or null for a key the slider does
    /// not handle; see <see cref="LabControls.NextValue"/>. The Uniform stop is not applied here:
    /// see <see cref="UniformStop"/>.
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
    /// <see cref="Constraint"/> of LAB02 (<c>a</c> or <c>b</c>); see
    /// <see cref="LabControls.UniformStop"/>. A parameter outside every constraint is returned
    /// unchanged.
    /// </summary>
    public static ControlStop UniformStop(string id, double current, double proposed, double other) =>
        Table.UniformStop(id, current, proposed, other);
}
