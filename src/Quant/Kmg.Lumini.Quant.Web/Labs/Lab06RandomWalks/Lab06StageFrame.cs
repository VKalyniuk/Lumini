using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// LAB06's per-frame step (spec Q-022, *The per-lab contract*): advance playback to the frame's
/// timestamp, fill one slice of the run through the frame's own <see cref="FillPolicy"/> with
/// LAB06's caps (the session passes M as the items per step, R2), build the chart model of what
/// the session shows in place, pack it and draw it with the transition of the newest change.
/// Plain C#: the draw comes in as a delegate. The step itself is
/// <see cref="LabStageFrame{TSession, TParameters, TResult, TModel}"/>'s.
/// </summary>
/// <remarks>
/// <para><b>The axes</b> (rule 6, DEC-141, DEC-142): the chart model is built with
/// <see cref="Lab06Session.HeldAxes"/> during a p drag, otherwise with
/// <see cref="Lab06ChartModel.AxesFor"/> of the shown result's parameters. The drag's release asks
/// for a morph when the axes moved.</para>
/// <para><b>The p drag</b> (rule 1): each input replays every walk, so a provisional frame draws the
/// first <c>Ready</c> steps of every path with the preview tag and no transition.</para>
/// <para><b>Held view</b> (DEC-46): the chart model is built (<see cref="Lab06ChartModel.Update"/>)
/// only in a frame that takes <see cref="Lab06Session"/>'s <c>Shown</c>, or before the stage is
/// live from the result the session filled synchronously; that is when the run is at the shown
/// inputs, so the drawn paths are read from it then. The frame rewrites the result model in place
/// (<see cref="Lab06ChartModel.Reusable"/>): a Razor component gets a
/// <see cref="Lab06ChartModel.Copy"/>.</para>
/// <para><b>Before any result</b> (DEC-54): the frame draws <see cref="Lab06ChartModel.NotComputed"/>
/// of the current parameters on their own axes - NoData set - without the caption (the live island
/// removes it).</para>
/// <para><b>Held tops</b> (spec Q-045, A3b, DEC-399): the position and time charts' y maxima are
/// kept between builds (<see cref="Lab06Tops"/>) and re-fitted only when their content leaves the
/// band <see cref="ChartTicks.HeldMax"/> allows; a re-fit asks for a morph. A new frame and a
/// re-open (<see cref="LabSession{TParameters, TSnapshot, TResult, TComputation}.OpenCount"/>) start
/// from <see cref="Lab06Tops.None"/>, so the first build fits as the prerender does.</para>
/// </remarks>
public sealed class Lab06StageFrame : LabStageFrame<Lab06Session, Lab06Parameters, Lab06Result, Lab06ChartModel>
{
    // The model this frame rewrites each draw, with its pack buffers: one per frame instance,
    // never static (spec Q-009, rule 24).
    private readonly Lab06ChartModel _model = Lab06ChartModel.Reusable();

    // The tops the last build drew, the session's open count they belong to, and whether that
    // build re-fitted a held one.
    private Lab06Tops _tops = Lab06Tops.None;
    private int _openCount;
    private bool _refitted;

    /// <summary>
    /// A step for <paramref name="session"/>, through its own <see cref="FillPolicy"/> with LAB06's
    /// caps. When the session is not live yet and holds a result, the model of that result is
    /// built here, so a first frame that holds has a view to keep.
    /// </summary>
    public Lab06StageFrame(Lab06Session session)
        : base(session, new FillPolicy(
            Lab06Session.PreviewItemsPerFrame, Lab06Session.HoldItemsPerFrame, Lab06Session.RefillItemsPerFrame))
    {
        BuildHeldIfNotLive();
    }

    /// <inheritdoc/>
    /// <remarks>
    /// The axes are the held drag-start axes during a p drag, else the shown parameters' own
    /// (rule 6); the seed rebuilds the drawn paths when it changes. The small plots' tops are held
    /// from the last build of this open (A3b).
    /// </remarks>
    protected override Lab06ChartModel BuildModel(Lab06Result shown)
    {
        if (Session.OpenCount != _openCount)
        {
            _openCount = Session.OpenCount;
            _tops = Lab06Tops.None;
        }

        var axes = Session.HeldAxes ?? Lab06ChartModel.AxesFor(shown.Parameters);
        var model = _model.Update(shown.Snapshot, shown.Parameters, Session.Computation, axes, Session.Seed, _tops);
        var tops = model.Tops;
        _refitted = Moved(_tops.PositionsYMax, tops.PositionsYMax) || Moved(_tops.TimeYMax, tops.TimeYMax);
        _tops = tops;
        return model;
    }

    /// <inheritdoc/>
    protected override bool Refitted(Lab06ChartModel model) => _refitted;

    /// <inheritdoc/>
    protected override Lab06ChartModel NotComputedModel(Lab06Parameters parameters, int progress) =>
        Lab06ChartModel.NotComputed(parameters, progress, caption: false);

    // A held top that a build replaced: none held is no re-fit.
    private static bool Moved(double held, double top) => double.IsFinite(held) && held != top;
}
