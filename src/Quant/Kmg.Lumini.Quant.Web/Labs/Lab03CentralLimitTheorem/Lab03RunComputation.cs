using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// The default <see cref="ILab03Computation"/>: one <see cref="Lab03Run"/>, created by the first
/// <see cref="Retarget"/> with <see cref="Lab03Run.Unfilled"/> - never the filling constructor -
/// so creating it computes nothing at any size (<see cref="Ready"/> is 0; spec Q-014, rule 3,
/// DEC-54). A full fill before the stage is live is the session's explicit <see cref="Fill"/>.
/// </summary>
public sealed class Lab03RunComputation : ILab03Computation
{
    private Lab03Run? _run;

    /// <inheritdoc />
    public int Ready => _run?.Ready ?? 0;

    /// <inheritdoc />
    public int Max => _run?.Max ?? 0;

    /// <inheritdoc />
    public void Retarget(Lab03Parameters parameters, Seed seed)
    {
        if (_run is null)
        {
            _run = Lab03Run.Unfilled(parameters, seed);
        }
        else
        {
            _run.Retarget(parameters, seed);
        }
    }

    /// <inheritdoc />
    public int Fill(int target, int maxItems) => Run.Fill(target, maxItems);

    /// <inheritdoc />
    public Lab03Snapshot Snapshot(int progress) => Run.Snapshot(progress);

    /// <inheritdoc />
    public Lab03Snapshot Provisional(int progress) => Run.Provisional(progress);

    private Lab03Run Run =>
        _run ?? throw new InvalidOperationException("Retarget the LAB03 computation before filling it.");
}
