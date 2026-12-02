using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// The default <see cref="ILab09Computation"/>: one <see cref="Lab09Run"/>, created by the first
/// <see cref="Retarget"/> with <see cref="Lab09Run.Unfilled"/> - never the filling constructor -
/// so creating it computes nothing at any size (<see cref="Ready"/> is 0; spec Q-031, rule 3,
/// DEC-54). A full fill before the stage is live is the session's explicit <see cref="Fill"/>.
/// </summary>
public sealed class Lab09RunComputation : ILab09Computation
{
    private Lab09Run? _run;

    /// <inheritdoc />
    public int Ready => _run?.Ready ?? 0;

    /// <inheritdoc />
    public int Max => _run?.Max ?? 0;

    /// <inheritdoc />
    public void Retarget(Lab09Parameters parameters, Seed seed)
    {
        if (_run is null)
        {
            _run = Lab09Run.Unfilled(parameters, seed);
        }
        else
        {
            _run.Retarget(parameters, seed);
        }
    }

    /// <inheritdoc />
    public int Fill(int target, int maxItems) => Run.Fill(target, maxItems);

    /// <inheritdoc />
    public Lab09Snapshot Snapshot(int progress) => Run.Snapshot(progress);

    /// <inheritdoc />
    public Lab09Snapshot Provisional(int progress) => Run.Provisional(progress);

    /// <inheritdoc />
    public double MarketExcess(int period) => Run.MarketExcess(period);

    /// <inheritdoc />
    public double AssetExcess(int period) => Run.AssetExcess(period);

    private Lab09Run Run =>
        _run ?? throw new InvalidOperationException("Retarget the LAB09 computation before filling it.");
}
