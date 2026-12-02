using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.LabEngine.Parameters;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// One LAB10 session for the Price, Monte Carlo and Hedging tabs (spec Q-035, *The per-lab
/// contract* and rules 1-5; spec Q-036, *The per-lab contract, extended* and its behaviour rules),
/// on <see cref="LabSession{TParameters, TSnapshot, TResult, TComputation}"/> (spec Q-019), as
/// <see cref="Lab08Session"/>: the parameter values, the seed, the <see cref="Labs.Playback"/> over
/// the paths on Monte Carlo (1x = 1 000 paths per second) and the steps on Hedging (1x = 12 steps
/// per second; Price, and Hedging at T = 0 or σ = 0, have no progress) and one
/// <see cref="ILab10Computation"/> that fills in slices. It applies a change - a parameter, the
/// tab, a typed value, a preset, a Try this, reset, a new or typed seed - and reports the
/// <see cref="Transition"/> it asks for; it owns the canonical query, the Share URL, the link's
/// notices, the work-warning state, the held axes and each tab's remembered progress. LAB10 has no
/// product limit, so there is no product stop. Plain C#: no JS interop, no clock, no random source.
/// </summary>
/// <remarks>
/// <para><b>Fill</b> (rule 1, R2): a path costs one item on Monte Carlo, so a frame plans with
/// <c>itemsPerUnit = 1</c>; Price has one item and every frame is final. A Hedging step costs
/// <c>M x</c> <see cref="HedgeItemWeight"/> items, and <see cref="Lab10RunComputation"/> divides
/// the cap by the weight back into path-steps. A model change re-folds the active run from the same
/// draws, within the preview cap per frame (provisional above it; on Hedging the step prefix the
/// cap allows, DEC-317), and every model release is <see cref="FillChange.AfterMove"/>. An N or M
/// drag, a maturity drag on Hedging, a typed size and a seed change hold (DEC-46, R3).</para>
/// <para><b>Fill before live</b> (rule 3, DEC-54): until the stage's first frame the session is
/// not live, and a read of <c>Shown</c> or <c>Complete</c> fills completely and synchronously -
/// only when the work (<see cref="WorkTotal"/>) is at or below the work level.</para>
/// <para><b>The level seam</b>: <see cref="Open"/> and <see cref="FromLink"/> take the work level L
/// (default <see cref="Lab10.MonteCarloWorkWarningLevel"/>) and the hedge level H (default
/// <see cref="Lab10.HedgeWorkWarningLevel"/>), both above 0 (spec Q-036, *Open questions* 26, 28);
/// <c>Reopen</c> keeps them, and every reader reads them, never the constants. The Hedging work is
/// scaled into L's units (DEC-316), so the warning shows exactly when <c>M x n &gt; H</c>.</para>
/// <para><b>The held axes</b> (DEC-218, DEC-318): a model drag holds the drag-start
/// <see cref="Lab10ChartModel.AxesFor"/> of every tab in <see cref="HeldAxes"/>, so a K drag moves
/// the strike line on a fixed axis; on Hedging with a shown result also tab C's group
/// (<see cref="Lab10HedgeChartModel.AxesFor"/>) and the shown density y
/// (<see cref="Lab10HedgeChartModel.DensityYMax"/>). A size drag holds nothing. The release clears
/// them and, when the axes moved, asks for a morph. Opening clears them.</para>
/// <para><b>Tabs</b> (rule 4, DEC-304): a tab change is a discrete change that cross-fades; the
/// outgoing tab's progress is remembered and the incoming tab opens at its remembered progress,
/// at 0 and ready on a first entry, never playing. On Hedging, σ or T reaching 0 remembers the step
/// and leaving 0 restores it, clamped to the new step count. Opening forgets every tab's
/// progress.</para>
/// <para><b>Transitions</b>: the tab and the seed (in the base's <c>ApplySeed</c>) cross-fade; a
/// model value morphs, except mu on Price and under Q, which moves nothing (rule 5, LAB10-2); an
/// N change grows. On Hedging the maturity cross-fades (R3), M grows, every other model value
/// morphs (the rebalancing computing nothing) and sigmah under <c>hvol = same</c> moves nothing.
/// A drag asks for <see cref="Transition.None"/>.</para>
/// <para><b>Percent controls</b> (DEC-278, spec Q-044): r, sigma, mu, sigmah and kappa are typed
/// and refused in percent (<see cref="Lab10Controls.Spec"/>), so "3.1" for r stores 0.031.</para>
/// </remarks>
public sealed class Lab10Session : LabSession<Lab10Parameters, Lab10Snapshot, Lab10Result, ILab10Computation>
{
    /// <summary>Playback at 1x adds 1 000 paths per second on Monte Carlo (spec Q-035, *The per-lab contract*).</summary>
    public const double PathsPerSecond = 1_000;

    /// <summary>Playback at 1x adds 12 steps per second on Hedging (spec Q-036, *The per-lab contract, extended*; doc 05).</summary>
    public const double HedgeStepsPerSecond = 12;

    /// <summary>
    /// The items one hedged path-step costs against the fill caps (R2, *Performance*): a Hedging
    /// step costs <c>M x HedgeItemWeight</c> items. Measured at x6 (spec Q-036): 42-44 ms per 10 000
    /// hedge path-steps against about 50 ms per 10 000 tab B paths, a ratio of about 0.85, so the
    /// nearest integer weight is 1.
    /// </summary>
    public const int HedgeItemWeight = 1;

    /// <summary>The lab's path relative to the site's base URI.</summary>
    public const string RelativePath = "labs/" + Lab10.Slug;

    // The caps at rule 2's values (default proposed by tech-lead): one policy for every tab.

    /// <summary>The most paths a provisional frame re-folds (rule 2): 20 000. <see cref="FillPolicy"/> rejects a zero cap.</summary>
    public const int PreviewItemsPerFrame = 20_000;

    /// <summary>
    /// The most items a held frame, or a frame filling on towards N, fills (rule 2): 50 000, at
    /// least spec Q-036's largest M, 2 000.
    /// </summary>
    public const int HoldItemsPerFrame = 50_000;

    /// <summary>The most items a frame fills after a model drag (<see cref="FillChange.AfterMove"/>), equal to the hold cap (rule 2).</summary>
    public const int RefillItemsPerFrame = HoldItemsPerFrame;

    private static readonly LabDefinition Definition = Lab10.Definition;

    // Each tab's progress when it was last left, and Hedging's when σ or T reached 0; forgotten on opening.
    private readonly Dictionary<Lab10Tab, int> _tabProgress = [];

    private Lab10Session(
        LinkParseResult link, string? appliedQuery, ILab10Computation computation, int workWarningLevel, int hedgeWorkWarningLevel, QuantText text)
        : base(Definition, computation, workWarningLevel, RelativePath, "LAB10", text)
    {
        // Set before Initialise, which can fill before live and so reads WorkTotal.
        HedgeWorkWarningLevel = hedgeWorkWarningLevel;
        Initialise(link, appliedQuery);
    }

    /// <summary>The active tab.</summary>
    public Lab10Tab Tab => Parameters.Tab;

    /// <summary>
    /// The hedge level H: the path-steps <c>M x n</c> on Hedging above which the work warning shows
    /// (DEC-316); injected on opening and kept by <c>Reopen</c>.
    /// </summary>
    public int HedgeWorkWarningLevel { get; }

    /// <summary>
    /// The axes held at the start of a model drag (DEC-218), which the stage frame builds the chart
    /// model with; null otherwise. Set when such a drag starts, cleared by its release and by
    /// opening; a size drag sets nothing.
    /// </summary>
    public Lab10Axes? HeldAxes { get; private set; }

    /// <summary>True when <c>Shown</c> is provisional: its values are taken at fewer paths or steps than its progress.</summary>
    public bool IsProvisional => Shown?.Snapshot.IsProvisional ?? false;

    /// <summary>The paths or steps <c>Shown</c>'s values are taken at; 0 with no result.</summary>
    public int Prefix => Shown?.Snapshot.Prefix ?? 0;

    /// <summary>
    /// The total work in the work level's units: 1 on Price, N paths on Monte Carlo and, on Hedging
    /// (DEC-316), <c>ceil(M x n x L / H)</c> with L the work level and H
    /// <see cref="HedgeWorkWarningLevel"/>, so the warning shows exactly when <c>M x n &gt; H</c>;
    /// 0 when Hedging is disabled (T = 0 or σ = 0).
    /// </summary>
    public override long WorkTotal => Tab switch
    {
        Lab10Tab.Price => 1,
        Lab10Tab.MonteCarlo => Parameters.Paths,
        _ => HedgeSteps > 0
            ? (((long)Parameters.HedgePaths * HedgeSteps * WorkWarningLevel) + HedgeWorkWarningLevel - 1) / HedgeWorkWarningLevel
            : 0,
    };

    /// <summary>
    /// The work-warning line while <c>ShowsWorkWarning</c>: "N = 200 000 paths" on Monte Carlo,
    /// "M × n = 25 200 path-steps" on Hedging; null otherwise.
    /// </summary>
    public string? WorkWarning => !ShowsWorkWarning ? null
        : Tab == Lab10Tab.Hedging ? Text.Lab10.HedgeWorkWarning(Parameters.HedgePaths, HedgeSteps)
        : Text.Lab10.WorkWarning(Parameters.Paths);

    /// <summary>
    /// The Try this experiments offered on the active tab (DEC-274), in definition order: Price's
    /// three on Price, Monte Carlo's three on Monte Carlo, Hedging's four on Hedging.
    /// </summary>
    public IReadOnlyList<TryThis> TryThisOffered =>
        Definition.TryThis.Where(t => (int)t.Values[Lab10.TabId] == (int)Tab).ToList();

    /// <inheritdoc/>
    protected override double UnitsPerSecond => Tab == Lab10Tab.Hedging ? HedgeStepsPerSecond : PathsPerSecond;

    /// <summary>
    /// A progress unit is one path, one item, on Monte Carlo and Price; one step of M paths,
    /// <c>M x</c> <see cref="HedgeItemWeight"/> items, on Hedging (R2).
    /// </summary>
    protected override int ItemsPerUnit => Tab == Lab10Tab.Hedging ? Parameters.HedgePaths * HedgeItemWeight : 1;

    // The Hedging step count n of the current values; 0 on another tab and when Hedging is disabled.
    private int HedgeSteps => Tab == Lab10Tab.Hedging ? Definition.ProgressMaxOf(Values) ?? 0 : 0;

    /// <summary>
    /// Opens a session from a raw query string over <paramref name="computation"/> (default: a new
    /// <see cref="Lab10RunComputation"/>), with <paramref name="workWarningLevel"/> (default
    /// <see cref="Lab10.MonteCarloWorkWarningLevel"/>) and <paramref name="hedgeWorkWarningLevel"/>
    /// (default <see cref="Lab10.HedgeWorkWarningLevel"/>); a test injects lower ones to reach the
    /// above-level state.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">A level is 0 or less.</exception>
    public static Lab10Session Open(
        QuantText text,
        string? query,
        ILab10Computation? computation = null,
        int workWarningLevel = Lab10.MonteCarloWorkWarningLevel,
        int hedgeWorkWarningLevel = Lab10.HedgeWorkWarningLevel)
    {
        CheckLevels(workWarningLevel, hedgeWorkWarningLevel);
        return new Lab10Session(
            LabLink.Parse(Definition, query), NormaliseQuery(query), computation ?? new Lab10RunComputation(),
            workWarningLevel, hedgeWorkWarningLevel, text);
    }

    /// <summary>Opens a session from a parsed link, as <see cref="Open"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">A level is 0 or less.</exception>
    public static Lab10Session FromLink(
        QuantText text,
        LinkParseResult link,
        ILab10Computation? computation = null,
        int workWarningLevel = Lab10.MonteCarloWorkWarningLevel,
        int hedgeWorkWarningLevel = Lab10.HedgeWorkWarningLevel)
    {
        ArgumentNullException.ThrowIfNull(link);
        CheckLevels(workWarningLevel, hedgeWorkWarningLevel);
        return new Lab10Session(link, null, computation ?? new Lab10RunComputation(), workWarningLevel, hedgeWorkWarningLevel, text);
    }

    /// <summary>
    /// Asks for a morph of the Hedging prefix axes (behaviour rule 6): the stage frame calls it when
    /// the price or value y it would draw differ from the last drawn as <c>Ready</c> grows.
    /// </summary>
    public void RequestPrefixMorph() => RequestTransition(Transition.Morph);

    /// <inheritdoc/>
    protected override Lab10Parameters ParametersFrom(ParameterValues values) => Lab10Parameters.From(values);

    /// <summary>
    /// The progress bound where the values have one: N on Monte Carlo, the step count n on Hedging;
    /// else the run's maximum, 1 on Price and 0 on a disabled Hedging tab (tech-lead).
    /// </summary>
    protected override int SizeOf(Lab10Parameters parameters) =>
        Definition.ProgressMaxOf(parameters.ToValues()) ?? (parameters.Tab == Lab10Tab.Hedging ? 0 : 1);

    /// <summary>
    /// On a tab change the outgoing tab's progress is remembered and the incoming tab's returned, 0
    /// on a first entry (rule 4). On Hedging, σ or T reaching 0 remembers the step in the tab's
    /// slot, never overwritten while the tab has no progress, and leaving 0 returns it (the base
    /// clamps it to the new step count); otherwise the progress is kept.
    /// </summary>
    protected override int ProgressAfterChange(ParameterValues from, ParameterValues to, int? progress)
    {
        var fromTab = TabOf(from);
        var toTab = TabOf(to);
        if (fromTab == toTab)
        {
            if (toTab == Lab10Tab.Hedging && progress is { } reaching && Definition.ProgressMaxOf(to) is null)
            {
                _tabProgress[Lab10Tab.Hedging] = reaching;
            }
            else if (toTab == Lab10Tab.Hedging && progress is null)
            {
                return _tabProgress.GetValueOrDefault(Lab10Tab.Hedging);
            }

            return progress ?? 0;
        }

        if (progress is { } before)
        {
            _tabProgress[fromTab] = before;
        }

        return _tabProgress.GetValueOrDefault(toTab);
    }

    /// <inheritdoc/>
    protected override IEnumerable<LabNotice> LinkNotices(LinkParseResult link) => Lab10LinkNotices.For(link, Text.Lab, Text.Lab10);

    /// <inheritdoc/>
    protected override Lab10Result ResultOf(Lab10Snapshot snapshot, Lab10Parameters parameters) => new(snapshot, parameters);

    /// <summary>
    /// A model slider's drag is a continuous move; an N or M drag holds, and on Hedging so does a
    /// maturity drag (DEC-317, R3).
    /// </summary>
    protected override bool IsContinuous(ParameterDefinition parameter) =>
        parameter.Class == ParameterClass.Model && parameter.Kind != ParameterKind.Choice
        && !(Tab == Lab10Tab.Hedging && parameter.Id == Lab10.MaturityId);

    /// <summary>
    /// A model move holds the drag-start axes of every tab (DEC-218, Q-019 rule 3a: before the
    /// values change); on Hedging with a shown result also tab C's group and the shown density y
    /// (DEC-318, spec Q-036 *Open questions* 29, 30), left NaN - not held - without one.
    /// </summary>
    protected override void OnMoveStarting(string id)
    {
        if (Definition.Parameter(id).Class != ParameterClass.Model)
        {
            return;
        }

        var axes = Lab10ChartModel.AxesFor(Parameters);
        if (Tab == Lab10Tab.Hedging && Shown?.Snapshot.Hedge is { } hedge)
        {
            var c = Lab10HedgeChartModel.AxesFor(Parameters, hedge.Theory, Computation, Ready);
            axes = axes with
            {
                PriceYMin = c.PriceYMin,
                PriceYMax = c.PriceYMax,
                ValueYMin = c.ValueYMin,
                ValueYMax = c.ValueYMax,
                ErrorXMin = c.ErrorXMin,
                ErrorXMax = c.ErrorXMax,
                ErrorYMax = Lab10HedgeChartModel.DensityYMax(hedge),
                SpreadYMin = c.SpreadYMin,
                SpreadYMax = c.SpreadYMax,
            };
        }

        HeldAxes = axes;
    }

    /// <summary>A model move re-folds, never refills (R2): its release is always AfterMove, with the refill cap (tech-lead).</summary>
    protected override bool ReleasesIntoAfterMove() => true;

    /// <summary>
    /// Every release clears the held axes and, when the axes moved, asks for a morph to the new
    /// ones. A held tab C group always differs from <see cref="Lab10ChartModel.AxesFor"/>'s unset
    /// one, so a Hedging release with a shown result morphs to the refolded run's axes.
    /// </summary>
    protected override void OnMoveEnded()
    {
        if (HeldAxes is { } held)
        {
            HeldAxes = null;
            if (held != Lab10ChartModel.AxesFor(Parameters))
            {
                RequestTransition(Transition.Morph);
            }
        }
    }

    /// <summary>Opening clears the held axes and every tab's remembered progress: no move or tab state outlives a re-open.</summary>
    protected override void OnOpened()
    {
        HeldAxes = null;
        _tabProgress.Clear();
    }

    // The tab cross-fades; a model value morphs, except mu on Price and under Q (rule 5) and the
    // Hedging tab's parameters, which move nothing on the other tabs; an N change grows. On Hedging
    // the maturity cross-fades (R3), M grows, N moves nothing and every other model value morphs;
    // sigmah under hvol = same does not apply and moves nothing.
    /// <inheritdoc/>
    protected override Transition TransitionBetween(ParameterValues from, ParameterValues to)
    {
        var tab = TabOf(to);
        var underP = (Lab10Measure)(int)to[Lab10.MeasureId] == Lab10Measure.P;
        bool crossFade = false, morph = false, grow = false;
        foreach (var parameter in Definition.Parameters)
        {
            if (from[parameter.Id].Equals(to[parameter.Id]) || !Definition.Applies(parameter.Id, to))
            {
                continue;
            }

            if (tab == Lab10Tab.Hedging)
            {
                crossFade |= parameter.Id is Lab10.TabId or Lab10.MaturityId;
                grow |= parameter.Id == Lab10.HedgePathsId;
                morph |= parameter.Class == ParameterClass.Model && parameter.Id != Lab10.MaturityId;
                continue;
            }

            switch (parameter.Id)
            {
                case Lab10.TabId:
                    crossFade = true;
                    break;
                case Lab10.PathsId:
                    grow = true;
                    break;
                case Lab10.DriftId:
                    morph |= tab == Lab10Tab.MonteCarlo && underP;
                    break;
                case Lab10.TypeId or Lab10.SpotId or Lab10.StrikeId or Lab10.MaturityId or Lab10.RateId
                    or Lab10.VolatilityId or Lab10.MeasureId:
                    morph = true;
                    break;
                default:
                    break;
            }
        }

        return crossFade ? Transition.CrossFade
            : morph ? Transition.Morph
            : grow ? Transition.Grow
            : Transition.None;
    }

    /// <summary>
    /// The message refusing a value: <see cref="LabSession{TParameters, TSnapshot, TResult, TComputation}.OutOfRangeMessage"/>,
    /// the whole-number message for N and M and the range message in display units - percent for r,
    /// sigma, mu, sigmah and kappa - for the rest (spec Q-044, rule 5). LAB10 has no constraint and
    /// no product limit, and its choices are segmented controls, a checkbox and the tab strip, so
    /// <see cref="ParameterCheck.ConstraintViolated"/> and <see cref="ParameterCheck.NotAChoice"/> throw (tech-lead).
    /// </summary>
    protected override string MessageFor(ParameterDefinition parameter, ParameterCheck check)
    {
        if (check is ParameterCheck.ConstraintViolated or ParameterCheck.NotAChoice)
        {
            throw new ArgumentOutOfRangeException(
                nameof(check), check, $"Parameter '{parameter.Id}' cannot be refused with {check}.");
        }

        return OutOfRangeMessage(parameter);
    }

    /// <inheritdoc/>
    protected override string Symbol(ParameterDefinition parameter) => Text.Lab10.ParameterSymbol(parameter.Id);

    /// <summary>
    /// The spec every non-choice panel control renders from (<see cref="Lab10Controls.Spec"/>):
    /// percent for r, sigma, mu, sigmah and kappa (tech-lead, DEC-278). A choice has none.
    /// </summary>
    protected override ControlSpec? ControlSpecOf(ParameterDefinition parameter) =>
        parameter.Kind == ParameterKind.Choice ? null : Lab10Controls.Spec(parameter.Id);

    // Both levels are above 0, stricter than the base's non-negative level (spec Q-036, *Open questions* 26, 28).
    private static void CheckLevels(int workWarningLevel, int hedgeWorkWarningLevel)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(workWarningLevel);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(hedgeWorkWarningLevel);
    }

    private static Lab10Tab TabOf(ParameterValues values) => (Lab10Tab)(int)values[Lab10.TabId];
}
