using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// The default <see cref="ILab10Computation"/>: one <see cref="Lab10Run"/>, created by the first
/// <see cref="Retarget"/> with <see cref="Lab10Run.Unfilled"/> - never the filling constructor -
/// so creating it computes nothing at any size (<see cref="Ready"/> is 0; spec Q-035, rule 3,
/// DEC-54). A full fill before the stage is live is the session's explicit <see cref="Fill"/>.
/// </summary>
public sealed class Lab10RunComputation : ILab10Computation
{
    private Lab10Run? _run;

    /// <inheritdoc />
    public int Ready => _run?.Ready ?? 0;

    /// <inheritdoc />
    public int Max => _run?.Max ?? 0;

    /// <inheritdoc />
    public void Retarget(Lab10Parameters parameters, Seed seed)
    {
        if (_run is null)
        {
            _run = Lab10Run.Unfilled(parameters, seed);
        }
        else
        {
            _run.Retarget(parameters, seed);
        }
    }

    /// <summary>
    /// Extends the active tab's ready prefix towards <paramref name="target"/> within
    /// <paramref name="maxItems"/> session items: on the Hedging tab a path-step costs
    /// <see cref="Lab10Session.HedgeItemWeight"/> items, so the run gets <c>maxItems</c> divided by
    /// the weight path-steps (spec Q-036, R2); on the other tabs the items are the run's.
    /// </summary>
    public int Fill(int target, int maxItems) =>
        Run.Fill(target, Run.Tab == Lab10Tab.Hedging ? maxItems / Lab10Session.HedgeItemWeight : maxItems);

    /// <inheritdoc />
    public Lab10Snapshot Snapshot(int progress) => Run.Snapshot(progress);

    /// <inheritdoc />
    public Lab10Snapshot Provisional(int progress) => Run.Provisional(progress);

    /// <inheritdoc />
    public Estimate RunningEstimateAt(int k) =>
        (Run.MonteCarloRun ?? throw new InvalidOperationException("Tab B has not been active in the LAB10 computation."))
            .RunningEstimateAt(k);

    /// <inheritdoc />
    public double Price(int step) => HedgeRun.Price(step);

    /// <inheritdoc />
    public double ModelValue(int step) => HedgeRun.ModelValue(step);

    /// <inheritdoc />
    public double Delta(Lab10Rebalancing rebalancing, int step) => HedgeRun.Delta(rebalancing, step);

    /// <inheritdoc />
    public double Portfolio(Lab10Rebalancing rebalancing, int step) => HedgeRun.Portfolio(rebalancing, step);

    private Lab10HedgeRun HedgeRun =>
        Run.HedgeRun ?? throw new InvalidOperationException("Tab C has not been active in the LAB10 computation.");

    private Lab10Run Run =>
        _run ?? throw new InvalidOperationException("Retarget the LAB10 computation before filling it.");
}
