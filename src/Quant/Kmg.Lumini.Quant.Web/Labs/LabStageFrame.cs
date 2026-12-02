using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>What one <see cref="LabStageFrame{TSession, TParameters, TResult, TModel}.Step"/> did.</summary>
/// <param name="Drew">True when it drew a chart (a new result, the held one re-packed, or the DEC-54 model).</param>
/// <param name="Added">The progress units playback added in this frame.</param>
/// <param name="KeepRunning">
/// True while the stage needs the next frame for itself: playing, or the run is still filling
/// (not complete and not failed; spec Q-009, rule 14).
/// </param>
/// <param name="View">What the frame shows (<see cref="FillPolicy.View"/>); <see cref="FillView.Hold"/> after a failure.</param>
/// <param name="ShownChanged">
/// True when the session's <c>Shown</c> became a new result in this frame, drawn or not (a
/// reduced-motion frame may defer the draw).
/// </param>
public readonly record struct LabStageFrameResult(
    bool Drew, int Added, bool KeepRunning, FillView View = FillView.Final, bool ShownChanged = false);

/// <summary>
/// The per-frame step LAB02-LAB07 share (spec Q-019, Contracts; DEC-110): advance playback to the
/// frame's timestamp, fill one slice of the run through the frame's own <see cref="FillPolicy"/>,
/// build the chart model of what the session shows, pack it and draw it with the transition of
/// the newest change. Plain C#: the draw comes in as a delegate. A lab builds its own model
/// (<see cref="BuildModel"/>, <see cref="NotComputedModel"/>), may re-pack a held one
/// (<see cref="RepackHeld"/>) and may report a model still catching up on its inputs
/// (<see cref="IsBehind"/>; spec Q-024, a Q-019 amendment).
/// </summary>
/// <remarks>
/// <para><b>Held view</b> (DEC-46): the chart model is built only in a frame that takes the
/// session's <c>Shown</c> - a <see cref="FillView.Final"/> or <see cref="FillView.Provisional"/>
/// frame - or, before the stage is live, from the result the session filled synchronously
/// (<see cref="BuildHeldIfNotLive"/>). A hold keeps the model and re-packs it only with the
/// Updating tag, on the frame the view turns <see cref="FillView.Updating"/>, or when
/// <see cref="RepackHeld"/> changed it.</para>
/// <list type="bullet">
/// <item><see cref="FillView.Final"/>: takes the newest pending transition and draws when the
/// shown result is new, when a change asked for a transition, when <see cref="RequestDraw"/> was
/// called, on the first result, to clear an Updating tag, or while the model is behind
/// (<see cref="IsBehind"/>: rebuilt each such frame until it catches up); otherwise it draws
/// nothing. While the model is behind, a change that asked for a transition holds (DEC-46): the
/// frame draws nothing, the last view stays and the transition is kept; the first caught-up frame
/// draws once with it and without the tag. The hold lasts at most
/// <see cref="FillPolicy.UpdatingAfterMs"/>, counted from the first stale frame (the fill's hold
/// clock continued). Past it, and for a change without a transition, the frame draws what the
/// model has with the Updating tag and <see cref="Transition.None"/> until it catches up, and the
/// kept transition is dropped.</item>
/// <item><see cref="FillView.Provisional"/>: draws the provisional result, with the preview tag,
/// with <see cref="Transition.None"/>; a transition pending from before the move, or kept by a
/// catch-up, is dropped.</item>
/// <item><see cref="FillView.Hold"/> and <see cref="FillView.Updating"/>: keep the last view;
/// neither the pending transition nor the draw request is taken.</item>
/// </list>
/// <para><b>Before any result</b> (above the session's work level, DEC-54): the frame draws
/// <see cref="NotComputedModel"/> of the current parameters once (again only when they or the
/// progress change), re-packed with the Updating tag after 1 s; the first complete frame is drawn
/// with no morph (the session drops the pending transition). A new not-computed model drops a
/// transition kept by a catch-up.</para>
/// <para>Under <see cref="StageEnvironment.ReducedMotion"/> every transition is
/// <see cref="Transition.None"/>, and while playing a new result is drawn at most every
/// <see cref="Playback.ReducedMotionIntervalMs"/> - the fill and the progress keep their speed.</para>
/// </remarks>
/// <typeparam name="TSession">The lab's session.</typeparam>
/// <typeparam name="TParameters">The lab's typed parameters.</typeparam>
/// <typeparam name="TResult">A snapshot with the parameters it was computed for.</typeparam>
/// <typeparam name="TModel">The lab's chart model.</typeparam>
public abstract class LabStageFrame<TSession, TParameters, TResult, TModel>
    where TSession : class, ILabFrameSession<TParameters, TResult>
    where TParameters : class
    where TResult : class
    where TModel : class, ILabChartModel
{
    // The frame's own scheduling: it keeps the hold clock (spec Q-009, rules 7 and 10).
    private readonly FillPolicy _policy;

    private bool _drawRequested = true;
    private bool _heldUndrawn;
    private bool _updatingDrawn;
    private bool _catchingUp;

    // True after a provisional draw until the next final one: a release swaps instantly (spec
    // Q-045, A3b; Q-009 rule 12), so that draw does not morph to a re-fitted top.
    private bool _afterProvisional;

    // A transition kept while the model catches up (CR-1): the first caught-up frame draws with it,
    // or the hold limit drops it; the hold clock starts with the fill's hold, if there was one.
    private Transition _heldTransition;
    private double? _catchUpHoldStartMs;
    private TResult? _drawn;
    private (TParameters Parameters, int Progress)? _notComputed;

    /// <summary>
    /// A step for <paramref name="session"/> through <paramref name="policy"/>. It makes no virtual
    /// call: the derived constructor ends with <see cref="BuildHeldIfNotLive"/>.
    /// </summary>
    protected LabStageFrame(TSession session, FillPolicy policy)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(policy);
        Session = session;
        _policy = policy;
    }

    /// <summary>The session this step advances and draws.</summary>
    public TSession Session { get; }

    /// <summary>
    /// The chart drawn last (or about to be held); null before the first. A lab's frame may
    /// rewrite its model in place: a Razor component gets a copy. Before any result it is the
    /// DEC-54 model.
    /// </summary>
    public TModel? Model { get; private set; }

    /// <summary>The timestamp of the last draw; null before the first.</summary>
    public double? LastDrawMs { get; private set; }

    /// <summary>True while a draw was requested (<see cref="RequestDraw"/>, or the first frame) and not yet made by a final or provisional frame.</summary>
    public bool IsDrawRequested => _drawRequested;

    /// <summary>Makes the next <see cref="Step"/> that shows a result draw even when nothing changed.</summary>
    public void RequestDraw() => _drawRequested = true;

    /// <summary>One frame at <paramref name="timestampMs"/>; see the remarks for what it fills and draws.</summary>
    public LabStageFrameResult Step(double timestampMs, StageEnvironment environment, LabStageDraw draw)
    {
        ArgumentNullException.ThrowIfNull(draw);

        var added = Session.Advance(timestampMs);
        var reducedMotion = environment.HasFlag(StageEnvironment.ReducedMotion);

        // A final view clears the fill's hold clock: the catch-up hold continues it.
        var fillHoldStartMs = _policy.HoldStartMs;
        var fill = Session.Refresh(_policy, timestampMs);
        OnFilled();
        var playing = Session.Playback.State == PlaybackState.Playing;

        var drew = !Session.HasResult
            ? DrawNotComputed(fill.View == FillView.Updating, timestampMs, draw)
            : fill.View switch
            {
                FillView.Final => DrawShown(
                    Session.TakePendingTransition(), fillHoldStartMs, timestampMs, reducedMotion, playing, draw),
                FillView.Provisional => DrawProvisional(timestampMs, reducedMotion, playing, draw),
                _ => DrawHeld(fill.View == FillView.Updating, timestampMs, draw),
            };

        var keepRunning = playing || (!fill.IsComplete && !fill.Failed) || (_catchingUp && !fill.Failed);
        return new LabStageFrameResult(drew, added, keepRunning, fill.View, fill.ShownChanged);
    }

    /// <summary>
    /// Ends the derived constructor: when the session is not live yet and holds a result, the
    /// model of that result is built here, so a first frame that holds has a view to keep.
    /// </summary>
    protected void BuildHeldIfNotLive()
    {
        if (!Session.IsLive && Session.Shown is { } shown)
        {
            Build(shown);
            _heldUndrawn = true;
        }
    }

    /// <summary>The chart model of <paramref name="shown"/>.</summary>
    protected abstract TModel BuildModel(TResult shown);

    /// <summary>The DEC-54 model of <paramref name="parameters"/> at <paramref name="progress"/>, with no run and no caption.</summary>
    protected abstract TModel NotComputedModel(TParameters parameters, int progress);

    /// <summary>
    /// Lets a hold change the kept <paramref name="model"/> (LAB02's band); true when it did, so the
    /// hold re-packs and draws it. False by default.
    /// </summary>
    protected virtual bool RepackHeld(TModel model) => false;

    /// <summary>
    /// True while the model built for the shown result has not finished reading its inputs within
    /// the frame's budget. The frame rebuilds it on the next frame until it is false. A change that
    /// asked for a transition holds meanwhile - nothing drawn, the transition kept - for at most
    /// <see cref="FillPolicy.UpdatingAfterMs"/> from the first stale frame (the fill's hold clock
    /// continued); the first caught-up frame draws once with the transition and without the tag.
    /// Past the limit, and for a change without a transition, the frame packs what the model has
    /// with the Updating tag and draws it with <see cref="Transition.None"/>. False by default.
    /// </summary>
    protected virtual bool IsBehind(TModel model) => false;

    /// <summary>
    /// True when the build of <paramref name="model"/> re-fitted a held chart top (spec Q-045,
    /// A3b): a final draw that asked for no transition then morphs to the new top. Not asked of a
    /// provisional draw, nor of the first final draw after one (a release swaps instantly, Q-009
    /// rule 12); reduced motion still draws without one. False by default.
    /// </summary>
    protected virtual bool Refitted(TModel model) => false;

    /// <summary>
    /// Runs once per frame after the frame's fill and before its draw, so a lab can ask for a draw
    /// (<see cref="RequestDraw"/>) and a transition from what the fill changed (LAB10's prefix
    /// axes, spec Q-036 rule 6). Nothing by default.
    /// </summary>
    protected virtual void OnFilled()
    {
    }

    private bool DrawProvisional(double timestampMs, bool reducedMotion, bool playing, LabStageDraw draw)
    {
        // A move draws without a transition (Q-009 rules 9, 12): a transition pending from before
        // the move is dropped.
        Session.TakePendingTransition();
        _heldTransition = Transition.None;
        _catchUpHoldStartMs = null;
        return DrawShown(Transition.None, null, timestampMs, reducedMotion, playing, draw, provisional: true);
    }

    // A frame that takes Shown. A transition asked while the model is behind is held (DEC-46): the
    // frame draws nothing until the model catches up or the hold passes FillPolicy.UpdatingAfterMs,
    // counted from fillHoldStartMs when the fill held before.
    private bool DrawShown(
        Transition transition, double? fillHoldStartMs, double timestampMs, bool reducedMotion, bool playing,
        LabStageDraw draw, bool provisional = false)
    {
        var shown = Session.Shown!;
        var requested = transition != Transition.None ? transition : _heldTransition;
        var forced = _drawRequested || requested != Transition.None || _heldUndrawn || _updatingDrawn
            || _notComputed is not null || Model is null || _catchingUp;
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

        Build(shown);
        _catchingUp = IsBehind(Model!);
        if (_catchingUp && requested != Transition.None)
        {
            _catchUpHoldStartMs ??= fillHoldStartMs ?? timestampMs;
            if (!Playback.IsDue(_catchUpHoldStartMs, timestampMs, FillPolicy.UpdatingAfterMs))
            {
                // Hold: the last view and its readouts stay, the transition is kept.
                _heldTransition = requested;
                return false;
            }

            // Past the hold limit: draw what the model has, with the Updating tag, and no transition.
            requested = Transition.None;
        }

        _heldTransition = Transition.None;
        _catchUpHoldStartMs = null;

        // A re-fitted top morphs (spec Q-045, A3b), except on the release of a move.
        if (requested == Transition.None && !provisional && !_afterProvisional && Refitted(Model!))
        {
            requested = Transition.Morph;
        }

        var (geometry, layout) = Model!.Pack(_catchingUp);
        draw(geometry, layout, reducedMotion ? Transition.None : requested);
        _afterProvisional = provisional;
        _drawRequested = false;
        _heldUndrawn = false;
        _updatingDrawn = false;
        LastDrawMs = timestampMs;
        return true;
    }

    // A hold keeps the last view, the pending transition and the draw request (Q-009 rule 10);
    // it only re-packs the kept model, with the Updating tag once the hold passes 1 s, or when
    // RepackHeld changed it.
    private bool DrawHeld(bool updating, double timestampMs, LabStageDraw draw)
    {
        if (Model is null || _notComputed is not null)
        {
            // No result model to keep (a live session's first frame holding): nothing to re-pack.
            return false;
        }

        var repacked = RepackHeld(Model);
        if (!repacked && !_heldUndrawn && (!updating || _updatingDrawn))
        {
            return false;
        }

        var (geometry, layout) = Model.Pack(updating);
        draw(geometry, layout, Transition.None);
        _heldTransition = Transition.None;
        _catchUpHoldStartMs = null;
        _heldUndrawn = false;
        _updatingDrawn = updating;
        LastDrawMs = timestampMs;
        return true;
    }

    // Before any result (DEC-54): the model of the parameters with no run, drawn once per inputs,
    // re-packed with the Updating tag once the hold passes 1 s.
    private bool DrawNotComputed(bool updating, double timestampMs, LabStageDraw draw)
    {
        var key = (Session.Parameters, Session.Playback.Progress);
        var changed = _notComputed is not { } drawn
            || !drawn.Parameters.Equals(key.Parameters) || drawn.Progress != key.Progress;
        if (!changed && updating == _updatingDrawn)
        {
            return false;
        }

        if (changed)
        {
            Model = NotComputedModel(key.Parameters, key.Progress);
            _catchingUp = false;
            _heldTransition = Transition.None;
            _catchUpHoldStartMs = null;
            _notComputed = key;
            _drawn = null;
        }

        var (geometry, layout) = Model!.Pack(updating);
        draw(geometry, layout, Transition.None);
        _heldUndrawn = false;
        _updatingDrawn = updating;
        LastDrawMs = timestampMs;
        return true;
    }

    private void Build(TResult shown)
    {
        Model = BuildModel(shown);
        _drawn = shown;
        _notComputed = null;
    }
}
