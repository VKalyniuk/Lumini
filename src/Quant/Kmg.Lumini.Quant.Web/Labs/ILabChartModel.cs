namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// A chart model <see cref="LabStageFrame{TSession, TParameters, TResult, TModel}"/> packs and
/// draws (spec Q-019, Contracts): its geometry and layout, optionally with the Updating tag.
/// </summary>
public interface ILabChartModel
{
    /// <summary>
    /// Packs the chart into the model's reused buffers; <paramref name="updating"/> adds the
    /// Updating tag. The views are valid until the next pack.
    /// </summary>
    Lab01PackedChart Pack(bool updating = false);
}
