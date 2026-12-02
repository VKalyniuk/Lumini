using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.LabEngine.Parameters;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// One LAB08 session (spec Q-029, *The per-lab contract* and rules 1-5), on
/// <see cref="LabSession{TParameters, TSnapshot, TResult, TComputation}"/> (spec Q-019): the
/// parameter values, the seed, the <see cref="Labs.Playback"/> over the steps (1x = 12.5 steps per
/// second) and one <see cref="ILab08Computation"/> that fills in slices. It applies a change - a
/// parameter, a typed value, a preset, a Try this, reset, a new or typed seed - and reports the
/// <see cref="Transition"/> it asks for; it owns the canonical query, the Share URL, the link's
/// notices, the work-warning state and the held axes. LAB08 has no product limit, so there is no
/// product stop. Plain C#: no JS interop, no clock, no random source.
/// </summary>
/// <remarks>
/// <para><b>Fill</b> (rule 1, R2): a step costs one item in each of the M paths, so every frame
/// plans with <c>itemsPerUnit = M</c>. A model change (S0, sigma, nu, T) keeps the run's ready
/// prefix, so a model drag over a complete run fills nothing and every frame is final. A model drag
/// that starts while the run is still filling gets provisional frames and stops filling once the
/// ready prefix reaches one preview cap; every model release is <see cref="FillChange.AfterMove"/>,
/// so the rest refills with the refill cap (D5c). A seed, K or M change fills; a K or M drag
/// holds (<see cref="FillChange.Held"/>).</para>
/// <para><b>Fill before live</b> (rule 3, DEC-54): until the stage's first frame the session is
/// not live, and a read of <c>Shown</c> or <c>Complete</c> fills completely and synchronously -
/// only when <c>K x M &lt;= </c> the work level. Above it nothing is computed before live (not
/// even a retarget), with the theory from <see cref="Theory"/>.</para>
/// <para><b>The level seam</b>: <see cref="Open"/> and <see cref="FromLink"/> take the work level
/// (default <see cref="Lab08.WorkWarningLevel"/>); <c>Reopen</c> keeps it, and every reader reads
/// it, never the constant.</para>
/// <para><b>The held axes</b> (rule 4, DEC-218): a model drag holds the drag-start
/// <see cref="Lab08ChartModel.AxesFor"/> in <see cref="HeldAxes"/>; a K or M drag holds nothing.
/// The release clears them and, when the axes moved, asks for a morph. Opening clears them.</para>
/// <para><b>Transitions</b>: the seed (in the base's <c>ApplySeed</c>) and a K change cross-fade (a
/// K change lays the same shocks on a new time grid, R4); a model change morphs (a T change rescales
/// the same paths, LAB08-4); an M change grows; the GBM overlay and the increments redraw at once.
/// A drag asks for <see cref="Transition.None"/>.</para>
/// </remarks>
public sealed class Lab08Session : LabSession<Lab08Parameters, Lab08Snapshot, Lab08Result, ILab08Computation>
{
    /// <summary>Playback at 1x adds 12.5 steps per second to every path (spec Q-029, *The per-lab contract*).</summary>
    public const double StepsPerSecond = 12.5;

    /// <summary>The lab's path relative to the site's base URI.</summary>
    public const string RelativePath = "labs/" + Lab08.Slug;

    // The caps at rule 2's values (LAB06's, decided by tech-lead), the hold cap raised by the first
    // measurement (spec Q-029, item 20).

    /// <summary>
    /// The most items (steps across all paths) a provisional frame fills (rule 2): LAB06's value, at
    /// least one step of the largest M, 5 000. <see cref="FillPolicy"/> rejects a zero cap.
    /// </summary>
    public const int PreviewItemsPerFrame = 10_000;

    /// <summary>
    /// The most items a held frame, or a frame filling on towards K, fills (rule 2): 50 000, raised
    /// from LAB06's 40 000 (spec Q-029, item 20); one step of the largest M, 5 000, fits.
    /// </summary>
    public const int HoldItemsPerFrame = 50_000;

    /// <summary>The most items a frame fills after a model drag (<see cref="FillChange.AfterMove"/>), equal to the hold cap (rule 2).</summary>
    public const int RefillItemsPerFrame = HoldItemsPerFrame;

    private static readonly LabDefinition Definition = Lab08.Definition;

    private Lab08Session(LinkParseResult link, string? appliedQuery, ILab08Computation computation, int workWarningLevel, QuantText text)
        : base(Definition, computation, workWarningLevel, RelativePath, "LAB08", text)
    {
        Initialise(link, appliedQuery);
    }

    /// <summary>The theory of the current parameters, with no run (<see cref="Lab08Theory.For"/>): the mean line, the band and the theory readouts while <c>HasResult</c> is false.</summary>
    public Lab08Theory Theory => Lab08Theory.For(Parameters);

    /// <summary>
    /// The axes held at the start of a model drag (rule 4, DEC-218), which the stage frame builds
    /// the chart model with; null otherwise. Set when such a drag starts, cleared by its release and
    /// by opening; a K or M drag sets nothing.
    /// </summary>
    public Lab08Axes? HeldAxes { get; private set; }

    /// <summary>True when <c>Shown</c> is provisional: its values are taken at fewer steps than its progress.</summary>
    public bool IsProvisional => Shown?.Snapshot.IsProvisional ?? false;

    /// <summary>The steps <c>Shown</c>'s values are taken at, {0} of the stage tag; 0 with no result.</summary>
    public int Prefix => Shown?.Snapshot.Prefix ?? 0;

    /// <summary>The total work K x M, in steps.</summary>
    public override long WorkTotal => (long)Parameters.Steps * Parameters.Paths;

    /// <summary>The work-warning line, "K × M = 500 000 steps", while <c>ShowsWorkWarning</c>; null otherwise.</summary>
    public string? WorkWarning =>
        ShowsWorkWarning ? Text.Lab08.WorkWarning(Parameters.Steps, Parameters.Paths) : null;

    /// <inheritdoc/>
    protected override double UnitsPerSecond => StepsPerSecond;

    /// <summary>A progress unit is one step in every path: M items (R2).</summary>
    protected override int ItemsPerUnit => Parameters.Paths;

    /// <summary>
    /// Opens a session from a raw query string over <paramref name="computation"/> (default: a new
    /// <see cref="Lab08RunComputation"/>), with <paramref name="workWarningLevel"/> (default
    /// <see cref="Lab08.WorkWarningLevel"/>; a test injects a lower one to reach the above-level state).
    /// </summary>
    public static Lab08Session Open(QuantText text, string? query, ILab08Computation? computation = null, int workWarningLevel = Lab08.WorkWarningLevel) =>
        new(LabLink.Parse(Definition, query), NormaliseQuery(query), computation ?? new Lab08RunComputation(), workWarningLevel, text);

    /// <summary>Opens a session from a parsed link, as <see cref="Open"/>.</summary>
    public static Lab08Session FromLink(QuantText text, LinkParseResult link, ILab08Computation? computation = null, int workWarningLevel = Lab08.WorkWarningLevel)
    {
        ArgumentNullException.ThrowIfNull(link);
        return new Lab08Session(link, null, computation ?? new Lab08RunComputation(), workWarningLevel, text);
    }

    /// <inheritdoc/>
    protected override Lab08Parameters ParametersFrom(ParameterValues values) => Lab08Parameters.From(values);

    /// <summary>The playback runs over the steps, K.</summary>
    protected override int SizeOf(Lab08Parameters parameters) => parameters.Steps;

    /// <inheritdoc/>
    protected override IEnumerable<LabNotice> LinkNotices(LinkParseResult link) => Lab08LinkNotices.For(link, Text.Lab, Text.Lab08);

    /// <inheritdoc/>
    protected override Lab08Result ResultOf(Lab08Snapshot snapshot, Lab08Parameters parameters) => new(snapshot, parameters);

    /// <summary>A model move holds the drag-start axes (rule 4, Q-019 rule 3a: before the values change).</summary>
    protected override void OnMoveStarting(string id)
    {
        if (IsModel(id))
        {
            HeldAxes = Lab08ChartModel.AxesFor(Parameters);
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
            if (held != Lab08ChartModel.AxesFor(Parameters))
            {
                RequestTransition(Transition.Morph);
            }
        }
    }

    /// <summary>Opening clears the held axes: no move state outlives a re-open.</summary>
    protected override void OnOpened() => HeldAxes = null;

    // A K change cross-fades (R4: the time grid changes); a model change morphs; an M change grows;
    // the two views redraw at once (LAB02's band).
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

            switch (parameter.Id)
            {
                case Lab08.StepsId:
                    crossFade = true;
                    break;
                case Lab08.PathsId:
                    grow = true;
                    break;
                case Lab08.GbmId or Lab08.IncrementsId:
                    break;
                default:
                    morph = true;
                    break;
            }
        }

        return crossFade ? Transition.CrossFade
            : morph ? Transition.Morph
            : grow ? Transition.Grow
            : Transition.None;
    }

    /// <summary>
    /// The message refusing a value: the range or whole-number message. LAB08 has no constraint and
    /// no product limit, and its views are checkboxes, so <see cref="ParameterCheck.ConstraintViolated"/>
    /// and <see cref="ParameterCheck.NotAChoice"/> throw.
    /// </summary>
    protected override string MessageFor(ParameterDefinition parameter, ParameterCheck check)
    {
        if (check is ParameterCheck.ConstraintViolated or ParameterCheck.NotAChoice)
        {
            throw new ArgumentOutOfRangeException(
                nameof(check), check, $"Parameter '{parameter.Id}' cannot be refused with {check}.");
        }

        var symbol = Text.Lab08.ParameterSymbol(parameter.Id);
        return parameter.Kind == ParameterKind.Integer
            ? Text.Lab.WholeNumberMessage(symbol, parameter.Min, parameter.Max)
            : Text.Lab.RangeMessage(symbol, parameter.Min, parameter.Max);
    }

    /// <inheritdoc/>
    protected override string Symbol(ParameterDefinition parameter) => Text.Lab08.ParameterSymbol(parameter.Id);

    private static bool IsModel(string id) => Definition.Parameter(id).Class == ParameterClass.Model;
}
