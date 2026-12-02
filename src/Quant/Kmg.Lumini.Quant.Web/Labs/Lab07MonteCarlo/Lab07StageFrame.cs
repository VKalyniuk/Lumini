using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// LAB07's per-frame step (spec Q-024, *The per-lab contract*): advance playback to the frame's
/// timestamp, fill one slice of the run through the frame's own <see cref="FillPolicy"/> with
/// LAB07's caps (the session passes R as the items per point, R2), build the chart model of what
/// the session shows in place, pack it and draw it with the transition of the newest change.
/// Plain C#: the draw comes in as a delegate. The step itself is
/// <see cref="LabStageFrame{TSession, TParameters, TResult, TModel}"/>'s.
/// </summary>
/// <remarks>
/// <para><b>The axis</b> (rule 6, DEC-166): the chart model is built with
/// <see cref="Lab07Session.HeldAxes"/> during an n drag, otherwise with
/// <see cref="Lab07ChartModel.AxesFor"/> of the shown result's parameters. The drag's release asks
/// for a morph when the axis moved.</para>
/// <para><b>Point reads</b> (*The square*): the frame owns one <see cref="Lab07Raster"/> and builds
/// the model within <see cref="Lab07Session.PointReadsPerFrame"/> reads, the dots first. While the
/// model is behind the shown k (<see cref="Lab07ChartModel.IsBehind"/>), the frame packs it with the
/// Updating tag and rebuilds it each frame, reading the next budget, until it catches up (DEC-46).</para>
/// <para><b>Held view</b> (DEC-46): the chart model is built (<see cref="Lab07ChartModel.Update"/>)
/// only in a frame that takes <see cref="Lab07Session"/>'s <c>Shown</c>, or before the stage is
/// live from the result the session filled synchronously; that is when the run is at the shown
/// inputs. The frame rewrites the result model in place (<see cref="Lab07ChartModel.Reusable"/>): a
/// Razor component gets a <see cref="Lab07ChartModel.Copy"/>.</para>
/// <para><b>Held top</b> (spec Q-045, A3b): the frame keeps the spread's y top it last built
/// (<see cref="Lab07Tops"/>) and passes it into each update, which holds it while the content stays
/// in its band and re-fits it when it leaves; a final draw that asked for no transition then morphs
/// (<see cref="Refitted"/>). A new frame and a re-open of the session (the session's <c>OpenCount</c>)
/// start with <see cref="Lab07Tops.None"/>, fitted afresh; a parameter or seed change keeps it.</para>
/// <para><b>Before any result</b> (DEC-54): the frame draws <see cref="Lab07ChartModel.NotComputed"/>
/// of the current parameters on their own axis - NoData set - without the caption (the live island
/// removes it).</para>
/// </remarks>
public sealed class Lab07StageFrame : LabStageFrame<Lab07Session, Lab07Parameters, Lab07Result, Lab07ChartModel>
{
    // The model this frame rewrites each draw, with its pack buffers, and the raster it folds:
    // one per frame instance, never static (spec Q-009, rule 24).
    private readonly Lab07ChartModel _model;
    private readonly Lab07Raster _raster;

    // A card preview's frame builds a compact model: at most SvgMaxDots dots, no raster (CR-2).
    private readonly bool _compact;

    // The held chart tops of the last build, the session's open count they belong to, and whether
    // the last build re-fitted a held top (spec Q-045, A3b).
    private Lab07Tops _tops = Lab07Tops.None;
    private int _openCount;
    private bool _refitted;

    /// <summary>
    /// A step for <paramref name="session"/>, through its own <see cref="FillPolicy"/> with LAB07's
    /// caps, with a new reusable model and raster. When the session is not live yet and holds a
    /// result, the model of that result is built here, so a first frame that holds has a view to keep.
    /// With <paramref name="compact"/> (a card preview) it builds a compact model, reading at most
    /// <see cref="Lab07ChartModel.SvgMaxDots"/> dots and no raster.
    /// </summary>
    public Lab07StageFrame(Lab07Session session, bool compact = false)
        : this(session, Lab07ChartModel.Reusable(), new Lab07Raster(), compact)
    {
    }

    /// <summary>
    /// A step for <paramref name="session"/> that takes over <paramref name="model"/> and
    /// <paramref name="raster"/> - the island's warm model, already updated without a cap on point
    /// reads for the shown result (spec Q-024, task 12) - so the first frame reads no point it holds
    /// and is not behind. The frame owns both from here on; the caller keeps no reference.
    /// <paramref name="compact"/> builds a compact (card) model.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="model"/> or <paramref name="raster"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="model"/> is not reusable.</exception>
    public Lab07StageFrame(Lab07Session session, Lab07ChartModel model, Lab07Raster raster, bool compact = false)
        : base(session, new FillPolicy(
            Lab07Session.PreviewItemsPerFrame, Lab07Session.HoldItemsPerFrame, Lab07Session.RefillItemsPerFrame))
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(raster);
        if (!model.IsReusable)
        {
            throw new ArgumentException("The stage frame rewrites its model: it must be reusable.", nameof(model));
        }

        _model = model;
        _raster = raster;
        _compact = compact;
        _openCount = session.OpenCount;
        BuildHeldIfNotLive();
    }

    /// <inheritdoc/>
    /// <remarks>
    /// The axis is the held drag-start axis during an n drag, else the shown parameters' own
    /// (rule 6); the dots and the raster read at most <see cref="Lab07Session.PointReadsPerFrame"/>
    /// points, and the seed restarts them when it changes. A compact frame's model reads at most
    /// <see cref="Lab07ChartModel.SvgMaxDots"/> dots. The spread's y top is the held one while its
    /// content stays in its band; after a re-open it is fitted afresh.
    /// </remarks>
    protected override Lab07ChartModel BuildModel(Lab07Result shown)
    {
        if (Session.OpenCount != _openCount)
        {
            _openCount = Session.OpenCount;
            _tops = Lab07Tops.None;
        }

        var axes = Session.HeldAxes ?? Lab07ChartModel.AxesFor(shown.Parameters);
        var held = _tops;
        var model = _model.Update(shown.Snapshot, shown.Parameters, Session.Computation, axes, _raster, Session.Seed,
            Lab07Session.PointReadsPerFrame, compact: _compact, tops: held);
        _tops = model.Tops;
        _refitted = double.IsFinite(held.SpreadY) && held != _tops;
        return model;
    }

    /// <inheritdoc/>
    protected override bool Refitted(Lab07ChartModel model) => _refitted;

    /// <inheritdoc/>
    protected override Lab07ChartModel NotComputedModel(Lab07Parameters parameters, int progress) =>
        Lab07ChartModel.NotComputed(parameters, progress, caption: false);

    /// <inheritdoc/>
    protected override bool IsBehind(Lab07ChartModel model) => model.IsBehind;
}
