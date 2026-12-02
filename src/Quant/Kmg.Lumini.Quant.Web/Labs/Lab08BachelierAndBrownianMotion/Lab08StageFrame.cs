using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// LAB08's per-frame step (spec Q-029, *The per-lab contract*): advance playback to the frame's
/// timestamp, fill one slice of the run through the frame's own <see cref="FillPolicy"/> with
/// LAB08's caps (the session passes M as the items per step, R2), build the chart model of what
/// the session shows in place, pack it and draw it with the transition of the newest change.
/// Plain C#: the draw comes in as a delegate. The step itself is
/// <see cref="LabStageFrame{TSession, TParameters, TResult, TModel}"/>'s.
/// </summary>
/// <remarks>
/// <para><b>The axes</b> (rule 4, DEC-218): the chart model is built with
/// <see cref="Lab08Session.HeldAxes"/> during a model drag (S0, sigma, nu or T), otherwise with
/// <see cref="Lab08ChartModel.AxesFor"/> of the shown result's parameters. The drag's release asks
/// for a morph when the axes moved.</para>
/// <para><b>The model drag</b> (rule 1, DEC-217): over a complete run it fills nothing, and the
/// reusable model keeps the drawn paths' sums B, the moments and the end slot it read for the run
/// of the seed, M and K; a frame repacks the header's model values only, and the stage module
/// transforms the same sums.</para>
/// <para><b>Held view</b> (DEC-46): the chart model is built (<see cref="Lab08ChartModel.Update"/>)
/// only in a frame that takes <see cref="Lab08Session"/>'s <c>Shown</c>, or before the stage is
/// live from the result the session filled synchronously; that is when the run is at the shown
/// inputs, so the sums are read from it then. The frame rewrites the result model in place
/// (<see cref="Lab08ChartModel.Reusable"/>): a Razor component gets a
/// <see cref="Lab08ChartModel.Copy"/>.</para>
/// <para><b>Before any result</b> (DEC-54): the frame draws <see cref="Lab08ChartModel.NotComputed"/>
/// of the current parameters on their own axes - NoData set - without the caption (the live island
/// removes it).</para>
/// </remarks>
public sealed class Lab08StageFrame : LabStageFrame<Lab08Session, Lab08Parameters, Lab08Result, Lab08ChartModel>
{
    // The model this frame rewrites each draw, with its pack buffers and its cached sums: one per
    // frame instance, never static (spec Q-009, rule 24).
    private readonly Lab08ChartModel _model;

    // A card preview's frame builds a compact model: the paths, the band and the mean line only.
    private readonly bool _compact;

    /// <summary>
    /// A step for <paramref name="session"/>, through its own <see cref="FillPolicy"/> with LAB08's
    /// caps. When the session is not live yet and holds a result, the model of that result is
    /// built here, so a first frame that holds has a view to keep. With <paramref name="compact"/>
    /// (a card preview) it builds a compact model.
    /// </summary>
    public Lab08StageFrame(Lab08Session session, bool compact = false)
        : this(session, Lab08ChartModel.Reusable(), compact)
    {
    }

    /// <summary>
    /// A step for <paramref name="session"/> that takes over <paramref name="model"/> - the island's
    /// warm model, already updated for the shown result (spec Q-029, item 20, as Q-024 task 12) - so
    /// the first frame reads no sums it holds. The frame owns it from here on; the caller keeps no
    /// reference. <paramref name="compact"/> builds a compact (card) model.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="model"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="model"/> is not reusable.</exception>
    public Lab08StageFrame(Lab08Session session, Lab08ChartModel model, bool compact = false)
        : base(session, new FillPolicy(
            Lab08Session.PreviewItemsPerFrame, Lab08Session.HoldItemsPerFrame, Lab08Session.RefillItemsPerFrame))
    {
        ArgumentNullException.ThrowIfNull(model);
        if (!model.IsReusable)
        {
            throw new ArgumentException("The stage frame rewrites its model: it must be reusable.", nameof(model));
        }

        _model = model;
        _compact = compact;
        BuildHeldIfNotLive();
    }

    /// <inheritdoc/>
    /// <remarks>
    /// The axes are the held drag-start axes during a model drag, else the shown parameters' own
    /// (rule 4); the model reads the sums again only when the seed, M or K changed or new grid
    /// points appeared (DEC-217).
    /// </remarks>
    protected override Lab08ChartModel BuildModel(Lab08Result shown)
    {
        var axes = Session.HeldAxes ?? Lab08ChartModel.AxesFor(shown.Parameters);
        return _model.Update(shown.Snapshot, shown.Parameters, Session.Computation, axes, Session.Seed, _compact);
    }

    /// <inheritdoc/>
    protected override Lab08ChartModel NotComputedModel(Lab08Parameters parameters, int progress) =>
        Lab08ChartModel.NotComputed(parameters, progress, caption: false, compact: _compact);
}
