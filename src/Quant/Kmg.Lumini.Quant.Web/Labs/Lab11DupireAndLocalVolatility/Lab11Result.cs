using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// What LAB11 shows (spec Q-038, *The per-lab contract*): the snapshot and the parameters it was
/// computed for, so a held view never reads the run.
/// </summary>
public sealed record Lab11Result(Lab11Snapshot Snapshot, Lab11Parameters Parameters);
