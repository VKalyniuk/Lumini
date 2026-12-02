using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// LAB12's three timed parts (spec Q-043, *Timings*), each over a <see cref="TimeProvider"/>: the
/// analytic formula, the FFT strip and the Monte Carlo. Each part runs on the shown result's
/// parameters (and seed), repeated until at least <see cref="MinimumBatch"/> has elapsed and at
/// least once, so the coarsened browser clock (the site is not cross-origin isolated) moves the
/// result by 1-10 % at most. Every time is in nanoseconds, a <c>double</c> taken from the raw
/// timestamps and divided only at the end: a <see cref="TimeSpan"/>'s 100 ns ticks would quantise a
/// sub-microsecond time per strike. The clock is only read here and in <see cref="Lab12Timings"/>,
/// never in the engine.
/// </summary>
public static class Lab12Timing
{
    /// <summary>The shortest timed batch: 10 ms.</summary>
    public static readonly TimeSpan MinimumBatch = TimeSpan.FromMilliseconds(10);

    private const double NanosecondsPerSecond = 1e9;

    // Where the timed calls leave their results, so no call is dropped as unused.
    private static double _sink;

    /// <summary>
    /// The analytic formula per strike: <see cref="Lab12Theory.CallPrice"/> at the 141 accuracy
    /// strikes <c>S0 (0.7 + 0.005 i)</c>, elapsed / (repeats x 141), in nanoseconds.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="clock"/> or <paramref name="parameters"/> is null.</exception>
    public static double Analytic(TimeProvider clock, Lab12Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(clock);
        var theory = Lab12Theory.For(parameters);
        var strikes = new double[Lab12.AccuracyStrikeCount];
        for (var i = 0; i < strikes.Length; i++)
        {
            strikes[i] = theory.Spot * (Lab12.AccuracyLow + 0.005 * i);
        }

        var (elapsed, repeats) = Batch(clock, () =>
        {
            var sum = 0.0;
            foreach (var strike in strikes)
            {
                sum += theory.CallPrice(strike);
            }

            _sink = sum;
        });
        return elapsed / ((double)repeats * Lab12.AccuracyStrikeCount);
    }

    /// <summary>
    /// The FFT strip and the FFT per strike: <see cref="Lab12Strip.For"/>, whose construction also
    /// prices the window nodes and the 141 accuracy strikes analytically (the eager error check).
    /// The strip is elapsed / repeats minus <paramref name="analyticPerStrike"/> x (the window
    /// nodes + 141), clamped at 0; per strike it is the strip / N. In nanoseconds.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="clock"/> or <paramref name="parameters"/> is null.</exception>
    public static (double Strip, double PerStrike) Fft(
        TimeProvider clock, Lab12Parameters parameters, double analyticPerStrike)
    {
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(parameters);
        Lab12Strip? strip = null;
        var (elapsed, repeats) = Batch(clock, () => strip = Lab12Strip.For(parameters));

        var analyticChecks = strip!.LastWindowNode - strip.FirstWindowNode + 1 + Lab12.AccuracyStrikeCount;
        var net = elapsed / repeats - analyticPerStrike * analyticChecks;
        var stripTime = Math.Max(net, 0);
        return (stripTime, stripTime / strip.Count);
    }

    /// <summary>
    /// The Monte Carlo per strike: with m = min(paths, <see cref="Lab12Session.PreviewItemsPerFrame"/>),
    /// a fresh <see cref="Lab12Run.Unfilled"/> then <see cref="Lab12Run.Fill"/> to m - so the draw
    /// counts - elapsed / (repeats x m) x paths / 7, in nanoseconds. No snapshot is taken inside
    /// the timed region.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="clock"/> or <paramref name="parameters"/> is null.</exception>
    public static double MonteCarlo(TimeProvider clock, Lab12Parameters parameters, Seed seed)
    {
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(parameters);
        var paths = Math.Min(parameters.Paths, Lab12Session.PreviewItemsPerFrame);
        var (elapsed, repeats) = Batch(clock, () => _sink = Lab12Run.Unfilled(parameters, seed).Fill(paths, int.MaxValue));
        return elapsed / ((double)repeats * paths) * parameters.Paths / 7;
    }

    // Runs part until at least MinimumBatch has elapsed, at least once; the elapsed nanoseconds and
    // the number of runs.
    private static (double Elapsed, int Repeats) Batch(TimeProvider clock, Action part)
    {
        var minimum = MinimumBatch.TotalNanoseconds;
        var start = clock.GetTimestamp();
        var repeats = 0;
        double elapsed;
        do
        {
            part();
            repeats++;
            elapsed = (clock.GetTimestamp() - start) * NanosecondsPerSecond / clock.TimestampFrequency;
        }
        while (elapsed < minimum);

        return (elapsed, repeats);
    }
}
