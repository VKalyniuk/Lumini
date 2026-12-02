using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// LAB12's session seam over one refresh step (spec Q-040, *The per-lab contract*; the ENG-04
/// failure seam): the run pattern's members the session calls - retarget, fill, snapshot, from
/// <see cref="ILabComputation{TParameters, TSnapshot}"/> (spec Q-019) - and nothing else: every
/// value comes from the snapshot, its <see cref="Lab12Snapshot.Strip"/> and
/// <see cref="Lab12Snapshot.Theory"/> included. The default, <see cref="Lab12RunComputation"/>, is
/// one <see cref="Lab12Run"/>; a test passes its own to make a step fail or to watch what the
/// session asks for. A path costs one work item in a fill.
/// </summary>
public interface ILab12Computation : ILabComputation<Lab12Parameters, Lab12Snapshot>;
