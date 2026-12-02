using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.LabEngine.Parameters;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// One LAB15 session for the Smile and Paths tabs (spec Q-069, *The per-lab contract* and rules
/// 1-3; spec Q-070, *The per-lab contract, extended* and its behaviour rules), on
/// <see cref="LabSession{TParameters, TSnapshot, TResult, TComputation}"/> (spec Q-019), with
/// <see cref="Lab10Session"/>'s tab mechanics (spec Q-035): the parameter values, the seed, the
/// <see cref="Labs.Playback"/> over the paths on Paths (1x = 100 paths per second; Smile has no
/// progress, spec Q-032, and is pinned at its 41 work items) and one <see cref="ILab15Computation"/>
/// that fills in slices. It applies a change - a parameter, the tab, a typed value, a preset, a Try
/// this, reset, a new or typed seed - and reports the <see cref="Transition"/> it asks for; it owns
/// the canonical query, the Share URL, the link's notices, the work-warning state, the held axes
/// and Paths' remembered progress. LAB15 has no product limit, so there is no product stop. Plain
/// C#: no JS interop, no clock, no random source.
/// </summary>
/// <remarks>
/// <para><b>Caps in path-steps</b> (spec Q-070, *Caps*): the three caps count path-steps on both
/// tabs. A Paths progress unit is one path of <see cref="StepCount"/> path-steps, exact; a Smile
/// work item costs <see cref="SmileItemWeight"/> path-steps, so the preview cap allows the 40
/// maturity items and the hold cap at least the 41, and <see cref="Lab15RunComputation"/> divides a
/// frame's cap by the weight back into Smile items.</para>
/// <para><b>Fill on Smile, staged</b> (spec Q-069, rule 1; Q-067 R2): 41 items - the 40 maturity
/// items (the smiles and the term structure), then the surface. A model change drops the run to 0,
/// so a model drag gets provisional frames that stop at the 40 maturity items, and each frame's fill
/// also stops between steps, inside an item if need be, at <see cref="DragCharacteristicFunctionsPerFrame"/>
/// phi-equivalents during the drag and <see cref="ReleaseCharacteristicFunctionsPerFrame"/> otherwise
/// (<see cref="ILab15Computation.IsMoving"/>), and before the surface (DEC-566; spec Q-071 rule 7). A frame that finishes no
/// item is not complete, so the next frame resumes it. The release is <see cref="FillChange.Discrete"/> and fills the rest with the
/// hold cap (no AfterMove, as LAB11). The spot, K*, the paths, the steps and the seed fill nothing on
/// Smile.</para>
/// <para><b>Fill on Paths</b> (spec Q-070, rule 1): one item is one path-step. A drag of v0, theta,
/// kappa, xi or rho is a continuous move whose frames re-simulate a prefix of paths, provisional,
/// when at least <c>min(10, paths)</c> paths fit the preview cap (<see cref="PreviewPathCount"/>),
/// and a held drag otherwise (DEC-583); its release refills with the hold cap. A maturity, steps or
/// paths drag holds (DEC-46); K*, s0 and rate are continuous and re-simulate nothing (Q-068 R2).</para>
/// <para><b>The level seam</b> (DEC-54): <see cref="Open"/> and <see cref="FromLink"/> take the work
/// level (default <see cref="Lab15.PathsWorkWarningLevel"/>, in path-steps) and the preview cap
/// (default <see cref="PreviewItemsPerFrame"/>), both above 0; <c>Reopen</c> keeps them, and every
/// reader reads them, never the constants. Until the stage's first frame a read of <c>Shown</c> or
/// <c>Complete</c> fills completely and synchronously only when <see cref="WorkTotal"/> is at or
/// below the level. Smile's work, <see cref="SmileWorkWarningLevel"/>, is below every level the
/// review may set (DEC-581).</para>
/// <para><b>The held axes</b>: on Smile a model drag holds the drag-start
/// <see cref="Lab15ChartModel.AxesFor"/> (spec Q-069, rule 3); on Paths every continuous drag holds
/// the drag-start <see cref="Lab15PathsChartModel.AxesFor"/> (spec Q-070, rule 2). A held drag holds
/// none. The release clears them and asks for a morph, except after a K* drag. Opening clears
/// them.</para>
/// <para><b>Tabs</b> (spec Q-035, rule 4; DEC-266, DEC-304): a tab change is a discrete change that
/// cross-fades; Paths' progress is remembered when it is left and restored when it is entered again,
/// at 0 and ready on a first entry, never playing. Opening forgets it. The page offers the active
/// tab's Try this items (DEC-274).</para>
/// <para><b>Transitions</b>: the tab and the seed (in the base's <c>ApplySeed</c>) cross-fade. On
/// Smile the eight model parameters morph and K*, the paths and the steps ask for none. On Paths
/// (DEC-582) s0, rate, v0, theta, kappa, xi and rho morph, the maturity and the steps cross-fade,
/// the paths grow and K* asks for none. A drag asks for <see cref="Transition.None"/>.</para>
/// <para><b>Percent and variance controls</b> (DEC-396, spec Q-044; rule 6): r is typed and
/// refused in percent (<see cref="Lab15Controls.Spec"/>), so "3.1" stores 0.031; v0 and theta are
/// typed as variances, unscaled.</para>
/// </remarks>
public sealed class Lab15Session : LabSession<Lab15Parameters, Lab15Snapshot, Lab15Result, ILab15Computation>
{
    /// <summary>The lab's path relative to the site's base URI.</summary>
    public const string RelativePath = "labs/" + Lab15.Slug;

    /// <summary>Playback at 1x adds 100 paths per second on Paths (spec Q-070, *The per-lab contract, extended*).</summary>
    public const double PathsPerSecond = 100;

    /// <summary>
    /// The fewest paths a model drag on Paths previews, or all the paths when fewer (rule 1,
    /// DEC-583): with fewer fitting the preview cap the drag holds instead.
    /// </summary>
    public const int PreviewPathCountMin = 10;

    // The caps in path-steps on both tabs (spec Q-070, *Caps*, *Provisional constants*; tech-lead),
    // measured in the review round at x6 (rule 7).

    /// <summary>
    /// The most path-steps a provisional frame fills (rule 1): 20 000, provisional until the review
    /// round measures it (rule 7). <see cref="FillPolicy"/> rejects a zero cap.
    /// </summary>
    public const int PreviewItemsPerFrame = 20_000;

    /// <summary>The most path-steps a held frame, or a frame filling on towards the run's end, fills: 50 000, as LAB10's (provisional).</summary>
    public const int HoldItemsPerFrame = 50_000;

    /// <summary>The refill cap, equal to the hold cap (LAB10's); unused, as a release is never AfterMove.</summary>
    public const int RefillItemsPerFrame = HoldItemsPerFrame;

    /// <summary>
    /// The path-steps one Smile work item costs against the caps (spec Q-070, *Caps*), as LAB10's
    /// hedge item weight: derived from the preview cap so that it allows exactly the 40 maturity
    /// items (<see cref="Lab15Run.SmileMaturityItemCount"/>), 500; the hold cap then allows 100, at
    /// least the 41.
    /// </summary>
    public const int SmileItemWeight = PreviewItemsPerFrame / Lab15Run.SmileMaturityItemCount;

    /// <summary>
    /// The Smile tab's work in path-steps (spec Q-070, *Caps*): the <see cref="Lab15Run.SmileMax"/>
    /// items at <see cref="SmileItemWeight"/>, below every work level the review may set (DEC-581),
    /// so Smile always fills completely before live.
    /// </summary>
    public const int SmileWorkWarningLevel = Lab15Run.SmileMax * SmileItemWeight;

    /// <summary>
    /// The phi-equivalents one frame's fill may spend during a continuous move before it stops
    /// between steps, inside an item if need be (rule 1; spec Q-071 rules 6, 7 and 15, DEC-591;
    /// <see cref="Lab15RunComputation.DefaultDragCharacteristicFunctionsPerFrame"/> is this value):
    /// 500, the largest of 500, 400 and 250 that keeps the corners' drag frame p95 at most 33 ms,
    /// set by the review round's measurement (DEC-565 as revised). It is far below the defaults'
    /// 7 973 (Q-067 Domain 3), so at the defaults a model drag fills the 40 maturity items over
    /// many frames. It stays in phi-equivalents, not path-steps.
    /// </summary>
    public const int DragCharacteristicFunctionsPerFrame = 500;

    /// <summary>
    /// The phi-equivalents one frame's fill may spend otherwise - after the release, a discrete
    /// change or opening - before it stops between steps (spec Q-071 rule 15, DEC-591;
    /// <see cref="Lab15RunComputation.DefaultReleaseCharacteristicFunctionsPerFrame"/> is this
    /// value): 4 000, the largest of 4 000 and 2 000 whose corner release frames stay at most
    /// 100 ms (ENG-62), set by the review round's measurement. It stays in phi-equivalents.
    /// </summary>
    public const int ReleaseCharacteristicFunctionsPerFrame = 4_000;

    private static readonly LabDefinition Definition = Lab15.Definition;

    // Paths' progress when it was last left; forgotten on opening.
    private int? _pathsProgress;

    // The parameter whose continuous drag set the held axes; null without held axes.
    private string? _heldFor;

    private Lab15Session(
        LinkParseResult link, string? appliedQuery, ILab15Computation computation, int workWarningLevel, int previewItemsPerFrame, QuantText text)
        : base(Definition, computation, workWarningLevel, RelativePath, "LAB15", text)
    {
        // Set before Initialise, which opens and fills.
        PreviewItemCap = previewItemsPerFrame;
        Initialise(link, appliedQuery);
    }

    /// <summary>The active tab.</summary>
    public Lab15Tab Tab => Parameters.Tab;

    /// <summary>
    /// The preview cap in path-steps a Paths model drag is decided by (rule 1): injected on opening
    /// (default <see cref="PreviewItemsPerFrame"/>), the cap the stage's <see cref="FillPolicy"/> is
    /// built with; kept by <c>Reopen</c>.
    /// </summary>
    public int PreviewItemCap { get; }

    /// <summary>
    /// The axes held at the start of a continuous drag, which the stage frame builds the chart
    /// model with; null otherwise: on Smile the drag-start <see cref="Lab15ChartModel.AxesFor"/> of
    /// a model drag (spec Q-069, rule 3), on Paths the drag-start
    /// <see cref="Lab15PathsChartModel.AxesFor"/> of any continuous drag (spec Q-070, rule 2). Set
    /// when such a drag starts, cleared by its release and by opening; a held drag sets nothing.
    /// </summary>
    public Lab15Axes? HeldAxes { get; private set; }

    /// <summary>
    /// True when <c>Shown</c> is provisional: on Smile its surface, or a maturity item too, is not
    /// computed yet; on Paths its values are taken at fewer paths than its progress.
    /// </summary>
    public bool IsProvisional => Shown?.Snapshot.IsProvisional ?? false;

    /// <summary>The work items (Smile, 0..41) or the paths (Paths) <c>Shown</c>'s values are taken at; 0 with no result.</summary>
    public int Prefix => Shown?.Snapshot.Prefix ?? 0;

    /// <summary>The total step count of every path of the current values, <see cref="Lab15.StepCount"/> of T and the steps per year.</summary>
    public int StepCount => Lab15.StepCount(Parameters.Maturity, Parameters.StepsPerYear);

    /// <summary>
    /// The paths a model drag on Paths re-simulates per frame (rule 1):
    /// <c>min(50, paths, floor(PreviewItemCap / StepCount))</c>, 50 the drawn paths
    /// (<see cref="Lab15.DrawnPathCount"/>). The drag previews when it is at least
    /// <c>min(10, paths)</c>, and holds otherwise (DEC-583).
    /// </summary>
    public int PreviewPathCount =>
        Math.Min(Math.Min(Lab15.DrawnPathCount, Parameters.Paths), PreviewItemCap / StepCount);

    /// <summary>
    /// The total work in path-steps (spec Q-068 R1; tech-lead, question 1): on Paths
    /// <c>paths x StepCount</c>; on Smile <see cref="SmileWorkWarningLevel"/>.
    /// </summary>
    public override long WorkTotal =>
        Tab == Lab15Tab.Paths ? (long)Parameters.Paths * StepCount : SmileWorkWarningLevel;

    /// <summary>
    /// The work-warning line while <c>ShowsWorkWarning</c> (DEC-49, DEC-587):
    /// <see cref="Lab15Text.PathsWorkWarning"/> of the paths and the total step count, under the
    /// paths on Paths; null otherwise.
    /// </summary>
    public string? WorkWarning =>
        Tab == Lab15Tab.Paths && ShowsWorkWarning ? Text.Lab15.PathsWorkWarning(Parameters.Paths, StepCount) : null;

    /// <summary>
    /// The Try this experiments offered on the active tab (DEC-274), in definition order: Smile's
    /// five on Smile, Paths' two on Paths.
    /// </summary>
    public IReadOnlyList<TryThis> TryThisOffered =>
        [.. Definition.TryThis.Where(t => (int)t.Values[Lab15.TabId] == (int)Tab)];

    /// <summary>The paths per second at 1x on Paths; never read on Smile, which has no progress.</summary>
    protected override double UnitsPerSecond => PathsPerSecond;

    /// <summary>
    /// The path-steps a progress unit costs (spec Q-070, *Caps*): on Paths one path,
    /// <see cref="StepCount"/> path-steps, exact (as LAB08); on Smile one work item,
    /// <see cref="SmileItemWeight"/>.
    /// </summary>
    protected override int ItemsPerUnit => Tab == Lab15Tab.Paths ? StepCount : SmileItemWeight;

    /// <summary>
    /// On Paths a continuous move previews <see cref="PreviewPathCount"/> paths and no more (spec
    /// Q-070, rule 1; tech-lead, question 25); on Smile no limit.
    /// </summary>
    protected override int? ProvisionalUnitLimit => Tab == Lab15Tab.Paths ? PreviewPathCount : null;

    /// <summary>
    /// Opens a session from a raw query string over <paramref name="computation"/> (default: a new
    /// <see cref="Lab15RunComputation"/>), with <paramref name="workWarningLevel"/> (default
    /// <see cref="Lab15.PathsWorkWarningLevel"/>) and <paramref name="previewItemsPerFrame"/> (default
    /// <see cref="PreviewItemsPerFrame"/>); a test injects lower ones to reach the above-level state
    /// or a held model drag.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The level or the preview cap is 0 or less.</exception>
    public static Lab15Session Open(
        QuantText text,
        string? query,
        ILab15Computation? computation = null,
        int workWarningLevel = Lab15.PathsWorkWarningLevel,
        int previewItemsPerFrame = PreviewItemsPerFrame)
    {
        CheckSeams(workWarningLevel, previewItemsPerFrame);
        return new(
            LabLink.Parse(Definition, query), NormaliseQuery(query), computation ?? new Lab15RunComputation(),
            workWarningLevel, previewItemsPerFrame, text);
    }

    /// <summary>Opens a session from a parsed link, as <see cref="Open"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The level or the preview cap is 0 or less.</exception>
    public static Lab15Session FromLink(
        QuantText text,
        LinkParseResult link,
        ILab15Computation? computation = null,
        int workWarningLevel = Lab15.PathsWorkWarningLevel,
        int previewItemsPerFrame = PreviewItemsPerFrame)
    {
        ArgumentNullException.ThrowIfNull(link);
        CheckSeams(workWarningLevel, previewItemsPerFrame);
        return new Lab15Session(
            link, null, computation ?? new Lab15RunComputation(), workWarningLevel, previewItemsPerFrame, text);
    }

    /// <inheritdoc/>
    protected override Lab15Parameters ParametersFrom(ParameterValues values) => Lab15Parameters.From(values);

    /// <summary>
    /// The progress bound on Paths, the paths (spec Q-068 R3); on Smile, which has no progress, the
    /// run's work items <see cref="Lab15Run.SmileMax"/>, the fill target (spec Q-032, C1).
    /// </summary>
    protected override int SizeOf(Lab15Parameters parameters) =>
        parameters.Tab == Lab15Tab.Paths ? parameters.Paths : Lab15Run.SmileMax;

    /// <summary>
    /// On leaving Paths its progress is remembered; on entering it the remembered progress is
    /// returned (the base clamps it to the paths), 0 on a first entry (spec Q-035, rule 4; DEC-266).
    /// Within a tab the progress is kept.
    /// </summary>
    protected override int ProgressAfterChange(ParameterValues from, ParameterValues to, int? progress)
    {
        var fromTab = TabOf(from);
        var toTab = TabOf(to);
        if (fromTab == toTab)
        {
            return progress ?? 0;
        }

        if (fromTab == Lab15Tab.Paths && progress is { } before)
        {
            _pathsProgress = before;
        }

        return toTab == Lab15Tab.Paths ? _pathsProgress ?? 0 : 0;
    }

    /// <inheritdoc/>
    protected override IEnumerable<LabNotice> LinkNotices(LinkParseResult link) => Lab15LinkNotices.For(link, Text.Lab, Text.Lab15);

    /// <inheritdoc/>
    protected override Lab15Result ResultOf(Lab15Snapshot snapshot, Lab15Parameters parameters) => new(snapshot, parameters);

    /// <summary>
    /// On Smile the eight model sliders are continuous and K*, the paths and the steps hold. On
    /// Paths (spec Q-070, *The per-lab contract, extended*) K*, s0 and rate are continuous; v0,
    /// theta, kappa, xi and rho only while <see cref="PreviewPathCount"/> is at least
    /// <c>min(10, paths)</c>, else held (DEC-583); the maturity, the steps and the paths hold
    /// (DEC-46). The tab is not a slider.
    /// </summary>
    protected override bool IsContinuous(ParameterDefinition parameter)
    {
        if (Tab != Lab15Tab.Paths)
        {
            return IsModel(parameter.Id);
        }

        return parameter.Id switch
        {
            Lab15.CheckMoneynessId or Lab15.SpotId or Lab15.RateId => true,
            _ when IsVarianceProcess(parameter.Id) =>
                PreviewPathCount >= Math.Min(PreviewPathCountMin, Parameters.Paths),
            _ => false,
        };
    }

    /// <summary>
    /// A continuous move holds the drag-start axes (Q-019 rule 3a: before the values change). On
    /// Smile a model move holds <see cref="Lab15ChartModel.AxesFor"/> of the parameters, the shown
    /// snapshot and the drawn surface - the shown one, else the last complete one (spec Q-069, rule
    /// 3). On Paths every continuous move holds <see cref="Lab15PathsChartModel.AxesFor"/> of the
    /// parameters and the shown snapshot, as LAB12's for K* (spec Q-070, rule 2); the drawn paths
    /// are read through the computation only while it holds them for the shown values. On both
    /// tabs the computation is told the move is active, so a Smile frame's fill stops at the drag
    /// ceiling (spec Q-071 rule 7, DEC-591).
    /// </summary>
    protected override void OnMoveStarting(string id)
    {
        Computation.IsMoving = true;
        var shown = Shown;
        if (Tab == Lab15Tab.Paths)
        {
            var drawn = shown is not null && shown.Parameters == Parameters
                && shown.Snapshot.Paths is { } paths && Ready >= paths.DrawnPathCount;
            HeldAxes = Lab15PathsChartModel.AxesFor(Parameters, shown?.Snapshot, drawn ? Computation : null);
            _heldFor = id;
            return;
        }

        if (!IsModel(id))
        {
            return;
        }

        HeldAxes = Lab15ChartModel.AxesFor(Parameters, shown?.Snapshot, shown?.Snapshot.Surface ?? Complete?.Snapshot.Surface);
        _heldFor = id;
    }

    /// <summary>A drag previews and its release fills the rest with the hold cap (rule 1): never AfterMove.</summary>
    protected override bool ReleasesIntoAfterMove() => false;

    /// <summary>
    /// The release of a continuous move clears the held axes and asks for a morph (spec Q-069, rule
    /// 3, DS-12; spec Q-070, rule 2), except a K* drag's, which redraws at once and asks for none
    /// (DEC-582). Any release tells the computation the move is over, so the rest fills at the
    /// release ceiling (spec Q-071 rule 7, DEC-591).
    /// </summary>
    protected override void OnMoveEnded()
    {
        Computation.IsMoving = false;
        if (HeldAxes is null)
        {
            return;
        }

        var heldFor = _heldFor;
        HeldAxes = null;
        _heldFor = null;
        if (heldFor != Lab15.CheckMoneynessId)
        {
            RequestTransition(Transition.Morph);
        }
    }

    /// <summary>
    /// Opening clears the held axes, Paths' remembered progress and the computation's moving flag
    /// (spec Q-071 rule 7): no move or tab state outlives a re-open.
    /// </summary>
    protected override void OnOpened()
    {
        Computation.IsMoving = false;
        HeldAxes = null;
        _heldFor = null;
        _pathsProgress = null;
    }

    // The tab cross-fades. On Smile a model value morphs and K*, the paths and the steps ask for
    // none. On Paths (DEC-582) s0 and rate re-transform and the variance process re-simulates, both
    // morphing; the maturity and the steps change the point count and cross-fade; the paths grow;
    // K* asks for none. The seed cross-fades in the base's ApplySeed, as on every lab (tech-lead).
    /// <inheritdoc/>
    protected override Transition TransitionBetween(ParameterValues from, ParameterValues to)
    {
        var onPaths = TabOf(to) == Lab15Tab.Paths;
        bool crossFade = false, morph = false, grow = false;
        foreach (var parameter in Definition.Parameters)
        {
            var id = parameter.Id;
            if (from[id].Equals(to[id]))
            {
                continue;
            }

            if (id == Lab15.TabId)
            {
                crossFade = true;
            }
            else if (!onPaths)
            {
                morph |= IsModel(id);
            }
            else
            {
                crossFade |= id is Lab15.MaturityId or Lab15.StepsId;
                grow |= id == Lab15.PathsId;
                morph |= id is Lab15.SpotId or Lab15.RateId || IsVarianceProcess(id);
            }
        }

        return crossFade ? Transition.CrossFade
            : morph ? Transition.Morph
            : grow ? Transition.Grow
            : Transition.None;
    }

    /// <summary>
    /// The message refusing a value: <see cref="LabSession{TParameters, TSnapshot, TResult, TComputation}.OutOfRangeMessage"/>,
    /// in percent for r (spec Q-044), as LAB12. LAB15 has no constraint and no product limit, and its
    /// tab has no control, so <see cref="ParameterCheck.ConstraintViolated"/> and
    /// <see cref="ParameterCheck.NotAChoice"/> throw.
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

    /// <summary>
    /// The name a message gives <paramref name="parameter"/>: its symbol; the tab, the paths and the
    /// steps, which have none, by their label (DEC-564).
    /// </summary>
    protected override string Symbol(ParameterDefinition parameter) =>
        parameter.Id is Lab15.TabId or Lab15.PathsId or Lab15.StepsId
            ? Text.Lab15.ParameterLabel(parameter.Id)
            : Text.Lab15.ParameterSymbol(parameter.Id);

    /// <summary>
    /// The spec every Smile panel control renders from (<see cref="Lab15Controls.Spec"/>): r in
    /// percent (DEC-396), v0 and theta unscaled (rule 6). A parameter with no control on the panel
    /// has none.
    /// </summary>
    protected override ControlSpec? ControlSpecOf(ParameterDefinition parameter) =>
        IsModel(parameter.Id) ? Lab15Controls.Spec(parameter.Id) : null;

    // The level and the preview cap are above 0, stricter than the base's non-negative level.
    private static void CheckSeams(int workWarningLevel, int previewItemsPerFrame)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(workWarningLevel);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(previewItemsPerFrame);
    }

    // The eight model parameters, the Smile panel's (Lab15Controls.PanelParameterIds): K* is Real
    // and Model-class in the definition but is the Paths tab's check strike, so the class is not used.
    private static bool IsModel(string id) => Lab15Controls.PanelParameterIds.Contains(id);

    // The variance process v0, theta, kappa, xi and rho: on Paths a change re-simulates every path.
    private static bool IsVarianceProcess(string id) =>
        id is Lab15.InitialVarianceId or Lab15.LongRunVarianceId or Lab15.MeanReversionId or Lab15.VolOfVolId
            or Lab15.CorrelationId;

    private static Lab15Tab TabOf(ParameterValues values) => (Lab15Tab)(int)values[Lab15.TabId];
}
