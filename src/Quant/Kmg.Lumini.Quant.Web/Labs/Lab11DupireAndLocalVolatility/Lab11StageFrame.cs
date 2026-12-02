using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// LAB11's per-frame step (spec Q-038, *The per-lab contract*, rules 1-3): fill one slice of the
/// run through the frame's own <see cref="FillPolicy"/> with LAB11's caps (one work item per
/// progress unit, R1), build the chart model of what the session shows in place, pack it and draw
/// it with the transition of the newest change. Plain C#: the draw comes in as a delegate. The
/// step itself is <see cref="LabStageFrame{TSession, TParameters, TResult, TModel}"/>'s.
/// </summary>
/// <remarks>
/// <para><b>The scales</b> (DEC-353): the chart model is built with
/// <see cref="Lab11Session.HeldScales"/> during a model drag, otherwise with the shown result's own
/// scales; the drag's release asks for a morph.</para>
/// <para><b>Held surfaces</b> (question 15): a model drag's provisional frames draw every surface
/// whose stage is complete from the snapshot and the rest from the reusable model's held arrays;
/// the model's tag is Updating while the selected heatmap or the slice's implied line is held, so
/// a model drag is tagged from its first frame until the final one.</para>
/// <para><b>Held view</b> (DEC-46): the chart model is built (<see cref="Lab11ChartModel.Update"/>)
/// only in a frame that takes the session's <c>Shown</c>, or before the stage is live from the
/// result the session filled synchronously. The frame rewrites the result model in place
/// (<see cref="Lab11ChartModel.Reusable"/>): a Razor component gets a
/// <see cref="Lab11ChartModel.Copy"/>.</para>
/// <para><b>Before any result</b>: LAB11 always fills at open (rule 3, DEC-54), so the
/// not-computed model of the current parameters is a fallback only.</para>
/// </remarks>
public sealed class Lab11StageFrame : LabStageFrame<Lab11Session, Lab11Parameters, Lab11Result, Lab11ChartModel>
{
    // The model this frame rewrites each draw, with its held surfaces and pack buffers: one per
    // frame instance, never static (spec Q-009, rule 24).
    private readonly Lab11ChartModel _model;

    // A card preview's frame builds a compact model: the selected heatmap's cells only.
    private readonly bool _compact;

    /// <summary>
    /// A step for <paramref name="session"/>, through its own <see cref="FillPolicy"/> with LAB11's
    /// caps. When the session is not live yet and holds a result, the model of that result is
    /// built here, so a first frame that holds has a view to keep. With <paramref name="compact"/>
    /// (a card preview) it builds a compact model.
    /// </summary>
    public Lab11StageFrame(Lab11Session session, bool compact = false)
        : this(session, Lab11ChartModel.Reusable(), compact)
    {
    }

    /// <summary>
    /// A step for <paramref name="session"/> that takes over <paramref name="model"/> - the island's
    /// warm model, already updated for the shown result (as Lab08's) - so the first frame keeps its
    /// held surfaces. The frame owns it from here on; the caller keeps no reference.
    /// <paramref name="compact"/> builds a compact (card) model.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="model"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="model"/> is not reusable.</exception>
    public Lab11StageFrame(Lab11Session session, Lab11ChartModel model, bool compact = false)
        : base(session, new FillPolicy(
            Lab11Session.PreviewItemsPerFrame, Lab11Session.HoldItemsPerFrame, Lab11Session.RefillItemsPerFrame))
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
    /// The summary sentence of <paramref name="snapshot"/> of <paramref name="parameters"/>
    /// (<c>#lab11-summary</c>, A11Y-04): <see cref="Lab11Text.Summary"/> with its invalid count.
    /// </summary>
    public static string Summary(Lab11Snapshot snapshot, Lab11Parameters parameters, Lab11Text lab11)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return lab11.Summary(parameters, snapshot.InvalidCount);
    }

    /// <summary>
    /// The readouts' polite announcement of the final <paramref name="snapshot"/> of
    /// <paramref name="parameters"/> (A11Y-06; <see cref="Lab11Text.Announcement"/>): each value as
    /// assistive technology reads it, in percent where the readouts show percent, an undefined one
    /// as its reason.
    /// </summary>
    public static string Announcement(Lab11Snapshot snapshot, Lab11Parameters parameters, Lab11Text lab11)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        var t = parameters.SliceMaturity;
        return lab11.Announcement(
            snapshot.InvalidCount,
            Spoken(Lab11Readout.LargestError, snapshot, t, lab11),
            t,
            Spoken(Lab11Readout.TrueLocal, snapshot, t, lab11),
            Spoken(Lab11Readout.Implied, snapshot, t, lab11),
            Spoken(Lab11Readout.Recovered, snapshot, t, lab11),
            (long)(Lab11ReadoutRoll.TargetOf(Lab11Readout.Violations, snapshot, t) ?? 0));
    }

    /// <inheritdoc/>
    /// <remarks>
    /// The scales are the held drag-start scales during a model drag, else the shown result's own
    /// (DEC-353).
    /// </remarks>
    protected override Lab11ChartModel BuildModel(Lab11Result shown) =>
        _model.Update(shown.Snapshot, shown.Parameters, Session.HeldScales, _compact);

    /// <inheritdoc/>
    protected override Lab11ChartModel NotComputedModel(Lab11Parameters parameters, int progress) =>
        Lab11ChartModel.NotComputed(parameters, Session.HeldScales, _compact);

    // A readout's value as read aloud with its unit, or its reason when undefined.
    private static string Spoken(Lab11Readout readout, Lab11Snapshot snapshot, double sliceMaturity, Lab11Text lab11)
    {
        if (Lab11ReadoutRoll.TargetOf(readout, snapshot, sliceMaturity) is not { } value)
        {
            return Lab11ReadoutRoll.ReasonOf(readout, snapshot, sliceMaturity, lab11) ?? NumberFormat.Undefined;
        }

        var text = Lab11ReadoutRoll.FormatSpoken(readout, value, lab11);
        return Lab11ReadoutRoll.Unit(readout) is { } unit ? $"{text} {unit}" : text;
    }
}
