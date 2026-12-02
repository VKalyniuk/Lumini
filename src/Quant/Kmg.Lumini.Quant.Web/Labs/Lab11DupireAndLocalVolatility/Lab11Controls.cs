using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// LAB11's controls (spec Q-038, *The panel and checks*): a <see cref="ControlSpec"/> per parameter
/// id of <see cref="Lab11.Definition"/>, its static range labels, and the moves of a slider
/// forwarded to <see cref="LabControls"/> through a <see cref="LabControlTable"/> (spec Q-019).
/// sigma0 is stored as a fraction and shown in percent at <see cref="ControlSpec.DisplayScale"/> 100
/// with the unit "%" (spec Q-044), moving by 1 % with a page of 5 %; the skew, the curvature and
/// the term slope by 0.05 with a page of 0.1; the noise by 0.001 with a page of 0.005; the
/// smoothing by 0.5 with a page of 1; T* by 0.04 from 0.02, the quote maturities (DEC-334), with a
/// page of 0.2, its keys and drags moving on those stops. The surface is the segmented selector above the stage with a one-step spec. LAB11
/// has no constraint and no product limit, so a slider never stops short of its static range.
/// </summary>
public static class Lab11Controls
{
    /// <summary>What a stored fraction is multiplied by to show it in percent.</summary>
    public const double PercentScale = 100;

    /// <summary>The unit after a value shown in percent.</summary>
    public const string PercentUnit = "%";

    private static readonly Dictionary<string, ControlSpec> Specs = new(StringComparer.Ordinal)
    {
        [Lab11.BaseVolatilityId] = new(0.01, 0.05, 2, null, PercentScale, PercentUnit),
        [Lab11.SkewId] = new(0.05, 0.1, 2, null),
        [Lab11.CurvatureId] = new(0.05, 0.1, 2, null),
        [Lab11.TermSlopeId] = new(0.05, 0.1, 2, null),
        [Lab11.NoiseId] = new(0.001, 0.005, 3, null),
        [Lab11.SmoothingId] = new(0.5, 1, 1, null),
        [Lab11.SliceMaturityId] = new(0.04, 0.2, 2, null),
        [Lab11.SurfaceId] = new(1, 1, 0, null),
    };

    // Declared after Specs, which it reads when the class initialises.
    private static readonly LabControlTable Table = new(Lab11.Definition, Specs);

    /// <summary>The panel's slider parameter ids, in definition order: every parameter but the surface.</summary>
    public static IReadOnlyList<string> SliderParameterIds { get; } =
    [
        Lab11.BaseVolatilityId, Lab11.SkewId, Lab11.CurvatureId, Lab11.TermSlopeId, Lab11.NoiseId, Lab11.SmoothingId,
        Lab11.SliceMaturityId,
    ];

    /// <summary>The control spec of parameter <paramref name="id"/>; an unknown id throws.</summary>
    public static ControlSpec Spec(string id) => Table.Spec(id);

    /// <summary>
    /// The range labels under the slider of <paramref name="id"/>: its static min and max as its
    /// spec shows them, in percent for sigma0 ("5 %", "60 %").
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
    /// not handle; see <see cref="LabControls.NextValue"/>. T*'s stops start at 0.02, off the grid of
    /// whole steps <see cref="LabControls.NextValue"/> moves on, so T* moves by stops: one per arrow,
    /// a page of 5 (0.2), from the stop of <paramref name="value"/> (<see cref="SliceMaturityStop"/>).
    /// </summary>
    public static double? NextValue(string id, double value, string key)
    {
        ArgumentNullException.ThrowIfNull(key);
        if (!string.Equals(id, Lab11.SliceMaturityId, StringComparison.Ordinal))
        {
            return Table.NextValue(id, value, key);
        }

        var spec = Spec(id);
        var stops = (int)Math.Round(spec.PageStep / spec.Step);
        var index = Lab11Grid.QuoteMaturityIndexOf(value);
        int? next = key switch
        {
            "ArrowUp" or "ArrowRight" => index + 1,
            "ArrowDown" or "ArrowLeft" => index - 1,
            "PageUp" => index + stops,
            "PageDown" => index - stops,
            "Home" => 0,
            "End" => SliderPositions(id) - 1,
            _ => null,
        };
        return next is { } stop ? SliderValue(id, stop) : null;
    }

    /// <summary>
    /// The T* stop for <paramref name="value"/> (R4, DEC-334): the slider value at the index of the
    /// nearest quote maturity, <c>LabControls.SliderValue(spec, 0.02, 1.98,
    /// Lab11Grid.QuoteMaturityIndexOf(value))</c>, so a snapped value is the decimal 0.02 + 0.04 m.
    /// </summary>
    public static double SliceMaturityStop(double value) =>
        SliderValue(Lab11.SliceMaturityId, Lab11Grid.QuoteMaturityIndexOf(value));

    /// <summary>The slider key split into its name and its <c>Repeat+</c> flag; see <see cref="LabControls.SplitRepeat"/>.</summary>
    public static (string Key, bool Repeat) SplitRepeat(string key) => LabControls.SplitRepeat(key);

    /// <summary>Whether a slider key takes the drag path; see <see cref="LabControls.KeyTakesDragPath"/>.</summary>
    public static bool KeyTakesDragPath(ParameterKind kind, bool repeat) =>
        LabControls.KeyTakesDragPath(kind, repeat);

    /// <summary>The option an arrow key moves the surface selector to; see <see cref="LabControls.NextChoice"/>.</summary>
    public static int? NextChoice(int current, int count, string key) =>
        LabControls.NextChoice(current, count, key);

    /// <summary>
    /// The value a drag of <paramref name="id"/> to slider <paramref name="position"/> gives; see
    /// <see cref="LabControls.DragValue"/>. T* snaps to its nearest stop (<see cref="SliceMaturityStop"/>).
    /// </summary>
    public static double DragValue(string id, double position) =>
        string.Equals(id, Lab11.SliceMaturityId, StringComparison.Ordinal)
            ? SliceMaturityStop(position)
            : Table.DragValue(id, position);
}
