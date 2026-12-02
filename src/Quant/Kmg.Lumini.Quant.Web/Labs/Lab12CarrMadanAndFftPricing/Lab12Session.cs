using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.LabEngine.Parameters;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// One LAB12 session (spec Q-040, *The per-lab contract* and rules 1-3), on
/// <see cref="LabSession{TParameters, TSnapshot, TResult, TComputation}"/> (spec Q-019), as
/// <see cref="Lab08Session"/>: the parameter values, the seed and one <see cref="ILab12Computation"/>
/// that fills in slices. LAB12 has no progress (spec Q-032): the playback is pinned at the paths,
/// the run's work items, and there is no playback bar. It applies a change - a parameter, a typed
/// value, a preset, a Try this, reset, a new or typed seed - and reports the
/// <see cref="Transition"/> it asks for; it owns the canonical query, the Share URL, the link's
/// notices, the work-warning and grid-warning state and the held axes. LAB12 has no product limit,
/// so there is no product stop. Plain C#: no JS interop, no clock, no random source.
/// </summary>
/// <remarks>
/// <para><b>Fill</b> (rule 1, R2): a path costs one item, so every frame plans with
/// <c>itemsPerUnit = 1</c> towards the paths. A model change (S0, r, sigma, T) re-folds the Monte
/// Carlo from the stored normals, so a model drag gets provisional frames above the preview cap
/// and stops at it; the strip, the curve, the errors and the integrand are exact every frame.
/// Every model release is <see cref="FillChange.AfterMove"/>, refilling with the refill cap, as
/// <see cref="Lab10Session"/>. A seed or paths change fills the Monte Carlo under the hold view
/// (DEC-46); a damping, structure (n, eta, the quadrature, the interpolation) or view (K*) change
/// fills nothing.</para>
/// <para><b>Fill before live</b> (rule 2, DEC-54): until the stage's first frame a read of
/// <c>Shown</c> or <c>Complete</c> fills completely and synchronously - only when the paths are at
/// or below the work level. Above it nothing is computed before live; the deterministic parts are
/// drawn from <see cref="Theory"/> and <see cref="Lab12Strip.For"/>.</para>
/// <para><b>The level seam</b>: <see cref="Open"/> and <see cref="FromLink"/> take the work level
/// (default <see cref="Lab12.WorkWarningLevel"/>) and the grid level (default
/// <see cref="Lab12.GridWarningExponent"/>), as <see cref="Lab10Session"/>'s two levels;
/// <c>Reopen</c> keeps both, and every reader reads them, never the constants. The grid level
/// drives only <see cref="GridWarning"/>, never the fill.</para>
/// <para><b>The held axes</b> (rule 3, DEC-218): a model drag holds the drag-start
/// <see cref="Lab12ChartModel.AxesFor"/> in <see cref="HeldAxes"/>; a K* drag holds nothing, and an
/// n, eta or paths drag holds the last frame (<see cref="FillChange.Held"/>). The release clears
/// them and, when the axes moved, asks for a morph. Opening clears them.</para>
/// <para><b>Transitions</b>: n, eta, the quadrature and the interpolation cross-fade; S0, r,
/// sigma, T and the damping morph; the paths and the seed (in the base's <c>ApplySeed</c>)
/// cross-fade, only the Monte Carlo marks differing (R4); K* redraws at once. A drag asks for
/// <see cref="Transition.None"/>.</para>
/// <para><b>Percent controls</b> (DEC-396, spec Q-044): r and sigma are typed and refused in
/// percent (<see cref="Lab12Controls.Spec"/>), so "3.1" for r stores 0.031.</para>
/// </remarks>
public sealed class Lab12Session : LabSession<Lab12Parameters, Lab12Snapshot, Lab12Result, ILab12Computation>
{
    /// <summary>The lab's path relative to the site's base URI.</summary>
    public const string RelativePath = "labs/" + Lab12.Slug;

    // The caps at rule 1's values (question 17): LAB08's.

    /// <summary>The most paths a provisional frame re-folds (rule 1): 10 000. <see cref="FillPolicy"/> rejects a zero cap.</summary>
    public const int PreviewItemsPerFrame = 10_000;

    /// <summary>The most paths a held frame, or a frame filling on towards the paths, fills: 50 000.</summary>
    public const int HoldItemsPerFrame = 50_000;

    /// <summary>The most paths a frame fills after a model drag (<see cref="FillChange.AfterMove"/>), equal to the hold cap.</summary>
    public const int RefillItemsPerFrame = HoldItemsPerFrame;

    private static readonly LabDefinition Definition = Lab12.Definition;

    private Lab12Session(
        LinkParseResult link, string? appliedQuery, ILab12Computation computation, int workWarningLevel, int gridWarningExponent, QuantText text)
        : base(Definition, computation, workWarningLevel, RelativePath, "LAB12", text)
    {
        // Set before Initialise, as Lab10Session's hedge level.
        GridWarningExponent = gridWarningExponent;
        Initialise(link, appliedQuery);
    }

    /// <summary>The theory of the current parameters, with no run (<see cref="Lab12Theory.For"/>).</summary>
    public Lab12Theory Theory => Lab12Theory.For(Parameters);

    /// <summary>
    /// The grid level: the grid exponent n above which <see cref="GridWarning"/> shows; injected on
    /// opening and kept by <c>Reopen</c>.
    /// </summary>
    public int GridWarningExponent { get; }

    /// <summary>
    /// The axes held at the start of a model drag (rule 3, DEC-218), which the stage frame builds
    /// the chart model with; null otherwise. Set when such a drag starts, cleared by its release and
    /// by opening; a K*, n, eta or paths drag sets nothing.
    /// </summary>
    public Lab12Axes? HeldAxes { get; private set; }

    /// <summary>True when <c>Shown</c> is provisional: its Monte Carlo values are taken at fewer paths than the paths.</summary>
    public bool IsProvisional => Shown?.Snapshot.IsProvisional ?? false;

    /// <summary>The paths <c>Shown</c>'s Monte Carlo values are taken at; 0 with no result.</summary>
    public int Prefix => Shown?.Snapshot.Prefix ?? 0;

    /// <summary>The total work: the paths.</summary>
    public override long WorkTotal => Parameters.Paths;

    /// <summary>The work-warning line under the paths, "200 000 Monte Carlo paths", while <c>ShowsWorkWarning</c>; null otherwise.</summary>
    public string? WorkWarning => ShowsWorkWarning ? Text.Lab12.WorkWarning(Parameters.Paths) : null;

    /// <summary>
    /// The warning line under Grid size N, "N = 65 536 grid points", while the grid exponent is
    /// above <see cref="GridWarningExponent"/>; null otherwise. It gates nothing.
    /// </summary>
    public string? GridWarning =>
        Parameters.GridExponent > GridWarningExponent ? Text.Lab12.GridWarning(Parameters.GridSize) : null;

    /// <summary>Never read: LAB12 has no progress (spec Q-032, rule 10).</summary>
    protected override double UnitsPerSecond => 1;

    /// <summary>A work item is one path (R2).</summary>
    protected override int ItemsPerUnit => 1;

    /// <summary>
    /// Opens a session from a raw query string over <paramref name="computation"/> (default: a new
    /// <see cref="Lab12RunComputation"/>), with <paramref name="workWarningLevel"/> (default
    /// <see cref="Lab12.WorkWarningLevel"/>) and <paramref name="gridWarningExponent"/> (default
    /// <see cref="Lab12.GridWarningExponent"/>); a test injects lower ones to reach the above-level
    /// states.
    /// </summary>
    public static Lab12Session Open(
        QuantText text,
        string? query,
        ILab12Computation? computation = null,
        int workWarningLevel = Lab12.WorkWarningLevel,
        int gridWarningExponent = Lab12.GridWarningExponent) =>
        new(
            LabLink.Parse(Definition, query), NormaliseQuery(query), computation ?? new Lab12RunComputation(),
            workWarningLevel, gridWarningExponent, text);

    /// <summary>Opens a session from a parsed link, as <see cref="Open"/>.</summary>
    public static Lab12Session FromLink(
        QuantText text,
        LinkParseResult link,
        ILab12Computation? computation = null,
        int workWarningLevel = Lab12.WorkWarningLevel,
        int gridWarningExponent = Lab12.GridWarningExponent)
    {
        ArgumentNullException.ThrowIfNull(link);
        return new Lab12Session(link, null, computation ?? new Lab12RunComputation(), workWarningLevel, gridWarningExponent, text);
    }

    /// <inheritdoc/>
    protected override Lab12Parameters ParametersFrom(ParameterValues values) => Lab12Parameters.From(values);

    /// <summary>The run's work items, the paths: no state has progress, so the run's maximum is the fill target (spec Q-032, C1).</summary>
    protected override int SizeOf(Lab12Parameters parameters) => parameters.Paths;

    /// <inheritdoc/>
    protected override IEnumerable<LabNotice> LinkNotices(LinkParseResult link) => Lab12LinkNotices.For(link, Text.Lab, Text.Lab12);

    /// <inheritdoc/>
    protected override Lab12Result ResultOf(Lab12Snapshot snapshot, Lab12Parameters parameters) => new(snapshot, parameters);

    /// <summary>The five model sliders and K* are continuous; n, eta and the paths hold; the two choices are not sliders.</summary>
    protected override bool IsContinuous(ParameterDefinition parameter) =>
        parameter.Kind != ParameterKind.Choice && parameter.Class is ParameterClass.Model or ParameterClass.View;

    /// <summary>A model move holds the drag-start axes (rule 3, Q-019 rule 3a: before the values change).</summary>
    protected override void OnMoveStarting(string id)
    {
        if (Definition.Parameter(id).Class == ParameterClass.Model)
        {
            HeldAxes = Lab12ChartModel.AxesFor(Parameters);
        }
    }

    /// <summary>A model move re-folds, never refills (rule 1): its release is always AfterMove, with the refill cap.</summary>
    protected override bool ReleasesIntoAfterMove() => true;

    /// <summary>Every release clears the held axes and, when the axes moved, asks for a morph to the new ones (rule 3).</summary>
    protected override void OnMoveEnded()
    {
        if (HeldAxes is { } held)
        {
            HeldAxes = null;
            if (held != Lab12ChartModel.AxesFor(Parameters))
            {
                RequestTransition(Transition.Morph);
            }
        }
    }

    /// <summary>Opening clears the held axes: no move state outlives a re-open.</summary>
    protected override void OnOpened() => HeldAxes = null;

    // n, eta, the quadrature, the interpolation and the paths cross-fade; a model value (the
    // damping included) morphs; K* redraws at once.
    /// <inheritdoc/>
    protected override Transition TransitionBetween(ParameterValues from, ParameterValues to)
    {
        bool crossFade = false, morph = false;
        foreach (var parameter in Definition.Parameters)
        {
            if (from[parameter.Id].Equals(to[parameter.Id]))
            {
                continue;
            }

            switch (parameter.Id)
            {
                case Lab12.GridExponentId or Lab12.FrequencyStepId or Lab12.QuadratureId or Lab12.InterpolationId
                    or Lab12.PathsId:
                    crossFade = true;
                    break;
                case Lab12.IntegrandStrikeId:
                    break;
                default:
                    morph = true;
                    break;
            }
        }

        return crossFade ? Transition.CrossFade
            : morph ? Transition.Morph
            : Transition.None;
    }

    /// <summary>
    /// The message refusing a value: <see cref="LabSession{TParameters, TSnapshot, TResult, TComputation}.OutOfRangeMessage"/>,
    /// in percent for r and sigma (spec Q-044), as LAB10; for the grid exponent, whose field reads
    /// the grid size N, <see cref="Lab12Text.GridSizeMessage"/> (DEC-376). LAB12 has no constraint and no product
    /// limit, and its choices are segmented controls, so <see cref="ParameterCheck.ConstraintViolated"/>
    /// and <see cref="ParameterCheck.NotAChoice"/> throw.
    /// </summary>
    protected override string MessageFor(ParameterDefinition parameter, ParameterCheck check)
    {
        if (check is ParameterCheck.ConstraintViolated or ParameterCheck.NotAChoice)
        {
            throw new ArgumentOutOfRangeException(
                nameof(check), check, $"Parameter '{parameter.Id}' cannot be refused with {check}.");
        }

        return parameter.Id == Lab12.GridExponentId ? Text.Lab12.GridSizeMessage : OutOfRangeMessage(parameter);
    }

    /// <summary>
    /// The name a message gives <paramref name="parameter"/>: its symbol; the paths, which have no
    /// symbol, by their panel label "Monte Carlo paths".
    /// </summary>
    protected override string Symbol(ParameterDefinition parameter) =>
        parameter.Id == Lab12.PathsId ? Text.Lab12.ParameterLabel(parameter.Id) : Text.Lab12.ParameterSymbol(parameter.Id);

    /// <summary>
    /// The spec every non-choice panel control renders from (<see cref="Lab12Controls.Spec"/>): r
    /// and sigma in percent (DEC-396). A choice has none.
    /// </summary>
    protected override ControlSpec? ControlSpecOf(ParameterDefinition parameter) =>
        parameter.Kind == ParameterKind.Choice ? null : Lab12Controls.Spec(parameter.Id);
}
