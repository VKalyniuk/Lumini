using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// LAB07's session seam over one refresh step (spec Q-024, *The per-lab contract*; the ENG-04
/// failure seam), as <see cref="ILab06Computation"/>: the run pattern's members the session calls -
/// retarget, fill, snapshot, from <see cref="ILabComputation{TParameters, TSnapshot}"/> (spec
/// Q-019) - and the run's accessors the chart model and the raster read: the main run's points for
/// the square (R6) and its running estimate for the convergence trace. The default,
/// <see cref="Lab07RunComputation"/>, is one <see cref="Lab07Run"/>; a test passes its own to make
/// a step fail or to watch what the session asks for. A point costs up to R items in a fill, one
/// pair per run (R2).
/// </summary>
public interface ILab07Computation : ILabComputation<Lab07Parameters, Lab07Snapshot>
{
    /// <summary>Main-run point <paramref name="i"/>, in <c>0..N - 1</c> (<see cref="Lab07Run.Point"/>).</summary>
    Lab07Point Point(int i);

    /// <summary>
    /// The main run's <c>pi-hat</c> over its first <paramref name="k"/> points, in <c>1..Ready</c>
    /// (<see cref="Lab07Run.RunningEstimate"/>).
    /// </summary>
    Estimate RunningEstimate(int k);
}
