using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// LAB02's per-frame step (spec Q-011, task 11; on the base since Q-019), Q-009's pattern as
/// <see cref="Lab01StageFrame"/>: advance playback to the frame's timestamp, fill one slice of the
/// run through the frame's own <see cref="FillPolicy"/> with LAB02's caps (the session passes the
/// current M as the items per progress unit), build the chart model of what the session shows,
/// pack it and draw it with the transition of the newest change. Plain C#: the draw comes in as a
/// delegate. The step itself is <see cref="LabStageFrame{TSession, TParameters, TResult, TModel}"/>'s.
/// </summary>
/// <remarks>
/// <para><b>Held view</b> (DEC-46): the chart model is built (<see cref="Lab02ChartModel.Update"/>)
/// only in a frame that takes <see cref="Lab02Session"/>'s <c>Shown</c> - a
/// <see cref="FillView.Final"/> or <see cref="FillView.Provisional"/> frame, while the run is at
/// those inputs - or, before the stage is live, from the result the session filled synchronously.
/// A hold never reads the run: it keeps the model, which owns its points, and re-packs it - with
/// the Updating tag on the frame the view turns <see cref="FillView.Updating"/>, and at once with
/// the new band when <c>band</c> changes (<see cref="Lab02ChartModel.WithBand"/>, through
/// <see cref="RepackHeld"/>). An <c>x</c> change during a hold changes the grid, so it waits until
/// the hold ends. The frame rewrites the result model in place
/// (<see cref="Lab02ChartModel.Reusable"/>): a Razor component gets a
/// <see cref="Lab02ChartModel.Copy"/>.</para>
/// <para><b>Before any result</b> (above <see cref="Lab02.WorkWarningLevel"/>, DEC-54): the frame
/// draws <see cref="Lab02ChartModel.NotComputed"/> of the current parameters, without the caption
/// (the live island removes it).</para>
/// </remarks>
public sealed class Lab02StageFrame : LabStageFrame<Lab02Session, Lab02Parameters, Lab02Result, Lab02ChartModel>
{
    // The model this frame rewrites each draw, with its pack buffers: one per frame instance,
    // never static (spec Q-009, rule 24).
    private readonly Lab02ChartModel _model = Lab02ChartModel.Reusable();

    // The band of the model built last, so a hold can apply a band change at once.
    private bool _band;

    /// <summary>
    /// A step for <paramref name="session"/>, through its own <see cref="FillPolicy"/> with LAB02's
    /// caps. When the session is not live yet and holds a result, the model of that result is
    /// built here, while the run is still at its inputs, so a first frame that holds has a view to keep.
    /// </summary>
    public Lab02StageFrame(Lab02Session session)
        : base(session, new FillPolicy(
            Lab02Session.PreviewItemsPerFrame, Lab02Session.HoldItemsPerFrame, Lab02Session.RefillItemsPerFrame))
    {
        BuildHeldIfNotLive();
    }

    /// <inheritdoc/>
    protected override Lab02ChartModel BuildModel(Lab02Result shown)
    {
        var model = _model.Update(shown.Snapshot, shown.Parameters, Session.Seed, Session.Computation);
        _band = shown.Parameters.ShowBand;
        return model;
    }

    /// <inheritdoc/>
    protected override Lab02ChartModel NotComputedModel(Lab02Parameters parameters, int progress) =>
        Lab02ChartModel.NotComputed(parameters, progress, caption: false);

    /// <summary>A hold applies a band change at once (<see cref="Lab02ChartModel.WithBand"/>); true when it did.</summary>
    protected override bool RepackHeld(Lab02ChartModel model)
    {
        var band = Session.Parameters.ShowBand;
        if (band == _band)
        {
            return false;
        }

        model.WithBand(band);
        _band = band;
        return true;
    }
}
