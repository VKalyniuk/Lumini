using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// What LAB13 shows (spec Q-064, *The per-lab contract*): the snapshot and the parameters it was
/// computed for, so a held view never reads the run.
/// </summary>
public sealed record Lab13Result(Lab13Snapshot Snapshot, Lab13Parameters Parameters);
