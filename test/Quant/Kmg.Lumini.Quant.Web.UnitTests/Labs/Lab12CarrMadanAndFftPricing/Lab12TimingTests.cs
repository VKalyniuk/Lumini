using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB12's three timed parts (spec Q-043, *Timings*) over a substitute TimeProvider whose
// timestamps rise by a fixed step in milliseconds: each part repeats until 10 ms have elapsed, at
// least once, and divides as the spec says, in nanoseconds.
public class Lab12TimingTests
{
    private static readonly Lab12Parameters Small = Lab12Parameters.From(
        Lab12.Definition.Defaults().With(Lab12.GridExponentId, 8).With(Lab12.PathsId, 2_000));

    // A clock reading 0, step, 2 step, ... milliseconds; the frequency is stubbed, since an
    // unstubbed one is 0.
    internal static TimeProvider Clock(long stepMs)
    {
        var clock = Substitute.For<TimeProvider>();
        clock.TimestampFrequency.Returns(1_000);
        var now = -stepMs;
        clock.GetTimestamp().Returns(_ => now += stepMs);
        return clock;
    }

    internal static int Readings(TimeProvider clock) =>
        clock.ReceivedCalls().Count(c => c.GetMethodInfo().Name == nameof(TimeProvider.GetTimestamp));

    [Fact]
    public void Analytic_RepeatsUntilTenMillisecondsAndDividesPerStrike()
    {
        // 4 ms per repeat: 4 and 8 are short of 10, 12 is not - three repeats of 141 strikes.
        var clock = Clock(4);

        var perStrike = Lab12Timing.Analytic(clock, Small);

        perStrike.ShouldBe(12e6 / (3.0 * Lab12.AccuracyStrikeCount));
        Readings(clock).ShouldBe(4);

        // A repeat longer than the batch still runs once.
        var slow = Clock(25);
        Lab12Timing.Analytic(slow, Small).ShouldBe(25e6 / (1.0 * Lab12.AccuracyStrikeCount));
        Readings(slow).ShouldBe(2);
    }

    [Fact]
    public void Fft_StripTimeExcludesAnalyticChecks_PerStrikeIsStripOverN()
    {
        var strip = Lab12Strip.For(Small);
        var checks = strip.LastWindowNode - strip.FirstWindowNode + 1 + Lab12.AccuracyStrikeCount;
        var analytic = 1_000.0;
        var clock = Clock(5);

        var (stripTime, perStrike) = Lab12Timing.Fft(clock, Small, analytic);

        // 5 ms per repeat: two repeats; the window nodes and the 141 accuracy strikes priced
        // analytically come off the strip.
        var expected = 10e6 / 2 - analytic * checks;
        stripTime.ShouldBe(expected);
        stripTime.ShouldBeLessThan(5e6);
        perStrike.ShouldBe(expected / 256);
        Readings(clock).ShouldBe(3);

        // Analytic checks that would take longer than the strip clamp it at 0.
        var (clamped, clampedPerStrike) = Lab12Timing.Fft(Clock(10), Small, 1e6);
        clamped.ShouldBe(0);
        clampedPerStrike.ShouldBe(0);
    }

    [Fact]
    public void MonteCarlo_IsFreshFillPerPathScaledToPaths_OverSeven()
    {
        // Below the preview cap every path is filled: 4 ms per fresh fill of 2 000 paths, three
        // fills; per path, times the 2 000 paths, over seven strikes.
        var clock = Clock(4);
        Lab12Timing.MonteCarlo(clock, Small, Seed.Default)
            .ShouldBe(12e6 / (3.0 * 2_000) * 2_000 / 7);
        Readings(clock).ShouldBe(4);

        // Above it only the preview cap is filled, and the time per path is scaled to all paths.
        var many = Small with { Paths = 50_000 };
        Lab12Timing.MonteCarlo(Clock(10), many, Seed.Default)
            .ShouldBe(10e6 / (1.0 * Lab12Session.PreviewItemsPerFrame) * 50_000 / 7);
    }
}
