using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>The kind of control a LAB13 parameter is shown as (spec Q-064, *The panel*).</summary>
public enum Lab13ControlKind
{
    /// <summary>A range slider with an editable field (a real or integer parameter).</summary>
    Slider,

    /// <summary>A select (the family, one option per choice).</summary>
    Select,

    /// <summary>A checkbox (the independent pair and the ellipses; <see cref="Lab13Controls.CheckedIndex"/> is checked).</summary>
    Checkbox,
}

/// <summary>
/// LAB13's controls (spec Q-064, *The panel*): a <see cref="ControlSpec"/> per parameter id of
/// <see cref="Lab13.Definition"/>, the kind of control each one is, its static range labels, and
/// the moves of a slider forwarded to <see cref="LabControls"/> through a
/// <see cref="LabControlTable"/> (spec Q-019). The family is a select with four options; rho moves
/// by 0.01 with a page of 0.1; sigma_x and sigma_y by 0.01 with a page of 0.25; n on
/// <see cref="PointsLadder"/> (a page of 3 rungs); x0 by 0.05 with a page of 0.5. The two switches
/// are checkboxes, the independent pair checked at <c>z = on</c> (index 1), the ellipses at
/// <c>ellipse = on</c> (index 0). The choices get a one-step spec too, so every parameter id has
/// one. LAB13 has no constraint and no product limit, so a slider never stops short of its static
/// range; the panel disables rho for the parabola and the switches outside the normal family
/// (LAB13-4) without changing their specs.
/// </summary>
public static class Lab13Controls
{
    /// <summary>
    /// The points ladder, 2..5 000 (11 rungs): 2, 5, 10, 20, 50, 100, 200, 500, 1 000, 2 000,
    /// 5 000. The default 500 and the 20 that <c>try-small-sample</c> names are rungs.
    /// </summary>
    public static IReadOnlyList<double> PointsLadder { get; } =
    [
        2, 5, 10, 20, 50, 100, 200, 500, 1_000, 2_000, 5_000,
    ];

    private static readonly Dictionary<string, ControlSpec> Specs = new(StringComparer.Ordinal)
    {
        [Lab13.FamilyId] = new(1, 1, 0, null),
        [Lab13.CorrelationId] = new(0.01, 0.1, 2, null),
        [Lab13.ScaleXId] = new(0.01, 0.25, 2, null),
        [Lab13.ScaleYId] = new(0.01, 0.25, 2, null),
        [Lab13.PointsId] = new(1, 3, 0, PointsLadder),
        [Lab13.SliceCentreId] = new(0.05, 0.5, 2, null),
        [Lab13.IndependentId] = new(1, 1, 0, null),
        [Lab13.EllipseId] = new(1, 1, 0, null),
    };

    // Declared after Specs and the ladder, which it reads when the class initialises.
    private static readonly LabControlTable Table = new(Lab13.Definition, Specs);

    /// <summary>The control spec of parameter <paramref name="id"/>; an unknown id throws.</summary>
    public static ControlSpec Spec(string id) => Table.Spec(id);

    /// <summary>
    /// The kind of control of parameter <paramref name="id"/>: the family a select, the two views
    /// checkboxes, every number a slider. An unknown id throws.
    /// </summary>
    public static Lab13ControlKind Kind(string id)
    {
        Spec(id);
        if (string.Equals(id, Lab13.FamilyId, StringComparison.Ordinal))
        {
            return Lab13ControlKind.Select;
        }

        return Lab13.Definition.Parameter(id).Kind == ParameterKind.Choice ? Lab13ControlKind.Checkbox : Lab13ControlKind.Slider;
    }

    /// <summary>
    /// The choice index a checkbox of parameter <paramref name="id"/> shows checked:
    /// <see cref="Lab13.IndependentOn"/> for the independent pair, <see cref="Lab13.EllipseOn"/> for
    /// the ellipses. An id that is not a checkbox throws.
    /// </summary>
    public static int CheckedIndex(string id) => id switch
    {
        Lab13.IndependentId => Lab13.IndependentOn,
        Lab13.EllipseId => Lab13.EllipseOn,
        _ => throw new ArgumentOutOfRangeException(nameof(id), id, "Not a LAB13 checkbox."),
    };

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
