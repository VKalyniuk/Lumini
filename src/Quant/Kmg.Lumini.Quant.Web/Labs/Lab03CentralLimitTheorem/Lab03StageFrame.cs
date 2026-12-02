using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// LAB03's per-frame step (spec Q-014, task 7; on the base since Q-019): advance playback
/// to the frame's timestamp, fill one slice of the run through the frame's own
/// <see cref="FillPolicy"/> with LAB03's caps (the session passes <c>n + 1</c> as the items per
/// replicate, R2), build the chart model of what the session shows in place, pack it and draw it
/// with the transition of the newest change. Plain C#: the draw comes in as a delegate. The step
/// itself is <see cref="LabStageFrame{TSession, TParameters, TResult, TModel}"/>'s.
/// </summary>
/// <remarks>
/// <para><b>Held view</b> (DEC-46): the chart model is built (<see cref="Lab03ChartModel.Update"/>)
/// only in a frame that takes <see cref="Lab03Session.Shown"/> - a <see cref="FillView.Final"/> or
/// <see cref="FillView.Provisional"/> frame - or, before the stage is live, from the result the
/// session filled synchronously. A hold keeps the model and re-packs it only with the Updating tag,
/// on the frame the view turns <see cref="FillView.Updating"/>. A Show change during a hold waits
/// until the hold ends.</para>
/// <list type="bullet">
/// <item><see cref="FillView.Final"/>: takes the newest pending transition and draws when the
/// shown result is new, when a change asked for a transition, when <c>RequestDraw</c> was
/// called, on the first result, or to clear an Updating tag; otherwise it draws nothing.</item>
/// <item><see cref="FillView.Provisional"/>: draws the provisional result, with the preview tag,
/// with <see cref="Transition.None"/>; a transition pending from before the move is dropped.</item>
/// <item><see cref="FillView.Hold"/> and <see cref="FillView.Updating"/>: keep the last view;
/// neither the pending transition nor the draw request is taken.</item>
/// </list>
/// <para><b>Before any result</b> (above <see cref="Lab03.WorkWarningLevel"/>, DEC-54): the frame
/// draws <see cref="Lab03ChartModel.NotComputed"/> of the current parameters - axes, overlay and
/// Source chart, no bars - without the caption (the live island removes it), once (again only
/// when they or the progress change), re-packed with the Updating tag after 1 s; the first
/// complete frame is drawn with no morph (the session drops the pending transition).</para>
/// <para>Under <see cref="StageEnvironment.ReducedMotion"/> every transition is
/// <see cref="Transition.None"/>, and while playing a new result is drawn at most every
/// <see cref="Playback.ReducedMotionIntervalMs"/> - the fill and the progress keep their speed.</para>
/// </remarks>
public sealed class Lab03StageFrame : LabStageFrame<Lab03Session, Lab03Parameters, Lab03Result, Lab03ChartModel>
{
    // The model this frame rewrites each draw, with its pack buffers: one per frame instance,
    // never static (spec Q-009, rule 24).
    private readonly Lab03ChartModel _model = Lab03ChartModel.Reusable();

    // The tops the last build drew, held into the next (spec Q-045, A3b); None in a new frame and
    // after a reopen (the session's OpenCount moved), so those fit their tops afresh.
    private Lab03Tops _tops = Lab03Tops.None;
    private int _openCount;
    private bool _refitted;

    /// <summary>
    /// A step for <paramref name="session"/>, through its own <see cref="FillPolicy"/> with LAB03's
    /// caps. When the session is not live yet and holds a result, the model of that result is
    /// built here, so a first frame that holds has a view to keep.
    /// </summary>
    public Lab03StageFrame(Lab03Session session)
        : base(session, new FillPolicy(
            Lab03Session.PreviewItemsPerFrame, Lab03Session.HoldItemsPerFrame, Lab03Session.RefillItemsPerFrame))
    {
        BuildHeldIfNotLive();
    }

    /// <inheritdoc/>
    /// <remarks>
    /// The histogram's and the Source chart's tops are held from the last build while their
    /// content stays inside the held band (<see cref="ChartTicks.HeldMax"/>), fitted afresh after
    /// a reopen; a re-fit of a held top makes the draw a morph (<see cref="Refitted"/>).
    /// </remarks>
    protected override Lab03ChartModel BuildModel(Lab03Result shown)
    {
        if (Session.OpenCount != _openCount)
        {
            _openCount = Session.OpenCount;
            _tops = Lab03Tops.None;
        }

        var held = _tops;
        var model = _model.Update(shown.Snapshot, shown.Parameters, held);
        var tops = model.Tops;
        _refitted = Moved(held.Y, tops.Y) || Moved(held.SourceY, tops.SourceY);
        _tops = tops;
        return model;
    }

    /// <inheritdoc/>
    protected override bool Refitted(Lab03ChartModel model) => _refitted;

    /// <inheritdoc/>
    protected override Lab03ChartModel NotComputedModel(Lab03Parameters parameters, int progress) =>
        Lab03ChartModel.NotComputed(parameters, progress, caption: false);

    // True when a held top (not None) was re-fitted to another value.
    private static bool Moved(double held, double top) => double.IsFinite(held) && !held.Equals(top);
}
