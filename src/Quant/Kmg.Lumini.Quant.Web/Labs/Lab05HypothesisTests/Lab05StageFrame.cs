using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// LAB05's per-frame step (spec Q-020, *The per-lab contract*): advance playback to the frame's
/// timestamp, fill one slice of the run through the frame's own <see cref="FillPolicy"/> with
/// LAB05's caps (the session passes <c>n + 1</c> as the items per replicate, R2), build the chart
/// model of what the session shows in place, pack it and draw it with the transition of the newest
/// change. Plain C#: the draw comes in as a delegate. The step itself is
/// <see cref="LabStageFrame{TSession, TParameters, TResult, TModel}"/>'s.
/// </summary>
/// <remarks>
/// <para><b>The axes</b> (rule 6, DEC-116, DEC-117): the chart model is built with
/// <see cref="Lab05Session.HeldAxes"/> during a mu, mu0, sigma or n drag, otherwise with
/// <see cref="Lab05ChartModel.AxesFor"/> of the shown result's parameters. The drag's release asks
/// for a morph when the axes moved.</para>
/// <para><b>The held top</b> (spec Q-045, A3b): the histogram's y top is kept in
/// <see cref="Lab05Tops"/> from build to build and re-fitted only when the content leaves its band;
/// a final draw that asked for no transition then morphs. A new frame and a re-open
/// (<see cref="LabSession{TParameters, TSnapshot, TResult, TComputation}.OpenCount"/>) fit it
/// afresh, so the first build agrees with <see cref="Lab05ChartModel.From"/>.</para>
/// <para><b>Held view</b> (DEC-46): the chart model is built (<see cref="Lab05ChartModel.Update"/>)
/// only in a frame that takes <see cref="Lab05Session.Shown"/>,
/// or before the stage is live from the result the session filled synchronously; that is when the
/// run is at the shown inputs, so the latest test and the tiles are read from it then. The frame
/// rewrites the result model in place (<see cref="Lab05ChartModel.Reusable"/>): a Razor component
/// gets a <see cref="Lab05ChartModel.Copy"/>.</para>
/// <para><b>Before any result</b> (DEC-54): the frame draws <see cref="Lab05ChartModel.NotComputed"/>
/// of the current parameters on their own axes - NoData set - without the caption (the live island
/// removes it).</para>
/// </remarks>
public sealed class Lab05StageFrame : LabStageFrame<Lab05Session, Lab05Parameters, Lab05Result, Lab05ChartModel>
{
    // The model this frame rewrites each draw, with its pack buffers: one per frame instance,
    // never static (spec Q-009, rule 24).
    private readonly Lab05ChartModel _model = Lab05ChartModel.Reusable();

    // The held top (A3b), the session's OpenCount it was held under, and whether the last build
    // re-fitted a held top.
    private Lab05Tops _tops = Lab05Tops.None;
    private int _openCount;
    private bool _refitted;

    /// <summary>
    /// A step for <paramref name="session"/>, through its own <see cref="FillPolicy"/> with LAB05's
    /// caps. When the session is not live yet and holds a result, the model of that result is
    /// built here, so a first frame that holds has a view to keep.
    /// </summary>
    public Lab05StageFrame(Lab05Session session)
        : base(session, new FillPolicy(
            Lab05Session.PreviewItemsPerFrame, Lab05Session.HoldItemsPerFrame, Lab05Session.RefillItemsPerFrame))
    {
        _openCount = session.OpenCount;
        BuildHeldIfNotLive();
    }

    /// <inheritdoc/>
    /// <remarks>
    /// The axes are the held drag-start axes during a mu, mu0, sigma or n drag, else the shown
    /// parameters' own (rule 6); the y top is the held one while the content stays in its band
    /// (A3b), fitted afresh after a re-open.
    /// </remarks>
    protected override Lab05ChartModel BuildModel(Lab05Result shown)
    {
        if (Session.OpenCount != _openCount)
        {
            _openCount = Session.OpenCount;
            _tops = Lab05Tops.None;
        }

        var axes = Session.HeldAxes ?? Lab05ChartModel.AxesFor(shown.Parameters);
        var model = _model.Update(shown.Snapshot, shown.Parameters, Session.Computation, axes, _tops);
        _refitted = double.IsFinite(_tops.YMax) && model.Tops != _tops;
        _tops = model.Tops;
        return model;
    }

    /// <inheritdoc/>
    protected override bool Refitted(Lab05ChartModel model) => _refitted;

    /// <inheritdoc/>
    protected override Lab05ChartModel NotComputedModel(Lab05Parameters parameters, int progress) =>
        Lab05ChartModel.NotComputed(parameters, progress, caption: false);
}
