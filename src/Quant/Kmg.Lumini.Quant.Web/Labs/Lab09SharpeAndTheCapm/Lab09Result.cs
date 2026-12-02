using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// What LAB09 shows (spec Q-031, *The per-lab contract*): the snapshot and the parameters it was
/// computed for, so a held view never reads the run.
/// </summary>
public sealed record Lab09Result(Lab09Snapshot Snapshot, Lab09Parameters Parameters);
