using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// The default <see cref="ILab13Computation"/>: one <see cref="Lab13Run"/>, created by the first
/// <see cref="Retarget"/> with <see cref="Lab13Run.Unfilled"/> - never the filling constructor -
/// so creating it computes nothing at any size (<see cref="Ready"/> is 0; spec Q-064, rule 3,
/// DEC-54). A full fill before the stage is live is the session's explicit <see cref="Fill"/>.
/// </summary>
public sealed class Lab13RunComputation : ILab13Computation
{
    private Lab13Run? _run;

    /// <inheritdoc />
    public int Ready => _run?.Ready ?? 0;

    /// <inheritdoc />
    public int Max => _run?.Max ?? 0;

    /// <inheritdoc />
    public void Retarget(Lab13Parameters parameters, Seed seed)
    {
        if (_run is null)
        {
            _run = Lab13Run.Unfilled(parameters, seed);
        }
        else
        {
            _run.Retarget(parameters, seed);
        }
    }

    /// <inheritdoc />
    public int Fill(int target, int maxItems) => Run.Fill(target, maxItems);

    /// <inheritdoc />
    public Lab13Snapshot Snapshot(int progress) => Run.Snapshot(progress);

    /// <inheritdoc />
    public Lab13Snapshot Provisional(int progress) => Run.Provisional(progress);

    /// <inheritdoc />
    public double X(int point) => Run.X(point);

    /// <inheritdoc />
    public double Y(int point) => Run.Y(point);

    /// <inheritdoc />
    public double IndependentX(int point) => Run.IndependentX(point);

    /// <inheritdoc />
    public double IndependentY(int point) => Run.IndependentY(point);

    /// <inheritdoc />
    public bool InSlice(int point) => Run.InSlice(point);

    private Lab13Run Run =>
        _run ?? throw new InvalidOperationException("Retarget the LAB13 computation before filling it.");
}
