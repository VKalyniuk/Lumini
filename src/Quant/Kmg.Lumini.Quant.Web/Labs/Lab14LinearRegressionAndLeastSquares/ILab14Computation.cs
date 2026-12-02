using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// LAB14's session seam over one refresh step (spec Q-066, *The per-lab contract*; the ENG-04
/// failure seam), as <see cref="ILab09Computation"/>: the run pattern's members the session calls -
/// retarget, fill, snapshot, from <see cref="ILabComputation{TParameters, TSnapshot}"/> (spec
/// Q-019) - and the two run accessors the chart model reads, and nothing else (R3): the scatter's
/// and the residual plot's points come from <see cref="X"/> and <see cref="Y"/>, the readouts, the
/// lines and the SSE map from the snapshot. The default, <see cref="Lab14RunComputation"/>, is one
/// <see cref="Lab14Run"/>; a test passes its own to make a step fail or to watch what the session
/// asks for. A point costs 1 item in a fill (Q-065 R2).
/// </summary>
public interface ILab14Computation : ILabComputation<Lab14Parameters, Lab14Snapshot>
{
    /// <summary>
    /// The x of drawn point <paramref name="point"/> (0-based), in <c>0..Ready - 1</c>
    /// (<see cref="Lab14Run.X"/>).
    /// </summary>
    double X(int point);

    /// <summary>
    /// The y of drawn point <paramref name="point"/> (0-based), in <c>0..Ready - 1</c>
    /// (<see cref="Lab14Run.Y"/>).
    /// </summary>
    double Y(int point);
}
