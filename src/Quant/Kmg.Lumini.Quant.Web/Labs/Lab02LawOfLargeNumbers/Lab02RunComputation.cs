using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// The default <see cref="ILab02Computation"/>: one <see cref="Lab02Run"/>, created by the first
/// <see cref="Retarget"/> with <see cref="Lab02Run.Unfilled"/> - never the filling constructor -
/// so creating it computes nothing at any size (<see cref="Ready"/> is 0; spec Q-011, DEC-54). A
/// full fill before the stage is live is the session's explicit <see cref="Fill"/>.
/// </summary>
public sealed class Lab02RunComputation : ILab02Computation
{
    private Lab02Run? _run;

    /// <inheritdoc />
    public int Ready => _run?.Ready ?? 0;

    /// <inheritdoc />
    public int Max => _run?.Max ?? 0;

    /// <inheritdoc />
    public int Sequences => _run?.Sequences ?? 0;

    /// <inheritdoc />
    public void Retarget(Lab02Parameters parameters, Seed seed)
    {
        if (_run is null)
        {
            _run = Lab02Run.Unfilled(parameters, seed);
        }
        else
        {
            _run.Retarget(parameters, seed);
        }
    }

    /// <inheritdoc />
    public int Fill(int target, int maxItems) => Run.Fill(target, maxItems);

    /// <inheritdoc />
    public Lab02Snapshot Snapshot(int progress) => Run.Snapshot(progress);

    /// <inheritdoc />
    public Lab02Snapshot Provisional(int progress) => Run.Provisional(progress);

    /// <inheritdoc />
    public double RunningMean(int sequence, int k) => Run.RunningMean(sequence, k);

    private Lab02Run Run =>
        _run ?? throw new InvalidOperationException("Retarget the LAB02 computation before filling it.");
}
