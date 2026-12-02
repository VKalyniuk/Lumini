using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>What one <see cref="Lab01StageFrame.Step"/> did.</summary>
/// <param name="Drew">True when it drew a chart (a new result, or the held one re-tagged Updating).</param>
/// <param name="Added">The observations playback added in this frame.</param>
/// <param name="KeepRunning">
/// True while the stage needs the next frame for itself: playing, or the run is still filling
/// (not complete and not failed; spec Q-009, rule 14).
/// </param>
/// <param name="View">What the frame shows (<see cref="FillPolicy.View"/>); <see cref="FillView.Hold"/> after a failure.</param>
/// <param name="ShownChanged">
/// True when the session's <see cref="Lab01Session.Shown"/> became a new result in this frame,
/// drawn or not (a reduced-motion frame may defer the draw).
/// </param>
public readonly record struct Lab01StageFrameResult(
    bool Drew, int Added, bool KeepRunning, FillView View = FillView.Final, bool ShownChanged = false);

/// <summary>
/// LAB01's per-frame step (spec Q-006, JS module and its bridge; decided by tech-lead), shared
/// by the page and spec Q-007's previews: advance playback to the frame's timestamp, fill one
/// slice of the run through the frame's own <see cref="FillPolicy"/> (spec Q-009), build the chart
/// model of what the session shows, pack it and draw it with the transition of the newest change.
/// Plain C#: the draw comes in as a delegate.
/// </summary>
/// <remarks>
/// <para>Every frame fills (<see cref="Lab01Session.Refresh(FillPolicy, double)"/>), in every
/// motion mode (rule 11); what it draws follows the frame's <see cref="FillView"/>:</para>
/// <list type="bullet">
/// <item><see cref="FillView.Final"/>: takes the newest pending transition and draws when the
/// shown result is new, when a change asked for a transition, when <see cref="RequestDraw"/> was
/// called, on the first frame, or to clear an Updating tag; otherwise it draws nothing, so an idle
/// stage costs no draw. After a continuous move's release no transition is pending, so the final
/// view is an instant swap (rule 12).</item>
/// <item><see cref="FillView.Provisional"/>: draws the provisional result, with the preview tag,
/// with <see cref="Transition.None"/>; a transition pending from before the move is dropped
/// (rule 9).</item>
/// <item><see cref="FillView.Hold"/> and <see cref="FillView.Updating"/>: keep the last view;
/// neither the pending transition nor the draw request is taken (rule 10). When the view turns
/// Updating, the held model is re-packed with the Updating tag and drawn with
/// <see cref="Transition.None"/>, not recomputed.</item>
/// </list>
/// <para>Under <see cref="StageEnvironment.ReducedMotion"/> every transition is
/// <see cref="Transition.None"/>, and while playing a new result is drawn at most every
/// <see cref="Playback.ReducedMotionIntervalMs"/> - the fill and the progress keep their speed;
/// a change, a pause or the completion draws at once (DEC-30).</para>
/// <para><b>Held top</b> (spec Q-045, A3b, DEC-399): the frame keeps the drawn chart's top
/// (<see cref="Lab01Tops"/>) and builds the next model with it, so the top holds while the content
/// stays inside its band and is re-fitted only when it leaves; a final draw that re-fitted it and
/// asked for no transition morphs to the new top - not a provisional one, which draws with the top
/// held before the move and keeps none of its own, nor the first final draw after one, since a
/// release swaps instantly (Q-009 rule 12); reduced motion still draws without. A new frame, a
/// re-open of the session (<see cref="Lab01Session.OpenCount"/>) and a y-axis toggle, which
/// changes what the axis measures, fit the top afresh.</para>
/// <para>A preview's session (spec Q-007) opens filled and is never retargeted, so its every
/// frame is <see cref="FillView.Final"/> (rule 13).</para>
/// </remarks>
public sealed class Lab01StageFrame
{
    // The model this frame rewrites each draw, with its overlay cache and pack buffers: one per
    // frame instance, never static - the previews share the runtime (spec Q-009, rule 24).
    private readonly Lab01ChartModel _model = Lab01ChartModel.Reusable();

    // The frame's own scheduling: it keeps the hold clock (spec Q-009, rules 7 and 10).
    private readonly FillPolicy _policy = new(
        Lab01Session.PreviewItemsPerFrame, Lab01Session.HoldItemsPerFrame, Lab01Session.RefillItemsPerFrame);

    private bool _drawRequested = true;
    private Lab01Result? _drawn;
    private bool _updatingDrawn;

    // The held top (spec Q-045, A3b): the drawn chart's, with the session open count and the y-axis
    // it was fitted for; _heldForBuild is what the last build was given.
    private Lab01Tops _tops = Lab01Tops.None;
    private Lab01Tops _heldForBuild = Lab01Tops.None;
    private int _topsOpenCount;
    private Lab01YAxis _topsYAxis;

    // True after a provisional draw until the next final one, which does not morph (rule 12).
    private bool _afterProvisional;

    /// <summary>A step for <paramref name="session"/>.</summary>
    public Lab01StageFrame(Lab01Session session)
    {
        ArgumentNullException.ThrowIfNull(session);
        Session = session;
    }

    /// <summary>The session this step advances and draws.</summary>
    public Lab01Session Session { get; }

    /// <summary>
    /// The chart drawn last; null before the first draw. The frame rewrites it in place at each
    /// draw (<see cref="Lab01ChartModel.Reusable"/>): a Razor component gets a
    /// <see cref="Lab01ChartModel.Copy"/>.
    /// </summary>
    public Lab01ChartModel? Model { get; private set; }

    /// <summary>The timestamp of the last draw; null before the first.</summary>
    public double? LastDrawMs { get; private set; }

    /// <summary>True while a draw was requested (<see cref="RequestDraw"/>, or the first frame) and not yet made by a final or provisional frame.</summary>
    public bool IsDrawRequested => _drawRequested;

    /// <summary>Makes the next <see cref="Step"/> that shows a result draw even when nothing changed.</summary>
    public void RequestDraw() => _drawRequested = true;

    /// <summary>One frame at <paramref name="timestampMs"/>; see the remarks for what it fills and draws.</summary>
    public Lab01StageFrameResult Step(double timestampMs, StageEnvironment environment, LabStageDraw draw)
    {
        ArgumentNullException.ThrowIfNull(draw);

        var added = Session.Advance(timestampMs);
        var reducedMotion = environment.HasFlag(StageEnvironment.ReducedMotion);
        var fill = Session.Refresh(_policy, timestampMs);
        var playing = Session.Playback.State == PlaybackState.Playing;

        var drew = fill.View switch
        {
            FillView.Final => DrawShown(Session.TakePendingTransition(), timestampMs, reducedMotion, playing, draw),
            FillView.Provisional => DrawProvisional(timestampMs, reducedMotion, playing, draw),
            _ => DrawHeld(fill.View == FillView.Updating, timestampMs, draw),
        };

        var keepRunning = playing || (!fill.IsComplete && !fill.Failed);
        return new Lab01StageFrameResult(drew, added, keepRunning, fill.View, fill.ShownChanged);
    }

    private bool DrawProvisional(double timestampMs, bool reducedMotion, bool playing, LabStageDraw draw)
    {
        // A move draws without a transition, and its release swaps instantly (rules 9, 12): a
        // transition pending from before the move is dropped.
        Session.TakePendingTransition();
        return DrawShown(Transition.None, timestampMs, reducedMotion, playing, draw, provisional: true);
    }

    // True when the build of model re-fitted a held chart top (spec Q-045, A3b), as
    // LabStageFrame.Refitted: it was given a top and drew another.
    private bool Refitted(Lab01ChartModel model) =>
        double.IsFinite(_heldForBuild.YMax) && !model.YMax.Equals(_heldForBuild.YMax);

    // The model of shown, built with the held top unless the session re-opened or the y-axis
    // changed since it was fitted; the frame then holds the new model's top, unless provisional:
    // a move's preview keeps the top held before it. Its release swaps instantly (rule 12), even
    // when the final content left that top's band and re-fits it (DrawShown).
    private Lab01ChartModel Build(Lab01Result shown, bool provisional = false)
    {
        var fresh = Session.OpenCount != _topsOpenCount || shown.Parameters.YAxis != _topsYAxis;
        _heldForBuild = fresh ? Lab01Tops.None : _tops;
        var model = _model.Update(shown.Snapshot, shown.Parameters, _heldForBuild);
        if (provisional)
        {
            return model;
        }

        _tops = model.Tops;
        _topsOpenCount = Session.OpenCount;
        _topsYAxis = shown.Parameters.YAxis;
        return model;
    }

    private bool DrawShown(
        Transition transition, double timestampMs, bool reducedMotion, bool playing, LabStageDraw draw,
        bool provisional = false)
    {
        var shown = Session.Shown;
        var forced = _drawRequested || transition != Transition.None || Model is null || _updatingDrawn;
        if (!forced)
        {
            if (ReferenceEquals(shown, _drawn))
            {
                return false;
            }

            if (reducedMotion && playing
                && !Playback.IsDue(LastDrawMs, timestampMs, Playback.ReducedMotionIntervalMs))
            {
                return false;
            }
        }

        Model = Build(shown, provisional);

        // A re-fitted top morphs (spec Q-045, A3b), except on the release of a move.
        if (transition == Transition.None && !provisional && !_afterProvisional && Refitted(Model))
        {
            transition = Transition.Morph;
        }

        var (geometry, layout) = Model.Pack();
        draw(geometry, layout, reducedMotion ? Transition.None : transition);
        _afterProvisional = provisional;
        _drawn = shown;
        _drawRequested = false;
        _updatingDrawn = false;
        LastDrawMs = timestampMs;
        return true;
    }

    // A hold keeps the last view, the pending transition and the draw request (rule 10).
    private bool DrawHeld(bool updating, double timestampMs, LabStageDraw draw)
    {
        if (Model is null)
        {
            // Nothing drawn yet: the held view is the session's shown result.
            var shown = Session.Shown;
            Model = Build(shown);
            _drawn = shown;
        }
        else if (!updating || _updatingDrawn)
        {
            return false;
        }

        var (geometry, layout) = Model.Pack(updating);
        draw(geometry, layout, Transition.None);
        _updatingDrawn = updating;
        LastDrawMs = timestampMs;
        return true;
    }
}
