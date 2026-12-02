using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB12's readouts (spec Q-040 copy, *Readouts*; DEC-45, DEC-54): the node and interpolated errors
// with the accuracy strikes, the K* group, the Monte Carlo price at the money against the formula,
// the "< 10⁻¹²" floor, the undefined reasons, the above-level dash and the phone strip. Snapshots
// come from real runs at the default grid with 2 000 paths.
public class Lab12ReadoutRollTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const int Paths = 2_000;
    private const int AtMoney = Lab12ReadoutRoll.AtMoneyStrikeIndex;

    private static readonly Lab12Parameters Parameters = Lab12Parameters.From(
        Lab12.Definition.Defaults().With(Lab12.PathsId, Paths).With(Lab12.IntegrandStrikeId, 1.2));

    private static Lab12Snapshot Complete(Lab12Parameters parameters) =>
        new Lab12Run(parameters, Seed.Default).Snapshot(parameters.Paths);

    // A run filled to ready paths, as a provisional frame shows it.
    private static Lab12Snapshot Partial(Lab12Parameters parameters, int ready)
    {
        var run = Lab12Run.Unfilled(parameters, Seed.Default);
        run.Fill(parameters.Paths, ready);
        return run.Provisional(parameters.Paths);
    }

    // The grid strikes in [0.7 S0, 1.4 S0], counted over the window nodes.
    private static int AccuracyStrikes(Lab12Strip strip, double spot)
    {
        var count = 0;
        for (var u = strip.FirstWindowNode; u <= strip.LastWindowNode; u++)
        {
            var strike = strip.Strike(u);
            count += strike >= 0.7 * spot && strike <= 1.4 * spot ? 1 : 0;
        }

        return count;
    }

    // Every deterministic readout of roll equals its value from strip and theory at K* = 120.
    private static void ShouldShowDeterministic(Lab12ReadoutRoll roll, Lab12Strip strip, Lab12Theory theory)
    {
        var fft = strip.PriceAt(120).Value;
        roll.Target(Lab12Readout.MaxNodeError).ShouldBe(strip.MaxNodeError.Value);
        roll.Target(Lab12Readout.AccuracyStrikes).ShouldBe(AccuracyStrikes(strip, 100));
        roll.Target(Lab12Readout.MaxInterpolatedError).ShouldBe(strip.MaxInterpolatedError.Value);
        roll.Target(Lab12Readout.KStarFormula).ShouldBe(theory.CallPrice(120));
        roll.Target(Lab12Readout.KStarFft).ShouldBe(fft);
        roll.Target(Lab12Readout.KStarDifference).ShouldBe(Math.Abs(fft - theory.CallPrice(120)));
        roll.Target(Lab12Readout.MonteCarloFormula).ShouldBe(theory.CallPrice(100));
        foreach (var readout in new[]
                 {
                     Lab12Readout.MaxNodeError, Lab12Readout.AccuracyStrikes, Lab12Readout.MaxInterpolatedError,
                     Lab12Readout.KStarFormula, Lab12Readout.KStarFft, Lab12Readout.KStarDifference,
                     Lab12Readout.MonteCarloFormula,
                 })
        {
            roll.IsProvisional(readout).ShouldBeFalse(readout.ToString());
            roll.Reason(readout).ShouldBeNull(readout.ToString());
        }
    }

    [Fact]
    public void Readouts_AreNodeAndInterpolatedErrorsKStarAndMonteCarloAtMoney()
    {
        var snapshot = Complete(Parameters);

        var roll = new Lab12ReadoutRoll(snapshot, Parameters, En.Lab12);

        ShouldShowDeterministic(roll, snapshot.Strip, snapshot.Theory);
        snapshot.Theory.McStrikes[AtMoney].ShouldBe(100);
        roll.Target(Lab12Readout.MonteCarloAtMoney).ShouldBe(snapshot.McPrices[AtMoney].Value);
        roll.Target(Lab12Readout.MonteCarloHalfWidth).ShouldBe(1.96 * snapshot.McStandardErrors[AtMoney].Value);
        roll.IsProvisional(Lab12Readout.MonteCarloAtMoney).ShouldBeFalse();
        roll.Reason(Lab12Readout.MonteCarloAtMoney).ShouldBeNull();
        roll.Target(Lab12Readout.AccuracyStrikes)!.Value.ShouldBeGreaterThan(0);
        roll.AccuracyStrikesLine(0).ShouldBe(
            En.Lab12.MaxNodeErrorStrikes((long)roll.Target(Lab12Readout.AccuracyStrikes)!.Value));
        roll.MonteCarloLine(0).ShouldBe(En.Lab12.MonteCarloValue(
            NumberFormat.Real(snapshot.McPrices[AtMoney].Value),
            NumberFormat.Real(1.96 * snapshot.McStandardErrors[AtMoney].Value)));
        roll.IntegrandStrike.ShouldBe(120);
        roll.KStarHeading.ShouldBe("At K* = 120");
        Lab12ReadoutRoll.Badge.ShouldBe(LabMeasure.Q);

        // The copy's names and tooltips.
        Lab12ReadoutRoll.Name(Lab12Readout.MaxNodeError, En.Lab12).ShouldBe("Max error at grid strikes");
        Lab12ReadoutRoll.Name(Lab12Readout.MaxInterpolatedError, En.Lab12).ShouldBe("Max error after interpolation");
        Lab12ReadoutRoll.Name(Lab12Readout.KStarFormula, En.Lab12).ShouldBe("Formula");
        Lab12ReadoutRoll.Name(Lab12Readout.KStarFft, En.Lab12).ShouldBe("FFT (interpolated)");
        Lab12ReadoutRoll.Name(Lab12Readout.KStarDifference, En.Lab12).ShouldBe("Difference");
        Lab12ReadoutRoll.Name(Lab12Readout.MonteCarloAtMoney, En.Lab12).ShouldBe("Monte Carlo at K = S₀");
        Lab12ReadoutRoll.Name(Lab12Readout.MonteCarloFormula, En.Lab12).ShouldBe("Formula");
        Lab12ReadoutRoll.Tooltip(Lab12Readout.MaxNodeError, En.Lab12).ShouldBe(En.Lab12.MaxNodeErrorTooltip);
        Lab12ReadoutRoll.Tooltip(Lab12Readout.MaxInterpolatedError, En.Lab12).ShouldBe(En.Lab12.MaxInterpolatedErrorTooltip);
        Lab12ReadoutRoll.Tooltip(Lab12Readout.MonteCarloAtMoney, En.Lab12).ShouldBe(En.Lab12.MonteCarloAtMoneyTooltip);
        Should.Throw<ArgumentOutOfRangeException>(() => Lab12ReadoutRoll.Name(Lab12Readout.MonteCarloHalfWidth, En.Lab12));

        // Set moves every readout to a new state.
        var moved = Parameters with { IntegrandMoneyness = 0.8, Paths = 1_000 };
        var next = Complete(moved);
        roll.Set(next, moved, 0, ReadoutChange.Discrete, reducedMotion: true);
        roll.Target(Lab12Readout.KStarFormula).ShouldBe(next.Theory.CallPrice(80));
        roll.Target(Lab12Readout.MonteCarloAtMoney).ShouldBe(next.McPrices[AtMoney].Value);
        roll.KStarHeading.ShouldBe("At K* = 80");
    }

    [Fact]
    public void Readouts_ErrorBelowOneEMinusTwelve_ShowsLessThanFloor()
    {
        Lab12ReadoutRoll.ErrorFloor.ShouldBe(1e-12);

        foreach (var readout in new[] { Lab12Readout.MaxNodeError, Lab12Readout.MaxInterpolatedError, Lab12Readout.KStarDifference })
        {
            Lab12ReadoutRoll.Format(readout, 4e-13).ShouldBe("< 10⁻¹²", readout.ToString());
            Lab12ReadoutRoll.Format(readout, 0).ShouldBe(Lab12Text.BelowFloor, readout.ToString());
            Lab12ReadoutRoll.Format(readout, 1e-12).ShouldBe(Lab12Text.BelowFloor, readout.ToString());
            Lab12ReadoutRoll.FormatSpoken(readout, 4e-13, En.Lab12).ShouldBe(Lab12Text.BelowFloor, readout.ToString());
            Lab12ReadoutRoll.Format(readout, 3e-12).ShouldBe(NumberFormat.Real(3e-12), readout.ToString());
            Lab12ReadoutRoll.Format(readout, 2.5e-7).ShouldBe(NumberFormat.Real(2.5e-7), readout.ToString());
        }

        // A price is never floored, and the strike count is a whole number.
        Lab12ReadoutRoll.Format(Lab12Readout.KStarFormula, 4e-13).ShouldBe(NumberFormat.Real(4e-13));
        Lab12ReadoutRoll.Format(Lab12Readout.MonteCarloAtMoney, 4e-13).ShouldBe(NumberFormat.Real(4e-13));
        Lab12ReadoutRoll.Format(Lab12Readout.AccuracyStrikes, 57).ShouldBe("57");
    }

    [Fact]
    public void Readouts_MonteCarloUndefinedBeforeFill_WithReason()
    {
        var empty = Partial(Parameters, 0);

        var roll = new Lab12ReadoutRoll(empty, Parameters, En.Lab12);

        // No path is folded: the price needs one, the half width two; the strip is shown.
        roll.Target(Lab12Readout.MonteCarloAtMoney).ShouldBeNull();
        roll.Reason(Lab12Readout.MonteCarloAtMoney).ShouldBe("Needs at least 1 path.");
        roll.IsProvisional(Lab12Readout.MonteCarloAtMoney).ShouldBeFalse();
        roll.Target(Lab12Readout.MonteCarloHalfWidth).ShouldBeNull();
        roll.Reason(Lab12Readout.MonteCarloHalfWidth).ShouldBe("Needs at least 2 paths.");
        roll.MonteCarloLine(0).ShouldBeNull();
        roll.Shown(Lab12Readout.MonteCarloAtMoney, 0).ShouldBe(new Lab12ReadoutValue(null, false, En.Lab12.NeedsOnePath));
        ShouldShowDeterministic(roll, empty.Strip, empty.Theory);

        // One path: the price is provisional, the half width still needs two paths.
        var one = Partial(Parameters, 1);
        roll.Set(one, Parameters, 0, ReadoutChange.Discrete, reducedMotion: true);

        roll.Target(Lab12Readout.MonteCarloAtMoney).ShouldBe(one.McPrices[AtMoney].Value);
        roll.IsProvisional(Lab12Readout.MonteCarloAtMoney).ShouldBeTrue();
        roll.Reason(Lab12Readout.MonteCarloAtMoney).ShouldBeNull();
        roll.Reason(Lab12Readout.MonteCarloHalfWidth).ShouldBe(En.Lab12.NeedsTwoPaths);
        roll.IsProvisional(Lab12Readout.MonteCarloHalfWidth).ShouldBeFalse();
        roll.MonteCarloLine(0).ShouldBe(NumberFormat.Real(one.McPrices[AtMoney].Value));
        roll.IsProvisional(Lab12Readout.MaxNodeError).ShouldBeFalse();
        Lab12ReadoutRoll.CanBeProvisional(Lab12Readout.MonteCarloAtMoney).ShouldBeTrue();
        Lab12ReadoutRoll.CanBeProvisional(Lab12Readout.MonteCarloFormula).ShouldBeFalse();
        Lab12ReadoutRoll.CanBeProvisional(Lab12Readout.MaxNodeError).ShouldBeFalse();
    }

    [Fact]
    public void Readouts_AboveLevelPrerender_DashWithReasonDeterministicShown()
    {
        var strip = Lab12Strip.For(Parameters);
        var theory = Lab12Theory.For(Parameters);

        var roll = Lab12ReadoutRoll.AboveLevel(Parameters, strip, En.Lab, En.Lab12);

        ShouldShowDeterministic(roll, strip, theory);
        foreach (var readout in new[] { Lab12Readout.MonteCarloAtMoney, Lab12Readout.MonteCarloHalfWidth })
        {
            roll.Target(readout).ShouldBeNull(readout.ToString());
            roll.Reason(readout).ShouldBe(En.Lab.AboveLevelReason, readout.ToString());
            roll.IsProvisional(readout).ShouldBeFalse(readout.ToString());
        }

        roll.MonteCarloLine(0).ShouldBeNull();
        Lab12ReadoutRoll.AboveLevel(Parameters, strip, En.Lab, En.Lab12, computing: true).Reason(Lab12Readout.MonteCarloAtMoney)
            .ShouldBe(En.Lab.Computing);

        // From a provisional frame back to the DEC-54 state: every mark clears.
        var shown = new Lab12ReadoutRoll(Partial(Parameters, 500), Parameters, En.Lab12);
        shown.IsProvisional(Lab12Readout.MonteCarloAtMoney).ShouldBeTrue();
        shown.SetAboveLevel(Parameters, strip, computing: true, En.Lab, 0, ReadoutChange.Discrete, reducedMotion: true);
        shown.IsProvisional(Lab12Readout.MonteCarloAtMoney).ShouldBeFalse();
        shown.Target(Lab12Readout.MonteCarloAtMoney).ShouldBeNull();
        shown.Reason(Lab12Readout.MonteCarloAtMoney).ShouldBe(En.Lab.Computing);
        ShouldShowDeterministic(shown, strip, theory);
    }

    [Fact]
    public void PhoneStrip_IsNodeErrorKStarAndMonteCarlo()
    {
        Lab12ReadoutRoll.PhoneStrip(En.Lab12).ShouldBe(
        [
            new Lab12StripEntry("Max node error", Lab12Readout.MaxNodeError, null),
            new Lab12StripEntry("At K*: FFT | formula", Lab12Readout.KStarFft, Lab12Readout.KStarFormula),
            new Lab12StripEntry("MC at S₀ | formula", Lab12Readout.MonteCarloAtMoney, Lab12Readout.MonteCarloFormula),
        ]);
    }

    // The four timings (spec Q-043, *Readouts*): "—" with the browser reason until the island hands
    // its timings over, then "—" with the settle reason until a measurement completes, then all four
    // at once; never a tween, so nothing rolls.
    [Fact]
    public void Readouts_Timings_DashWithReasonUntilMeasured()
    {
        var timingReadouts = Enum.GetValues<Lab12TimingReadout>();
        var small = Parameters with { Paths = 1_000 };
        var roll = new Lab12ReadoutRoll(Complete(small), small, En.Lab12);

        // The prerender and no script: the browser reason.
        foreach (var readout in timingReadouts)
        {
            roll.Timing(readout).ShouldBeNull(readout.ToString());
            roll.TimingReason(readout).ShouldBe(En.Lab12.TimingBrowserReason, readout.ToString());
        }

        // In the browser, shown but not measured, and while a measurement is pending: the settle reason.
        var timings = new Lab12Timings(Lab12TimingTests.Clock(10));
        roll.SetTimings(timings);
        timings.Show(small, Seed.Default);
        roll.SetTimings(timings);
        timings.Tick(16, settled: true).ShouldBeFalse();
        timings.Tick(32, settled: true).ShouldBeFalse();
        roll.SetTimings(timings);
        foreach (var readout in timingReadouts)
        {
            roll.Timing(readout).ShouldBeNull(readout.ToString());
            roll.TimingReason(readout).ShouldBe(En.Lab12.TimingSettleReason, readout.ToString());
        }

        // Measured: all four at once, with no reason, and nothing rolls.
        timings.Tick(48, settled: true).ShouldBeTrue();
        roll.SetTimings(timings);
        roll.Timing(Lab12TimingReadout.FormulaPerStrike).ShouldBe(timings.FormulaPerStrike);
        roll.Timing(Lab12TimingReadout.FftStrip).ShouldBe(timings.FftStrip);
        roll.Timing(Lab12TimingReadout.FftPerStrike).ShouldBe(timings.FftPerStrike);
        roll.Timing(Lab12TimingReadout.MonteCarloPerStrike).ShouldBe(timings.MonteCarloPerStrike);
        foreach (var readout in timingReadouts)
        {
            roll.Timing(readout).ShouldNotBeNull(readout.ToString());
            roll.TimingReason(readout).ShouldBeNull(readout.ToString());
        }

        roll.IsRolling(48).ShouldBeFalse();

        // New inputs: "—" with the settle reason again.
        timings.Show(small with { Volatility = 0.3 }, Seed.Default);
        roll.SetTimings(timings);
        roll.Timing(Lab12TimingReadout.MonteCarloPerStrike).ShouldBeNull();
        roll.TimingReason(Lab12TimingReadout.MonteCarloPerStrike).ShouldBe(En.Lab12.TimingSettleReason);

        // The names and the one tooltip (the copy's *Readouts*).
        Lab12ReadoutRoll.TimingName(Lab12TimingReadout.FormulaPerStrike, 4_096, En.Lab12).ShouldBe(En.Lab12.FormulaPerStrike);
        Lab12ReadoutRoll.TimingName(Lab12TimingReadout.FftStrip, 4_096, En.Lab12).ShouldBe(En.Lab12.FftWholeStrip(4_096));
        Lab12ReadoutRoll.TimingName(Lab12TimingReadout.FftPerStrike, 4_096, En.Lab12).ShouldBe(En.Lab12.FftPerStrike);
        Lab12ReadoutRoll.TimingName(Lab12TimingReadout.MonteCarloPerStrike, 4_096, En.Lab12).ShouldBe(En.Lab12.MonteCarloPerStrike);
        Lab12ReadoutRoll.TimingTooltip(Lab12TimingReadout.MonteCarloPerStrike, En.Lab12).ShouldBe(En.Lab12.MonteCarloPerStrikeTooltip);
        Lab12ReadoutRoll.TimingTooltip(Lab12TimingReadout.FftStrip, En.Lab12).ShouldBeNull();
    }
}
