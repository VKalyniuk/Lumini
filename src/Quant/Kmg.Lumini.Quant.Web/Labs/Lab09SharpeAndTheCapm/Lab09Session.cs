using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.LabEngine.Parameters;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// One LAB09 session (spec Q-031, *The per-lab contract* and rules 1-5), on
/// <see cref="LabSession{TParameters, TSnapshot, TResult, TComputation}"/> (spec Q-019), as
/// <see cref="Lab08Session"/>: the parameter values, the seed, the <see cref="Labs.Playback"/> over
/// the periods (1x = 6 periods per second) and one <see cref="ILab09Computation"/> that fills in
/// slices. It applies a change - a parameter, a typed value, a preset, a Try this, reset, a new or
/// typed seed - and reports the <see cref="Transition"/> it asks for; it owns the canonical query,
/// the Share URL, the link's notices, the work-warning state and the held axes. LAB09 has no
/// product limit, so there is no product stop. Plain C#: no JS interop, no clock, no random source.
/// </summary>
/// <remarks>
/// <para><b>Fill</b> (rule 1, R2): a period costs one item, so every frame plans with
/// <c>itemsPerUnit = 1</c>. A model change (m_x, s_x, beta, alpha, s_eps, R_f) keeps the run's
/// ready prefix, so a model drag over a complete run fills nothing and every frame is final; every
/// model release is <see cref="FillChange.AfterMove"/>. A seed or n change fills; an n drag holds
/// (<see cref="FillChange.Held"/>).</para>
/// <para><b>Fill before live</b> (rule 3, DEC-54): until the stage's first frame the session is
/// not live, and a read of <c>Shown</c> or <c>Complete</c> fills completely and synchronously -
/// only when <c>n &lt;= </c> the work level. Above it nothing is computed before live, with the
/// theory from <see cref="Theory"/>.</para>
/// <para><b>The level seam</b>: <see cref="Open"/> and <see cref="FromLink"/> take the work level
/// (default <see cref="Lab09.WorkWarningLevel"/>); <c>Reopen</c> keeps it, and every reader reads
/// it, never the constant.</para>
/// <para><b>The held axes</b> (rule 4, DEC-218): a model drag holds the drag-start
/// <see cref="Lab09Axes"/> in <see cref="HeldAxes"/>; an n drag holds nothing. The release clears
/// them and, when the axes moved, asks for a morph. Opening clears them.</para>
/// <para><b>Transitions</b>: the seed (in the base's <c>ApplySeed</c>) cross-fades; a model change
/// morphs; the raw view morphs (a translation by R_f over raw-independent axes; question 6); an n
/// change grows. A drag asks for <see cref="Transition.None"/>.</para>
/// <para><b>Percent controls</b> (question 18, spec Q-044): a typed value is read in its control's
/// display units (<see cref="Lab09Controls.Spec"/>), so "0.6" for m_x stores 0.006, and a refusal
/// names the range in percent.</para>
/// </remarks>
public sealed class Lab09Session : LabSession<Lab09Parameters, Lab09Snapshot, Lab09Result, ILab09Computation>
{
    /// <summary>Playback at 1x adds 6 periods per second (spec Q-031, *The per-lab contract*).</summary>
    public const double PeriodsPerSecond = 6;

    /// <summary>The lab's path relative to the site's base URI.</summary>
    public const string RelativePath = "labs/" + Lab09.Slug;

    // The caps at rule 2's values (question 14, decided by tech-lead): the largest n, so any fill
    // completes in one frame.

    /// <summary>The most periods a provisional frame fills (rule 2): 2 000, the largest n. <see cref="FillPolicy"/> rejects a zero cap.</summary>
    public const int PreviewItemsPerFrame = 2_000;

    /// <summary>The most periods a held frame, or a frame filling on towards n, fills (rule 2): 2 000, the largest n.</summary>
    public const int HoldItemsPerFrame = 2_000;

    /// <summary>The most periods a frame fills after a model drag (<see cref="FillChange.AfterMove"/>), equal to the hold cap (rule 2).</summary>
    public const int RefillItemsPerFrame = HoldItemsPerFrame;

    private static readonly LabDefinition Definition = Lab09.Definition;

    private Lab09Session(LinkParseResult link, string? appliedQuery, ILab09Computation computation, int workWarningLevel, QuantText text)
        : base(Definition, computation, workWarningLevel, RelativePath, "LAB09", text)
    {
        Initialise(link, appliedQuery);
    }

    /// <summary>The theory of the current parameters, with no run (<see cref="Lab09Theory.For"/>): the true line, the theory bars, the SML line and the theory readouts while <c>HasResult</c> is false.</summary>
    public Lab09Theory Theory => Lab09Theory.For(Parameters);

    /// <summary>
    /// The axes held at the start of a model drag (rule 4, DEC-218), which the stage frame builds
    /// the chart model with; null otherwise. Set when such a drag starts, cleared by its release and
    /// by opening; an n drag sets nothing.
    /// </summary>
    public Lab09Axes? HeldAxes { get; private set; }

    /// <summary>True when <c>Shown</c> is provisional: its values are taken at fewer periods than its progress.</summary>
    public bool IsProvisional => Shown?.Snapshot.IsProvisional ?? false;

    /// <summary>The periods <c>Shown</c>'s values are taken at; 0 with no result.</summary>
    public int Prefix => Shown?.Snapshot.Prefix ?? 0;

    /// <summary>The total work n, in periods.</summary>
    public override long WorkTotal => Parameters.Periods;

    /// <summary>The work-warning line, "n = 2 000 months", while <c>ShowsWorkWarning</c>; null otherwise.</summary>
    public string? WorkWarning =>
        ShowsWorkWarning ? Text.Lab09.WorkWarning(Parameters.Periods) : null;

    /// <inheritdoc/>
    protected override double UnitsPerSecond => PeriodsPerSecond;

    /// <summary>A progress unit is one period: one item (R2).</summary>
    protected override int ItemsPerUnit => 1;

    /// <summary>
    /// Opens a session from a raw query string over <paramref name="computation"/> (default: a new
    /// <see cref="Lab09RunComputation"/>), with <paramref name="workWarningLevel"/> (default
    /// <see cref="Lab09.WorkWarningLevel"/>; a test injects a lower one to reach the above-level state).
    /// </summary>
    public static Lab09Session Open(QuantText text, string? query, ILab09Computation? computation = null, int workWarningLevel = Lab09.WorkWarningLevel) =>
        new(LabLink.Parse(Definition, query), NormaliseQuery(query), computation ?? new Lab09RunComputation(), workWarningLevel, text);

    /// <summary>Opens a session from a parsed link, as <see cref="Open"/>.</summary>
    public static Lab09Session FromLink(QuantText text, LinkParseResult link, ILab09Computation? computation = null, int workWarningLevel = Lab09.WorkWarningLevel)
    {
        ArgumentNullException.ThrowIfNull(link);
        return new Lab09Session(link, null, computation ?? new Lab09RunComputation(), workWarningLevel, text);
    }

    /// <inheritdoc/>
    protected override Lab09Parameters ParametersFrom(ParameterValues values) => Lab09Parameters.From(values);

    /// <summary>The playback runs over the periods, n.</summary>
    protected override int SizeOf(Lab09Parameters parameters) => parameters.Periods;

    /// <inheritdoc/>
    protected override IEnumerable<LabNotice> LinkNotices(LinkParseResult link) => Lab09LinkNotices.For(link, Text.Lab, Text.Lab09);

    /// <inheritdoc/>
    protected override Lab09Result ResultOf(Lab09Snapshot snapshot, Lab09Parameters parameters) => new(snapshot, parameters);

    /// <summary>A model move holds the drag-start axes (rule 4, Q-019 rule 3a: before the values change).</summary>
    protected override void OnMoveStarting(string id)
    {
        if (IsModel(id))
        {
            HeldAxes = Lab09ChartModel.AxesFor(Parameters);
        }
    }

    /// <summary>A model move never refills (R2): its release is always AfterMove, with the refill cap.</summary>
    protected override bool ReleasesIntoAfterMove() => true;

    /// <summary>
    /// Every release clears the held axes and, when the axes moved, asks for a morph to the new
    /// ones (rule 4).
    /// </summary>
    protected override void OnMoveEnded()
    {
        if (HeldAxes is { } held)
        {
            HeldAxes = null;
            if (held != Lab09ChartModel.AxesFor(Parameters))
            {
                RequestTransition(Transition.Morph);
            }
        }
    }

    /// <summary>Opening clears the held axes: no move state outlives a re-open.</summary>
    protected override void OnOpened() => HeldAxes = null;

    // A model change morphs; the raw view morphs too (a translation by R_f, question 6); an n
    // change grows.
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

            if (parameter.Id == Lab09.PeriodsId)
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
    /// The message refusing a value: <see cref="LabSession{TParameters, TSnapshot, TResult, TComputation}.OutOfRangeMessage"/>,
    /// the whole-number message for n and the range message in display units - percent for the
    /// five returns - for the rest (spec Q-044, rule 5). LAB09 has no constraint and no product
    /// limit, and its view is a checkbox, so <see cref="ParameterCheck.ConstraintViolated"/> and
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

    /// <inheritdoc/>
    protected override string Symbol(ParameterDefinition parameter) => Text.Lab09.ParameterSymbol(parameter.Id);

    /// <summary>The spec every non-choice control renders from (<see cref="Lab09Controls.Spec"/>): percent for the five returns.</summary>
    protected override ControlSpec? ControlSpecOf(ParameterDefinition parameter) =>
        parameter.Kind == ParameterKind.Choice ? null : Lab09Controls.Spec(parameter.Id);

    private static bool IsModel(string id) => Definition.Parameter(id).Class == ParameterClass.Model;
}
