using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// The default <see cref="ILab14Computation"/>: one <see cref="Lab14Run"/>, created by the first
/// <see cref="Retarget"/> with <see cref="Lab14Run.Unfilled"/> - never the filling constructor -
/// so creating it computes nothing at any size (<see cref="Ready"/> is 0; DEC-54). A full fill
/// before the stage is live is the session's explicit <see cref="Fill"/>.
/// </summary>
public sealed class Lab14RunComputation : ILab14Computation
{
    private Lab14Run? _run;

    /// <inheritdoc />
    public int Ready => _run?.Ready ?? 0;

    /// <inheritdoc />
    public int Max => _run?.Max ?? 0;

    /// <inheritdoc />
    public void Retarget(Lab14Parameters parameters, Seed seed)
    {
        if (_run is null)
        {
            _run = Lab14Run.Unfilled(parameters, seed);
        }
        else
        {
            _run.Retarget(parameters, seed);
        }
    }

    /// <inheritdoc />
    public int Fill(int target, int maxItems) => Run.Fill(target, maxItems);

    /// <inheritdoc />
    public Lab14Snapshot Snapshot(int progress) => Run.Snapshot(progress);

    /// <inheritdoc />
    public Lab14Snapshot Provisional(int progress) => Run.Provisional(progress);

    /// <inheritdoc />
    public double X(int point) => Run.X(point);

    /// <inheritdoc />
    public double Y(int point) => Run.Y(point);

    private Lab14Run Run =>
        _run ?? throw new InvalidOperationException("Retarget the LAB14 computation before filling it.");
}
