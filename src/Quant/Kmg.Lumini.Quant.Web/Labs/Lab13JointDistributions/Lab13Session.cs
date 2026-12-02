using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.LabEngine.Parameters;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// One LAB13 session (spec Q-064, *The per-lab contract* and *Behaviour rules*), on
/// <see cref="LabSession{TParameters, TSnapshot, TResult, TComputation}"/> (spec Q-019), as
/// <see cref="Lab09Session"/>: the parameter values, the seed, the <see cref="Labs.Playback"/> over
/// the points (1x = 25 points per second) and one <see cref="ILab13Computation"/> that fills in
/// slices. It applies a change - a parameter, a typed value, a preset, a Try this, reset, a new or
/// typed seed - and reports the <see cref="Transition"/> it asks for; it owns the canonical query,
/// the Share URL, the link's notices, the work-warning state, the held axes and which controls are
/// disabled. LAB13 has no product limit, so there is no product stop. Plain C#: no JS interop, no
/// clock, no random source.
/// </summary>
/// <remarks>
/// <para><b>Fill</b> (rule 1, R2): a point costs one item, so every frame plans with
/// <c>itemsPerUnit = 1</c>. A model change (family, rho, sigma_x, sigma_y) and a view change (x0,
/// the independent pair, the ellipses) keep the run's ready prefix, so a drag of rho, a scale or x0
/// over a complete run fills nothing and every frame is final; every such release is
/// <see cref="FillChange.AfterMove"/>. A seed or n change fills; an n drag holds
/// (<see cref="FillChange.Held"/>).</para>
/// <para><b>Fill before live</b> (rule 3, DEC-54): until the stage's first frame the session is
/// not live, and a read of <c>Shown</c> or <c>Complete</c> fills completely and synchronously -
/// only when <c>n &lt;= </c> the work level. Above it nothing is computed before live, with the
/// theory from <see cref="Theory"/>.</para>
/// <para><b>The level seam</b>: <see cref="Open"/> and <see cref="FromLink"/> take the work level
/// (default <see cref="Lab13.WorkWarningLevel"/>); <c>Reopen</c> keeps it, and every reader reads
/// it, never the constant.</para>
/// <para><b>The held axes</b> (DEC-218): a model drag holds the drag-start <see cref="Lab13Axes"/>
/// in <see cref="HeldAxes"/>; an x0 drag and an n drag hold nothing. The release clears them and,
/// when the axes moved, asks for a morph. Opening clears them.</para>
/// <para><b>Transitions</b>: the seed (in the base's <c>ApplySeed</c>) cross-fades; a model change
/// morphs the same points; the independent pair morphs with the same point count; an n change
/// grows; x0 and the ellipses ask for none (the band, the flags and the ellipses are the target's).
/// A drag asks for <see cref="Transition.None"/>.</para>
/// <para><b>Disabled controls</b> (rule 5, LAB13-4): rho does not apply to the parabola, the two
/// switches only to the normal family; such a control is disabled with its note
/// (<see cref="IsDisabled"/>, <see cref="DisabledNote"/>), and its value is kept for when it
/// applies again. The independent view is <see cref="Lab13Parameters.IndependentView"/>, never
/// <c>ShowsIndependent</c> alone.</para>
/// </remarks>
public sealed class Lab13Session : LabSession<Lab13Parameters, Lab13Snapshot, Lab13Result, ILab13Computation>
{
    /// <summary>Playback at 1x adds 25 points per second (spec Q-064, *The per-lab contract*).</summary>
    public const double PointsPerSecond = 25;

    /// <summary>The lab's path relative to the site's base URI.</summary>
    public const string RelativePath = "labs/" + Lab13.Slug;

    // The caps at rule 2's values: the largest n, so any fill completes in one frame, as Lab09Session.

    /// <summary>The most points a provisional frame fills (rule 2): 5 000, the largest n. <see cref="FillPolicy"/> rejects a zero cap.</summary>
    public const int PreviewItemsPerFrame = 5_000;

    /// <summary>The most points a held frame, or a frame filling on towards n, fills (rule 2): 5 000, the largest n.</summary>
    public const int HoldItemsPerFrame = 5_000;

    /// <summary>The most points a frame fills after a model or view drag (<see cref="FillChange.AfterMove"/>), equal to the hold cap (rule 2).</summary>
    public const int RefillItemsPerFrame = HoldItemsPerFrame;

    private static readonly LabDefinition Definition = Lab13.Definition;

    private Lab13Session(LinkParseResult link, string? appliedQuery, ILab13Computation computation, int workWarningLevel, QuantText text)
        : base(Definition, computation, workWarningLevel, RelativePath, "LAB13", text)
    {
        Initialise(link, appliedQuery);
    }

    /// <summary>The theory of the current parameters, with no run (<see cref="Lab13Theory.For"/>): the ellipses, the slice theory and the theory readouts while <c>HasResult</c> is false.</summary>
    public Lab13Theory Theory => Lab13Theory.For(Parameters);

    /// <summary>
    /// The axes held at the start of a model drag (DEC-218), which the stage frame builds the chart
    /// model with; null otherwise. Set when such a drag starts, cleared by its release and by
    /// opening; an x0 or n drag sets nothing.
    /// </summary>
    public Lab13Axes? HeldAxes { get; private set; }

    /// <summary>True when <c>Shown</c> is provisional: its values are taken at fewer points than its progress.</summary>
    public bool IsProvisional => Shown?.Snapshot.IsProvisional ?? false;

    /// <summary>The points <c>Shown</c>'s values are taken at; 0 with no result.</summary>
    public int Prefix => Shown?.Snapshot.Prefix ?? 0;

    /// <summary>The total work n, in points.</summary>
    public override long WorkTotal => Parameters.Points;

    /// <summary>The work-warning line, "n = 5 000 points", while <c>ShowsWorkWarning</c>; null otherwise.</summary>
    public string? WorkWarning =>
        ShowsWorkWarning ? Text.Lab13.WorkWarning(Parameters.Points) : null;

    /// <inheritdoc/>
    protected override double UnitsPerSecond => PointsPerSecond;

    /// <summary>A progress unit is one point: one item (R2).</summary>
    protected override int ItemsPerUnit => 1;

    /// <summary>
    /// Opens a session from a raw query string over <paramref name="computation"/> (default: a new
    /// <see cref="Lab13RunComputation"/>), with <paramref name="workWarningLevel"/> (default
    /// <see cref="Lab13.WorkWarningLevel"/>; a test injects a lower one to reach the above-level state).
    /// </summary>
    public static Lab13Session Open(QuantText text, string? query, ILab13Computation? computation = null, int workWarningLevel = Lab13.WorkWarningLevel) =>
        new(LabLink.Parse(Definition, query), NormaliseQuery(query), computation ?? new Lab13RunComputation(), workWarningLevel, text);

    /// <summary>Opens a session from a parsed link, as <see cref="Open"/>.</summary>
    public static Lab13Session FromLink(QuantText text, LinkParseResult link, ILab13Computation? computation = null, int workWarningLevel = Lab13.WorkWarningLevel)
    {
        ArgumentNullException.ThrowIfNull(link);
        return new Lab13Session(link, null, computation ?? new Lab13RunComputation(), workWarningLevel, text);
    }

    /// <summary>
    /// Whether the control of parameter <paramref name="id"/> is disabled for the current values
    /// (rule 5, LAB13-4): rho for the parabola, the independent pair and the ellipses outside the
    /// normal family - exactly the parameters that do not apply (<see cref="LabDefinition.Applies"/>).
    /// The disabled control keeps its value. An unknown id throws.
    /// </summary>
    public bool IsDisabled(string id)
    {
        Definition.Parameter(id);
        return !Definition.Applies(id, Values);
    }

    /// <summary>
    /// The note under the control of parameter <paramref name="id"/> while it is disabled
    /// (<see cref="IsDisabled"/>): <see cref="Lab13Text.CorrelationParabolaNote"/> for rho,
    /// <see cref="Lab13Text.NormalFamilyOnlyNote"/> for the two switches; null while it applies.
    /// </summary>
    public string? DisabledNote(string id) => IsDisabled(id)
        ? id == Lab13.CorrelationId ? Text.Lab13.CorrelationParabolaNote : Text.Lab13.NormalFamilyOnlyNote
        : null;

    /// <inheritdoc/>
    protected override Lab13Parameters ParametersFrom(ParameterValues values) => Lab13Parameters.From(values);

    /// <summary>The playback runs over the points, n.</summary>
    protected override int SizeOf(Lab13Parameters parameters) => parameters.Points;

    /// <inheritdoc/>
    protected override IEnumerable<LabNotice> LinkNotices(LinkParseResult link) => Lab13LinkNotices.For(link, Text.Lab, Text.Lab13);

    /// <inheritdoc/>
    protected override Lab13Result ResultOf(Lab13Snapshot snapshot, Lab13Parameters parameters) => new(snapshot, parameters);

    /// <summary>
    /// A drag of a model or view slider - rho, sigma_x, sigma_y, x0 - is a continuous move (rule 1:
    /// it keeps every computed point); n holds, and the choices are not dragged.
    /// </summary>
    protected override bool IsContinuous(ParameterDefinition parameter) =>
        parameter.Kind != ParameterKind.Choice && parameter.Class is ParameterClass.Model or ParameterClass.View;

    /// <summary>A model move holds the drag-start axes (DEC-218, Q-019 rule 3a: before the values change); an x0 move holds nothing.</summary>
    protected override void OnMoveStarting(string id)
    {
        if (Definition.Parameter(id).Class == ParameterClass.Model)
        {
            HeldAxes = Lab13ChartModel.AxesFor(Parameters);
        }
    }

    /// <summary>A model or view move never refills (R2): its release is always AfterMove, with the refill cap.</summary>
    protected override bool ReleasesIntoAfterMove() => true;

    /// <summary>
    /// Every release clears the held axes and, when the axes moved, asks for a morph to the new
    /// ones (DEC-218).
    /// </summary>
    protected override void OnMoveEnded()
    {
        if (HeldAxes is { } held)
        {
            HeldAxes = null;
            if (held != Lab13ChartModel.AxesFor(Parameters))
            {
                RequestTransition(Transition.Morph);
            }
        }
    }

    /// <summary>Opening clears the held axes: no move state outlives a re-open.</summary>
    protected override void OnOpened() => HeldAxes = null;

    // A model change morphs the same points; the independent pair morphs with the same point count;
    // an n change grows; x0 and the ellipses ask for none. A parameter that does not apply after
    // the change is skipped.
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

            switch (parameter.Id)
            {
                case Lab13.PointsId:
                    grow = true;
                    break;
                case Lab13.SliceCentreId or Lab13.EllipseId:
                    break;
                default:
                    morph = true;
                    break;
            }
        }

        return morph ? Transition.Morph
            : grow ? Transition.Grow
            : Transition.None;
    }

    /// <summary>
    /// The message refusing a value: <see cref="LabSession{TParameters, TSnapshot, TResult, TComputation}.OutOfRangeMessage"/>,
    /// the whole-number message for n and the range message for the rest. LAB13 has no constraint
    /// and no product limit, and its choices are a select and checkboxes, so
    /// <see cref="ParameterCheck.ConstraintViolated"/> and <see cref="ParameterCheck.NotAChoice"/> throw.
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
    protected override string Symbol(ParameterDefinition parameter) => Text.Lab13.ParameterSymbol(parameter.Id);

    /// <summary>The spec every non-choice control renders from (<see cref="Lab13Controls.Spec"/>).</summary>
    protected override ControlSpec? ControlSpecOf(ParameterDefinition parameter) =>
        parameter.Kind == ParameterKind.Choice ? null : Lab13Controls.Spec(parameter.Id);
}
