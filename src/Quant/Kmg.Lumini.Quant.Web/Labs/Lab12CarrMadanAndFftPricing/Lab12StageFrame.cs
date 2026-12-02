using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// LAB12's per-frame step (spec Q-040, *The per-lab contract*, rules 1-3): fill one slice of the
/// run through the frame's own <see cref="FillPolicy"/> with LAB12's caps (one work item per path,
/// R2), build the chart model of what the session shows in place, pack it and draw it with the
/// transition of the newest change. Plain C#: the draw comes in as a delegate. The step itself is
/// <see cref="LabStageFrame{TSession, TParameters, TResult, TModel}"/>'s.
/// </summary>
/// <remarks>
/// <para><b>The axes</b> (rule 3, DEC-218): the chart model is built with
/// <see cref="Lab12Session.HeldAxes"/> during a model drag (S0, r, sigma or T), otherwise with
/// <see cref="Lab12ChartModel.AxesFor"/> of the shown result's parameters. The drag's release asks
/// for a morph when the axes moved. The strikes always come from the current window; the plot is
/// drawn in the held axes and clipped.</para>
/// <para><b>The model drag</b> (rule 1): the Monte Carlo re-folds from the stored normals, at most
/// the preview cap per frame; above it the Monte Carlo marks are provisional (flag bit 1, the stage
/// tag) while the strip, the curve, the errors and the integrand are exact every frame.</para>
/// <para><b>Held view</b> (DEC-46): the chart model is built (<see cref="Lab12ChartModel.Update"/>)
/// only in a frame that takes the session's <c>Shown</c>, or before the stage is live from the
/// result the session filled synchronously. The frame rewrites the result model in place
/// (<see cref="Lab12ChartModel.Reusable"/>): a Razor component gets a
/// <see cref="Lab12ChartModel.Copy"/>.</para>
/// <para><b>Before any result</b> (rule 2, DEC-54): above the work level the frame draws
/// <see cref="Lab12ChartModel.NotComputed"/> of the current parameters - the strip, the curve,
/// the errors and the integrand, no Monte Carlo marks, NoData set - on the held axes during a model
/// drag, else on their own.</para>
/// </remarks>
public sealed class Lab12StageFrame : LabStageFrame<Lab12Session, Lab12Parameters, Lab12Result, Lab12ChartModel>
{
    // The model this frame rewrites each draw, with its pack buffers: one per frame instance, never
    // static (spec Q-009, rule 24).
    private readonly Lab12ChartModel _model;

    // A card preview's frame builds a compact model: the analytic curve and the nodes only.
    private readonly bool _compact;

    /// <summary>
    /// A step for <paramref name="session"/>, through its own <see cref="FillPolicy"/> with LAB12's
    /// caps. When the session is not live yet and holds a result, the model of that result is
    /// built here, so a first frame that holds has a view to keep. With <paramref name="compact"/>
    /// (a card preview) it builds a compact model.
    /// </summary>
    public Lab12StageFrame(Lab12Session session, bool compact = false)
        : this(session, Lab12ChartModel.Reusable(), compact)
    {
    }

    /// <summary>
    /// A step for <paramref name="session"/> that takes over <paramref name="model"/> - the island's
    /// warm model, already updated for the shown result (as Lab08's) - so the first frame builds
    /// nothing again. The frame owns it from here on; the caller keeps no reference.
    /// <paramref name="compact"/> builds a compact (card) model.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="model"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="model"/> is not reusable.</exception>
    public Lab12StageFrame(Lab12Session session, Lab12ChartModel model, bool compact = false)
        : base(session, new FillPolicy(
            Lab12Session.PreviewItemsPerFrame, Lab12Session.HoldItemsPerFrame, Lab12Session.RefillItemsPerFrame))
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
    /// The summary sentence (<c>#lab12-summary</c>, A11Y-04) of <paramref name="snapshot"/> of
    /// <paramref name="parameters"/> (<see cref="Lab12Text.Summary"/>), or, with no snapshot above
    /// the work level (DEC-54), of the parameters' own strip (<see cref="Lab12Text.AboveLevelSummary"/>):
    /// the grid strikes in the window, those the chart draws and the largest node error as read aloud.
    /// </summary>
    public static string Summary(Lab12Snapshot? snapshot, Lab12Parameters parameters, Lab12Text lab12)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var strip = snapshot?.Strip ?? Lab12Strip.For(parameters);
        var windowNodes = strip.LastWindowNode - strip.FirstWindowNode + 1;
        var drawnNodes = Lab12ChartModel.DrawnNodeCountOf(strip);
        var largestError = strip.MaxNodeError.IsDefined
            ? Lab12ReadoutRoll.FormatSpoken(Lab12Readout.MaxNodeError, strip.MaxNodeError.Value, lab12)
            : NumberFormat.Undefined;
        return snapshot is null
            ? lab12.AboveLevelSummary(parameters, windowNodes, drawnNodes, largestError)
            : lab12.Summary(parameters, windowNodes, drawnNodes, largestError);
    }

    /// <summary>
    /// The readouts' polite announcement of the final <paramref name="snapshot"/> of
    /// <paramref name="parameters"/> (A11Y-06; <see cref="Lab12Text.Announcement"/>): each value as
    /// assistive technology reads it, an undefined one as its reason.
    /// </summary>
    public static string Announcement(Lab12Snapshot snapshot, Lab12Parameters parameters, Lab12Text lab12)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        var strike = lab12.IntegrandStrike(parameters);
        return lab12.Announcement(
            Spoken(Lab12Readout.MaxNodeError, snapshot, strike, lab12),
            strike,
            Spoken(Lab12Readout.KStarFft, snapshot, strike, lab12),
            Spoken(Lab12Readout.KStarFormula, snapshot, strike, lab12),
            Spoken(Lab12Readout.MonteCarloAtMoney, snapshot, strike, lab12),
            Spoken(Lab12Readout.MonteCarloHalfWidth, snapshot, strike, lab12));
    }

    /// <inheritdoc/>
    /// <remarks>The axes are the held drag-start axes during a model drag, else the shown parameters' own (rule 3).</remarks>
    protected override Lab12ChartModel BuildModel(Lab12Result shown)
    {
        var axes = Session.HeldAxes ?? Lab12ChartModel.AxesFor(shown.Parameters);
        return _model.Update(shown.Snapshot, shown.Parameters, axes, _compact);
    }

    /// <inheritdoc/>
    protected override Lab12ChartModel NotComputedModel(Lab12Parameters parameters, int progress) =>
        Lab12ChartModel.NotComputed(parameters, Session.HeldAxes ?? Lab12ChartModel.AxesFor(parameters), _compact);

    // A readout's value as read aloud, or its reason when undefined.
    private static string Spoken(Lab12Readout readout, Lab12Snapshot snapshot, double strike, Lab12Text lab12) =>
        Lab12ReadoutRoll.TargetOf(readout, snapshot, strike) is { } value
            ? Lab12ReadoutRoll.FormatSpoken(readout, value, lab12)
            : Lab12ReadoutRoll.ReasonOf(readout, snapshot, strike, lab12) ?? NumberFormat.Undefined;
}
