using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// <see cref="Lab03Session"/>'s seam over one refresh step (spec Q-014, Contracts; the ENG-04
/// failure seam), as <see cref="ILab02Computation"/>: the run pattern's members the session calls
/// - retarget, fill, snapshot, from <see cref="ILabComputation{TParameters, TSnapshot}"/> (spec
/// Q-019). The default, <see cref="Lab03RunComputation"/>, is one <see cref="Lab03Run"/>; a test
/// passes its own to make a step fail or to watch what the session asks for. A replicate costs its
/// missing observations plus one fold in a fill, so up to <c>n + 1</c> items. The chart model reads
/// everything it draws from the snapshot, so there is no per-replicate accessor here.
/// </summary>
public interface ILab03Computation : ILabComputation<Lab03Parameters, Lab03Snapshot>;
