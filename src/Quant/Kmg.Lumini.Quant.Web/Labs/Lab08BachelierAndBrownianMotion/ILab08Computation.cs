using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// LAB08's session seam over one refresh step (spec Q-029, *The per-lab contract*; the ENG-04
/// failure seam), as <see cref="ILab07Computation"/>: the run pattern's members the session calls -
/// retarget, fill, snapshot, from <see cref="ILabComputation{TParameters, TSnapshot}"/> (spec
/// Q-019) - and the three run accessors the chart model reads, and nothing else: the paths come
/// from <see cref="Brownian"/>, the moments of W from <see cref="BrownianMeanAt"/> and
/// <see cref="BrownianVarianceAt"/>, everything else from the snapshot (R3). The GBM twin is
/// computed from the packed sums (DEC-217), so the run's price accessors are not on it. The
/// default, <see cref="Lab08RunComputation"/>, is one <see cref="Lab08Run"/>; a test passes its
/// own to make a step fail or to watch what the session asks for. A step costs M items in a fill
/// (R2).
/// </summary>
public interface ILab08Computation : ILabComputation<Lab08Parameters, Lab08Snapshot>
{
    /// <summary>
    /// The Brownian value <c>W</c> of path <paramref name="path"/> (0-based) at step
    /// <paramref name="step"/>, in <c>0..Ready</c> (<see cref="Lab08Run.Brownian"/>).
    /// </summary>
    double Brownian(int path, int step);

    /// <summary>The mean of <c>W</c> over all paths at step <paramref name="step"/> (<see cref="Lab08Run.BrownianMeanAt"/>).</summary>
    Estimate BrownianMeanAt(int step);

    /// <summary>
    /// The sample variance of <c>W</c> over all paths at step <paramref name="step"/>
    /// (<see cref="Lab08Run.BrownianVarianceAt"/>).
    /// </summary>
    Estimate BrownianVarianceAt(int step);
}
