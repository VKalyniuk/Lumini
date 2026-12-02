using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// LAB15's controls (spec Q-069, *The panel*; the Paths tab's, spec Q-070, *The panel and
/// readouts*): a <see cref="ControlSpec"/> per model parameter of <see cref="Lab15.Definition"/>, in
/// definition order, and per Paths control, its static range labels, and the moves of a slider
/// forwarded to <see cref="LabControls"/> through a <see cref="LabControlTable"/> (spec Q-019).
/// Every one is a slider. S0 moves by 1 with a page of
/// 10. The rate is stored as a fraction and shown in percent at <see cref="ControlSpec.DisplayScale"/>
/// 100 with the unit "%" (spec Q-044, DEC-396), its step and page held here in stored units: r by
/// 0.1 % with a page of 1 %. v0 and theta are variances, shown unscaled as the variance they are
/// (rule 6), by 0.0025 with a page of 0.025; their approximate volatility is the slider's secondary
/// text. kappa moves by 0.1 with a page of 1, xi by 0.01 with a page of 0.1, rho by 0.05 with a page
/// of 0.25 and T by 0.05 with a page of 0.25. The Paths tab's controls: K/S0 by 0.01 with a page
/// of 0.1, shown as the multiple of S0 it is stored as with the strike beside it (as LAB12's K*);
/// the paths on <see cref="PathsLadder"/> and the steps per year on <see cref="StepsLadder"/>, each
/// with a page of 3 rungs; an off-rung steps value is kept, and a key or drag moves to the next rung
/// that way (DEC-585). The tab is the tab strip, not a panel control, and has no spec here. LAB15
/// has no constraint and no product limit, so a slider never stops short of its static range.
/// </summary>
public static class Lab15Controls
{
    /// <summary>What a stored fraction is multiplied by to show it in percent.</summary>
    public const double PercentScale = 100;

    /// <summary>The unit after a value shown in percent.</summary>
    public const string PercentUnit = "%";

    /// <summary>
    /// The paths ladder, 100..20 000 (8 rungs): the 1-2-5 ladder from 100. Every default of
    /// DEC-581 (2 000, 1 000, 500, 200 or 100, the default's rung at the measured level) is a rung.
    /// </summary>
    public static IReadOnlyList<double> PathsLadder { get; } =
    [
        100, 200, 500, 1_000, 2_000, 5_000, 10_000, 20_000,
    ];

    /// <summary>
    /// The steps-per-year ladder, 12..504 (5 rungs), each named by <see cref="Text.Lab15Text.StepsRungName"/>:
    /// monthly, weekly, every 2 days, daily and twice daily.
    /// </summary>
    public static IReadOnlyList<double> StepsLadder { get; } = [12, 52, 126, 252, 504];

    /// <summary>The Paths tab's parameter ids, in definition order: K/S0, the paths and the steps per year.</summary>
    public static IReadOnlyList<string> PathsParameterIds { get; } = [Lab15.CheckMoneynessId, Lab15.PathsId, Lab15.StepsId];

    private static readonly Dictionary<string, ControlSpec> Specs = new(StringComparer.Ordinal)
    {
        [Lab15.SpotId] = new(1, 10, 0, null),
        [Lab15.RateId] = new(0.001, 0.01, 3, null, PercentScale, PercentUnit),
        [Lab15.InitialVarianceId] = new(0.0025, 0.025, 4, null),
        [Lab15.LongRunVarianceId] = new(0.0025, 0.025, 4, null),
        [Lab15.MeanReversionId] = new(0.1, 1, 1, null),
        [Lab15.VolOfVolId] = new(0.01, 0.1, 2, null),
        [Lab15.CorrelationId] = new(0.05, 0.25, 2, null),
        [Lab15.MaturityId] = new(0.05, 0.25, 2, null),
        [Lab15.CheckMoneynessId] = new(0.01, 0.1, 2, null),
        [Lab15.PathsId] = new(1, 3, 0, PathsLadder),
        [Lab15.StepsId] = new(1, 3, 0, StepsLadder),
    };

    // Declared after Specs, which it reads when the class initialises.
    private static readonly LabControlTable Table = new(Lab15.Definition, Specs);

    /// <summary>
    /// The shared parameter ids above the tabs, in definition order: the eight model parameters S0,
    /// r, v0, theta, kappa, xi, rho and T. The Paths tab's parameters are not among them
    /// (<see cref="PathsParameterIds"/>).
    /// </summary>
    public static IReadOnlyList<string> PanelParameterIds { get; } =
        [.. Lab15.Definition.Parameters.Select(p => p.Id).Where(id => Specs.ContainsKey(id) && !PathsParameterIds.Contains(id))];

    /// <summary>
    /// The tab's own controls the panel renders below the shared ones (spec Q-070, rule 4): on Paths
    /// <see cref="PathsParameterIds"/>, on Smile none.
    /// </summary>
    public static IReadOnlyList<string> TabParameterIds(Lab15Tab tab) => tab == Lab15Tab.Paths ? PathsParameterIds : [];

    /// <summary>The variance parameters v0 and theta, whose sliders show the approximate volatility beside the variance.</summary>
    public static IReadOnlyList<string> VarianceParameterIds { get; } = [Lab15.InitialVarianceId, Lab15.LongRunVarianceId];

    /// <summary>The control spec of parameter <paramref name="id"/>; an id with no rendered control throws.</summary>
    public static ControlSpec Spec(string id) => Table.Spec(id);

    /// <summary>
    /// The range labels under the slider of <paramref name="id"/>: its static min and max as its
    /// spec shows them, in percent for the rate ("−2 %", "10 %").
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
