using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// LAB10's per-frame step (spec Q-035, *The per-lab contract* and rules 1-5; spec Q-036, *The
/// per-lab contract, extended* and its behaviour rules), as <see cref="Lab08StageFrame"/>: advance
/// playback to the frame's timestamp, fill one slice of the run through the frame's one
/// <see cref="FillPolicy"/> with LAB10's caps - the same policy on every tab (rule 2), a Hedging
/// step planned at <c>M x</c> <see cref="Lab10Session.HedgeItemWeight"/> items (the session's) -,
/// build the chart model of the tab the shown result is for (layout v12: kind 10 on Price, kind 11
/// on Monte Carlo, kind 12 on Hedging), pack it and draw it with the transition of the newest
/// change. Plain C#: the draw comes in as a delegate. The step itself is
/// <see cref="LabStageFrame{TSession, TParameters, TResult, TModel}"/>'s.
/// </summary>
/// <remarks>
/// <para><b>The axes</b> (DEC-218): the chart model is built with <see cref="Lab10Session.HeldAxes"/>
/// during a model drag, otherwise with <see cref="Lab10ChartModel.AxesFor"/> of the shown result's
/// parameters (on Hedging the tab C group computed by the model at the run's <c>Ready</c>); the
/// drag's release asks for a morph when the axes moved (the session's).</para>
/// <para><b>Prefix axes</b> (spec Q-036, rule 6(2)): on Hedging the frame keeps the price and value
/// y it drew last and the <c>Ready</c> it computed them at. Once per frame, after the fill and only
/// when <c>Ready</c> changed, it recomputes them (<see cref="Lab10HedgeChartModel.AxesFor"/>); when
/// they differ from the drawn ones it asks for a draw and a morph
/// (<see cref="Lab10Session.RequestPrefixMorph"/>) - never during a continuous move, and never while
/// a change of the inputs is still to be drawn, whose own transition stands.</para>
/// <para><b>Tab switch</b> (rule 4): the shown result's tab picks the kind, so the frame that first
/// shows the incoming tab packs the target kind and draws it with the cross-fade the change asked
/// for; until then the last view is held (DEC-46).</para>
/// <para><b>Held view</b> (DEC-46): the chart model is built only in a frame that takes the
/// session's <c>Shown</c>, or before the stage is live from the result the session filled
/// synchronously. The frame rewrites the result model in place
/// (<see cref="Lab10ChartModel.Reusable"/>): a Razor component gets a
/// <see cref="Lab10ChartModel.Copy"/>.</para>
/// <para><b>Before any result</b> (DEC-54): the frame draws <see cref="Lab10ChartModel.NotComputed"/>
/// of the current parameters on their own axes - NoData set - without the caption.</para>
/// <para><b>Text alternatives</b> (rule 9, DEC-315): <see cref="Summary"/> is the charts' summary
/// sentence, always led by the measure; <see cref="Announcement"/> keeps the bookkeeping of the
/// readouts' announcements, led only when the measure differs from the previous one's. A disabled
/// Hedging tab announces its text with no lead and leaves that bookkeeping as it was.</para>
/// </remarks>
public sealed class Lab10StageFrame : LabStageFrame<Lab10Session, Lab10Parameters, Lab10Result, Lab10ChartModel>
{
    // The model this frame rewrites each draw, with its pack buffers: one per frame instance,
    // never static (spec Q-009, rule 24).
    private readonly Lab10ChartModel _model;

    // The measure of the previous announcement; null before the first (spec Q-035 copy: the first
    // announcement after load is not led).
    private LabMeasure? _announcedMeasure;

    // Rule 6(2): the Hedging price and value y last drawn, the inputs they were drawn for, and the
    // Ready they were last computed at; null when the last model was not a Hedging result's.
    private PrefixAxes? _drawnPrefixAxes;
    private (Lab10Parameters Parameters, Seed Seed)? _prefixAxesInputs;
    private int _prefixAxesReady = -1;

    // Path 1 at the prefix of the result the model was last built for (the summary's values).
    private (Lab10Result Shown, PathOne Values)? _pathOne;

    /// <summary>
    /// A step for <paramref name="session"/>, through its own <see cref="FillPolicy"/> with LAB10's
    /// caps. When the session is not live yet and holds a result, the model of that result is
    /// built here, so a first frame that holds has a view to keep.
    /// </summary>
    public Lab10StageFrame(Lab10Session session)
        : this(session, Lab10ChartModel.Reusable())
    {
    }

    /// <summary>
    /// A step for <paramref name="session"/> that takes over <paramref name="model"/> - the island's
    /// warm model, already updated for the shown result - so the first frame reads nothing again.
    /// The frame owns it from here on; the caller keeps no reference.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="model"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="model"/> is not reusable.</exception>
    public Lab10StageFrame(Lab10Session session, Lab10ChartModel model)
        : base(session, new FillPolicy(
            Lab10Session.PreviewItemsPerFrame, Lab10Session.HoldItemsPerFrame, Lab10Session.RefillItemsPerFrame))
    {
        ArgumentNullException.ThrowIfNull(model);
        if (!model.IsReusable)
        {
            throw new ArgumentException("The stage frame rewrites its model: it must be reusable.", nameof(model));
        }

        _model = model;
        BuildHeldIfNotLive();
    }

    /// <summary>
    /// The charts' summary sentence (<c>#lab10-summary</c>, A11Y-04) of <paramref name="snapshot"/>
    /// for <paramref name="parameters"/>, always led by its measure (rule 9, DEC-315): on Price
    /// <see cref="Lab10Text.PriceSummary"/> (under Q); on Monte Carlo
    /// <see cref="Lab10Text.MonteCarloSummary"/>, or with no snapshot (DEC-54)
    /// <see cref="Lab10Text.MonteCarloAboveLevelSummary"/>, under the measure; on Hedging
    /// <see cref="Lab10Text.HedgingSummary"/> with path 1's values at the prefix
    /// (<paramref name="pathOne"/>, see <see cref="PathOneOf"/>), or with no snapshot
    /// <see cref="Lab10Text.HedgingAboveLevelSummary"/>, under P - the disabled text when disabled.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    public static string Summary(Lab10Snapshot? snapshot, Lab10Parameters parameters, Lab10Text lab10, PathOne? pathOne = null)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        switch (parameters.Tab)
        {
            case Lab10Tab.Price:
                return lab10.PriceSummary(parameters, snapshot?.Pricing ?? Lab10Pricing.For(parameters));
            case Lab10Tab.Hedging:
                if (snapshot?.Hedge is not { } hedge)
                {
                    return lab10.HedgingAboveLevelSummary(parameters);
                }

                var values = pathOne ?? new PathOne(double.NaN, double.NaN, double.NaN);
                return lab10.HedgingSummary(parameters, hedge, values.Price, values.Portfolio, values.ModelValue);
            default:
                return snapshot?.MonteCarlo is { } monteCarlo
                    ? lab10.MonteCarloSummary(parameters, monteCarlo)
                    : lab10.MonteCarloAboveLevelSummary(parameters);
        }
    }

    /// <summary>
    /// Path 1's price, hedge value at the selected frequency and model value at the prefix of
    /// <paramref name="shown"/>, read from <paramref name="computation"/>, which must be at the
    /// shown inputs with that prefix ready (the session before the stage is live); null on another
    /// tab, when disabled, or when the prefix is not ready.
    /// </summary>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    public static PathOne? PathOneOf(Lab10Result shown, ILab10Computation computation)
    {
        ArgumentNullException.ThrowIfNull(shown);
        ArgumentNullException.ThrowIfNull(computation);
        if (shown.Parameters.Tab != Lab10Tab.Hedging || shown.Snapshot.Hedge is not { IsDisabled: false } hedge
            || hedge.Prefix > computation.Ready)
        {
            return null;
        }

        var k = hedge.Prefix;
        return new PathOne(computation.Price(k), computation.Portfolio(shown.Parameters.Rebalancing, k), computation.ModelValue(k));
    }

    /// <summary>
    /// Path 1's values at the prefix of <paramref name="shown"/> for the summary: those read when the
    /// model of <paramref name="shown"/> was built; else, when the session's run is still at its
    /// inputs, read now; else null.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="shown"/> is null.</exception>
    public PathOne? PathOneFor(Lab10Result shown)
    {
        ArgumentNullException.ThrowIfNull(shown);
        if (_pathOne is { } built && ReferenceEquals(built.Shown, shown))
        {
            return built.Values;
        }

        return shown.Parameters.Equals(Session.Parameters) ? PathOneOf(shown, Session.Computation) : null;
    }

    /// <summary>
    /// The readouts' announcement (A11Y-06) of <paramref name="snapshot"/> for
    /// <paramref name="parameters"/>, and the bookkeeping of its lead (rule 9): it is led by its
    /// measure - Q on Price, the measure on Monte Carlo, P on Hedging - only when that measure
    /// differs from the previous announcement's (a switch from Monte Carlo under P to Price counts);
    /// the first one is not led. A disabled Hedging tab says <see cref="Lab10Text.HedgingDisabled"/>
    /// with no lead and leaves the remembered measure as it was; the announcer says it once (it
    /// never repeats the text it announced last). The caller asks for final values only.
    /// </summary>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    public string Announcement(Lab10Snapshot snapshot, Lab10Parameters parameters, Lab10Text lab10)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        if (parameters.Tab == Lab10Tab.Hedging && snapshot.Hedge is { IsDisabled: true })
        {
            return lab10.HedgingDisabled;
        }

        var measure = Lab10ReadoutRoll.BadgeOf(parameters.Tab, parameters.Measure);
        var lead = _announcedMeasure is { } previous && previous != measure;
        _announcedMeasure = measure;
        if (parameters.Tab == Lab10Tab.Hedging && snapshot.Hedge is { } hedge)
        {
            return lab10.HedgingAnnouncement(parameters, hedge, lead);
        }

        return snapshot.MonteCarlo is { } monteCarlo && parameters.Tab == Lab10Tab.MonteCarlo
            ? lab10.MonteCarloAnnouncement(monteCarlo, parameters.Measure, parameters.Paths, lead)
            : lab10.PriceAnnouncement(snapshot.Pricing, lead);
    }

    /// <inheritdoc/>
    /// <remarks>
    /// The axes are the held drag-start axes during a model drag, else the shown parameters' own
    /// (on Hedging the prefix axes at the run's <c>Ready</c>); a Hedging model's price and value y
    /// are kept as the last drawn (rule 6(2)).
    /// </remarks>
    protected override Lab10ChartModel BuildModel(Lab10Result shown)
    {
        var axes = Session.HeldAxes ?? Lab10ChartModel.AxesFor(shown.Parameters);
        var model = _model.Update(shown.Snapshot, shown.Parameters, Session.Computation, axes);
        if (model.Hedge is { IsDisabled: false } hedge)
        {
            _drawnPrefixAxes = new PrefixAxes(hedge.PriceYMin, hedge.PriceYMax, hedge.ValueYMin, hedge.ValueYMax);
            _prefixAxesInputs = (shown.Parameters, Session.Seed);
            _prefixAxesReady = Session.Ready;
            _pathOne = PathOneOf(shown, Session.Computation) is { } values ? (shown, values) : null;
        }
        else
        {
            _drawnPrefixAxes = null;
            _prefixAxesInputs = null;
            _pathOne = null;
        }

        return model;
    }

    /// <inheritdoc/>
    protected override Lab10ChartModel NotComputedModel(Lab10Parameters parameters, int progress) =>
        Lab10ChartModel.NotComputed(parameters, progress, caption: false);

    /// <summary>
    /// Rule 6(2): when <c>Ready</c> changed since the drawn Hedging axes were computed, recomputes
    /// the price and value y over the new prefix and, when they differ from the drawn ones, asks for
    /// a draw with a morph - not during a continuous move, and not while the session's inputs or the
    /// shown result differ from the ones drawn (a change's own transition replaces the morph).
    /// </summary>
    protected override void OnFilled()
    {
        var ready = Session.Ready;
        if (_drawnPrefixAxes is not { } drawn || ready == _prefixAxesReady)
        {
            return;
        }

        _prefixAxesReady = ready;
        if (Session.IsContinuousMove || Session.HeldAxes is not null
            || Session.Shown is not { Snapshot.Hedge: { IsDisabled: false } hedge } shown
            || _prefixAxesInputs is not { } inputs
            || !inputs.Parameters.Equals(shown.Parameters) || !inputs.Parameters.Equals(Session.Parameters)
            || inputs.Seed != Session.Seed)
        {
            return;
        }

        var axes = Lab10HedgeChartModel.AxesFor(shown.Parameters, hedge.Theory, Session.Computation, Math.Min(ready, hedge.Theory.Steps));
        if (new PrefixAxes(axes.PriceYMin, axes.PriceYMax, axes.ValueYMin, axes.ValueYMax) != drawn)
        {
            RequestDraw();
            Session.RequestPrefixMorph();
        }
    }

    /// <summary>Path 1's price S, hedge value Pi and model value C at a step (the Hedging summary's values).</summary>
    /// <param name="Price">Path 1's price S.</param>
    /// <param name="Portfolio">Path 1's hedge value Pi at the selected frequency.</param>
    /// <param name="ModelValue">Path 1's model value C at sigma_h.</param>
    public readonly record struct PathOne(double Price, double Portfolio, double ModelValue);

    // The Hedging price and value rows' y ranges as drawn.
    private readonly record struct PrefixAxes(double PriceYMin, double PriceYMax, double ValueYMin, double ValueYMax);
}
