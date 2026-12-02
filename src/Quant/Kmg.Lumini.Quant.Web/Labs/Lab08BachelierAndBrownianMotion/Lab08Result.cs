using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// What LAB08 shows (spec Q-029, *The per-lab contract*): the snapshot and the parameters it was
/// computed for, so a held view never reads the run.
/// </summary>
public sealed record Lab08Result(Lab08Snapshot Snapshot, Lab08Parameters Parameters);
