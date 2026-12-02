using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// The default <see cref="ILab04Computation"/>: one <see cref="Lab04Run"/>, created by the first
/// <see cref="Retarget"/> with <see cref="Lab04Run.Unfilled"/> - never the filling constructor -
/// so creating it computes nothing at any size (<see cref="Ready"/> is 0; spec Q-017, rule 3,
/// DEC-54). A full fill before the stage is live is the session's explicit <see cref="Fill"/>.
/// </summary>
public sealed class Lab04RunComputation : ILab04Computation
{
    private Lab04Run? _run;

    /// <inheritdoc />
    public int Ready => _run?.Ready ?? 0;

    /// <inheritdoc />
    public int Max => _run?.Max ?? 0;

    /// <inheritdoc />
    public void Retarget(Lab04Parameters parameters, Seed seed)
    {
        if (_run is null)
        {
            _run = Lab04Run.Unfilled(parameters, seed);
        }
        else
        {
            _run.Retarget(parameters, seed);
        }
    }

    /// <inheritdoc />
    public int Fill(int target, int maxItems) => Run.Fill(target, maxItems);

    /// <inheritdoc />
    public Lab04Snapshot Snapshot(int progress) => Run.Snapshot(progress);

    /// <inheritdoc />
    public Lab04Snapshot Provisional(int progress) => Run.Provisional(progress);

    /// <inheritdoc />
    public double RunningCoverage(int k) => Run.RunningCoverage(k);

    /// <inheritdoc />
    public double RunningUnbiasedVariance(int k) => Run.RunningUnbiasedVariance(k);

    /// <inheritdoc />
    public double RunningBiasedVariance(int k) => Run.RunningBiasedVariance(k);

    private Lab04Run Run =>
        _run ?? throw new InvalidOperationException("Retarget the LAB04 computation before filling it.");
}
