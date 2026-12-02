using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// LAB09's session seam over one refresh step (spec Q-031, *The per-lab contract*; the ENG-04
/// failure seam), as <see cref="ILab08Computation"/>: the run pattern's members the session calls -
/// retarget, fill, snapshot, from <see cref="ILabComputation{TParameters, TSnapshot}"/> (spec
/// Q-019) - and the two run accessors the chart model reads, and nothing else (R3): the scatter's
/// points come from <see cref="MarketExcess"/> and <see cref="AssetExcess"/>, the readouts, the
/// decomposition and the Security Market Line from the snapshot. The default,
/// <see cref="Lab09RunComputation"/>, is one <see cref="Lab09Run"/>; a test passes its own to make a
/// step fail or to watch what the session asks for. A period costs 1 item in a fill (R2).
/// </summary>
public interface ILab09Computation : ILabComputation<Lab09Parameters, Lab09Snapshot>
{
    /// <summary>
    /// The market excess return of period <paramref name="period"/> (0-based), in <c>0..Ready - 1</c>
    /// (<see cref="Lab09Run.MarketExcess"/>).
    /// </summary>
    double MarketExcess(int period);

    /// <summary>
    /// The studied asset's excess return of period <paramref name="period"/> (0-based), in
    /// <c>0..Ready - 1</c> (<see cref="Lab09Run.AssetExcess"/>).
    /// </summary>
    double AssetExcess(int period);
}
