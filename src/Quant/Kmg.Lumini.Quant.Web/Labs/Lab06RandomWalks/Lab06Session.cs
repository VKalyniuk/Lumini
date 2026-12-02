using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.LabEngine.Parameters;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// One LAB06 session (spec Q-022, *The per-lab contract* and rules 1-4, 6), on
/// <see cref="LabSession{TParameters, TSnapshot, TResult, TComputation}"/> (spec Q-019): the
/// parameter values, the seed, the <see cref="Labs.Playback"/> over the steps (1x = 25 steps per
/// second) and one <see cref="ILab06Computation"/> that fills in slices. It applies a change - a
/// parameter, a typed value, a preset, a Try this, reset, a new or typed seed - and reports the
/// <see cref="Transition"/> it asks for; it owns the canonical query, the Share URL, the link's
/// notices, the product stop and refusal (R4), the work-warning state and the held axes.
/// Plain C#: no JS interop, no clock, no random source.
/// </summary>
/// <remarks>
/// <para><b>Fill</b> (rule 1, R2): a step costs one item in each of the M paths, so every frame
/// plans with <c>itemsPerUnit = M</c>. A p change replays every walk from the same draws: the run
/// sets its ready prefix to 0 and refills. A p drag is a continuous move whose frames preview the
/// first steps (at most <see cref="PreviewItemsPerFrame"/> items); its release is
/// <see cref="FillChange.AfterMove"/> (the refill cap) when the move began on a complete result and
/// neither K nor M grew during it, else <see cref="FillChange.Discrete"/> (LAB02's non-affine
/// rule).</para>
/// <para><b>Fill before live</b> (rule 3, DEC-54): until the stage's first frame the session is
/// not live, and a read of <c>Shown</c> or <c>Complete</c> fills completely and synchronously -
/// only when <c>K x M &lt;= </c> the work level. Above it nothing is computed before live (not
/// even a retarget), with the theory from <see cref="Theory"/>. At or below the level a failing
/// first computation, in the constructor, throws.</para>
/// <para><b>The level seam</b>: <see cref="Open"/> and <see cref="FromLink"/> take the work level
/// (default <see cref="Lab06.WorkWarningLevel"/>); <c>Reopen</c> keeps it, and every reader reads
/// it, never the constant.</para>
/// <para><b>Moves</b> (DEC-44, DEC-46): a drag or held key on p (Model class) is a continuous move
/// until <c>DragEnd</c> or <c>SliderKeyEnd</c>; a drag on K or M holds
/// (<see cref="FillChange.Held"/>), with no preview, and K updates once each value it passes
/// through is ready.</para>
/// <para><b>The held axes</b> (rule 6, DEC-141): a p drag holds the drag-start
/// <see cref="Lab06ChartModel.AxesFor"/> in <see cref="HeldAxes"/>; a K or M drag holds nothing (no
/// axis depends on M, and a K change cross-fades per ready rung). The release clears them and,
/// when the axes moved, asks for a morph. Opening clears them.</para>
/// <para><b>Transitions</b>: the seed and a K change cross-fade (a K change changes the x axis and
/// the grid); a p change morphs; an M change grows. A drag asks for <see cref="Transition.None"/>.</para>
/// </remarks>
public sealed class Lab06Session : LabSession<Lab06Parameters, Lab06Snapshot, Lab06Result, ILab06Computation>
{
    /// <summary>Playback at 1x adds 25 steps per second to every walk (spec Q-022, *The per-lab contract*).</summary>
    public const double StepsPerSecond = 25;

    /// <summary>The lab's path relative to the site's base URI.</summary>
    public const string RelativePath = "labs/" + Lab06.Slug;

    // The caps at rule 2's starting values; the profile task (task 11) confirms or raises them.

    /// <summary>
    /// The most items (steps across all paths) a provisional frame fills (rule 2): at least one
    /// step of the largest M, 5 000; LAB02-LAB04's measured cap, since a drag frame's fixed cost
    /// already fills the x6 frame. At the defaults it previews the first 10 000 / 200 = 50 steps.
    /// Raised by the profile only with a measurement, up to 100 000 (DEC-151).
    /// </summary>
    public const int PreviewItemsPerFrame = 10_000;

    /// <summary>
    /// The most items a held frame, or a frame filling on towards K, fills (rule 2): at least
    /// playback's largest per-frame advance at <c>M = 500</c> (16 000 at the default <c>M = 200</c>, DEC-151),
    /// 64 x 25 /s x 50 ms x 500 = 40 000 items.
    /// </summary>
    public const int HoldItemsPerFrame = 40_000;

    /// <summary>The most items a frame fills after a p drag (<see cref="FillChange.AfterMove"/>), equal to the hold cap (rule 2).</summary>
    public const int RefillItemsPerFrame = HoldItemsPerFrame;

    private static readonly LabDefinition Definition = Lab06.Definition;

    // The continuous move in progress began on a complete result of the inputs it moves from,
    // with (K, M) at its start (rule 1, LAB02's rule).
    private bool _moveBeganComplete;
    private int _moveSteps;
    private int _movePaths;

    private Lab06Session(LinkParseResult link, string? appliedQuery, ILab06Computation computation, int workWarningLevel, QuantText text)
        : base(Definition, computation, workWarningLevel, RelativePath, "LAB06", text)
    {
        Initialise(link, appliedQuery);
    }

    /// <summary>The theory of the current parameters, with no run (<see cref="Lab06Theory.For"/>): the mean line, the band and the theory readouts while <c>HasResult</c> is false.</summary>
    public Lab06Theory Theory => Lab06Theory.For(Parameters);

    /// <summary>
    /// The axes held at the start of a p drag (rule 6, DEC-141), which the stage frame builds the
    /// chart model with; null otherwise. Set when such a drag starts, cleared by its release and
    /// by opening; a K or M drag sets nothing.
    /// </summary>
    public Lab06Axes? HeldAxes { get; private set; }

    /// <summary>True when <c>Shown</c> is provisional: its values are taken at fewer steps than its progress.</summary>
    public bool IsProvisional => Shown?.Snapshot.IsProvisional ?? false;

    /// <summary>The steps <c>Shown</c>'s values are taken at, {0} of the stage tag; 0 with no result.</summary>
    public int Prefix => Shown?.Snapshot.Prefix ?? 0;

    /// <summary>The total work K x M, in steps.</summary>
    public override long WorkTotal => (long)Parameters.Steps * Parameters.Paths;

    /// <summary>The work-warning line, "K x M = 1 000 000 steps", while <c>ShowsWorkWarning</c>; null otherwise.</summary>
    public string? WorkWarning =>
        ShowsWorkWarning ? Text.Lab06.WorkWarning(Parameters.Steps, Parameters.Paths) : null;

    /// <inheritdoc/>
    protected override double UnitsPerSecond => StepsPerSecond;

    /// <summary>A progress unit is one step in every path: M items (R2).</summary>
    protected override int ItemsPerUnit => Parameters.Paths;

    /// <summary>
    /// Opens a session from a raw query string over <paramref name="computation"/> (default: a new
    /// <see cref="Lab06RunComputation"/>), with <paramref name="workWarningLevel"/> (default
    /// <see cref="Lab06.WorkWarningLevel"/>; a test injects a lower one to reach the above-level state).
    /// </summary>
    public static Lab06Session Open(QuantText text, string? query, ILab06Computation? computation = null, int workWarningLevel = Lab06.WorkWarningLevel) =>
        new(LabLink.Parse(Definition, query), NormaliseQuery(query), computation ?? new Lab06RunComputation(), workWarningLevel, text);

    /// <summary>Opens a session from a parsed link, as <see cref="Open"/>.</summary>
    public static Lab06Session FromLink(QuantText text, LinkParseResult link, ILab06Computation? computation = null, int workWarningLevel = Lab06.WorkWarningLevel)
    {
        ArgumentNullException.ThrowIfNull(link);
        return new Lab06Session(link, null, computation ?? new Lab06RunComputation(), workWarningLevel, text);
    }

    /// <summary>
    /// The largest value parameter <paramref name="id"/> may take now (R4):
    /// <see cref="LabDefinition.EffectiveMax"/> over <c>Values</c>, so K follows M and M follows K;
    /// p's static maximum.
    /// </summary>
    public double EffectiveMax(string id) => Lab06Controls.EffectiveMax(id, Values);

    /// <summary>
    /// Where a slider drag or key move of <paramref name="id"/> from <paramref name="current"/>
    /// towards <paramref name="proposed"/> stops (UX-15; rule 4, R4): the product stop at
    /// <see cref="EffectiveMax"/> for K and M (Home and End included), else
    /// <paramref name="proposed"/> unchanged.
    /// </summary>
    public ControlStop StopAt(string id, double current, double proposed)
    {
        ArgumentNullException.ThrowIfNull(id);
        return Lab06Controls.ProductStop(id, current, proposed, Values);
    }

    /// <inheritdoc/>
    protected override Lab06Parameters ParametersFrom(ParameterValues values) => Lab06Parameters.From(values);

    /// <summary>The playback runs over the steps, K.</summary>
    protected override int SizeOf(Lab06Parameters parameters) => parameters.Steps;

    /// <inheritdoc/>
    protected override IEnumerable<LabNotice> LinkNotices(LinkParseResult link) => Lab06LinkNotices.For(link, Text.Lab, Text.Lab06);

    /// <inheritdoc/>
    protected override Lab06Result ResultOf(Lab06Snapshot snapshot, Lab06Parameters parameters) => new(snapshot, parameters);

    /// <summary>
    /// A continuous move starts: a p move holds the drag-start axes (rule 6, before the values
    /// change); every move records whether it starts on a complete result, and (K, M) (rule 1).
    /// </summary>
    protected override void OnMoveStarting(string id)
    {
        if (id is Lab06.UpProbabilityId)
        {
            HeldAxes = Lab06ChartModel.AxesFor(Parameters);
        }

        _moveBeganComplete = IsRunCompleteForCurrentInputs();
        _moveSteps = Parameters.Steps;
        _movePaths = Parameters.Paths;
    }

    /// <summary>
    /// The release of a move that began on a complete result and grew neither K nor M is AfterMove
    /// (a p change refills, so its release takes the refill cap); any other is Discrete.
    /// </summary>
    protected override bool ReleasesIntoAfterMove() =>
        _moveBeganComplete && Parameters.Steps <= _moveSteps && Parameters.Paths <= _movePaths;

    /// <summary>
    /// Every release clears the move-began-complete mark and the held axes and, when the axes
    /// moved, asks for a morph to the new ones (rule 6).
    /// </summary>
    protected override void OnMoveEnded()
    {
        _moveBeganComplete = false;
        if (HeldAxes is { } held)
        {
            HeldAxes = null;
            if (held != Lab06ChartModel.AxesFor(Parameters))
            {
                RequestTransition(Transition.Morph);
            }
        }
    }

    /// <summary>A change other than a drag clears the move-began-complete mark.</summary>
    protected override void OnDiscreteChange() => _moveBeganComplete = false;

    /// <summary>Opening clears the held axes and the move-began-complete mark: no move state outlives a re-open.</summary>
    protected override void OnOpened()
    {
        HeldAxes = null;
        _moveBeganComplete = false;
    }

    // A K change cross-fades (the x axis and the grid change, as LAB02's n); a p change morphs; an
    // M change grows.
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
                case Lab06.StepsId:
                    crossFade = true;
                    break;
                case Lab06.PathsId:
                    grow = true;
                    break;
                default:
                    if (parameter.Class == ParameterClass.Structure)
                    {
                        crossFade = true;
                    }
                    else
                    {
                        morph = true;
                    }

                    break;
            }
        }

        return crossFade ? Transition.CrossFade
            : morph ? Transition.Morph
            : grow ? Transition.Grow
            : Transition.None;
    }

    /// <summary>
    /// The message refusing a value: a typed or dragged K or M over the product limit with
    /// <see cref="Lab06Text.ProductLimitMessage"/> (DEC-59, R4), otherwise the range or
    /// whole-number message.
    /// </summary>
    protected override string MessageFor(ParameterDefinition parameter, ParameterCheck check)
    {
        if (check == ParameterCheck.ConstraintViolated)
        {
            return parameter.Id switch
            {
                // The product limit: name the other size and the largest allowed value.
                Lab06.StepsId => Text.Lab06.ProductLimitMessage(
                    parameter.Id, Parameters.Paths, (long)EffectiveMax(parameter.Id)),
                Lab06.PathsId => Text.Lab06.ProductLimitMessage(
                    parameter.Id, Parameters.Steps, (long)EffectiveMax(parameter.Id)),
                _ => throw new ArgumentOutOfRangeException(
                    nameof(check), check, $"Parameter '{parameter.Id}' has no constraint."),
            };
        }

        if (check == ParameterCheck.NotAChoice)
        {
            throw new ArgumentOutOfRangeException(
                nameof(check), check, $"Parameter '{parameter.Id}' cannot be refused with {check}.");
        }

        var symbol = Text.Lab06.ParameterSymbol(parameter.Id);
        return parameter.Kind == ParameterKind.Integer
            ? Text.Lab.WholeNumberMessage(symbol, parameter.Min, parameter.Max)
            : Text.Lab.RangeMessage(symbol, parameter.Min, parameter.Max);
    }

    /// <inheritdoc/>
    protected override string Symbol(ParameterDefinition parameter) => Text.Lab06.ParameterSymbol(parameter.Id);
}
