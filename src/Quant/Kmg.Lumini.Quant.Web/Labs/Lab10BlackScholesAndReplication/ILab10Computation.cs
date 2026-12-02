using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// LAB10's session seam over one refresh step (spec Q-035, *The per-lab contract*; the ENG-04
/// failure seam), as <see cref="ILab09Computation"/>: the run pattern's members the session calls -
/// retarget, fill, snapshot, from <see cref="ILabComputation{TParameters, TSnapshot}"/> (spec
/// Q-019) - and the run accessors the charts read, and nothing else: the trace of the running
/// estimate comes from <see cref="RunningEstimateAt"/>, path 1's series on Hedging from
/// <see cref="Price"/>, <see cref="ModelValue"/>, <see cref="Delta"/> and <see cref="Portfolio"/>
/// (spec Q-036, R4), everything else from the snapshot, which carries no per-k trace (tech-lead).
/// No accessor is read above <c>Ready</c>. The default,
/// <see cref="Lab10RunComputation"/>, is one <see cref="Lab10Run"/>; a test passes its own to make
/// a step fail or to watch what the session asks for. A path costs 1 item in a fill on tab B, the
/// pricing 1 item on tab A (R2).
/// </summary>
public interface ILab10Computation : ILabComputation<Lab10Parameters, Lab10Snapshot>
{
    /// <summary>
    /// Tab B's running estimate over paths <c>0..k-1</c>, in <c>0..Ready</c>
    /// (<see cref="Lab10MonteCarloRun.RunningEstimateAt"/>); undefined, needing 1 path, at
    /// <c>k = 0</c>. Only while tab B is active.
    /// </summary>
    Estimate RunningEstimateAt(int k);

    /// <summary>
    /// Path 1's price <c>S_step</c> on Hedging, S0 at step 0, in <c>0..Ready</c>
    /// (<see cref="Lab10HedgeRun.Price"/>). Only while tab C is active.
    /// </summary>
    double Price(int step);

    /// <summary>
    /// Path 1's model value <c>C_step</c> at sigma_h on Hedging, V0 at step 0 and the payoff at n, in
    /// <c>0..Ready</c> (<see cref="Lab10HedgeRun.ModelValue"/>). Only while tab C is active.
    /// </summary>
    double ModelValue(int step);

    /// <summary>
    /// The shares path 1's hedge at frequency <paramref name="rebalancing"/> holds after
    /// <paramref name="step"/>, in <c>0..Ready</c> (<see cref="Lab10HedgeRun.Delta"/>). Only while
    /// tab C is active.
    /// </summary>
    double Delta(Lab10Rebalancing rebalancing, int step);

    /// <summary>
    /// The value <c>Pi_step</c> of path 1's hedge at frequency <paramref name="rebalancing"/>, in
    /// <c>0..Ready</c> (<see cref="Lab10HedgeRun.Portfolio"/>). Only while tab C is active.
    /// </summary>
    double Portfolio(Lab10Rebalancing rebalancing, int step);
}
