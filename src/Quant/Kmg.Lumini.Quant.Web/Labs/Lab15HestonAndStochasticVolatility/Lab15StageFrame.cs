using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// LAB15's per-frame step (spec Q-069, *The per-lab contract*, rules 1-3; spec Q-070, *The per-lab
/// contract, extended* and rules 1-2), as <see cref="Lab12StageFrame"/> and, on Paths, as
/// <see cref="Lab10StageFrame"/>: advance playback on Paths, fill one slice of the run through the
/// frame's own <see cref="FillPolicy"/> with LAB15's caps in path-steps - the preview cap the
/// session's <see cref="Lab15Session.PreviewItemCap"/> (question 25), a Smile item weighted by
/// <see cref="Lab15Session.SmileItemWeight"/> and a path by its step count (the session's items per
/// unit) -, build the chart model of the tab the shown result is for (kind 17 on Smile, kind 18 on
/// Paths) in place, pack it and draw it with the transition of the newest change. Plain C#: the draw
/// comes in as a delegate. The step itself is
/// <see cref="LabStageFrame{TSession, TParameters, TResult, TModel}"/>'s.
/// </summary>
/// <remarks>
/// <para><b>Paths</b> (spec Q-070, rule 2): the spot and log axes come from the parameters alone,
/// so playback never moves them; the variance and density axes follow the data. Every continuous
/// drag on Paths, a K* drag included, draws on the session's held axes; a re-simulation holds the
/// last view (DEC-46) and draws once, on its last frame, with its morph.</para>
/// <para><b>The axes</b> (rule 3): the chart model is built with <see cref="Lab15Session.HeldAxes"/>
/// during a model drag, otherwise with <see cref="Lab15ChartModel.AxesFor"/> of the shown snapshot
/// and the drawn surface. The drag's release always asks for a morph (DS-12).</para>
/// <para><b>Held panels</b> (rule 1): during a continuous move the model marks each panel it draws
/// from the last complete one (<c>markHeld</c>, as <see cref="Lab10StageFrame"/>), so the canvas
/// dims and tags it. A discrete change leaves panels behind unmarked (DEC-46): the model is behind
/// while it draws a held surface it does not mark (<see cref="IsBehind"/>, as
/// <see cref="Lab07StageFrame"/>). A hold after the release keeps the last view; its marks are
/// dropped from the kept model (<see cref="RepackHeld"/>), so the Updating re-pack past 1 s shows
/// DEC-46's tag and no panel tag.</para>
/// <para><b>Held view</b> (DEC-46): the chart model is built (<see cref="Lab15ChartModel.Update"/>)
/// only in a frame that takes the session's <c>Shown</c>, or before the stage is live from the
/// result the session filled synchronously. The frame rewrites the result model in place
/// (<see cref="Lab15ChartModel.Reusable"/>): a Razor component gets a
/// <see cref="Lab15ChartModel.Copy"/>.</para>
/// <para><b>Before any result</b>: never above the work level on Smile (rule 2); on Paths above
/// the level (DEC-54), or a session that failed before its first result, the frame draws
/// <see cref="Lab15ChartModel.NotComputed"/> of the current parameters at the progress.</para>
/// </remarks>
public sealed class Lab15StageFrame : LabStageFrame<Lab15Session, Lab15Parameters, Lab15Result, Lab15ChartModel>
{
    // The model this frame rewrites each draw, with its pack buffers: one per frame instance, never
    // static (spec Q-009, rule 24).
    private readonly Lab15ChartModel _model;

    // A card preview's frame builds a compact model: the three smiles only.
    private readonly bool _compact;

    // The result the model was built from last: a hold re-writes the model from it, unmarked.
    private Lab15Result? _built;

    /// <summary>
    /// A step for <paramref name="session"/>, through its own <see cref="FillPolicy"/> with LAB15's
    /// caps. When the session is not live yet and holds a result, the model of that result is
    /// built here, so a first frame that holds has a view to keep. With <paramref name="compact"/>
    /// (a card preview) it builds a compact model.
    /// </summary>
    public Lab15StageFrame(Lab15Session session, bool compact = false)
        : this(session, Lab15ChartModel.Reusable(), compact)
    {
    }

    /// <summary>
    /// A step for <paramref name="session"/> that takes over <paramref name="model"/> - the island's
    /// warm model, already updated for the shown result (as Lab12's) - so the first frame builds
    /// nothing again. The frame owns it from here on; the caller keeps no reference.
    /// <paramref name="compact"/> builds a compact (card) model.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="model"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="model"/> is not reusable.</exception>
    public Lab15StageFrame(Lab15Session session, Lab15ChartModel model, bool compact = false)
        : base(session, PolicyFor(session))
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

    /// <summary>
    /// The readouts' polite announcement of the final <paramref name="snapshot"/> of
    /// <paramref name="parameters"/> (A11Y-06). On Paths <see cref="Lab15Text.PathsAnnouncement"/>
    /// (spec Q-070, the copy's *Announcement*: no tab prefix and no lead). On Smile
    /// <see cref="Lab15Text.Announcement"/>: the at-the-money volatility and the skew as assistive
    /// technology reads them with their units, an undefined one as its reason, the Feller line and
    /// the surface cells without an implied volatility; with no value defined at all,
    /// <see cref="Lab15Text.NoData"/>.
    /// </summary>
    public static string Announcement(Lab15Snapshot snapshot, Lab15Parameters parameters, Lab15Text lab15)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(lab15);
        if (parameters.Tab == Lab15Tab.Paths && snapshot.Paths is not null)
        {
            return lab15.PathsAnnouncement(snapshot, parameters);
        }

        var atm = Spoken(Lab15Readout.AtmVolatility, snapshot, lab15);
        var skew = Spoken(Lab15Readout.Skew, snapshot, lab15);
        if (atm is null && skew is null && snapshot.Smile?.VolatilityRange is null && snapshot.Surface?.VolatilityRange is null)
        {
            return lab15.NoData;
        }

        return lab15.Announcement(parameters.Maturity, atm, skew, snapshot.Theory.FellerHolds, snapshot.Surface?.UndefinedCount ?? 0);
    }

    /// <summary>
    /// The drawn paths whose variance reached 0 in the model built for <paramref name="shown"/>, for
    /// the Paths summary (read from the run when the model was built); null when the model drawn
    /// last was not built for it, or is not a Paths model.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="shown"/> is null.</exception>
    public long? DrawnZeroCountFor(Lab15Result shown)
    {
        ArgumentNullException.ThrowIfNull(shown);
        return ReferenceEquals(_built, shown) && ReferenceEquals(Model, _model) && _model.Paths is { } paths
            ? paths.ZeroPathCount
            : null;
    }

    /// <inheritdoc/>
    /// <remarks>
    /// The axes are the held drag-start axes during a continuous drag (on Smile a model drag, rule
    /// 3; on Paths any, spec Q-070 rule 2), else the shown result's own: on Smile the snapshot's and
    /// the drawn surface's, on Paths <see cref="Lab15PathsChartModel.AxesFor"/>, the spot and log
    /// axes from the parameters and the variance and density axes from the data, which may rescale
    /// during playback and a fill. A continuous move marks the held Smile panels (rule 1). On Paths
    /// the drawn paths are read from the session's computation, which a frame that takes
    /// <c>Shown</c> holds at the shown inputs.
    /// </remarks>
    protected override Lab15ChartModel BuildModel(Lab15Result shown)
    {
        _built = shown;
        return _model.Update(
            shown.Snapshot, shown.Parameters, Session.HeldAxes, _compact, markHeld: Session.IsContinuousMove, Session.Computation);
    }

    /// <inheritdoc/>
    /// <remarks>On Paths the DEC-54 model at <paramref name="progress"/> paths: the axes, the theta line, the density and the strike, no path.</remarks>
    protected override Lab15ChartModel NotComputedModel(Lab15Parameters parameters, int progress) =>
        Lab15ChartModel.NotComputed(parameters, Session.HeldAxes, _compact, parameters.Tab == Lab15Tab.Paths ? progress : null);

    /// <inheritdoc/>
    /// <remarks>A surface drawn from the last complete one and not marked: a discrete change left it behind (DEC-46).</remarks>
    protected override bool IsBehind(Lab15ChartModel model) => model.HoldsSurface && !model.MarksHeldSurface;

    /// <inheritdoc/>
    /// <remarks>
    /// Once the move has ended, a kept model that still marks a held panel is re-written from its
    /// result on its own axes without the marks; the hold still draws nothing, so the view stays
    /// until the data is complete, and the Updating re-pack past 1 s carries DEC-46's tag instead of
    /// the panel tags. Returns false: nothing to draw now.
    /// </remarks>
    protected override bool RepackHeld(Lab15ChartModel model)
    {
        if (!Session.IsContinuousMove && (model.MarksHeldSmile || model.MarksHeldSurface)
            && ReferenceEquals(model, _model) && _built is { } built)
        {
            model.Update(built.Snapshot, built.Parameters, model.Axes, _compact, markHeld: false);
        }

        return false;
    }

    // The frame's policy: the preview cap the session decides a Paths model drag by
    // (Lab15Session.PreviewItemCap, question 25), LAB15's hold and refill caps.
    private static FillPolicy PolicyFor(Lab15Session session)
    {
        ArgumentNullException.ThrowIfNull(session);
        return new FillPolicy(session.PreviewItemCap, Lab15Session.HoldItemsPerFrame, Lab15Session.RefillItemsPerFrame);
    }

    // A readout's value as read aloud with its unit, or null when undefined (the text reads its reason).
    private static string? Spoken(Lab15Readout readout, Lab15Snapshot snapshot, Lab15Text lab15) =>
        Lab15ReadoutRoll.TargetOf(readout, snapshot) is { } value
            ? Lab15ReadoutRoll.FormatSpoken(readout, value, lab15)
                + (Lab15ReadoutRoll.Unit(readout, lab15) is { } unit ? " " + unit : string.Empty)
            : null;
}
