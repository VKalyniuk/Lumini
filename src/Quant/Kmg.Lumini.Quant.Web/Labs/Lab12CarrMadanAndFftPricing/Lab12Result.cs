using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// What LAB12 shows (spec Q-040, *The per-lab contract*): the snapshot and the parameters it was
/// computed for, so a held view never reads the run.
/// </summary>
public sealed record Lab12Result(Lab12Snapshot Snapshot, Lab12Parameters Parameters);
