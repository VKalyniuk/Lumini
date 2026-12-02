using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.LabEngine.Parameters;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>A LAB02 snapshot and the parameters it was computed for: what the stage and the readouts show together (spec Q-009, rule 16).</summary>
/// <param name="Snapshot">The snapshot.</param>
/// <param name="Parameters">The parameters <paramref name="Snapshot"/> was computed for.</param>
public sealed record Lab02Result(Lab02Snapshot Snapshot, Lab02Parameters Parameters);

/// <summary>
/// One LAB02 session (spec Q-011), on <see cref="LabSession{TParameters, TSnapshot, TResult, TComputation}"/>
/// (spec Q-019): the parameter values (every distribution's, DEC-29), the seed, the
/// <see cref="Labs.Playback"/> (1x = 100 observations per second) and one
/// <see cref="ILab02Computation"/> that fills in slices (Q-009's pattern). It applies a change - a
/// parameter, a typed value, a preset, a Try this, reset, a new or typed seed - and reports the
/// <see cref="Transition"/> it asks for (UX-13); it owns the canonical query, the Share URL, the
/// link's notices and the work-warning state. Plain C#: no JS interop, no clock, no random source.
/// </summary>
/// <remarks>
/// <para><b>Fill</b> (Domain rule 5): progress runs over the observations n, and a progress unit
/// costs one observation in each of the M sequences, so every frame plans with
/// <c>itemsPerUnit = M</c>.</para>
/// <para><b>Fill before live</b> (ENG-62, DEC-54): until the stage's first frame the session is
/// not live, and a read of <c>Shown</c> or <c>Complete</c> fills completely and synchronously -
/// only when <c>n × M &lt;= </c><see cref="Lab02.WorkWarningLevel"/>. Above it nothing is computed
/// before live (not even a retarget): <c>HasResult</c> is false, <c>Shown</c> and <c>Complete</c>
/// are null and <c>DrawState</c> says what to render instead, with the theory from
/// <see cref="Theory"/>. Live, <c>HasResult</c> turns true at the first complete frame, which asks
/// for no transition (no morph). A failure before that frame sets
/// <see cref="PlaybackState.Failed"/> and keeps the DEC-54 state; it never throws. At or below the
/// level a failing first computation, in the constructor, throws, as <see cref="Lab01Session"/>'s.</para>
/// <para><b>Moves</b> (DEC-44, DEC-46, DEC-50): a drag or held key on a Model-class parameter is a
/// continuous move (previewed) until <c>DragEnd</c> or <c>SliderKeyEnd</c>; a drag on n or M holds
/// (<see cref="FillChange.Held"/>), with no preview. The session records (n, M) at a move's start:
/// the release is <see cref="FillChange.AfterMove"/> (the refill cap) only when the move began on a
/// complete result, neither n nor M grew during it, and the distribution is not affine - an affine
/// model drag (Normal, Uniform, Exponential, Cauchy) fills nothing and its release is
/// <see cref="FillChange.Discrete"/>. Before the first result a continuous move is not previewed:
/// it fills and holds as a discrete change.</para>
/// <para><b>Transitions</b> (UX-13): the distribution, the seed, n (always: every n change changes
/// the grid) and the x axis cross-fade; otherwise a Model change morphs; otherwise an M change
/// grows; a band change redraws at once (<see cref="Transition.None"/>). Only parameters that apply
/// under the new values count. A drag asks for <see cref="Transition.None"/>.</para>
/// </remarks>
public sealed class Lab02Session : LabSession<Lab02Parameters, Lab02Snapshot, Lab02Result, ILab02Computation>
{
    /// <summary>Playback at 1x adds 100 observations per second to every sequence (doc 4).</summary>
    public const double ObservationsPerSecond = 100;

    /// <summary>The lab's path relative to the site's base URI.</summary>
    public const string RelativePath = "labs/" + Lab02.Slug;

    // The three caps are set by the profile (spec Q-011, task 19) by Q-009 rule 7's method at
    // M = 50: the largest round item count whose costliest slice fits one x6 frame (33 ms) with
    // about 5 ms of other work, so about 28 ms of fill. The per-item costs are measured at x6 with
    // test/Quant/perf/measure.mjs (Release publish, Production) as the difference of the hold
    // frame p50 between two builds whose caps differ by 48 000 items (16 000 and 64 000) at
    // n = 100 000, M = 50.

    /// <summary>
    /// The most items (observations across all sequences) a provisional frame fills (Q3): at least
    /// the default work, 2 000 × 5. Measured: a Binomial p / Poisson lambda preview item costs
    /// 1.44 / 1.49 us at x6, so 10 000 items are about 15 ms; but a drag frame's other work (the
    /// input, Blazor, the provisional chart model and draw, layout) is already about 60 ms at x6,
    /// so no count above the default work fits one x6 frame: the cap stays at its floor.
    /// </summary>
    public const int PreviewItemsPerFrame = 10_000;

    /// <summary>
    /// The most items a held frame, or a frame filling on towards n, fills (Q3): never below
    /// playback's largest per-frame advance, 64 × 100 /s × 50 ms × 50 = 16 000. Measured: the
    /// costliest hold item is a seed change on Poisson, 1.35 us at x6 (Binomial 1.33, Normal 0.90,
    /// Exponential 0.48; a distribution change keeps the uniforms: to Binomial 1.04, Poisson 0.99,
    /// Normal 0.60). 28 ms / 1.35 us = 20 770, so 20 000 (about 27 ms of fill plus about 2 ms
    /// fixed per frame).
    /// </summary>
    public const int HoldItemsPerFrame = 20_000;

    /// <summary>
    /// The most items a frame fills after a continuous move (<see cref="FillChange.AfterMove"/>,
    /// the Binomial/Poisson running-mean refill; Q3): never below the hold cap. Measured: a refill
    /// item costs 1.02 us (Binomial p) and 1.11 us (Poisson lambda) at x6. 28 ms / 1.11 us =
    /// 25 170, but at 25 000 the Poisson refill frames measured p50 31.8 / p95 35.2 ms at x6 (over
    /// one frame), so 22 000.
    /// </summary>
    public const int RefillItemsPerFrame = 22_000;

    private static readonly LabDefinition Definition = Lab02.Definition;

    // The continuous move in progress began on a complete result of the inputs it moves from,
    // with (n, M) at its start (rule 7, Release after a move).
    private bool _moveBeganComplete;
    private int _moveObservations;
    private int _moveSequences;

    private Lab02Session(LinkParseResult link, string? appliedQuery, ILab02Computation computation, QuantText text)
        : base(Definition, computation, Lab02.WorkWarningLevel, RelativePath, "LAB02", text)
    {
        Initialise(link, appliedQuery);
    }

    /// <summary>The theory of the current parameters, with no run (<see cref="Lab02Theory.For"/>): the readouts that need no draw while <c>HasResult</c> is false.</summary>
    public Lab02Theory Theory => Lab02Theory.For(Parameters);

    /// <summary>True when <c>Shown</c> is provisional: its values are taken at fewer observations than its progress.</summary>
    public bool IsProvisional => Shown?.Snapshot.IsProvisional ?? false;

    /// <summary>The observations <c>Shown</c>'s values are taken at, N of the stage tag; 0 with no result.</summary>
    public int Prefix => Shown?.Snapshot.Prefix ?? 0;

    /// <summary>The total work n × M, in draws.</summary>
    public override long WorkTotal => (long)Parameters.Observations * Parameters.Sequences;

    /// <summary>The work-warning line, "n × M = 2.5 M draws", while <c>ShowsWorkWarning</c>; null otherwise.</summary>
    public string? WorkWarning =>
        ShowsWorkWarning ? Text.Lab02.WorkWarning(Parameters.Observations, Parameters.Sequences) : null;

    /// <inheritdoc/>
    protected override double UnitsPerSecond => ObservationsPerSecond;

    /// <summary>A progress unit is one observation in every sequence: M items (Domain rule 5).</summary>
    protected override int ItemsPerUnit => Parameters.Sequences;

    /// <summary>Opens a session from a raw query string over <paramref name="computation"/> (default: a new <see cref="Lab02RunComputation"/>).</summary>
    public static Lab02Session Open(QuantText text, string? query, ILab02Computation? computation = null) =>
        new(LabLink.Parse(Definition, query), NormaliseQuery(query), computation ?? new Lab02RunComputation(), text);

    /// <summary>Opens a session from a parsed link over <paramref name="computation"/> (default: a new <see cref="Lab02RunComputation"/>).</summary>
    public static Lab02Session FromLink(QuantText text, LinkParseResult link, ILab02Computation? computation = null)
    {
        ArgumentNullException.ThrowIfNull(link);
        return new Lab02Session(link, null, computation ?? new Lab02RunComputation(), text);
    }

    /// <inheritdoc/>
    protected override Lab02Parameters ParametersFrom(ParameterValues values) => Lab02Parameters.From(values);

    /// <summary>The playback runs over the observations, n (Domain rule 5).</summary>
    protected override int SizeOf(Lab02Parameters parameters) => parameters.Observations;

    /// <inheritdoc/>
    protected override IEnumerable<LabNotice> LinkNotices(LinkParseResult link) => Lab02LinkNotices.For(link, Text.Lab, Text.Lab02);

    /// <inheritdoc/>
    protected override Lab02Result ResultOf(Lab02Snapshot snapshot, Lab02Parameters parameters) => new(snapshot, parameters);

    /// <summary>A move starts: record whether it starts on a complete result, and (n, M) (rule 7).</summary>
    protected override void OnMoveStarting(string id)
    {
        _moveBeganComplete = IsRunCompleteForCurrentInputs();
        _moveObservations = Parameters.Observations;
        _moveSequences = Parameters.Sequences;
    }

    /// <summary>
    /// The release of a move that began on a complete result, grew neither n nor M and moved a
    /// non-affine model is AfterMove; any other is Discrete.
    /// </summary>
    protected override bool ReleasesIntoAfterMove() =>
        _moveBeganComplete && !IsAffine(Parameters.Distribution)
        && Parameters.Observations <= _moveObservations && Parameters.Sequences <= _moveSequences;

    /// <summary>Every release, ended or not, clears the move-began-complete mark.</summary>
    protected override void OnMoveEnded() => _moveBeganComplete = false;

    /// <summary>A change other than a drag clears the move-began-complete mark.</summary>
    protected override void OnDiscreteChange() => _moveBeganComplete = false;

    /// <summary>Opening clears the move-began-complete mark.</summary>
    protected override void OnOpened() => _moveBeganComplete = false;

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
                case Lab02.ObservationsId or Lab02.XAxisId:
                    // Both change the grid (UX-13, tech-lead): never a morph or a grow.
                    crossFade = true;
                    break;
                case Lab02.SequencesId:
                    grow = true;
                    break;
                case Lab02.BandId:
                    // Redraws at once.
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

    /// <inheritdoc/>
    protected override string MessageFor(ParameterDefinition parameter, ParameterCheck check)
    {
        if (check == ParameterCheck.ConstraintViolated)
        {
            return Text.Lab.GapMessage(Text.Lab02.ParameterSymbol(Lab02.AId), Text.Lab02.ParameterSymbol(Lab02.BId), Lab02.MinUniformWidth);
        }

        if (check == ParameterCheck.NotAChoice)
        {
            throw new ArgumentOutOfRangeException(
                nameof(check), check, $"Parameter '{parameter.Id}' takes a choice index.");
        }

        var symbol = Text.Lab02.ParameterSymbol(parameter.Id);
        return parameter.Kind == ParameterKind.Integer
            ? Text.Lab.WholeNumberMessage(symbol, parameter.Min, parameter.Max)
            : Text.Lab.RangeMessage(symbol, parameter.Min, parameter.Max);
    }

    /// <inheritdoc/>
    protected override string Symbol(ParameterDefinition parameter) => Text.Lab02.ParameterSymbol(parameter.Id);

    // A model change on an affine family maps the stored running means: nothing to fill (Q-010 item 4).
    private static bool IsAffine(Lab02Distribution distribution) =>
        distribution is Lab02Distribution.Normal or Lab02Distribution.Uniform
            or Lab02Distribution.Exponential or Lab02Distribution.Cauchy;
}
