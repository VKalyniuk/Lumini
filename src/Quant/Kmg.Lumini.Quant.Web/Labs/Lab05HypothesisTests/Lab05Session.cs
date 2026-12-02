using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.LabEngine.Parameters;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// One LAB05 session (spec Q-020, *The per-lab contract* and rules 1-4, 6), on
/// <see cref="LabSession{TParameters, TSnapshot, TResult, TComputation}"/> (spec Q-019): the
/// parameter values, the seed, the <see cref="Labs.Playback"/> over the replicates (1x = 50
/// replicates per second) and one <see cref="ILab05Computation"/> that fills in slices. It applies a
/// change - a parameter, a typed value, a preset, a Try this, reset, a new or typed seed - and
/// reports the <see cref="Transition"/> it asks for; it owns the canonical query, the Share URL, the
/// link's notices, the product stop and refusal (R5), the work-warning state and the held axes.
/// Plain C#: no JS interop, no clock, no random source.
/// </summary>
/// <remarks>
/// <para><b>Fill</b> (rule 1, R2): a replicate costs up to <c>n + 1</c> items (its observations
/// plus one test), so every frame plans with <c>itemsPerUnit = n + 1</c>. A mu, mu0, sigma, alpha
/// or family change keeps the run's ready prefix (Z moves by Delta, an alpha change recounts, a
/// family change regroups), so a model drag fills nothing and every frame draws the exact result;
/// its release is always <see cref="FillChange.Discrete"/>, never <see cref="FillChange.AfterMove"/>.</para>
/// <para><b>Fill before live</b> (rule 3, DEC-54): until the stage's first frame the session is
/// not live, and a read of <c>Shown</c> or <c>Complete</c> fills completely and synchronously -
/// only when <c>n × R &lt;= </c> the work level. Above it nothing is computed before live (not
/// even a retarget), with the theory from <see cref="Theory"/>. At or below the level a failing
/// first computation, in the constructor, throws.</para>
/// <para><b>The level seam</b>: <see cref="Open"/> and <see cref="FromLink"/> take the work level
/// (default <see cref="Lab05.WorkWarningLevel"/>); <c>Reopen</c> keeps it, and every reader reads
/// it, never the constant.</para>
/// <para><b>Moves</b> (DEC-44, DEC-46): a drag or held key on a Model-class parameter (mu0, mu,
/// sigma, alpha, family) is a continuous move until <c>DragEnd</c> or <c>SliderKeyEnd</c>; a drag
/// on n or R holds (<see cref="FillChange.Held"/>), with no preview, and n updates once each value
/// it passes through is ready.</para>
/// <para><b>The held axes</b> (rule 6, DEC-116, DEC-117): a mu, mu0, sigma or n drag holds the
/// whole drag-start <see cref="Lab05ChartModel.AxesFor"/> in <see cref="HeldAxes"/> (n through
/// <c>OnHeldDragStarting</c>); an alpha, family or R drag holds nothing. The release clears them
/// and, when the axes moved, asks for a morph. Opening clears them.</para>
/// <para><b>Transitions</b>: the seed cross-fades; a mu0, mu, sigma, alpha, n or family change
/// morphs; an R change grows. A drag asks for <see cref="Transition.None"/>.</para>
/// </remarks>
public sealed class Lab05Session : LabSession<Lab05Parameters, Lab05Snapshot, Lab05Result, ILab05Computation>
{
    /// <summary>Playback at 1x adds 50 replicates per second (spec Q-020, *The per-lab contract*).</summary>
    public const double ReplicatesPerSecond = 50;

    /// <summary>The lab's path relative to the site's base URI.</summary>
    public const string RelativePath = "labs/" + Lab05.Slug;

    // The caps at their floors (spec Q-020, rule 2); the profile task confirms them.

    /// <summary>
    /// The most items (observations plus tests, across all replicates) a provisional frame fills:
    /// at least the default work, <c>R (n + 1)</c> = 1 000 × 26 = 26 000 items (rule 2).
    /// </summary>
    public const int PreviewItemsPerFrame = 30_000;

    /// <summary>
    /// The most items a held frame, or a frame filling on towards R, fills (LAB04's measured
    /// value): at least playback's largest per-frame advance at the default <c>n = 25</c>,
    /// 64 × 50 /s × 50 ms = 160 replicates of 26 items, 4 160 items (rule 2). Above <c>n = 124</c>
    /// a 64x playback outruns it and shows the hold (DEC-115's residual).
    /// </summary>
    public const int HoldItemsPerFrame = 20_000;

    /// <summary>
    /// The refill cap, equal to the hold cap: LAB05 has no <see cref="FillChange.AfterMove"/>, so
    /// it is never used (<see cref="FillPolicy"/> requires it positive; rule 2).
    /// </summary>
    public const int RefillItemsPerFrame = HoldItemsPerFrame;

    private static readonly LabDefinition Definition = Lab05.Definition;

    private Lab05Session(LinkParseResult link, string? appliedQuery, ILab05Computation computation, int workWarningLevel, QuantText text)
        : base(Definition, computation, workWarningLevel, RelativePath, "LAB05", text)
    {
        Initialise(link, appliedQuery);
    }

    /// <summary>The theory of the current parameters, with no run (<see cref="Lab05Theory.For"/>): the curves, the regions and the theory readouts while <c>HasResult</c> is false.</summary>
    public Lab05Theory Theory => Lab05Theory.For(Parameters);

    /// <summary>
    /// The axes held at the start of a mu, mu0, sigma or n drag (rule 6, DEC-116, DEC-117), which
    /// the stage frame builds the chart model with; null otherwise. Set when such a drag starts,
    /// cleared by its release and by opening; an alpha, family or R drag sets nothing.
    /// </summary>
    public Lab05Axes? HeldAxes { get; private set; }

    /// <summary>True when <c>Shown</c> is provisional: its values are taken at fewer replicates than its progress.</summary>
    public bool IsProvisional => Shown?.Snapshot.IsProvisional ?? false;

    /// <summary>The replicates <c>Shown</c>'s values are taken at, {0} of the stage tag; 0 with no result.</summary>
    public int Prefix => Shown?.Snapshot.Prefix ?? 0;

    /// <summary>The items one replicate costs at most, <c>n + 1</c>: the fill plan's items per progress unit (R2).</summary>
    public int ItemsPerReplicate => Parameters.Observations + 1;

    /// <summary>The total work n × R, in draws.</summary>
    public override long WorkTotal => (long)Parameters.Observations * Parameters.Replicates;

    /// <summary>The work-warning line, "n × R = 500 000 draws", while <c>ShowsWorkWarning</c>; null otherwise.</summary>
    public string? WorkWarning =>
        ShowsWorkWarning ? Text.Lab05.WorkWarning(Parameters.Observations, Parameters.Replicates) : null;

    /// <inheritdoc/>
    protected override double UnitsPerSecond => ReplicatesPerSecond;

    /// <inheritdoc/>
    protected override int ItemsPerUnit => ItemsPerReplicate;

    /// <summary>
    /// Opens a session from a raw query string over <paramref name="computation"/> (default: a new
    /// <see cref="Lab05RunComputation"/>), with <paramref name="workWarningLevel"/> (default
    /// <see cref="Lab05.WorkWarningLevel"/>; a test injects a lower one to reach the above-level state).
    /// </summary>
    public static Lab05Session Open(QuantText text, string? query, ILab05Computation? computation = null, int workWarningLevel = Lab05.WorkWarningLevel) =>
        new(LabLink.Parse(Definition, query), NormaliseQuery(query), computation ?? new Lab05RunComputation(), workWarningLevel, text);

    /// <summary>Opens a session from a parsed link, as <see cref="Open"/>.</summary>
    public static Lab05Session FromLink(QuantText text, LinkParseResult link, ILab05Computation? computation = null, int workWarningLevel = Lab05.WorkWarningLevel)
    {
        ArgumentNullException.ThrowIfNull(link);
        return new Lab05Session(link, null, computation ?? new Lab05RunComputation(), workWarningLevel, text);
    }

    /// <summary>
    /// The largest value parameter <paramref name="id"/> may take now (R5):
    /// <see cref="LabDefinition.EffectiveMax"/> over <c>Values</c>, so n follows R and R follows n;
    /// any other parameter's static maximum.
    /// </summary>
    public double EffectiveMax(string id) => Lab05Controls.EffectiveMax(id, Values);

    /// <summary>
    /// Where a slider drag or key move of <paramref name="id"/> from <paramref name="current"/>
    /// towards <paramref name="proposed"/> stops (UX-15; rule 4, R5): the product stop at
    /// <see cref="EffectiveMax"/> for n and R (Home and End included, since a key's next value is
    /// the static maximum), else <paramref name="proposed"/> unchanged.
    /// </summary>
    public ControlStop StopAt(string id, double current, double proposed)
    {
        ArgumentNullException.ThrowIfNull(id);
        return Lab05Controls.ProductStop(id, current, proposed, Values);
    }

    /// <inheritdoc/>
    protected override Lab05Parameters ParametersFrom(ParameterValues values) => Lab05Parameters.From(values);

    /// <summary>The playback runs over the replicates, R.</summary>
    protected override int SizeOf(Lab05Parameters parameters) => parameters.Replicates;

    /// <inheritdoc/>
    protected override IEnumerable<LabNotice> LinkNotices(LinkParseResult link) => Lab05LinkNotices.For(link, Text.Lab, Text.Lab05);

    /// <inheritdoc/>
    protected override Lab05Result ResultOf(Lab05Snapshot snapshot, Lab05Parameters parameters) => new(snapshot, parameters);

    /// <summary>A mu, mu0 or sigma move starts: the axes hold at their drag-start values (rule 6); alpha and family hold nothing.</summary>
    protected override void OnMoveStarting(string id)
    {
        if (id is Lab05.MuId or Lab05.Mu0Id or Lab05.SigmaId)
        {
            HeldAxes = Lab05ChartModel.AxesFor(Parameters);
        }
    }

    /// <summary>An n drag starts: the axes hold at their drag-start values (rule 6, Q-019's hook); an R drag holds nothing.</summary>
    protected override void OnHeldDragStarting(string id)
    {
        if (id is Lab05.ObservationsId)
        {
            HeldAxes = Lab05ChartModel.AxesFor(Parameters);
        }
    }

    /// <summary>
    /// The release of a drag clears the held axes and, when the axes moved, asks for a morph to the
    /// new ones (rule 6); the release itself is always Discrete (rule 1).
    /// </summary>
    protected override void OnMoveEnded()
    {
        if (HeldAxes is { } held)
        {
            HeldAxes = null;
            if (held != Lab05ChartModel.AxesFor(Parameters))
            {
                RequestTransition(Transition.Morph);
            }
        }
    }

    /// <summary>Opening clears the held axes.</summary>
    protected override void OnOpened() => HeldAxes = null;

    // LAB05 has no Structure parameter, so a parameter change never cross-fades: a mu0, mu, sigma,
    // alpha, n or family change morphs; an R change grows.
    /// <inheritdoc/>
    protected override Transition TransitionBetween(ParameterValues from, ParameterValues to)
    {
        bool crossFade = false, morph = false, grow = false;
        foreach (var parameter in Definition.Parameters)
        {
            if (from[parameter.Id].Equals(to[parameter.Id]) || !Definition.Applies(parameter.Id, to))
            {
                continue;
            }

            if (string.Equals(parameter.Id, Lab05.ReplicatesId, StringComparison.Ordinal))
            {
                grow = true;
            }
            else if (parameter.Class == ParameterClass.Structure)
            {
                crossFade = true;
            }
            else
            {
                morph = true;
            }
        }

        return crossFade ? Transition.CrossFade
            : morph ? Transition.Morph
            : grow ? Transition.Grow
            : Transition.None;
    }

    /// <summary>
    /// The message refusing a value: a typed or dragged n or R over the product limit with
    /// <see cref="Lab05Text.ProductLimitMessage"/> (DEC-59, R5), otherwise the range or
    /// whole-number message.
    /// </summary>
    protected override string MessageFor(ParameterDefinition parameter, ParameterCheck check)
    {
        if (check == ParameterCheck.ConstraintViolated)
        {
            return parameter.Id switch
            {
                // The product limit: name the other size and the largest allowed value.
                Lab05.ObservationsId => Text.Lab05.ProductLimitMessage(
                    parameter.Id, Parameters.Replicates, (long)EffectiveMax(parameter.Id)),
                Lab05.ReplicatesId => Text.Lab05.ProductLimitMessage(
                    parameter.Id, Parameters.Observations, (long)EffectiveMax(parameter.Id)),
                _ => throw new ArgumentOutOfRangeException(
                    nameof(check), check, $"Parameter '{parameter.Id}' has no constraint."),
            };
        }

        if (check == ParameterCheck.NotAChoice)
        {
            throw new ArgumentOutOfRangeException(
                nameof(check), check, $"Parameter '{parameter.Id}' cannot be refused with {check}.");
        }

        var symbol = Text.Lab05.ParameterSymbol(parameter.Id);
        return parameter.Kind == ParameterKind.Integer
            ? Text.Lab.WholeNumberMessage(symbol, parameter.Min, parameter.Max)
            : Text.Lab.RangeMessage(symbol, parameter.Min, parameter.Max);
    }

    /// <inheritdoc/>
    protected override string Symbol(ParameterDefinition parameter) => Text.Lab05.ParameterSymbol(parameter.Id);
}
