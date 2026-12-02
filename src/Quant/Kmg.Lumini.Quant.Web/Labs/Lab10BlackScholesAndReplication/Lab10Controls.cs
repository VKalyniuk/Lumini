using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Parameters;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>The kind of control a LAB10 parameter is shown as (spec Q-035, *The panel*).</summary>
public enum Lab10ControlKind
{
    /// <summary>A range slider with an editable field (a real or integer parameter).</summary>
    Slider,

    /// <summary>A segmented control (a choice: the option, the measure and the rebalancing frequency).</summary>
    Segmented,

    /// <summary>A checkbox (the hedge volatility's "Same as σ", choice index 0 is checked).</summary>
    Checkbox,
}

/// <summary>
/// LAB10's controls (spec Q-035, *The panel*; DEC-303; the Hedging section spec Q-036, *The panel*): a
/// <see cref="ControlSpec"/> per panel parameter id of <see cref="Lab10.Definition"/>, the kind of
/// control each one is, the panel's shared and tab sections, the tab section's heading and the
/// line under mu, its static range labels, and the moves of a slider forwarded to
/// <see cref="LabControls"/> through a <see cref="LabControlTable"/> (spec Q-019). S0 and K move by
/// 1 with a page of 10, T by 0.01 with a page of 0.25. The rate, sigma and mu are stored as
/// fractions (DEC-278) and shown in percent at <see cref="ControlSpec.DisplayScale"/> 100 with the
/// unit "%" (spec Q-044); their steps and pages, decided in percent, are held here in stored units:
/// r moves by 0.1 % with a page of 1 %, sigma by 1 % with a page of 5 %, mu by 1 % with a page of
/// 5 %. N moves on <see cref="PathsLadder"/> (a page of 3 rungs). The option and the measure are
/// segmented controls with a one-step spec. The Hedging section: M moves on
/// <see cref="HedgePathsLadder"/> (a page of 3 rungs); the rebalancing frequency is a segmented
/// control; the hedge volatility's choice is the checkbox "Same as σ", and sigma_h's slider is
/// shown only when it is unchecked; sigma_h (1 % by 1 %, page 5 %) and kappa (by 0.05 %, page
/// 0.25 %) are fractions shown in percent as r is. The tab is the tab strip, not a panel control,
/// and has no spec here. LAB10 has no constraint and no product limit, so a slider never stops
/// short of its static range.
/// </summary>
public static class Lab10Controls
{
    /// <summary>What a stored fraction is multiplied by to show it in percent.</summary>
    public const double PercentScale = 100;

    /// <summary>The unit after a value shown in percent.</summary>
    public const string PercentUnit = "%";

    /// <summary>
    /// The paths ladder, 1..200 000 (17 rungs): the 1-2-5 ladder. The default 20 000, every curated
    /// size and the N* probes' sizes on the 1-2-5 ladder are rungs.
    /// </summary>
    public static IReadOnlyList<double> PathsLadder { get; } =
    [
        1, 2, 5, 10, 20, 50, 100, 200, 500, 1_000, 2_000, 5_000, 10_000, 20_000, 50_000, 100_000, 200_000,
    ];

    /// <summary>
    /// The hedge paths ladder, 1..2 000 (11 rungs): the 1-2-5 ladder. The default 500 and the N*
    /// probes' sizes are rungs.
    /// </summary>
    public static IReadOnlyList<double> HedgePathsLadder { get; } =
    [
        1, 2, 5, 10, 20, 50, 100, 200, 500, 1_000, 2_000,
    ];

    /// <summary>The shared section's parameter ids, in definition order (DEC-303).</summary>
    public static IReadOnlyList<string> SharedParameterIds { get; } =
    [
        Lab10.TypeId, Lab10.SpotId, Lab10.StrikeId, Lab10.MaturityId, Lab10.RateId, Lab10.VolatilityId, Lab10.DriftId,
    ];

    private static readonly IReadOnlyList<string> MonteCarloParameterIds = [Lab10.PathsId, Lab10.MeasureId];

    private static readonly IReadOnlyList<string> HedgingParameterIds =
    [
        Lab10.HedgePathsId, Lab10.RebalancingId, Lab10.HedgeVolatilityChoiceId, Lab10.HedgeVolatilityId, Lab10.CostId,
    ];

    private static readonly Dictionary<string, ControlSpec> Specs = new(StringComparer.Ordinal)
    {
        [Lab10.TypeId] = new(1, 1, 0, null),
        [Lab10.SpotId] = new(1, 10, 0, null),
        [Lab10.StrikeId] = new(1, 10, 0, null),
        [Lab10.MaturityId] = new(0.01, 0.25, 2, null),
        [Lab10.RateId] = Percent(0.001, 0.01, 3),
        [Lab10.VolatilityId] = Percent(0.01, 0.05, 2),
        [Lab10.DriftId] = Percent(0.01, 0.05, 2),
        [Lab10.PathsId] = new(1, 3, 0, PathsLadder),
        [Lab10.MeasureId] = new(1, 1, 0, null),
        [Lab10.HedgePathsId] = new(1, 3, 0, HedgePathsLadder),
        [Lab10.RebalancingId] = new(1, 1, 0, null),
        [Lab10.HedgeVolatilityChoiceId] = new(1, 1, 0, null),
        [Lab10.HedgeVolatilityId] = Percent(0.01, 0.05, 2),
        [Lab10.CostId] = Percent(0.0005, 0.0025, 4),
    };

    // Declared after Specs and the ladder, which it reads when the class initialises.
    private static readonly LabControlTable Table = new(Lab10.Definition, Specs);

    /// <summary>The control spec of parameter <paramref name="id"/>; an id without a panel control throws.</summary>
    public static ControlSpec Spec(string id) => Table.Spec(id);

    /// <summary>
    /// The kind of control of parameter <paramref name="id"/>: the hedge volatility's choice is a
    /// checkbox, every other choice segmented, every number a slider. An id without a panel control
    /// throws.
    /// </summary>
    public static Lab10ControlKind Kind(string id)
    {
        Spec(id);
        if (string.Equals(id, Lab10.HedgeVolatilityChoiceId, StringComparison.Ordinal))
        {
            return Lab10ControlKind.Checkbox;
        }

        return Lab10.Definition.Parameter(id).Kind == ParameterKind.Choice ? Lab10ControlKind.Segmented : Lab10ControlKind.Slider;
    }

    /// <summary>
    /// Whether the control of parameter <paramref name="id"/> is shown for <paramref name="values"/>:
    /// sigma_h's slider only while "Same as σ" is unchecked (<c>hvol=own</c>), every other control
    /// always (<see cref="LabDefinition.Applies"/>). An id without a panel control throws.
    /// </summary>
    public static bool IsShown(string id, ParameterValues values)
    {
        ArgumentNullException.ThrowIfNull(values);
        Spec(id);
        return Lab10.Definition.Applies(id, values);
    }

    /// <summary>
    /// Whether a change of choice <paramref name="id"/> renders the whole panel: the measure (the tab
    /// section's heading and the line under mu follow it) and the hedge volatility's choice (sigma_h's
    /// slider follows it) do; the option and the rebalancing frequency, which nothing else in the
    /// panel reads, render their own control alone (spec Q-036, review round 1, P2). An id without a
    /// panel control throws.
    /// </summary>
    public static bool ChoiceRendersPanel(string id)
    {
        Spec(id);
        return id is Lab10.MeasureId or Lab10.HedgeVolatilityChoiceId;
    }

    /// <summary>
    /// The tab section's parameter ids on <paramref name="tab"/>: none on Price, N and the measure
    /// on Monte Carlo, and on Hedging M, the rebalancing frequency, the hedge volatility's choice,
    /// sigma_h and kappa, in definition order.
    /// </summary>
    public static IReadOnlyList<string> TabParameterIds(Lab10Tab tab) => tab switch
    {
        Lab10Tab.MonteCarlo => MonteCarloParameterIds,
        Lab10Tab.Hedging => HedgingParameterIds,
        _ => [],
    };

    /// <summary>
    /// The tab section's heading: none on Price (DEC-271 amended), "Monte Carlo under Q" or "Monte
    /// Carlo under P" on Monte Carlo, following <paramref name="measure"/>; "Delta hedging under P"
    /// on Hedging whatever <paramref name="measure"/>.
    /// </summary>
    public static string? TabHeading(Lab10Tab tab, Lab10Measure measure, Lab10Text lab10) => tab switch
    {
        Lab10Tab.MonteCarlo => measure == Lab10Measure.P ? lab10.MonteCarloUnderPHeading : lab10.MonteCarloUnderQHeading,
        Lab10Tab.Hedging => lab10.HedgingHeading,
        _ => null,
    };

    /// <summary>
    /// The line under mu (LAB10-2): "Moves nothing on this tab." on Price, "Moves nothing under Q."
    /// on Monte Carlo under Q; none under P, where mu is the drift, and none on Hedging, whose paths are
    /// under P.
    /// </summary>
    public static string? MuNote(Lab10Tab tab, Lab10Measure measure, Lab10Text lab10) => tab switch
    {
        Lab10Tab.Price => lab10.MuMovesNothingOnPrice,
        Lab10Tab.MonteCarlo when measure == Lab10Measure.Q => lab10.MuMovesNothingUnderQ,
        _ => null,
    };

    /// <summary>
    /// The range labels under the slider of <paramref name="id"/>: its static min and max as its
    /// spec shows them, in percent for a percent control ("−2 %", "10 %").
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

    // A rate or volatility stored as a fraction and shown in percent; step, page and decimals in
    // stored units.
    private static ControlSpec Percent(double step, double pageStep, int decimals) =>
        new(step, pageStep, decimals, null, PercentScale, PercentUnit);
}
