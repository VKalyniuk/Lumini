using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// The default <see cref="ILab11Computation"/>: one <see cref="Lab11Run"/>, created by the first
/// <see cref="Retarget"/> with <see cref="Lab11Run.Unfilled"/> - never the filling constructor -
/// so creating it computes nothing (<see cref="Ready"/> is 0; DEC-54). A full fill before the stage
/// is live is the session's explicit <see cref="Fill"/>. The last snapshot returned is returned
/// again while <see cref="Ready"/>, the model values, the noise, the smoothing and the seed are
/// unchanged since it was taken (spec Q-038, review round 1, FG-PERF): a T* or surface change then
/// assembles nothing, and the chart model, which skips a snapshot it has seen, reads no cell again.
/// </summary>
public sealed class Lab11RunComputation : ILab11Computation
{
    private Lab11Run? _run;
    private Lab11Snapshot? _last;
    private int _lastReady;

    /// <inheritdoc />
    public int Ready => _run?.Ready ?? 0;

    /// <inheritdoc />
    public int Max => _run?.Max ?? 0;

    /// <inheritdoc />
    public void Retarget(Lab11Parameters parameters, Seed seed)
    {
        if (_run is null)
        {
            _run = Lab11Run.Unfilled(parameters, seed);
            return;
        }

        var before = _run.Parameters;
        var seedBefore = _run.Seed;
        _run.Retarget(parameters, seed);
        if (seed != seedBefore
            || parameters.BaseVolatility != before.BaseVolatility
            || parameters.Skew != before.Skew
            || parameters.Curvature != before.Curvature
            || parameters.TermSlope != before.TermSlope
            || parameters.Noise != before.Noise
            || parameters.Smoothing != before.Smoothing)
        {
            _last = null;
        }
    }

    /// <inheritdoc />
    public int Fill(int target, int maxItems)
    {
        var before = Run.Ready;
        var ready = Run.Fill(target, maxItems);
        if (ready != before)
        {
            _last = null;
        }

        return ready;
    }

    /// <inheritdoc />
    public Lab11Snapshot Snapshot(int progress) => Reused(progress, complete: true) ?? Kept(Run.Snapshot(progress));

    /// <inheritdoc />
    public Lab11Snapshot Provisional(int progress) => Reused(progress, complete: false) ?? Kept(Run.Provisional(progress));

    private Lab11Run Run =>
        _run ?? throw new InvalidOperationException("Retarget the LAB11 computation before filling it.");

    // The last snapshot while the run has not moved since it was taken and the call would not throw;
    // otherwise null, and the run assembles (or refuses) as before.
    private Lab11Snapshot? Reused(int progress, bool complete)
    {
        var run = Run;
        return _last is null || run.Ready != _lastReady || progress != run.Max || (complete && !run.IsComplete)
            ? null
            : _last;
    }

    private Lab11Snapshot Kept(Lab11Snapshot snapshot)
    {
        _last = snapshot;
        _lastReady = Run.Ready;
        return snapshot;
    }
}
