using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.LabEngine.Parameters;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>A LAB03 snapshot and the parameters it was computed for: what the stage and the readouts show together (spec Q-009, rule 16).</summary>
/// <param name="Snapshot">The snapshot.</param>
/// <param name="Parameters">The parameters <paramref name="Snapshot"/> was computed for, <c>show</c> included.</param>
public sealed record Lab03Result(Lab03Snapshot Snapshot, Lab03Parameters Parameters);

/// <summary>
/// One LAB03 session (spec Q-014, Contracts and rules 1-4), on
/// <see cref="LabSession{TParameters, TSnapshot, TResult, TComputation}"/> (spec Q-019): the
/// parameter values (every distribution's, DEC-29), the seed, the <see cref="Labs.Playback"/> over
/// the replicates (1x = 200 replicates per second) and one <see cref="ILab03Computation"/> that
/// fills in slices. It applies a change - a parameter, a typed value, a preset, a Try this, reset,
/// a new or typed seed - and reports the <see cref="Transition"/> it asks for (rule 1a); it owns the
/// canonical query, the Share URL, the link's notices, the product stop and refusal (rule 4) and
/// the work-warning state. Plain C#: no JS interop, no clock, no random source.
/// </summary>
/// <remarks>
/// <para><b>Fill</b> (rule 1, R2): a replicate costs up to <c>n + 1</c> items (its observations
/// plus one fold), so every frame plans with <c>itemsPerUnit = n + 1</c>.</para>
/// <para><b>Fill before live</b> (rule 3, DEC-54): until the stage's first frame the session is
/// not live, and a read of <c>Shown</c> or <c>Complete</c> fills completely and synchronously -
/// only when <c>n × R &lt;= </c><see cref="Lab03.WorkWarningLevel"/>. Above it nothing is computed
/// before live (not even a retarget): <c>HasResult</c> is false, <c>Shown</c> and
/// <c>Complete</c> are null and <c>DrawState</c> says what to render instead, with the theory from
/// <see cref="Theory"/> and the bins from <see cref="Bins"/>. Live, <c>HasResult</c> turns true at
/// the first complete frame, which asks for no transition. A failure before that frame sets
/// <see cref="PlaybackState.Failed"/> and keeps the DEC-54 state; it never throws. At or below the
/// level a failing first computation, in the constructor, throws.</para>
/// <para><b>Moves</b> (DEC-44, DEC-46): a drag or held key on a Model-class parameter is a
/// continuous move until <c>DragEnd</c> or <c>SliderKeyEnd</c>; a drag on n or R holds
/// (<see cref="FillChange.Held"/>), with no preview, and n updates once each value it passes
/// through is ready. On an affine source (Normal, Uniform, Exponential) a model move changes no Z
/// (Q-013): the run stays complete, every frame draws the exact result with the new theory and bins,
/// and the release is <see cref="FillChange.Discrete"/>. On Binomial or Poisson the move previews
/// by replicate prefix, and the release is <see cref="FillChange.AfterMove"/> (the refill cap) only
/// when the move began on a complete result and neither n nor R grew during it.</para>
/// <para><b>Transitions</b> (rule 1a): the distribution and the seed cross-fade; otherwise a
/// model, n or Show change morphs (a discrete source's n change alters the bin count, so the module
/// cross-fades by shape itself); otherwise an R change grows. Only parameters that apply under the
/// new values count. A drag asks for <see cref="Transition.None"/>.</para>
/// </remarks>
public sealed class Lab03Session : LabSession<Lab03Parameters, Lab03Snapshot, Lab03Result, ILab03Computation>
{
    /// <summary>Playback at 1x adds 200 replicates per second (spec Q-014, rule 1).</summary>
    public const double ReplicatesPerSecond = 200;

    /// <summary>The lab's path relative to the site's base URI.</summary>
    public const string RelativePath = "labs/" + Lab03.Slug;

    // The three caps are LAB02's values (spec Q-014, rule 2), each at or above its floor, and were
    // kept by the profile (task 12, x6, Q-011's rule-7 budget of about 28 ms of fill per frame): a
    // hold frame at 20 000 items (a seed change at n = 500, R = 4 000) is 25.3-25.7 ms p50
    // (Binomial, Poisson; about 1.2 us an item), a refill frame at 22 000 items 23-25 ms (about
    // 1.0 us an item), so a preview at 10 000 items is about 10-12 ms of fill. A drag frame's other
    // work is already over one x6 frame, as LAB02's (DEC-68), so a larger preview would not help.

    /// <summary>
    /// The most items (observations plus folds, across all replicates) a provisional frame fills:
    /// at least the default work, <c>R (n + 1)</c> = 4 000 × 2 = 8 000 items (rule 2).
    /// </summary>
    public const int PreviewItemsPerFrame = 10_000;

    /// <summary>
    /// The most items a held frame, or a frame filling on towards R, fills: at least playback's
    /// largest per-frame advance at <c>n = 30</c>, 64 × 200 /s × 50 ms = 640 replicates of 31
    /// items, 19 840 items (rule 2).
    /// </summary>
    public const int HoldItemsPerFrame = 20_000;

    /// <summary>
    /// The most items a frame fills after a Binomial or Poisson model move
    /// (<see cref="FillChange.AfterMove"/>): at least the hold cap (rule 2).
    /// </summary>
    public const int RefillItemsPerFrame = 22_000;

    private static readonly LabDefinition Definition = Lab03.Definition;

    // The continuous move in progress began on a complete result of the inputs it moves from,
    // with (n, R) at its start (rule 1, the release after a move).
    private bool _moveBeganComplete;
    private int _moveObservations;
    private int _moveReplicates;

    private Lab03Session(LinkParseResult link, string? appliedQuery, ILab03Computation computation, QuantText text)
        : base(Definition, computation, Lab03.WorkWarningLevel, RelativePath, "LAB03", text)
    {
        Initialise(link, appliedQuery);
    }

    /// <summary>The theory of the current parameters, with no run (<see cref="Lab03Theory.For"/>): the overlay, the Source chart and the theory readouts while <c>HasResult</c> is false.</summary>
    public Lab03Theory Theory => Lab03Theory.For(Parameters);

    /// <summary>The bins of the current parameters, with no run (<see cref="Lab03Bins.For"/>): the axis while <c>HasResult</c> is false.</summary>
    public Lab03Bins Bins => Lab03Bins.For(Parameters);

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
        ShowsWorkWarning ? Text.Lab03.WorkWarning(Parameters.Observations, Parameters.Replicates) : null;

    /// <inheritdoc/>
    protected override double UnitsPerSecond => ReplicatesPerSecond;

    /// <inheritdoc/>
    protected override int ItemsPerUnit => ItemsPerReplicate;

    /// <summary>Opens a session from a raw query string over <paramref name="computation"/> (default: a new <see cref="Lab03RunComputation"/>).</summary>
    public static Lab03Session Open(QuantText text, string? query, ILab03Computation? computation = null) =>
        new(LabLink.Parse(Definition, query), NormaliseQuery(query), computation ?? new Lab03RunComputation(), text);

    /// <summary>Opens a session from a parsed link over <paramref name="computation"/> (default: a new <see cref="Lab03RunComputation"/>).</summary>
    public static Lab03Session FromLink(QuantText text, LinkParseResult link, ILab03Computation? computation = null)
    {
        ArgumentNullException.ThrowIfNull(link);
        return new Lab03Session(link, null, computation ?? new Lab03RunComputation(), text);
    }

    /// <summary>
    /// The largest value parameter <paramref name="id"/> may take now (R4):
    /// <see cref="LabDefinition.EffectiveMax"/> over <c>Values</c>, so n follows R and R
    /// follows n; any other parameter's static maximum.
    /// </summary>
    public double EffectiveMax(string id) => Lab03Controls.EffectiveMax(id, Values);

    /// <summary>
    /// Where a slider drag or key move of <paramref name="id"/> from <paramref name="current"/>
    /// towards <paramref name="proposed"/> stops (UX-15; rule 4): the Uniform stop for <c>a</c> and
    /// <c>b</c>, the product stop at <see cref="EffectiveMax"/> for n and R (Home and End included,
    /// since a key's next value is the static maximum), else <paramref name="proposed"/> unchanged.
    /// </summary>
    public ControlStop StopAt(string id, double current, double proposed)
    {
        ArgumentNullException.ThrowIfNull(id);
        var constraint = Definition.Constraints.FirstOrDefault(c =>
            string.Equals(c.LowerId, id, StringComparison.Ordinal) || string.Equals(c.UpperId, id, StringComparison.Ordinal));
        if (constraint is not null)
        {
            var otherId = string.Equals(constraint.LowerId, id, StringComparison.Ordinal) ? constraint.UpperId : constraint.LowerId;
            return Lab03Controls.UniformStop(id, current, proposed, Values[otherId]);
        }

        return Lab03Controls.ProductStop(id, current, proposed, Values);
    }

    /// <inheritdoc/>
    protected override Lab03Parameters ParametersFrom(ParameterValues values) => Lab03Parameters.From(values);

    /// <summary>The playback runs over the replicates, R.</summary>
    protected override int SizeOf(Lab03Parameters parameters) => parameters.Replicates;

    /// <inheritdoc/>
    protected override IEnumerable<LabNotice> LinkNotices(LinkParseResult link) => Lab03LinkNotices.For(link, Text.Lab, Text.Lab03);

    /// <inheritdoc/>
    protected override Lab03Result ResultOf(Lab03Snapshot snapshot, Lab03Parameters parameters) => new(snapshot, parameters);

    /// <summary>A move starts: record whether it starts on a complete result, and (n, R).</summary>
    protected override void OnMoveStarting(string id)
    {
        _moveBeganComplete = IsRunCompleteForCurrentInputs();
        _moveObservations = Parameters.Observations;
        _moveReplicates = Parameters.Replicates;
    }

    /// <summary>
    /// The release of a move that began on a complete result, grew neither n nor R and moved a
    /// non-affine model is AfterMove; any other Discrete.
    /// </summary>
    protected override bool ReleasesIntoAfterMove() =>
        _moveBeganComplete && !IsAffine(Parameters.Distribution)
        && Parameters.Observations <= _moveObservations && Parameters.Replicates <= _moveReplicates;

    /// <summary>Every release, ended or not, clears the move-began-complete mark.</summary>
    protected override void OnMoveEnded() => _moveBeganComplete = false;

    /// <summary>A change other than a drag clears the move-began-complete mark.</summary>
    protected override void OnDiscreteChange() => _moveBeganComplete = false;

    /// <summary>Opening clears the move-began-complete mark.</summary>
    protected override void OnOpened() => _moveBeganComplete = false;

    // Rule 1a: a distribution change cross-fades; a model, n or Show change morphs (a discrete
    // source's n change alters the bin count, and the module cross-fades by shape); an R change grows.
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

            if (string.Equals(parameter.Id, Lab03.ReplicatesId, StringComparison.Ordinal))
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
    /// <see cref="Lab03Text.ProductLimitMessage"/> (DEC-59), the Uniform gap with
    /// <see cref="Text.Lab.GapMessage(Text.Lab03.ParameterSymbol(Lab03.AId), Text.Lab03.ParameterSymbol(Lab03.BId), Lab03.MinUniformWidth)"/>, otherwise the range or whole-number message.
    /// </summary>
    protected override string MessageFor(ParameterDefinition parameter, ParameterCheck check)
    {
        if (check == ParameterCheck.ConstraintViolated)
        {
            return parameter.Id switch
            {
                // The product limit (DEC-59): name the other size and the largest allowed value.
                Lab03.ObservationsId => Text.Lab03.ProductLimitMessage(
                    parameter.Id, Parameters.Replicates, (long)EffectiveMax(parameter.Id)),
                Lab03.ReplicatesId => Text.Lab03.ProductLimitMessage(
                    parameter.Id, Parameters.Observations, (long)EffectiveMax(parameter.Id)),
                _ => Text.Lab.GapMessage(Text.Lab03.ParameterSymbol(Lab03.AId), Text.Lab03.ParameterSymbol(Lab03.BId), Lab03.MinUniformWidth),
            };
        }

        if (check == ParameterCheck.NotAChoice)
        {
            throw new ArgumentOutOfRangeException(
                nameof(check), check, $"Parameter '{parameter.Id}' takes a choice index.");
        }

        var symbol = Text.Lab03.ParameterSymbol(parameter.Id);
        return parameter.Kind == ParameterKind.Integer
            ? Text.Lab.WholeNumberMessage(symbol, parameter.Min, parameter.Max)
            : Text.Lab.RangeMessage(symbol, parameter.Min, parameter.Max);
    }

    /// <inheritdoc/>
    protected override string Symbol(ParameterDefinition parameter) => Text.Lab03.ParameterSymbol(parameter.Id);

    // A model change on an affine family changes no Z (Q-013): nothing to fill.
    private static bool IsAffine(Lab03Distribution distribution) =>
        distribution is Lab03Distribution.Normal or Lab03Distribution.Uniform or Lab03Distribution.Exponential;
}
