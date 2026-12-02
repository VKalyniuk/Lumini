using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// What LAB07 shows (spec Q-024, *The per-lab contract*): the snapshot and the parameters it was
/// computed for, so a held view never reads the run; N comes from the parameters (R3).
/// </summary>
public sealed record Lab07Result(Lab07Snapshot Snapshot, Lab07Parameters Parameters);
