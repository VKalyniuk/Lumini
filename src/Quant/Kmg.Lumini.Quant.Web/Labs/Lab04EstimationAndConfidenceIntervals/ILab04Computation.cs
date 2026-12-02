using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// <see cref="Lab04Session"/>'s seam over one refresh step (spec Q-017, *Page and island*; the
/// ENG-04 failure seam), as <see cref="ILab03Computation"/>: the run pattern's members the session
/// calls - retarget, fill, snapshot, from <see cref="ILabComputation{TParameters, TSnapshot}"/>
/// (spec Q-019) - and the run's running accessors <see cref="Lab04ChartModel"/> reads for the
/// coverage and bias series (R3). The default, <see cref="Lab04RunComputation"/>, is one
/// <see cref="Lab04Run"/>; a test passes its own to make a step fail or to watch what the session
/// asks for. A replicate costs its missing observations plus one fold in a fill, so up to
/// <c>n + 1</c> items.
/// </summary>
public interface ILab04Computation : ILabComputation<Lab04Parameters, Lab04Snapshot>
{
    /// <summary>The share of covering intervals over replicates <c>0..k-1</c>, <paramref name="k"/> in <c>1..Ready</c> (<see cref="Lab04Run.RunningCoverage"/>).</summary>
    double RunningCoverage(int k);

    /// <summary>The mean of <c>s^2_(n-1)</c> over replicates <c>0..k-1</c> (<see cref="Lab04Run.RunningUnbiasedVariance"/>).</summary>
    double RunningUnbiasedVariance(int k);

    /// <summary>The mean of <c>s^2_n</c> over replicates <c>0..k-1</c> (<see cref="Lab04Run.RunningBiasedVariance"/>).</summary>
    double RunningBiasedVariance(int k);
}
