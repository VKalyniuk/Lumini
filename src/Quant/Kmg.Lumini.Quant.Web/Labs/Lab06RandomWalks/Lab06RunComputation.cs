using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// The default <see cref="ILab06Computation"/>: one <see cref="Lab06Run"/>, created by the first
/// <see cref="Retarget"/> with <see cref="Lab06Run.Unfilled"/> - never the filling constructor -
/// so creating it computes nothing at any size (<see cref="Ready"/> is 0; spec Q-022, rule 3,
/// DEC-54). A full fill before the stage is live is the session's explicit <see cref="Fill"/>.
/// </summary>
public sealed class Lab06RunComputation : ILab06Computation
{
    private Lab06Run? _run;

    /// <inheritdoc />
    public int Ready => _run?.Ready ?? 0;

    /// <inheritdoc />
    public int Max => _run?.Max ?? 0;

    /// <inheritdoc />
    public void Retarget(Lab06Parameters parameters, Seed seed)
    {
        if (_run is null)
        {
            _run = Lab06Run.Unfilled(parameters, seed);
        }
        else
        {
            _run.Retarget(parameters, seed);
        }
    }

    /// <inheritdoc />
    public int Fill(int target, int maxItems) => Run.Fill(target, maxItems);

    /// <inheritdoc />
    public Lab06Snapshot Snapshot(int progress) => Run.Snapshot(progress);

    /// <inheritdoc />
    public Lab06Snapshot Provisional(int progress) => Run.Provisional(progress);

    /// <inheritdoc />
    public int Position(int path, int step) => Run.Position(path, step);

    private Lab06Run Run =>
        _run ?? throw new InvalidOperationException("Retarget the LAB06 computation before filling it.");
}
