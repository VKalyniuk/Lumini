using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.LabEngine.Parameters;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// One LAB07 session (spec Q-024, *The per-lab contract* and rules 1-4, 6), on
/// <see cref="LabSession{TParameters, TSnapshot, TResult, TComputation}"/> (spec Q-019): the
/// parameter values, the seed, the <see cref="Labs.Playback"/> over the points (1x = 1 000 points
/// per second) and one <see cref="ILab07Computation"/> that fills in slices. It applies a change - a
/// parameter, a typed value, a preset, a Try this, reset, a new or typed seed - and reports the
/// <see cref="Transition"/> it asks for; it owns the canonical query, the Share URL, the link's
/// notices, the product stop and refusal (R5), the work-warning state and the held axis.
/// Plain C#: no JS interop, no clock, no random source.
/// </summary>
/// <remarks>
/// <para><b>Fill</b> (rule 1, R2): a point costs one item in each of the R replicates, so every
/// frame plans with <c>itemsPerUnit = R</c>. The estimator switch keeps the run's ready prefix
/// (both estimators come from the same points) and fills nothing. No parameter is a continuous
/// move: the estimator is a segmented choice, and an n or reps drag holds
/// (<see cref="FillChange.Held"/>), with no preview; n updates once each value it passes through
/// is ready. DEC-44's preview never shows.</para>
/// <para><b>Fill before live</b> (rule 3, DEC-54): until the stage's first frame the session is
/// not live, and a read of <c>Shown</c> or <c>Complete</c> fills completely and synchronously -
/// only when <c>N x R &lt;= </c> the work level. Above it nothing is computed before live (not
/// even a retarget), with the theory from <see cref="Theory"/>. At or below the level a failing
/// first computation, in the constructor, throws.</para>
/// <para><b>The level seam</b>: <see cref="Open"/> and <see cref="FromLink"/> take the work level
/// (default <see cref="Lab07.WorkWarningLevel"/>); <c>Reopen</c> keeps it, and every reader reads
/// it, never the constant.</para>
/// <para><b>The held axis</b> (rule 6, DEC-166): an n drag holds the drag-start
/// <see cref="Lab07ChartModel.AxesFor"/> in <see cref="HeldAxes"/> (through
/// <c>OnHeldDragStarting</c>), since the convergence chart's x axis ends at N; a reps drag holds
/// nothing. The release clears it and, when the axis moved, asks for a morph. Opening clears it.</para>
/// <para><b>Transitions</b>: the seed cross-fades (in the base's <c>ApplySeed</c>); an estimator
/// change morphs; an n or reps change grows. A drag asks for <see cref="Transition.None"/>.</para>
/// </remarks>
public sealed class Lab07Session : LabSession<Lab07Parameters, Lab07Snapshot, Lab07Result, ILab07Computation>
{
    /// <summary>Playback at 1x adds 1 000 points per second (spec Q-024, *The per-lab contract*).</summary>
    public const double PointsPerSecond = 1_000;

    /// <summary>The lab's path relative to the site's base URI.</summary>
    public const string RelativePath = "labs/" + Lab07.Slug;

    // The caps at rule 2's starting values; the profile task (task 12) confirms them.

    /// <summary>
    /// The most items a provisional frame fills (rule 2). LAB07 has no continuous move, so no
    /// preview path uses it; it is kept for the base's contract (<see cref="FillPolicy"/> requires
    /// it positive).
    /// </summary>
    public const int PreviewItemsPerFrame = 10_000;

    /// <summary>
    /// The most items (points across all replicates) a held frame, or a frame filling on towards N,
    /// fills (rule 2): LAB04's measured value, above its floor, the 1x advance at the default R,
    /// 1 000 /s x 50 ms x R.
    /// </summary>
    public const int HoldItemsPerFrame = 20_000;

    /// <summary>
    /// The refill cap, equal to the hold cap: LAB07 has no <see cref="FillChange.AfterMove"/>, so
    /// it is never used (<see cref="FillPolicy"/> requires it positive; rule 2).
    /// </summary>
    public const int RefillItemsPerFrame = HoldItemsPerFrame;

    /// <summary>
    /// The most main-run point reads per frame, shared by the chart model's dot cache and the
    /// raster fold, dots first (rule 2, *The square*): LAB01's per-item hold.
    /// </summary>
    public const int PointReadsPerFrame = 6_000;

    private static readonly LabDefinition Definition = Lab07.Definition;

    private Lab07Session(LinkParseResult link, string? appliedQuery, ILab07Computation computation, int workWarningLevel, QuantText text)
        : base(Definition, computation, workWarningLevel, RelativePath, "LAB07", text)
    {
        Initialise(link, appliedQuery);
    }

    /// <summary>The theory of the current parameters, with no run (<see cref="Lab07Theory.For"/>): the band, the curve and the theory readouts while <c>HasResult</c> is false.</summary>
    public Lab07Theory Theory => Lab07Theory.For(Parameters);

    /// <summary>
    /// The axis held at the start of an n drag (rule 6, DEC-166), which the stage frame builds the
    /// chart model with; null otherwise. Set when such a drag starts, cleared by its release and by
    /// opening; a reps drag sets nothing.
    /// </summary>
    public Lab07Axes? HeldAxes { get; private set; }

    /// <summary>True when <c>Shown</c> is provisional: its values are taken at fewer points than its progress.</summary>
    public bool IsProvisional => Shown?.Snapshot.IsProvisional ?? false;

    /// <summary>The points <c>Shown</c>'s values are taken at; 0 with no result.</summary>
    public int Prefix => Shown?.Snapshot.Prefix ?? 0;

    /// <summary>The items one point costs, one in each replicate, R: the fill plan's items per progress unit (R2).</summary>
    public int ItemsPerPoint => Parameters.Replicates;

    /// <summary>The total work N x R, in points.</summary>
    public override long WorkTotal => (long)Parameters.Points * Parameters.Replicates;

    /// <summary>The work-warning line, "N × R = 5 000 000 points", while <c>ShowsWorkWarning</c>; null otherwise.</summary>
    public string? WorkWarning =>
        ShowsWorkWarning ? Text.Lab07.WorkWarning(Parameters.Points, Parameters.Replicates) : null;

    /// <inheritdoc/>
    protected override double UnitsPerSecond => PointsPerSecond;

    /// <inheritdoc/>
    protected override int ItemsPerUnit => ItemsPerPoint;

    /// <summary>
    /// Opens a session from a raw query string over <paramref name="computation"/> (default: a new
    /// <see cref="Lab07RunComputation"/>), with <paramref name="workWarningLevel"/> (default
    /// <see cref="Lab07.WorkWarningLevel"/>; a test injects a lower one to reach the above-level state).
    /// </summary>
    public static Lab07Session Open(QuantText text, string? query, ILab07Computation? computation = null, int workWarningLevel = Lab07.WorkWarningLevel) =>
        new(LabLink.Parse(Definition, query), NormaliseQuery(query), computation ?? new Lab07RunComputation(), workWarningLevel, text);

    /// <summary>Opens a session from a parsed link, as <see cref="Open"/>.</summary>
    public static Lab07Session FromLink(QuantText text, LinkParseResult link, ILab07Computation? computation = null, int workWarningLevel = Lab07.WorkWarningLevel)
    {
        ArgumentNullException.ThrowIfNull(link);
        return new Lab07Session(link, null, computation ?? new Lab07RunComputation(), workWarningLevel, text);
    }

    /// <summary>
    /// The largest value parameter <paramref name="id"/> may take now (R5):
    /// <see cref="LabDefinition.EffectiveMax"/> over <c>Values</c>, so N follows R and R follows N;
    /// the estimator's static maximum.
    /// </summary>
    public double EffectiveMax(string id) => Lab07Controls.EffectiveMax(id, Values);

    /// <summary>
    /// Where a slider drag or key move of <paramref name="id"/> from <paramref name="current"/>
    /// towards <paramref name="proposed"/> stops (UX-15; rule 4, R5): the product stop at
    /// <see cref="EffectiveMax"/> for N and R (Home and End included), else
    /// <paramref name="proposed"/> unchanged.
    /// </summary>
    public ControlStop StopAt(string id, double current, double proposed)
    {
        ArgumentNullException.ThrowIfNull(id);
        return Lab07Controls.ProductStop(id, current, proposed, Values);
    }

    /// <inheritdoc/>
    protected override Lab07Parameters ParametersFrom(ParameterValues values) => Lab07Parameters.From(values);

    /// <summary>The playback runs over the points, N.</summary>
    protected override int SizeOf(Lab07Parameters parameters) => parameters.Points;

    /// <inheritdoc/>
    protected override IEnumerable<LabNotice> LinkNotices(LinkParseResult link) => Lab07LinkNotices.For(link, Text.Lab, Text.Lab07);

    /// <inheritdoc/>
    protected override Lab07Result ResultOf(Lab07Snapshot snapshot, Lab07Parameters parameters) => new(snapshot, parameters);

    /// <summary>No LAB07 parameter is a continuous move: the estimator is a segmented choice, n and reps are held sizes (rule 1).</summary>
    protected override bool IsContinuous(ParameterDefinition parameter) => false;

    /// <summary>An n drag starts: the convergence axis holds at its drag-start end (rule 6, Q-019's hook); a reps drag holds nothing.</summary>
    protected override void OnHeldDragStarting(string id)
    {
        if (id is Lab07.PointsId)
        {
            HeldAxes = Lab07ChartModel.AxesFor(Parameters);
        }
    }

    /// <summary>
    /// The release of a drag clears the held axis and, when the axis moved, asks for a morph to the
    /// new one (rule 6); the release itself is always Discrete (rule 1).
    /// </summary>
    protected override void OnMoveEnded()
    {
        if (HeldAxes is { } held)
        {
            HeldAxes = null;
            if (held != Lab07ChartModel.AxesFor(Parameters))
            {
                RequestTransition(Transition.Morph);
            }
        }
    }

    /// <summary>Opening clears the held axis.</summary>
    protected override void OnOpened() => HeldAxes = null;

    // LAB07 has no Structure parameter, so a parameter change never cross-fades: an estimator change
    // morphs; an n or reps change grows.
    /// <inheritdoc/>
    protected override Transition TransitionBetween(ParameterValues from, ParameterValues to)
    {
        bool morph = false, grow = false;
        foreach (var parameter in Definition.Parameters)
        {
            if (from[parameter.Id].Equals(to[parameter.Id]) || !Definition.Applies(parameter.Id, to))
            {
                continue;
            }

            if (parameter.Id is Lab07.PointsId or Lab07.ReplicatesId)
            {
                grow = true;
            }
            else
            {
                morph = true;
            }
        }

        return morph ? Transition.Morph
            : grow ? Transition.Grow
            : Transition.None;
    }

    /// <summary>
    /// The message refusing a value: a typed or dragged N or R over the product limit with
    /// <see cref="Lab07Text.ProductLimitMessage"/> (DEC-59, R5), otherwise the range or
    /// whole-number message.
    /// </summary>
    protected override string MessageFor(ParameterDefinition parameter, ParameterCheck check)
    {
        if (check == ParameterCheck.ConstraintViolated)
        {
            return parameter.Id switch
            {
                // The product limit: name the other size and the largest allowed value.
                Lab07.PointsId => Text.Lab07.ProductLimitMessage(
                    parameter.Id, Parameters.Replicates, (long)EffectiveMax(parameter.Id)),
                Lab07.ReplicatesId => Text.Lab07.ProductLimitMessage(
                    parameter.Id, Parameters.Points, (long)EffectiveMax(parameter.Id)),
                _ => throw new ArgumentOutOfRangeException(
                    nameof(check), check, $"Parameter '{parameter.Id}' has no constraint."),
            };
        }

        if (check == ParameterCheck.NotAChoice)
        {
            throw new ArgumentOutOfRangeException(
                nameof(check), check, $"Parameter '{parameter.Id}' cannot be refused with {check}.");
        }

        var symbol = Text.Lab07.ParameterSymbol(parameter.Id);
        return parameter.Kind == ParameterKind.Integer
            ? Text.Lab.WholeNumberMessage(symbol, parameter.Min, parameter.Max)
            : Text.Lab.RangeMessage(symbol, parameter.Min, parameter.Max);
    }

    /// <inheritdoc/>
    protected override string Symbol(ParameterDefinition parameter) => Text.Lab07.ParameterSymbol(parameter.Id);
}
