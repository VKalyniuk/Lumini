using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// The default <see cref="ILab08Computation"/>: one <see cref="Lab08Run"/>, created by the first
/// <see cref="Retarget"/> with <see cref="Lab08Run.Unfilled"/> - never the filling constructor -
/// so creating it computes nothing at any size (<see cref="Ready"/> is 0; spec Q-029, rule 3,
/// DEC-54). A full fill before the stage is live is the session's explicit <see cref="Fill"/>.
/// </summary>
public sealed class Lab08RunComputation : ILab08Computation
{
    private Lab08Run? _run;

    /// <inheritdoc />
    public int Ready => _run?.Ready ?? 0;

    /// <inheritdoc />
    public int Max => _run?.Max ?? 0;

    /// <inheritdoc />
    public void Retarget(Lab08Parameters parameters, Seed seed)
    {
        if (_run is null)
        {
            _run = Lab08Run.Unfilled(parameters, seed);
        }
        else
        {
            _run.Retarget(parameters, seed);
        }
    }

    /// <inheritdoc />
    public int Fill(int target, int maxItems) => Run.Fill(target, maxItems);

    /// <inheritdoc />
    public Lab08Snapshot Snapshot(int progress) => Run.Snapshot(progress);

    /// <inheritdoc />
    public Lab08Snapshot Provisional(int progress) => Run.Provisional(progress);

    /// <inheritdoc />
    public double Brownian(int path, int step) => Run.Brownian(path, step);

    /// <inheritdoc />
    public Estimate BrownianMeanAt(int step) => Run.BrownianMeanAt(step);

    /// <inheritdoc />
    public Estimate BrownianVarianceAt(int step) => Run.BrownianVarianceAt(step);

    private Lab08Run Run =>
        _run ?? throw new InvalidOperationException("Retarget the LAB08 computation before filling it.");
}
