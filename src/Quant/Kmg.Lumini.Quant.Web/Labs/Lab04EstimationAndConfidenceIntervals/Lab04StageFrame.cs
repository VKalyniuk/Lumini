using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// LAB04's per-frame step (spec Q-017, *Plain C# types*; on the base since Q-019): advance
/// playback to the frame's timestamp, fill one slice of the run through the frame's own
/// <see cref="FillPolicy"/> with LAB04's caps (the session passes <c>n + 1</c> as the items per
/// replicate, R2), build the chart model of what the session shows in place, pack it and draw it
/// with the transition of the newest change. Plain C#: the draw comes in as a delegate. The step
/// itself is <see cref="LabStageFrame{TSession, TParameters, TResult, TModel}"/>'s.
/// </summary>
/// <remarks>
/// <para><b>The stack's axis</b> (rule 6, DEC-87): the chart model is built with
/// <see cref="Lab04Session.HeldStackRange"/> during a mu or sigma drag, otherwise with
/// <see cref="Lab04ChartModel.StackRange"/> of the shown result's parameters - the range comes
/// from what is shown (rule 16). The drag's release asks for a morph to the new range.</para>
/// <para><b>Held view</b> (DEC-46): the chart model is built (<see cref="Lab04ChartModel.Update"/>)
/// only in a frame that takes <see cref="Lab04Session.Shown"/>, or before the stage is live from
/// the result the session filled synchronously; that is when the run is at the shown inputs, so
/// the model's running series are read from it then. The frame rewrites the result model in
/// place (<see cref="Lab04ChartModel.Reusable"/>): a Razor component gets a
/// <see cref="Lab04ChartModel.Copy"/>.</para>
/// <para><b>Before any result</b> (DEC-54): the frame draws <see cref="Lab04ChartModel.NotComputed"/>
/// of the current parameters - axes, theory lines and band, no intervals or series - without the
/// caption (the live island removes it).</para>
/// </remarks>
public sealed class Lab04StageFrame : LabStageFrame<Lab04Session, Lab04Parameters, Lab04Result, Lab04ChartModel>
{
    // The model this frame rewrites each draw, with its pack buffers: one per frame instance,
    // never static (spec Q-009, rule 24).
    private readonly Lab04ChartModel _model = Lab04ChartModel.Reusable();

    /// <summary>
    /// A step for <paramref name="session"/>, through its own <see cref="FillPolicy"/> with LAB04's
    /// caps. When the session is not live yet and holds a result, the model of that result is
    /// built here, so a first frame that holds has a view to keep.
    /// </summary>
    public Lab04StageFrame(Lab04Session session)
        : base(session, new FillPolicy(
            Lab04Session.PreviewItemsPerFrame, Lab04Session.HoldItemsPerFrame, Lab04Session.RefillItemsPerFrame))
    {
        BuildHeldIfNotLive();
    }

    /// <inheritdoc/>
    /// <remarks>
    /// The stack's axis is the held drag-start range during a mu or sigma drag, else the shown
    /// parameters' own (DEC-87, rule 16).
    /// </remarks>
    protected override Lab04ChartModel BuildModel(Lab04Result shown)
    {
        var stackRange = Session.HeldStackRange ?? Lab04ChartModel.StackRange(shown.Parameters);
        return _model.Update(shown.Snapshot, shown.Parameters, Session.Computation, stackRange);
    }

    /// <inheritdoc/>
    protected override Lab04ChartModel NotComputedModel(Lab04Parameters parameters, int progress) =>
        Lab04ChartModel.NotComputed(parameters, progress, caption: false);
}
