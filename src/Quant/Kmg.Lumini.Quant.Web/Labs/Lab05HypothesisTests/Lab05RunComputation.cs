using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// The default <see cref="ILab05Computation"/>: one <see cref="Lab05Run"/>, created by the first
/// <see cref="Retarget"/> with <see cref="Lab05Run.Unfilled"/> - never the filling constructor -
/// so creating it computes nothing at any size (<see cref="Ready"/> is 0; spec Q-020, rule 3,
/// DEC-54). A full fill before the stage is live is the session's explicit <see cref="Fill"/>.
/// </summary>
public sealed class Lab05RunComputation : ILab05Computation
{
    private Lab05Run? _run;

    /// <inheritdoc />
    public int Ready => _run?.Ready ?? 0;

    /// <inheritdoc />
    public int Max => _run?.Max ?? 0;

    /// <inheritdoc />
    public void Retarget(Lab05Parameters parameters, Seed seed)
    {
        if (_run is null)
        {
            _run = Lab05Run.Unfilled(parameters, seed);
        }
        else
        {
            _run.Retarget(parameters, seed);
        }
    }

    /// <inheritdoc />
    public int Fill(int target, int maxItems) => Run.Fill(target, maxItems);

    /// <inheritdoc />
    public Lab05Snapshot Snapshot(int progress) => Run.Snapshot(progress);

    /// <inheritdoc />
    public Lab05Snapshot Provisional(int progress) => Run.Provisional(progress);

    /// <inheritdoc />
    public bool FamilyHasRejection(int b) => Run.FamilyHasRejection(b);

    /// <inheritdoc />
    public Lab05Test Test(int replicate) => Run.Test(replicate);

    private Lab05Run Run =>
        _run ?? throw new InvalidOperationException("Retarget the LAB05 computation before filling it.");
}
