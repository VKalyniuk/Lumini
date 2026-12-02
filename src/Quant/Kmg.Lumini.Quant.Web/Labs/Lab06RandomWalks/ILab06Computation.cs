using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// LAB06's session seam over one refresh step (spec Q-022, *The per-lab contract*; the ENG-04
/// failure seam), as <see cref="ILab05Computation"/>: the run pattern's members the session calls -
/// retarget, fill, snapshot, from <see cref="ILabComputation{TParameters, TSnapshot}"/> (spec
/// Q-019) - and the run's position accessor the chart model reads for the drawn paths (R3). The
/// default, <see cref="Lab06RunComputation"/>, is one <see cref="Lab06Run"/>; a test passes its own
/// to make a step fail or to watch what the session asks for. A step costs <c>M</c> items in a
/// fill (R2).
/// </summary>
public interface ILab06Computation : ILabComputation<Lab06Parameters, Lab06Snapshot>
{
    /// <summary>
    /// The position <c>S_step</c> of path <paramref name="path"/> (0-based, in <c>0..M - 1</c>) at
    /// <paramref name="step"/>, in <c>0..Ready</c> (<see cref="Lab06Run.Position"/>).
    /// </summary>
    int Position(int path, int step);
}
