namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// The readout range counts of a LAB01 snapshot (spec Q-009): how many of the observations it
/// covers fall below and above the histogram's range, of how many. The range is the bin range of a
/// continuous distribution or the display range of a discrete one; it does not depend on the bin
/// count. In a final snapshot they equal the histogram's own below, above and total.
/// </summary>
/// <param name="Below">The number of observations below the range.</param>
/// <param name="Above">The number of observations above the range.</param>
/// <param name="Total">The number of observations counted.</param>
public sealed record Lab01RangeCounts(long Below, long Above, long Total)
{
    private static readonly Estimate NeedsOne = Estimate.Undefined(new NeedsAtLeastObservations(1));

    /// <summary>The share below the range, as the histogram computes it; undefined, needing 1 observation, while <see cref="Total"/> is 0.</summary>
    public Estimate BelowShare => Total == 0 ? NeedsOne : Estimate.Of((double)Below / Total);

    /// <summary>The share above the range, as the histogram computes it; undefined, needing 1 observation, while <see cref="Total"/> is 0.</summary>
    public Estimate AboveShare => Total == 0 ? NeedsOne : Estimate.Of((double)Above / Total);
}
