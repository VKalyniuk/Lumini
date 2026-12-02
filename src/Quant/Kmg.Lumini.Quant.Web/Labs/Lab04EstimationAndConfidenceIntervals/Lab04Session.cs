using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.LabEngine.Parameters;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>A LAB04 snapshot and the parameters it was computed for: what the stage and the readouts show together (spec Q-009, rule 16).</summary>
/// <param name="Snapshot">The snapshot.</param>
/// <param name="Parameters">The parameters <paramref name="Snapshot"/> was computed for.</param>
public sealed record Lab04Result(Lab04Snapshot Snapshot, Lab04Parameters Parameters);

/// <summary>
/// One LAB04 session (spec Q-017, Contracts and rules 1-6), on
/// <see cref="LabSession{TParameters, TSnapshot, TResult, TComputation}"/> (spec Q-019) without
/// LAB03's product limit and AfterMove parts: the parameter values, the seed, the
/// <see cref="Labs.Playback"/> over the replicates (1x = 10 replicates per second) and one
/// <see cref="ILab04Computation"/> that fills in slices. It applies a change - a parameter, a typed
/// value, a preset, a Try this, reset, a new or typed seed - and reports the
/// <see cref="Transition"/> it asks for; it owns the canonical query, the Share URL, the link's
/// notices, the work-warning state and the held stack axis. Plain C#: no JS interop, no clock, no
/// random source.
/// </summary>
/// <remarks>
/// <para><b>Fill</b> (rule 1, R2): a replicate costs up to <c>n + 1</c> items (its observations
/// plus one fold), so every frame plans with <c>itemsPerUnit = n + 1</c>. A mu, sigma, confidence
/// or method change keeps the run's ready prefix (a q change recounts the cover flags), so a model
/// drag fills nothing and every frame draws the exact result; its release is always
/// <see cref="FillChange.Discrete"/>, never <see cref="FillChange.AfterMove"/>.</para>
/// <para><b>Fill before live</b> (rule 3, DEC-54): until the stage's first frame the session is
/// not live, and a read of <c>Shown</c> or <c>Complete</c> fills completely and synchronously -
/// only when <c>n × R &lt;= </c> the work level. Above it nothing is computed before live (not
/// even a retarget), with the theory from <see cref="Theory"/>. At or below the level a failing
/// first computation, in the constructor, throws.</para>
/// <para><b>The level seam</b>: <see cref="Open"/> and <see cref="FromLink"/> take the work level
/// (default <see cref="Lab04.WorkWarningLevel"/>); <c>Reopen</c> keeps it, and every reader reads
/// it, never the constant.</para>
/// <para><b>Moves</b> (DEC-44, DEC-46): a drag or held key on a Model-class parameter is a
/// continuous move until <c>DragEnd</c> or <c>SliderKeyEnd</c>; a drag on n or R holds
/// (<see cref="FillChange.Held"/>), with no preview, and n updates once each value it passes
/// through is ready.</para>
/// <para><b>The held stack axis</b> (rule 6, DEC-87): a continuous mu or sigma move holds the
/// stack's axis at its start range (<see cref="HeldStackRange"/>); its release clears it and, when
/// the range moved, asks for a morph. <see cref="Open"/> clears it.</para>
/// <para><b>Transitions</b>: the seed cross-fades; a mu, sigma, confidence, method or n change
/// morphs; an R change grows. A drag asks for <see cref="Transition.None"/>.</para>
/// </remarks>
public sealed class Lab04Session : LabSession<Lab04Parameters, Lab04Snapshot, Lab04Result, ILab04Computation>
{
    /// <summary>Playback at 1x adds 10 replicates per second (spec Q-017, *Plain C# types*).</summary>
    public const double ReplicatesPerSecond = 10;

    /// <summary>The lab's path relative to the site's base URI.</summary>
    public const string RelativePath = "labs/" + Lab04.Slug;

    // The caps start at LAB03's measured values (spec Q-017, rule 2); the profile task confirms
    // them by Q-011's rule-7 method.

    /// <summary>
    /// The most items (observations plus folds, across all replicates) a provisional frame fills:
    /// at least the default work, <c>R (n + 1)</c> = 200 × 11 = 2 200 items (rule 2).
    /// </summary>
    public const int PreviewItemsPerFrame = 10_000;

    /// <summary>
    /// The most items a held frame, or a frame filling on towards R, fills: at least playback's
    /// largest per-frame advance at <c>n = 200</c>, 64 × 10 /s × 50 ms = 32 replicates of 201
    /// items, 6 432 items (rule 2).
    /// </summary>
    public const int HoldItemsPerFrame = 20_000;

    /// <summary>
    /// The refill cap, equal to the hold cap: LAB04 has no <see cref="FillChange.AfterMove"/>, so
    /// it is never used (<see cref="FillPolicy"/> requires it positive; rule 2).
    /// </summary>
    public const int RefillItemsPerFrame = HoldItemsPerFrame;

    private static readonly LabDefinition Definition = Lab04.Definition;

    private Lab04Session(LinkParseResult link, string? appliedQuery, ILab04Computation computation, int workWarningLevel, QuantText text)
        : base(Definition, computation, workWarningLevel, RelativePath, "LAB04", text)
    {
        Initialise(link, appliedQuery);
    }

    /// <summary>The theory of the current parameters, with no run (<see cref="Lab04Theory.For"/>): the theory lines, the band and the theory readouts while <c>HasResult</c> is false.</summary>
    public Lab04Theory Theory => Lab04Theory.For(Parameters);

    /// <summary>
    /// The stack's axis held at the start of a continuous mu or sigma move (rule 6, DEC-87), which
    /// the stage frame builds the chart model with; null otherwise. Set when such a move starts,
    /// cleared by its release and by <see cref="Open"/>; a confidence drag sets nothing.
    /// </summary>
    public (double Min, double Max)? HeldStackRange { get; private set; }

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
        ShowsWorkWarning ? Text.Lab04.WorkWarning(Parameters.Observations, Parameters.Replicates) : null;

    /// <inheritdoc/>
    protected override double UnitsPerSecond => ReplicatesPerSecond;

    /// <inheritdoc/>
    protected override int ItemsPerUnit => ItemsPerReplicate;

    /// <summary>
    /// Opens a session from a raw query string over <paramref name="computation"/> (default: a new
    /// <see cref="Lab04RunComputation"/>), with <paramref name="workWarningLevel"/> (default
    /// <see cref="Lab04.WorkWarningLevel"/>; a test injects a lower one to reach the above-level state).
    /// </summary>
    public static Lab04Session Open(QuantText text, string? query, ILab04Computation? computation = null, int workWarningLevel = Lab04.WorkWarningLevel) =>
        new(LabLink.Parse(Definition, query), NormaliseQuery(query), computation ?? new Lab04RunComputation(), workWarningLevel, text);

    /// <summary>Opens a session from a parsed link, as <see cref="Open"/>.</summary>
    public static Lab04Session FromLink(QuantText text, LinkParseResult link, ILab04Computation? computation = null, int workWarningLevel = Lab04.WorkWarningLevel)
    {
        ArgumentNullException.ThrowIfNull(link);
        return new Lab04Session(link, null, computation ?? new Lab04RunComputation(), workWarningLevel, text);
    }

    /// <inheritdoc/>
    protected override Lab04Parameters ParametersFrom(ParameterValues values) => Lab04Parameters.From(values);

    /// <summary>The playback runs over the replicates, R.</summary>
    protected override int SizeOf(Lab04Parameters parameters) => parameters.Replicates;

    /// <inheritdoc/>
    protected override IEnumerable<LabNotice> LinkNotices(LinkParseResult link) => Lab04LinkNotices.For(link, Text.Lab, Text.Lab04);

    /// <inheritdoc/>
    protected override Lab04Result ResultOf(Lab04Snapshot snapshot, Lab04Parameters parameters) => new(snapshot, parameters);

    /// <summary>A mu or sigma move starts: the stack's axis holds at its start range (DEC-87).</summary>
    protected override void OnMoveStarting(string id)
    {
        if (id is Lab04.MuId or Lab04.SigmaId)
        {
            HeldStackRange = Lab04ChartModel.StackRange(Parameters);
        }
    }

    /// <summary>
    /// The release of a mu or sigma move clears the held stack axis and, when the range moved, asks
    /// for a morph to the new one (rule 6); the release itself is always Discrete (rule 1).
    /// </summary>
    protected override void OnMoveEnded()
    {
        if (HeldStackRange is { } held)
        {
            HeldStackRange = null;
            if (held != Lab04ChartModel.StackRange(Parameters))
            {
                RequestTransition(Transition.Morph);
            }
        }
    }

    /// <summary>Opening clears the held stack axis.</summary>
    protected override void OnOpened() => HeldStackRange = null;

    // Lab03's rule with LAB04's classes: LAB04 has no Structure parameter, so a parameter change
    // never cross-fades; a mu, sigma, confidence, method or n change morphs; an R change grows.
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

            if (string.Equals(parameter.Id, Lab04.ReplicatesId, StringComparison.Ordinal))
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

    /// <inheritdoc/>
    protected override string MessageFor(ParameterDefinition parameter, ParameterCheck check)
    {
        if (check is ParameterCheck.NotAChoice or ParameterCheck.ConstraintViolated)
        {
            // LAB04 has no constraint and no product limit; a choice takes an index.
            throw new ArgumentOutOfRangeException(
                nameof(check), check, $"Parameter '{parameter.Id}' cannot be refused with {check}.");
        }

        var symbol = Text.Lab04.ParameterSymbol(parameter.Id);
        return parameter.Kind == ParameterKind.Integer
            ? Text.Lab.WholeNumberMessage(symbol, parameter.Min, parameter.Max)
            : Text.Lab.RangeMessage(symbol, parameter.Min, parameter.Max);
    }

    /// <inheritdoc/>
    protected override string Symbol(ParameterDefinition parameter) => Text.Lab04.ParameterSymbol(parameter.Id);
}
