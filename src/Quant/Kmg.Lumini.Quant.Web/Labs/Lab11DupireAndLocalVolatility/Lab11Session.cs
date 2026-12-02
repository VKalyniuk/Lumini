using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.LabEngine.Parameters;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// One LAB11 session (spec Q-038, *The per-lab contract* and rules 1-3), on
/// <see cref="LabSession{TParameters, TSnapshot, TResult, TComputation}"/> (spec Q-019), as
/// <see cref="Lab08Session"/>: the parameter values, the seed and one <see cref="ILab11Computation"/>
/// that fills in slices. LAB11 has no progress (spec Q-032): the playback is pinned at the run's
/// 2 850 work items, and there is no playback bar. It applies a change - a parameter, a typed value,
/// a preset, a Try this, reset, a new or typed seed - and reports the <see cref="Transition"/> it
/// asks for; it owns the canonical query, the Share URL, the link's notices, the T* snap and the
/// held scales. LAB11 has no product limit and never shows the work warning. Plain C#: no JS
/// interop, no clock, no random source.
/// </summary>
/// <remarks>
/// <para><b>Fill</b> (rule 1, R1): a work item is one progress unit, so every frame plans with
/// <c>itemsPerUnit = 1</c> towards the run's <c>Max</c>. A model change restarts the run, so a
/// model drag gets provisional frames that stop at the preview cap; its release is
/// <see cref="FillChange.Discrete"/> and fills the rest with the hold cap (no AfterMove). A noise
/// or smoothing change restarts at the quotes; T* and the surface fill nothing but take a fresh
/// snapshot.</para>
/// <para><b>Fill before live</b> (rule 3, DEC-54): the whole run is within the work level, so until
/// the stage's first frame a read of <c>Shown</c> or <c>Complete</c> fills it completely and
/// synchronously.</para>
/// <para><b>The T* snap</b> (R4, DEC-334): every T* is snapped onto the nearest quote maturity
/// (<see cref="Lab11Controls.SliceMaturityStop"/>) before it is opened (<see cref="AdjustLink"/>)
/// or applied (<see cref="Normalise"/>), silently, so the values, the canonical query and the
/// stage hold the snapped value.</para>
/// <para><b>The held scales</b> (DEC-353): a model drag holds the drag-start
/// <see cref="Lab11ChartModel.ScalesFor"/> in <see cref="HeldScales"/>; a T* drag holds nothing.
/// The release clears them and asks for a morph. Opening clears them.</para>
/// <para><b>Transitions</b>: a model value (sigma0, the skew, the curvature, the term slope, the
/// noise and the smoothing) morphs; the surface and the seed (in the base's <c>ApplySeed</c>)
/// cross-fade; T* redraws at once. A drag asks for <see cref="Transition.None"/>.</para>
/// </remarks>
public sealed class Lab11Session : LabSession<Lab11Parameters, Lab11Snapshot, Lab11Result, ILab11Computation>
{
    /// <summary>The lab's path relative to the site's base URI.</summary>
    public const string RelativePath = "labs/" + Lab11.Slug;

    // The caps at rule 2's values (tech-lead, question 18), retuned from the x6 profile.

    /// <summary>
    /// The most work items a provisional frame fills (rule 2): 300, so a model drag's frame ends
    /// exactly at the repricing stage - every stage but the implied volatilities.
    /// <see cref="FillPolicy"/> rejects a zero cap.
    /// </summary>
    public const int PreviewItemsPerFrame = 300;

    /// <summary>
    /// The most work items a held frame, or a frame filling on towards the run's end, fills (rule 2). Measured at x6
    /// (round 2): 250 gives release-to-final 728.7 ms vs 759.7 at 150, frames p50 44 ms under ENG-62's 100 ms; 1 000
    /// (632.6 ms) rejected because its ~177 ms frames break ENG-62; no cap meets 500 ms - implied inversion
    /// ~0.17 ms/item x 2 550 + a ~100 ms final frame, floor ~530 ms (residual, spec Q-038).
    /// </summary>
    public const int HoldItemsPerFrame = 250;

    /// <summary>The refill cap, equal to the hold cap (rule 2); unused, as a release is never AfterMove.</summary>
    public const int RefillItemsPerFrame = HoldItemsPerFrame;

    private static readonly LabDefinition Definition = Lab11.Definition;

    // A missing largest error: the Error scale falls back to its least top.
    private static readonly Estimate NoError = Estimate.Undefined(new NoValidCell());

    private Lab11Session(LinkParseResult link, string? appliedQuery, ILab11Computation computation, int workWarningLevel, QuantText text)
        : base(Definition, computation, workWarningLevel, RelativePath, "LAB11", text)
    {
        Initialise(link, appliedQuery);
    }

    /// <summary>The theory of the current parameters, with no run (<see cref="Lab11Theory.For"/>): the true local volatility.</summary>
    public Lab11Theory Theory => Lab11Theory.For(Parameters);

    /// <summary>
    /// The scales and the slice y range held at the start of a model drag (DEC-353), which the stage
    /// frame builds the chart model with; null otherwise. Set when such a drag starts, cleared by
    /// its release and by opening; a T* drag sets nothing.
    /// </summary>
    public Lab11Scales? HeldScales { get; private set; }

    /// <summary>True when <c>Shown</c> is provisional: a stage of it is not complete.</summary>
    public bool IsProvisional => Shown?.Snapshot.IsProvisional ?? false;

    /// <summary>The total work: the whole run, <see cref="Lab11Grid.WorkItems"/>, never above <see cref="Lab11.WorkWarningLevel"/>.</summary>
    public override long WorkTotal => Lab11Grid.WorkItems;

    /// <inheritdoc/>
    protected override double UnitsPerSecond => 1;

    /// <summary>A progress unit is one work item (R1).</summary>
    protected override int ItemsPerUnit => 1;

    /// <summary>
    /// Opens a session from a raw query string over <paramref name="computation"/> (default: a new
    /// <see cref="Lab11RunComputation"/>), with <paramref name="workWarningLevel"/> (default
    /// <see cref="Lab11.WorkWarningLevel"/>).
    /// </summary>
    public static Lab11Session Open(QuantText text, string? query, ILab11Computation? computation = null, int workWarningLevel = Lab11.WorkWarningLevel) =>
        new(LabLink.Parse(Definition, query), NormaliseQuery(query), computation ?? new Lab11RunComputation(), workWarningLevel, text);

    /// <summary>Opens a session from a parsed link, as <see cref="Open"/>.</summary>
    public static Lab11Session FromLink(QuantText text, LinkParseResult link, ILab11Computation? computation = null, int workWarningLevel = Lab11.WorkWarningLevel)
    {
        ArgumentNullException.ThrowIfNull(link);
        return new Lab11Session(link, null, computation ?? new Lab11RunComputation(), workWarningLevel, text);
    }

    /// <inheritdoc/>
    protected override Lab11Parameters ParametersFrom(ParameterValues values) => Lab11Parameters.From(values);

    /// <summary>
    /// The run's work items, <see cref="Lab11Grid.WorkItems"/>: no state has progress, so the
    /// run's maximum is the fill target (spec Q-032, C1).
    /// </summary>
    protected override int SizeOf(Lab11Parameters parameters) => Lab11Grid.WorkItems;

    /// <summary>Opening snaps the link's T* onto its quote maturity (R4, DEC-334).</summary>
    protected override LinkParseResult AdjustLink(LinkParseResult link)
    {
        ArgumentNullException.ThrowIfNull(link);
        return link with { Values = Snap(link.Values) };
    }

    /// <summary>Applying snaps T* onto its quote maturity (R4, DEC-334); idempotent.</summary>
    protected override ParameterValues Normalise(ParameterValues values) => Snap(values);

    /// <inheritdoc/>
    protected override IEnumerable<LabNotice> LinkNotices(LinkParseResult link) => Lab11LinkNotices.For(link, Text.Lab, Text.Lab11);

    /// <inheritdoc/>
    protected override Lab11Result ResultOf(Lab11Snapshot snapshot, Lab11Parameters parameters) => new(snapshot, parameters);

    /// <summary>The six model sliders and T* are continuous; the surface, a choice, is not.</summary>
    protected override bool IsContinuous(ParameterDefinition parameter) => parameter.Kind != ParameterKind.Choice;

    /// <summary>
    /// A model move holds the drag-start scales and slice y range (DEC-353, Q-019 rule 3a: before
    /// the values change): the theory's, the shown snapshot's largest interior error - none while
    /// its recovered stage is not complete - and the current T*.
    /// </summary>
    protected override void OnMoveStarting(string id)
    {
        if (!IsModel(id))
        {
            return;
        }

        var error = Shown?.Snapshot is { } snapshot && snapshot.CompleteStages.HasFlag(Lab11Stages.Recovered)
            ? snapshot.MaxInteriorError
            : NoError;
        HeldScales = Lab11ChartModel.ScalesFor(Theory, error, Parameters.SliceMaturity);
    }

    /// <summary>A drag fills in slices and the release fills the rest (R1): never AfterMove.</summary>
    protected override bool ReleasesIntoAfterMove() => false;

    /// <summary>The release of a model move clears the held scales and asks for a morph to the new ones (DEC-353).</summary>
    protected override void OnMoveEnded()
    {
        if (HeldScales is not null)
        {
            HeldScales = null;
            RequestTransition(Transition.Morph);
        }
    }

    /// <summary>Opening clears the held scales: no move state outlives a re-open.</summary>
    protected override void OnOpened() => HeldScales = null;

    // A model value morphs; the surface cross-fades; T* redraws at once.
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
                case Lab11.SurfaceId:
                    crossFade = true;
                    break;
                case Lab11.SliceMaturityId:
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
    /// in percent for sigma0 (spec Q-044). LAB11 has no constraint and no product limit, and its
    /// surface is a segmented control, so <see cref="ParameterCheck.ConstraintViolated"/> and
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
    protected override string Symbol(ParameterDefinition parameter) => Text.Lab11.ParameterSymbol(parameter.Id);

    /// <summary>
    /// The spec every non-choice panel control renders from (<see cref="Lab11Controls.Spec"/>):
    /// sigma0 in percent (spec Q-044). The surface has none.
    /// </summary>
    protected override ControlSpec? ControlSpecOf(ParameterDefinition parameter) =>
        parameter.Kind == ParameterKind.Choice ? null : Lab11Controls.Spec(parameter.Id);

    private static bool IsModel(string id) => Definition.Parameter(id).Class == ParameterClass.Model;

    // T* on its quote maturity; every other value as it is.
    private static ParameterValues Snap(ParameterValues values) =>
        values.With(Lab11.SliceMaturityId, Lab11Controls.SliceMaturityStop(values[Lab11.SliceMaturityId]));
}
