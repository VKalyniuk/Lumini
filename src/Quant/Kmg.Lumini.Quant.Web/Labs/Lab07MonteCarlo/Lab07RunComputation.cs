using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// The default <see cref="ILab07Computation"/>: one <see cref="Lab07Run"/>, created by the first
/// <see cref="Retarget"/> with <see cref="Lab07Run.Unfilled"/> - never the filling constructor -
/// so creating it computes nothing at any size (<see cref="Ready"/> is 0; spec Q-024, rule 3,
/// DEC-54). A full fill before the stage is live is the session's explicit <see cref="Fill"/>.
/// </summary>
public sealed class Lab07RunComputation : ILab07Computation
{
    private Lab07Run? _run;

    /// <inheritdoc />
    public int Ready => _run?.Ready ?? 0;

    /// <inheritdoc />
    public int Max => _run?.Max ?? 0;

    /// <inheritdoc />
    public void Retarget(Lab07Parameters parameters, Seed seed)
    {
        if (_run is null)
        {
            _run = Lab07Run.Unfilled(parameters, seed);
        }
        else
        {
            _run.Retarget(parameters, seed);
        }
    }

    /// <inheritdoc />
    public int Fill(int target, int maxItems) => Run.Fill(target, maxItems);

    /// <inheritdoc />
    public Lab07Snapshot Snapshot(int progress) => Run.Snapshot(progress);

    /// <inheritdoc />
    public Lab07Snapshot Provisional(int progress) => Run.Provisional(progress);

    /// <inheritdoc />
    public Lab07Point Point(int i) => Run.Point(i);

    /// <inheritdoc />
    public Estimate RunningEstimate(int k) => Run.RunningEstimate(k);

    private Lab07Run Run =>
        _run ?? throw new InvalidOperationException("Retarget the LAB07 computation before filling it.");
}
