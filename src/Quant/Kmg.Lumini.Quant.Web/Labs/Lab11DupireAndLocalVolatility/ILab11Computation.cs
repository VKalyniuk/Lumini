using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// LAB11's session seam over one refresh step (spec Q-038, *The per-lab contract*; the ENG-04
/// failure seam): the run pattern's members the session calls - retarget, fill, snapshot, from
/// <see cref="ILabComputation{TParameters, TSnapshot}"/> (spec Q-019) - and nothing else: every
/// surface, count and check comes from the snapshot. The default,
/// <see cref="Lab11RunComputation"/>, is one <see cref="Lab11Run"/>; a test passes its own to make a
/// step fail or to watch what the session asks for. A step costs one work item in a fill.
/// </summary>
public interface ILab11Computation : ILabComputation<Lab11Parameters, Lab11Snapshot>;
