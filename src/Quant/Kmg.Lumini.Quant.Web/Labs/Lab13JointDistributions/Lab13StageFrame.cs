using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// LAB13's per-frame step (spec Q-064, *The per-lab contract*): advance playback to the frame's
/// timestamp, fill one slice of the run through the frame's own <see cref="FillPolicy"/> with
/// LAB13's caps (one item per point, R2), build the chart model of what the session shows in
/// place, pack it and draw it with the transition of the newest change. Plain C#: the draw comes
/// in as a delegate. The step itself is
/// <see cref="LabStageFrame{TSession, TParameters, TResult, TModel}"/>'s.
/// </summary>
/// <remarks>
/// <para><b>The axes</b> (Q-063 R4, DEC-218): the chart model is built with
/// <see cref="Lab13Session.HeldAxes"/> during a model drag (rho, sigma_x or sigma_y), otherwise with
/// <see cref="Lab13ChartModel.AxesFor"/> of the shown result's parameters. The drag's release asks
/// for a morph when the axes moved.</para>
/// <para><b>The model drag</b> (rule 1, R2): over a complete run it fills nothing; every frame
/// re-reads the shown pair of the prefix through the O(1) accessors and the snapshot over the held
/// axes.</para>
/// <para><b>Held view</b> (DEC-46): the chart model is built (<see cref="Lab13ChartModel.Update"/>)
/// only in a frame that takes <see cref="Lab13Session"/>'s <c>Shown</c>, or before the stage is
/// live from the result the session filled synchronously; that is when the run is at the shown
/// inputs, so the points are read from it then. The frame rewrites the result model in place
/// (<see cref="Lab13ChartModel.Reusable"/>): a Razor component gets a
/// <see cref="Lab13ChartModel.Copy"/>.</para>
/// <para><b>Before any result</b> (DEC-54): the frame draws <see cref="Lab13ChartModel.NotComputed"/>
/// of the current parameters on their own axes - NoData set - without the caption (the live island
/// removes it).</para>
/// </remarks>
public sealed class Lab13StageFrame : LabStageFrame<Lab13Session, Lab13Parameters, Lab13Result, Lab13ChartModel>
{
    // The model this frame rewrites each draw, with its pack buffers: one per frame instance, never
    // static (spec Q-009, rule 24).
    private readonly Lab13ChartModel _model;

    // A card preview's frame builds a compact model: the scatter, the marginals and the ellipses.
    private readonly bool _compact;

    /// <summary>
    /// A step for <paramref name="session"/>, through its own <see cref="FillPolicy"/> with LAB13's
    /// caps. When the session is not live yet and holds a result, the model of that result is
    /// built here, so a first frame that holds has a view to keep. With <paramref name="compact"/>
    /// (a card preview) it builds a compact model.
    /// </summary>
    public Lab13StageFrame(Lab13Session session, bool compact = false)
        : this(session, Lab13ChartModel.Reusable(), compact)
    {
    }

    /// <summary>
    /// A step for <paramref name="session"/> that takes over <paramref name="model"/> - the island's
    /// warm model, already updated for the shown result (as LAB09's) - so the first frame reads no
    /// point it holds. The frame owns it from here on; the caller keeps no reference.
    /// <paramref name="compact"/> builds a compact (card) model.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="model"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="model"/> is not reusable.</exception>
    public Lab13StageFrame(Lab13Session session, Lab13ChartModel model, bool compact = false)
        : base(session, new FillPolicy(
            Lab13Session.PreviewItemsPerFrame, Lab13Session.HoldItemsPerFrame, Lab13Session.RefillItemsPerFrame))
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
    /// (Q-063 R4).
    /// </remarks>
    protected override Lab13ChartModel BuildModel(Lab13Result shown)
    {
        var axes = Session.HeldAxes ?? Lab13ChartModel.AxesFor(shown.Parameters);
        return _model.Update(shown.Snapshot, shown.Parameters, Session.Computation, axes, _compact);
    }

    /// <inheritdoc/>
    protected override Lab13ChartModel NotComputedModel(Lab13Parameters parameters, int progress) =>
        Lab13ChartModel.NotComputed(parameters, progress, caption: false, compact: _compact);
}
