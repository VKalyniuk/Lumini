using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// LAB12's timing readouts (spec Q-043, *Timings*, the measurement frames): the island shows the
/// shown result's inputs with <see cref="Show"/> and ticks once per frame. A settled frame runs one
/// <see cref="Lab12Timing"/> part - the analytic formula, then the FFT, then the Monte Carlo - and
/// an unsettled frame or a changed input discards the parts done and starts again, so no partial
/// measurement is ever shown. A measurement runs only when the parameters other than K* or the
/// seed differ from the last measured: a K* move invalidates nothing timed. Never part of the
/// snapshot, the result, the link or the announcement. Every time is in nanoseconds
/// (<see cref="Lab12Timing"/>).
/// </summary>
public sealed class Lab12Timings
{
    private readonly TimeProvider _clock;

    // The shown inputs as they are, and as compared - K* set aside - with the last measured ones.
    private (Lab12Parameters Parameters, Seed Seed)? _shownInputs;
    private (Lab12Parameters Parameters, Seed Seed)? _shown;
    private (Lab12Parameters Parameters, Seed Seed)? _measured;

    // The parts done for the shown inputs: 0 none, 1 analytic, 2 analytic and FFT.
    private int _partsDone;
    private double _analytic;
    private double _fftStrip;
    private double _fftPerStrike;

    // The last complete measurement, of _measured.
    private double _measuredAnalytic;
    private double _measuredFftStrip;
    private double _measuredFftPerStrike;
    private double _measuredMonteCarlo;

    /// <summary>Timings over <paramref name="timeProvider"/>, <see cref="TimeProvider.System"/> by default.</summary>
    public Lab12Timings(TimeProvider? timeProvider = null)
    {
        _clock = timeProvider ?? TimeProvider.System;
    }

    /// <summary>
    /// <c>true</c> while the shown inputs have no complete measurement: the island keeps its frames
    /// running.
    /// </summary>
    public bool IsPending => _shown is not null && _shown != _measured;

    /// <summary>The analytic formula per strike in nanoseconds, or <c>null</c> until measured for the shown inputs.</summary>
    public double? FormulaPerStrike => IsMeasured ? _measuredAnalytic : null;

    /// <summary>The whole FFT strip in nanoseconds, net of its analytic checks, or <c>null</c> until measured.</summary>
    public double? FftStrip => IsMeasured ? _measuredFftStrip : null;

    /// <summary>The FFT per strike in nanoseconds, the strip over N, or <c>null</c> until measured.</summary>
    public double? FftPerStrike => IsMeasured ? _measuredFftPerStrike : null;

    /// <summary>The Monte Carlo per strike in nanoseconds, or <c>null</c> until measured.</summary>
    public double? MonteCarloPerStrike => IsMeasured ? _measuredMonteCarlo : null;

    private bool IsMeasured => _shown is not null && _shown == _measured;

    /// <summary>
    /// Whether a frame is settled for a measurement (spec Q-043, the measurement frames): its
    /// <paramref name="step"/> shows the final view, drew nothing - so a measurement frame emits no
    /// stage draw - and does not keep running, with no <paramref name="continuousMove"/> and no
    /// readout refresh pending (<paramref name="readoutsPending"/>).
    /// </summary>
    public static bool IsSettled(LabStageFrameResult step, bool continuousMove, bool readoutsPending) =>
        step.View == FillView.Final && !step.Drew && !step.KeepRunning && !continuousMove && !readoutsPending;

    /// <summary>
    /// Shows <paramref name="parameters"/> and <paramref name="seed"/>, the shown result's. Inputs
    /// that differ from the shown ones other than in K* discard the parts done.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    public void Show(Lab12Parameters parameters, Seed seed)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        _shownInputs = (parameters, seed);
        var shown = (parameters with { IntegrandMoneyness = 1 }, seed);
        if (shown == _shown)
        {
            return;
        }

        _shown = shown;
        _partsDone = 0;
    }

    /// <summary>
    /// One frame at <paramref name="timestampMs"/>: when a measurement is pending, a
    /// <paramref name="settled"/> frame runs the next part and an unsettled one discards the parts
    /// done. Returns <c>true</c> on the frame the third part completes, when the four timings
    /// change together.
    /// </summary>
    public bool Tick(double timestampMs, bool settled)
    {
        if (!IsPending)
        {
            return false;
        }

        if (!settled)
        {
            _partsDone = 0;
            return false;
        }

        var (parameters, seed) = _shownInputs!.Value;
        switch (_partsDone)
        {
            case 0:
                _analytic = Lab12Timing.Analytic(_clock, parameters);
                _partsDone = 1;
                return false;
            case 1:
                (_fftStrip, _fftPerStrike) = Lab12Timing.Fft(_clock, parameters, _analytic);
                _partsDone = 2;
                return false;
            default:
                _measuredMonteCarlo = Lab12Timing.MonteCarlo(_clock, parameters, seed);
                _measuredAnalytic = _analytic;
                _measuredFftStrip = _fftStrip;
                _measuredFftPerStrike = _fftPerStrike;
                _measured = _shown;
                _partsDone = 0;
                return true;
        }
    }
}
