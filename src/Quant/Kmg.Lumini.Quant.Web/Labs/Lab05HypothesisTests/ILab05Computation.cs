using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// LAB05's session seam over one refresh step (spec Q-020, *The per-lab contract*; the ENG-04
/// failure seam), as <see cref="ILab04Computation"/>: the run pattern's members the session calls -
/// retarget, fill, snapshot, from <see cref="ILabComputation{TParameters, TSnapshot}"/> (spec
/// Q-019) - and the run's accessors the chart model reads for the families grid and the
/// latest-test triangle. The default, <see cref="Lab05RunComputation"/>, is one
/// <see cref="Lab05Run"/>; a test passes its own to make a step fail or to watch what the session
/// asks for. A replicate costs its missing observations plus one test in a fill, so up to
/// <c>n + 1</c> items (R2).
/// </summary>
public interface ILab05Computation : ILabComputation<Lab05Parameters, Lab05Snapshot>
{
    /// <summary>
    /// Whether complete family <paramref name="b"/>, in <c>0..Ready / m - 1</c>, holds a rejection
    /// (<see cref="Lab05Run.FamilyHasRejection"/>).
    /// </summary>
    bool FamilyHasRejection(int b);

    /// <summary>Replicate <paramref name="replicate"/>'s test, in <c>0..Ready - 1</c> (<see cref="Lab05Run.Test"/>).</summary>
    Lab05Test Test(int replicate);
}
