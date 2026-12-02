using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// The default <see cref="ILab12Computation"/>: one <see cref="Lab12Run"/>, created by the first
/// <see cref="Retarget"/> with <see cref="Lab12Run.Unfilled"/> - never the filling constructor -
/// so creating it folds no path (<see cref="Ready"/> is 0; DEC-54). A full fill before the stage is
/// live is the session's explicit <see cref="Fill"/>.
/// </summary>
public sealed class Lab12RunComputation : ILab12Computation
{
    private Lab12Run? _run;

    /// <inheritdoc />
    public int Ready => _run?.Ready ?? 0;

    /// <inheritdoc />
    public int Max => _run?.Max ?? 0;

    /// <inheritdoc />
    public void Retarget(Lab12Parameters parameters, Seed seed)
    {
        if (_run is null)
        {
            _run = Lab12Run.Unfilled(parameters, seed);
        }
        else
        {
            _run.Retarget(parameters, seed);
        }
    }

    /// <inheritdoc />
    public int Fill(int target, int maxItems) => Run.Fill(target, maxItems);

    /// <inheritdoc />
    public Lab12Snapshot Snapshot(int progress) => Run.Snapshot(progress);

    /// <inheritdoc />
    public Lab12Snapshot Provisional(int progress) => Run.Provisional(progress);

    private Lab12Run Run =>
        _run ?? throw new InvalidOperationException("Retarget the LAB12 computation before filling it.");
}
