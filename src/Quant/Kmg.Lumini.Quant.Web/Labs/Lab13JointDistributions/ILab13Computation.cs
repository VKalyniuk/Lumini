using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// LAB13's session seam over one refresh step (spec Q-064, *The per-lab contract*; the ENG-04
/// failure seam), as <see cref="ILab09Computation"/>: the run pattern's members the session calls -
/// retarget, fill, snapshot, from <see cref="ILabComputation{TParameters, TSnapshot}"/> (spec
/// Q-019) - and the five run accessors the chart model reads, and nothing else (R3): the scatter's
/// points come from <see cref="X"/> and <see cref="Y"/>, or from <see cref="IndependentX"/> and
/// <see cref="IndependentY"/> in the independent view, each flagged by <see cref="InSlice"/>; the
/// readouts, the marginals and the slice histogram from the snapshot. The default,
/// <see cref="Lab13RunComputation"/>, is one <see cref="Lab13Run"/>; a test passes its own to make a
/// step fail or to watch what the session asks for. A point costs 1 item in a fill (R2).
/// </summary>
public interface ILab13Computation : ILabComputation<Lab13Parameters, Lab13Snapshot>
{
    /// <summary>The correlated x of point <paramref name="point"/> (0-based), in <c>0..Ready - 1</c> (<see cref="Lab13Run.X"/>).</summary>
    double X(int point);

    /// <summary>The correlated y of point <paramref name="point"/> (0-based), in <c>0..Ready - 1</c> (<see cref="Lab13Run.Y"/>).</summary>
    double Y(int point);

    /// <summary>
    /// The independent x, sigma_x Z1, of point <paramref name="point"/> (0-based), in
    /// <c>0..Ready - 1</c> (<see cref="Lab13Run.IndependentX"/>).
    /// </summary>
    double IndependentX(int point);

    /// <summary>
    /// The independent y, sigma_y Z2, of point <paramref name="point"/> (0-based), in
    /// <c>0..Ready - 1</c> (<see cref="Lab13Run.IndependentY"/>).
    /// </summary>
    double IndependentY(int point);

    /// <summary>
    /// Whether the shown x of point <paramref name="point"/> (0-based) lies in the slice around x0,
    /// in <c>0..Ready - 1</c> (<see cref="Lab13Run.InSlice"/>).
    /// </summary>
    bool InSlice(int point);
}
