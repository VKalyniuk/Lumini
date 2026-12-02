using System.Reflection;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB12's measurement frames (spec Q-043, *Timings*): one part per settled frame - analytic, FFT,
// Monte Carlo -, a restart on an unsettled frame or an input, no partial timing shown, and a
// measurement only when the inputs other than K* change. The clock is a substitute TimeProvider
// rising 10 ms per reading (the first test's FFT reads 1 000 ms), so every part runs once and reads it
// twice.
public class Lab12TimingsTests
{
    private static readonly Lab12Parameters Small = Lab12Parameters.From(
        Lab12.Definition.Defaults().With(Lab12.GridExponentId, 8).With(Lab12.PathsId, 2_000));

    // One part's 10 ms, in nanoseconds.
    private const double Part = 10e6;

    private static TimeProvider Clock() => Lab12TimingTests.Clock(10);

    private static int Readings(TimeProvider clock) => Lab12TimingTests.Readings(clock);

    private static void ShouldShowNothing(Lab12Timings timings)
    {
        timings.FormulaPerStrike.ShouldBeNull();
        timings.FftStrip.ShouldBeNull();
        timings.FftPerStrike.ShouldBeNull();
        timings.MonteCarloPerStrike.ShouldBeNull();
    }

    // Three settled frames from the first; the third returns true.
    private static void Measure(Lab12Timings timings, ref double timestampMs)
    {
        timings.Tick(timestampMs += 16, settled: true).ShouldBeFalse();
        timings.Tick(timestampMs += 16, settled: true).ShouldBeFalse();
        timings.Tick(timestampMs += 16, settled: true).ShouldBeTrue();
    }

    [Fact]
    public void Tick_SettledFrames_MeasuresOnePartPerFrameThenCompletes()
    {
        // The FFT part reads 1 000 ms, so its strip stays above the analytic checks taken off it.
        var clock = Substitute.For<TimeProvider>();
        clock.TimestampFrequency.Returns(1_000);
        clock.GetTimestamp().Returns(0, 10, 20, 1_020, 1_030, 1_040);
        var timings = new Lab12Timings(clock);
        timings.IsPending.ShouldBeFalse();
        timings.Tick(0, settled: true).ShouldBeFalse();
        Readings(clock).ShouldBe(0);

        timings.Show(Small, Seed.Default);
        timings.IsPending.ShouldBeTrue();
        ShouldShowNothing(timings);

        // One part per frame, each reading the clock twice; pending, so the island keeps running.
        timings.Tick(16, settled: true).ShouldBeFalse();
        Readings(clock).ShouldBe(2);
        timings.IsPending.ShouldBeTrue();
        ShouldShowNothing(timings);

        timings.Tick(32, settled: true).ShouldBeFalse();
        Readings(clock).ShouldBe(4);
        timings.IsPending.ShouldBeTrue();
        ShouldShowNothing(timings);

        timings.Tick(48, settled: true).ShouldBeTrue();
        Readings(clock).ShouldBe(6);
        timings.IsPending.ShouldBeFalse();

        // The four timings, the FFT net of the analytic checks priced at the analytic part's time.
        var analytic = Part / (1.0 * Lab12.AccuracyStrikeCount);
        var strip = Lab12Strip.For(Small);
        var fftStrip = 1e9 / 1 - analytic * (strip.LastWindowNode - strip.FirstWindowNode + 1 + Lab12.AccuracyStrikeCount);
        timings.FormulaPerStrike.ShouldBe(analytic);
        timings.FftStrip.ShouldBe(fftStrip);
        fftStrip.ShouldBeGreaterThan(0);
        timings.FftPerStrike.ShouldBe(fftStrip / strip.Count);
        timings.MonteCarloPerStrike.ShouldBe(Part / (1.0 * 2_000) * 2_000 / 7);

        // Measured: later frames measure nothing.
        timings.Tick(64, settled: true).ShouldBeFalse();
        Readings(clock).ShouldBe(6);
    }

    [Fact]
    public void Tick_UnsettledFrameOrInput_RestartsAndNoPartialShows()
    {
        var clock = Clock();
        var timings = new Lab12Timings(clock);
        var timestampMs = 0.0;
        timings.Show(Small, Seed.Default);

        // Two parts done, then an unsettled frame: they are discarded, and three settled frames
        // measure again from the analytic part.
        timings.Tick(timestampMs += 16, settled: true).ShouldBeFalse();
        timings.Tick(timestampMs += 16, settled: true).ShouldBeFalse();
        timings.Tick(timestampMs += 16, settled: false).ShouldBeFalse();
        Readings(clock).ShouldBe(4);
        timings.IsPending.ShouldBeTrue();
        ShouldShowNothing(timings);
        Measure(timings, ref timestampMs);
        Readings(clock).ShouldBe(10);
        var measured = timings.FormulaPerStrike;
        measured.ShouldNotBeNull();

        // An input: the shown timings are no longer the shown result's, so none shows.
        var sigma = Small with { Volatility = 0.3 };
        timings.Show(sigma, Seed.Default);
        timings.IsPending.ShouldBeTrue();
        ShouldShowNothing(timings);

        // Another input after one part restarts the measurement too.
        timings.Tick(timestampMs += 16, settled: true).ShouldBeFalse();
        timings.Show(sigma, new Seed(7));
        timings.Tick(timestampMs += 16, settled: true).ShouldBeFalse();
        timings.Tick(timestampMs += 16, settled: true).ShouldBeFalse();
        ShouldShowNothing(timings);
        timings.Tick(timestampMs += 16, settled: true).ShouldBeTrue();
        Readings(clock).ShouldBe(18);
        timings.IsPending.ShouldBeFalse();
        timings.FormulaPerStrike.ShouldBe(measured);
    }

    [Fact]
    public void Show_KStarMoveOnly_MeasuresNothing()
    {
        var clock = Clock();
        var timings = new Lab12Timings(clock);
        var timestampMs = 0.0;
        timings.Show(Small, Seed.Default);
        Measure(timings, ref timestampMs);
        var monteCarlo = timings.MonteCarloPerStrike;

        // A K* move keeps the timings and measures nothing.
        timings.Show(Small with { IntegrandMoneyness = 1.2 }, Seed.Default);
        timings.IsPending.ShouldBeFalse();
        timings.MonteCarloPerStrike.ShouldBe(monteCarlo);
        timings.Tick(timestampMs += 16, settled: true).ShouldBeFalse();
        Readings(clock).ShouldBe(6);

        // A K* move during a measurement does not restart it.
        timings.Show(Small with { Volatility = 0.3 }, Seed.Default);
        timings.Tick(timestampMs += 16, settled: true).ShouldBeFalse();
        timings.Show(Small with { Volatility = 0.3, IntegrandMoneyness = 0.8 }, Seed.Default);
        timings.Tick(timestampMs += 16, settled: true).ShouldBeFalse();
        timings.Tick(timestampMs += 16, settled: true).ShouldBeTrue();
        Readings(clock).ShouldBe(12);

        // Back to the inputs measured last: nothing to measure again.
        timings.Show(Small with { Volatility = 0.3, IntegrandMoneyness = 1.5 }, Seed.Default);
        timings.IsPending.ShouldBeFalse();
        timings.Tick(timestampMs += 16, settled: true).ShouldBeFalse();
        Readings(clock).ShouldBe(12);
    }

    [Fact]
    public void Timings_NotInSnapshotOrLink()
    {
        // No member of the snapshot or the result is a time.
        foreach (var type in new[] { typeof(Lab12Snapshot), typeof(Lab12Result), typeof(Lab12Parameters) })
        {
            type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .ShouldNotContain(p => p.PropertyType == typeof(TimeSpan) || p.PropertyType == typeof(TimeSpan?));
        }

        // The link of the measured inputs is the same before and after a measurement, and every key
        // is a parameter, the seed, the progress or the engine version.
        var before = LabLink.Format(Lab12.Definition, Small.ToValues(), Seed.Default, 0);
        var timings = new Lab12Timings(Clock());
        var timestampMs = 0.0;
        timings.Show(Small, Seed.Default);
        Measure(timings, ref timestampMs);
        var after = LabLink.Format(Lab12.Definition, Small.ToValues(), Seed.Default, 0);

        after.ShouldBe(before);
        foreach (var key in after.Split('&').Select(pair => pair.Split('=')[0]))
        {
            if (key is "s" or "t" or "v")
            {
                continue;
            }

            Lab12.Definition.Parameter(key).Id.ShouldBe(key);
        }
    }
}
