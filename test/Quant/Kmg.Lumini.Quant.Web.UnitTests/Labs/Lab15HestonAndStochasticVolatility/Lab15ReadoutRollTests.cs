using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB15's readouts on the Smile tab (spec Q-069 copy, *Readouts*; rules 1, 5 and 7): the
// at-the-money implied volatility at T in percent, the signed skew at T in percentage points, the
// Feller readout, the undefined reason and the phone strip. Snapshots come from real runs at the
// defaults, at try-flip-skew's rho and at a small-variance corner whose 1.1 S0 call at T 0.1 is too
// cheap for an implied volatility.
public class Lab15ReadoutRollTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private static Lab15Parameters Defaults => Lab15Parameters.From(Lab15.Definition.Defaults());

    private static Lab15Parameters With(params (string Id, double Value)[] values)
    {
        var parameters = Lab15.Definition.Defaults();
        foreach (var (id, value) in values)
        {
            parameters = parameters.With(id, value);
        }

        return Lab15Parameters.From(parameters);
    }

    private static Lab15Snapshot Complete(Lab15Parameters parameters) =>
        new Lab15Run(parameters, Seed.Default).Snapshot(Lab15Run.SmileMax);

    // A frame before any maturity item of parameters is computed: the smile and the surface are held.
    private static Lab15Snapshot Unfilled(Lab15Parameters parameters) =>
        Lab15Run.Unfilled(parameters, Seed.Default).Provisional(Lab15Run.SmileMax);

    [Fact]
    public void Readouts_AreAtmSkewAndFeller()
    {
        var snapshot = Complete(Defaults);
        var smile = snapshot.Smile.ShouldNotBeNull();

        var roll = new Lab15ReadoutRoll(snapshot, En.Lab15);

        roll.Target(Lab15Readout.AtmVolatility).ShouldBe(snapshot.Theory.AtmVolatility.Value);
        roll.Target(Lab15Readout.AtmVolatility).ShouldBe(smile.AtmVolatility.Value);
        roll.Target(Lab15Readout.Skew).ShouldBe(smile.Skew.Value);
        roll.Target(Lab15Readout.FellerLeft).ShouldBe(snapshot.Theory.FellerLeft);
        roll.Target(Lab15Readout.FellerRight).ShouldBe(snapshot.Theory.FellerRight);
        foreach (var readout in Enum.GetValues<Lab15Readout>())
        {
            roll.IsProvisional(readout).ShouldBeFalse(readout.ToString());
            roll.Reason(readout).ShouldBeNull(readout.ToString());
        }

        // The names and units of the copy; the volatility in percent, the skew in signed pp.
        Lab15ReadoutRoll.Name(Lab15Readout.AtmVolatility, En.Lab15).ShouldBe("At-the-money implied volatility (T)");
        Lab15ReadoutRoll.Name(Lab15Readout.Skew, En.Lab15).ShouldBe("Skew at T: IV(0.9 S₀) − IV(1.1 S₀)");
        Lab15ReadoutRoll.Unit(Lab15Readout.AtmVolatility, En.Lab15).ShouldBe("%");
        Lab15ReadoutRoll.Unit(Lab15Readout.Skew, En.Lab15).ShouldBe("pp");
        Lab15ReadoutRoll.Format(Lab15Readout.AtmVolatility, smile.AtmVolatility.Value)
            .ShouldBe(NumberFormat.Real(smile.AtmVolatility.Value * 100));
        smile.Skew.Value.ShouldBeGreaterThan(0);
        Lab15ReadoutRoll.Format(Lab15Readout.Skew, smile.Skew.Value).ShouldBe(NumberFormat.Real(smile.Skew.Value * 100));
        var flipped = Complete(With((Lab15.CorrelationId, 0.6))).Smile.ShouldNotBeNull().Skew.Value;
        Lab15ReadoutRoll.Format(Lab15Readout.Skew, flipped).ShouldStartWith("−");

        // A frame whose smile is not computed yet (rule 1; spec Q-071, rule 14): the Feller sides
        // come from its theory; the skew and the volatility keep their last values, marked
        // provisional, until a smile arrives.
        var dragged = With((Lab15.VolOfVolId, 0.6));
        var held = Unfilled(dragged);
        held.Smile.ShouldBeNull();
        roll.Set(held, 0, ReadoutChange.Drag, reducedMotion: true);

        roll.Target(Lab15Readout.AtmVolatility).ShouldBe(smile.AtmVolatility.Value);
        roll.IsProvisional(Lab15Readout.AtmVolatility).ShouldBeTrue();
        roll.Target(Lab15Readout.FellerRight).ShouldBe(held.Theory.FellerRight);
        held.Theory.FellerRight.ShouldBe(0.36, 1e-15);
        roll.Target(Lab15Readout.Skew).ShouldBe(smile.Skew.Value);
        roll.IsProvisional(Lab15Readout.Skew).ShouldBeTrue();
        Lab15ReadoutRoll.CanBeProvisional(Lab15Readout.Skew).ShouldBeTrue();

        var settled = Complete(dragged);
        roll.Set(settled, 0, ReadoutChange.Discrete, reducedMotion: true);

        roll.Target(Lab15Readout.Skew).ShouldBe(settled.Smile.ShouldNotBeNull().Skew.Value);
        roll.IsProvisional(Lab15Readout.Skew).ShouldBeFalse();
    }

    [Fact]
    public void Readouts_UndefinedVolatility_DashWithReason()
    {
        var corner = With(
            (Lab15.InitialVarianceId, 0.0025), (Lab15.LongRunVarianceId, 0.0025), (Lab15.MeanReversionId, 0.1),
            (Lab15.VolOfVolId, 1.5), (Lab15.CorrelationId, -0.95), (Lab15.MaturityId, 0.1));
        var snapshot = Complete(corner);
        snapshot.Smile.ShouldNotBeNull().Skew.IsDefined.ShouldBeFalse();

        var roll = new Lab15ReadoutRoll(snapshot, En.Lab15);

        roll.Target(Lab15Readout.Skew).ShouldBeNull();
        roll.Reason(Lab15Readout.Skew).ShouldBe("No implied volatility for this price.");
        roll.IsProvisional(Lab15Readout.Skew).ShouldBeFalse();
        roll.Shown(Lab15Readout.Skew, 0).ShouldBe(new Lab15ReadoutValue(null, false, En.Lab15.NoImpliedVolatilityReason));
        roll.Target(Lab15Readout.AtmVolatility).ShouldBe(snapshot.Theory.AtmVolatility.Value);
        roll.Reason(Lab15Readout.AtmVolatility).ShouldBeNull();

        // A held frame keeps an undefined skew undefined, unmarked, with its reason.
        roll.Set(Unfilled(Defaults), 0, ReadoutChange.Drag, reducedMotion: true);

        roll.Target(Lab15Readout.Skew).ShouldBeNull();
        roll.IsProvisional(Lab15Readout.Skew).ShouldBeFalse();
        roll.Reason(Lab15Readout.Skew).ShouldBe(En.Lab15.NoImpliedVolatilityReason);

        // The next complete frame defines it again and clears the reason.
        roll.Set(Complete(Defaults), 0, ReadoutChange.Discrete, reducedMotion: true);

        roll.Target(Lab15Readout.Skew).ShouldNotBeNull();
        roll.Reason(Lab15Readout.Skew).ShouldBeNull();
    }

    [Fact]
    public void Feller_HoldsAndViolatedLabels()
    {
        // The defaults: 2 x 2 x 0.04 = 0.16 against 0.3^2 = 0.09.
        var roll = new Lab15ReadoutRoll(Complete(Defaults), En.Lab15);

        roll.FellerHolds.ShouldBeTrue();
        roll.FellerLine.ShouldBe("Feller condition holds");
        roll.FellerComparison(0).ShouldBe("2κθ = 0.1600 vs ξ² = 0.09000");
        roll.FellerComparisonSpoken.ShouldBe("2κθ = 0.1600 vs ξ² = 0.09000");

        // xi 1: 0.16 against 1, a violation; the volatility readouts are unaffected (rule 5).
        var violated = Complete(With((Lab15.VolOfVolId, 1)));
        roll.Set(violated, 0, ReadoutChange.Discrete, reducedMotion: true);

        roll.FellerHolds.ShouldBeFalse();
        roll.FellerLine.ShouldBe("Feller condition violated: variance can reach 0");
        roll.FellerComparison(0).ShouldBe("2κθ = 0.1600 vs ξ² = 1.000");
        roll.Target(Lab15Readout.AtmVolatility).ShouldBe(violated.Theory.AtmVolatility.Value);
        new Lab15ReadoutRoll(violated, En.Lab15).FellerHolds.ShouldBeFalse();
    }

    [Fact]
    public void PhoneStrip_IsAtmSkewAndFeller()
    {
        Lab15ReadoutRoll.PhoneStrip(Lab15Tab.Smile, En.Lab15).ShouldBe(
        [
            new Lab15StripEntry("At-the-money implied volatility (T)", Lab15Readout.AtmVolatility),
            new Lab15StripEntry("Skew at T: IV(0.9 S₀) − IV(1.1 S₀)", Lab15Readout.Skew),
            new Lab15StripEntry(null, Lab15Readout.FellerLeft),
        ]);
    }

    // The at-the-money volatility holds on the skew's condition (spec Q-071, rule 14; DEC-590,
    // UX-43): on Smile, while a snapshot has no smile, it keeps its last value marked provisional.

    // A corner whose at-the-money implied volatility at T is undefined (Lab15PathsSnapshotTests):
    // the forward is far above S0 and the out-of-the-money put at S0 is below the price floor.
    private static Lab15Parameters NoAtmVolatility => Defaults with
    {
        Rate = 0.1, InitialVariance = 0.0025, LongRunVariance = 0.0025, MeanReversion = 0.1, VolOfVol = 0.01,
        Correlation = 0.95, Maturity = 3,
    };

    [Fact]
    public void AtmVolatility_SmileNotReady_HoldsLastValueProvisional()
    {
        var complete = Complete(Defaults);
        var last = complete.Theory.AtmVolatility.Value;
        var roll = new Lab15ReadoutRoll(complete, En.Lab15);
        roll.IsProvisional(Lab15Readout.AtmVolatility).ShouldBeFalse();

        // During a drag, and as well after a discrete change (a preset, a typed value, a release).
        foreach (var change in new[] { ReadoutChange.Drag, ReadoutChange.Discrete })
        {
            roll.Set(Unfilled(With((Lab15.VolOfVolId, 0.6), (Lab15.MaturityId, 2))), 0, change, reducedMotion: false);

            roll.Target(Lab15Readout.AtmVolatility).ShouldBe(last, change.ToString());
            roll.ValueAt(Lab15Readout.AtmVolatility, 1_000).ShouldBe(last, change.ToString());
            roll.IsProvisional(Lab15Readout.AtmVolatility).ShouldBeTrue(change.ToString());
            roll.Reason(Lab15Readout.AtmVolatility).ShouldBeNull(change.ToString());
            roll.Shown(Lab15Readout.AtmVolatility, 1_000).ShouldBe(new Lab15ReadoutValue(last, true, null), change.ToString());
        }
    }

    [Fact]
    public void AtmVolatility_HeldUndefined_KeepsReasonUnmarked()
    {
        var undefined = Complete(NoAtmVolatility);
        undefined.Theory.AtmVolatility.IsDefined.ShouldBeFalse();
        var roll = new Lab15ReadoutRoll(undefined, En.Lab15);
        roll.Reason(Lab15Readout.AtmVolatility).ShouldBe(En.Lab15.NoImpliedVolatilityReason);

        // A held frame of a state whose volatility is defined keeps the "—", its reason, no mark.
        var held = Unfilled(Defaults);
        held.Theory.AtmVolatility.IsDefined.ShouldBeTrue();
        roll.Set(held, 0, ReadoutChange.Drag, reducedMotion: true);

        roll.Shown(Lab15Readout.AtmVolatility, 0)
            .ShouldBe(new Lab15ReadoutValue(null, false, En.Lab15.NoImpliedVolatilityReason));
        roll.Shown(Lab15Readout.Skew, 0).IsProvisional.ShouldBe(roll.Target(Lab15Readout.Skew) is not null);
    }

    [Fact]
    public void AtmVolatility_NoLastValue_ShowsDashNotApprox()
    {
        var held = Unfilled(Defaults);
        held.Theory.AtmVolatility.IsDefined.ShouldBeTrue();

        var roll = new Lab15ReadoutRoll(held, En.Lab15);

        roll.Shown(Lab15Readout.AtmVolatility, 0).ShouldBe(new Lab15ReadoutValue(null, false, null));
        roll.Shown(Lab15Readout.Skew, 0).ShouldBe(new Lab15ReadoutValue(null, false, null));

        // A further held frame still has nothing to hold: "—", never "≈".
        roll.Set(Unfilled(With((Lab15.VolOfVolId, 0.6))), 0, ReadoutChange.Drag, reducedMotion: true);

        roll.Shown(Lab15Readout.AtmVolatility, 0).ShouldBe(new Lab15ReadoutValue(null, false, null));
    }

    [Fact]
    public void AtmVolatility_SmileReady_ShowsFinalValue()
    {
        var roll = new Lab15ReadoutRoll(Complete(Defaults), En.Lab15);
        var from = roll.Target(Lab15Readout.AtmVolatility).ShouldNotBeNull();
        var dragged = With((Lab15.VolOfVolId, 0.6), (Lab15.MaturityId, 2));
        roll.Set(Unfilled(dragged), 0, ReadoutChange.Drag, reducedMotion: false);
        roll.IsProvisional(Lab15Readout.AtmVolatility).ShouldBeTrue();

        // The first snapshot with a smile: the theory's value, the mark cleared, tweened to it.
        var settled = Complete(dragged);
        var final = settled.Theory.AtmVolatility.Value;
        final.ShouldBe(settled.Smile.ShouldNotBeNull().AtmVolatility.Value);
        final.ShouldNotBe(from);
        roll.Set(settled, 100, ReadoutChange.Discrete, reducedMotion: false);

        roll.Target(Lab15Readout.AtmVolatility).ShouldBe(final);
        roll.IsProvisional(Lab15Readout.AtmVolatility).ShouldBeFalse();
        roll.Reason(Lab15Readout.AtmVolatility).ShouldBeNull();
        roll.IsRolling(100).ShouldBeTrue();
        roll.ValueAt(Lab15Readout.AtmVolatility, 100_000).ShouldBe(final);
    }

    [Fact]
    public void AtmVolatility_HeldReadsNothingFromTheory()
    {
        // A held snapshot's theory has a defined volatility, yet neither the target nor the reason
        // is taken from it.
        var held = Unfilled(With((Lab15.VolOfVolId, 0.6)));
        held.Theory.AtmVolatility.IsDefined.ShouldBeTrue();

        Lab15ReadoutRoll.TargetOf(Lab15Readout.AtmVolatility, held).ShouldBeNull();
        Lab15ReadoutRoll.ReasonOf(Lab15Readout.AtmVolatility, held, En.Lab15).ShouldBeNull();
        Lab15ReadoutRoll.IsProvisionalIn(Lab15Readout.AtmVolatility, held).ShouldBeTrue();

        // Holding a defined value over a held state whose volatility is undefined: neither its
        // "—" nor its reason reaches the readout.
        var roll = new Lab15ReadoutRoll(Complete(Defaults), En.Lab15);
        var last = roll.Target(Lab15Readout.AtmVolatility).ShouldNotBeNull();
        var undefinedHeld = Unfilled(NoAtmVolatility);
        undefinedHeld.Theory.AtmVolatility.IsDefined.ShouldBeFalse();
        roll.Set(undefinedHeld, 0, ReadoutChange.Drag, reducedMotion: true);

        roll.Shown(Lab15Readout.AtmVolatility, 0).ShouldBe(new Lab15ReadoutValue(last, true, null));
    }

    [Fact]
    public void CanBeProvisional_AtmVolatility_True()
    {
        // The card and the phone strip reserve the "≈" width of both held Smile readouts (UX-41);
        // the Feller sides and the semi-closed form are never provisional.
        Lab15ReadoutRoll.CanBeProvisional(Lab15Readout.AtmVolatility).ShouldBeTrue();
        Lab15ReadoutRoll.CanBeProvisional(Lab15Readout.Skew).ShouldBeTrue();
        Lab15ReadoutRoll.CanBeProvisional(Lab15Readout.FellerLeft).ShouldBeFalse();
        Lab15ReadoutRoll.CanBeProvisional(Lab15Readout.FellerRight).ShouldBeFalse();
        Lab15ReadoutRoll.CanBeProvisional(Lab15Readout.SemiClosedPrice).ShouldBeFalse();
        Lab15ReadoutRoll.PhoneStrip(Lab15Tab.Smile, En.Lab15)
            .Where(entry => entry.Label is not null)
            .ShouldAllBe(entry => Lab15ReadoutRoll.CanBeProvisional(entry.Readout));
    }

    [Fact]
    public void AtmVolatility_PathsTab_Unchanged()
    {
        // On Paths a snapshot has no smile, yet the volatility is the theory's, live and unmarked
        // (DEC-590), at a final and at a provisional prefix.
        var final = PathsAt(Defaults, 100);
        final.Smile.ShouldBeNull();
        var parameters = OnPaths(With((Lab15.VolOfVolId, 0.6)));
        var run = Lab15Run.Unfilled(parameters, Seed.Default);
        run.Fill(parameters.Paths, 10 * Lab15.StepCount(parameters.Maturity, parameters.StepsPerYear));
        var provisional = run.Provisional(parameters.Paths);
        provisional.IsProvisional.ShouldBeTrue();

        var roll = new Lab15ReadoutRoll(final, En.Lab15);
        roll.Target(Lab15Readout.AtmVolatility).ShouldBe(final.Theory.AtmVolatility.Value);
        roll.IsProvisional(Lab15Readout.AtmVolatility).ShouldBeFalse();

        roll.Set(provisional, 0, ReadoutChange.Drag, reducedMotion: true);

        roll.Target(Lab15Readout.AtmVolatility).ShouldBe(provisional.Theory.AtmVolatility.Value);
        roll.IsProvisional(Lab15Readout.AtmVolatility).ShouldBeFalse();
        roll.Reason(Lab15Readout.AtmVolatility).ShouldBeNull();
        Lab15ReadoutRoll.IsProvisionalIn(Lab15Readout.AtmVolatility, provisional).ShouldBeFalse();
        Lab15ReadoutRoll.ReadoutsOf(Lab15Tab.Paths).ShouldNotContain(Lab15Readout.AtmVolatility);
    }

    [Fact]
    public void Feller_SmileNotReady_StaysLive()
    {
        var roll = new Lab15ReadoutRoll(Complete(Defaults), En.Lab15);
        roll.FellerHolds.ShouldBeTrue();

        // xi 1 on a held frame: the Feller sides follow the theory at once, unmarked.
        var held = Unfilled(With((Lab15.VolOfVolId, 1)));
        roll.Set(held, 0, ReadoutChange.Drag, reducedMotion: true);

        roll.Target(Lab15Readout.FellerLeft).ShouldBe(held.Theory.FellerLeft);
        roll.Target(Lab15Readout.FellerRight).ShouldBe(held.Theory.FellerRight);
        roll.IsProvisional(Lab15Readout.FellerLeft).ShouldBeFalse();
        roll.IsProvisional(Lab15Readout.FellerRight).ShouldBeFalse();
        roll.FellerHolds.ShouldBeFalse();
        roll.FellerComparison(0).ShouldBe("2κθ = 0.1600 vs ξ² = 1.000");
        roll.IsProvisional(Lab15Readout.AtmVolatility).ShouldBeTrue();
    }

    // The Paths readouts (spec Q-070 copy, *Paths readouts*; FIN-05, DEC-54, DEC-588). Runs are small
    // (100 paths, 52 steps per year, T at most 1, except the capped corner's T 3).

    private static readonly Lab15Readout[] DrawDependent =
    [
        Lab15Readout.MonteCarloPrice, Lab15Readout.StandardError, Lab15Readout.ErrorInStandardErrors, Lab15Readout.ZeroShare,
    ];

    private static Lab15Parameters OnPaths(Lab15Parameters parameters) =>
        parameters with { Tab = Lab15Tab.Paths, Paths = 100, StepsPerYear = 52 };

    private static Lab15Snapshot PathsAt(Lab15Parameters parameters, int progress) =>
        new Lab15Run(OnPaths(parameters), Seed.Default).Snapshot(progress);

    // The capped corner of Lab15TheoryTests: its check price has a positive truncation bound.
    private static Lab15Parameters Capped => Defaults with
    {
        Spot = 100, Rate = 0.03, InitialVariance = 0.0025, LongRunVariance = 0.0025, MeanReversion = 0.1,
        VolOfVol = 1.5, Correlation = -0.95, Maturity = 3,
    };

    [Fact]
    public void PathsReadouts_AreMonteCarloWithSeSemiClosedErrorInSeAndZeroShare()
    {
        var snapshot = PathsAt(With((Lab15.VolOfVolId, 1), (Lab15.MeanReversionId, 1)), 100);
        var paths = snapshot.Paths.ShouldNotBeNull();

        var roll = new Lab15ReadoutRoll(snapshot, En.Lab15);

        roll.Tab.ShouldBe(Lab15Tab.Paths);
        roll.Target(Lab15Readout.MonteCarloPrice).ShouldBe(paths.CheckEstimate.Value);
        roll.Target(Lab15Readout.StandardError).ShouldBe(paths.CheckStandardError.Value);
        roll.Target(Lab15Readout.SemiClosedPrice).ShouldBe(snapshot.Theory.CheckPrice);
        roll.Target(Lab15Readout.ErrorInStandardErrors).ShouldBe(paths.CheckErrorInStandardErrors.Value);
        roll.Target(Lab15Readout.ZeroShare).ShouldBe(paths.ZeroVarianceShare.Value);
        paths.ZeroVarianceShare.Value.ShouldBeGreaterThan(0);
        roll.Target(Lab15Readout.Skew).ShouldBeNull();
        foreach (var readout in Lab15ReadoutRoll.ReadoutsOf(Lab15Tab.Paths))
        {
            roll.IsProvisional(readout).ShouldBeFalse(readout.ToString());
            roll.Reason(readout).ShouldBeNull(readout.ToString());
        }

        // In the copy's order, the Feller readout last, in the same block.
        Lab15ReadoutRoll.ReadoutsOf(Lab15Tab.Paths).ShouldBe(
        [
            Lab15Readout.MonteCarloPrice, Lab15Readout.StandardError, Lab15Readout.SemiClosedPrice,
            Lab15Readout.ErrorInStandardErrors, Lab15Readout.ZeroShare, Lab15Readout.FellerLeft, Lab15Readout.FellerRight,
        ]);
        Lab15ReadoutRoll.Name(Lab15Readout.MonteCarloPrice, En.Lab15).ShouldBe("Monte Carlo price at K");
        Lab15ReadoutRoll.Name(Lab15Readout.StandardError, En.Lab15).ShouldBe("± SE");
        Lab15ReadoutRoll.Name(Lab15Readout.SemiClosedPrice, En.Lab15).ShouldBe("Semi-closed-form price at K");
        Lab15ReadoutRoll.Name(Lab15Readout.ErrorInStandardErrors, En.Lab15).ShouldBe("Error in standard errors");
        Lab15ReadoutRoll.Name(Lab15Readout.ZeroShare, En.Lab15).ShouldBe("Paths whose variance reached 0");
        Lab15ReadoutRoll.Tooltip(Lab15Readout.MonteCarloPrice, En.Lab15).ShouldBe(En.Lab15.MonteCarloPriceTooltip);
        Lab15ReadoutRoll.Tooltip(Lab15Readout.ErrorInStandardErrors, En.Lab15).ShouldBe(En.Lab15.ErrorInStandardErrorsTooltip);
        Lab15ReadoutRoll.Tooltip(Lab15Readout.ZeroShare, En.Lab15).ShouldBe(En.Lab15.ZeroShareTooltip);
        Lab15ReadoutRoll.Tooltip(Lab15Readout.AtmVolatility, En.Lab15).ShouldBeNull();

        // The zero share in percent; the prices and the error in standard errors as they are.
        Lab15ReadoutRoll.Unit(Lab15Readout.ZeroShare, En.Lab15).ShouldBe("%");
        Lab15ReadoutRoll.Unit(Lab15Readout.MonteCarloPrice, En.Lab15).ShouldBeNull();
        Lab15ReadoutRoll.Format(Lab15Readout.ZeroShare, 0.25).ShouldBe(NumberFormat.Real(25));
        Lab15ReadoutRoll.Format(Lab15Readout.MonteCarloPrice, 8.12345).ShouldBe(NumberFormat.Real(8.12345));

        // A prefix below the progress marks the draw-dependent readouts provisional (DEC-317).
        var parameters = OnPaths(Defaults);
        var run = Lab15Run.Unfilled(parameters, Seed.Default);
        run.Fill(parameters.Paths, 10 * Lab15.StepCount(parameters.Maturity, parameters.StepsPerYear));
        var provisional = run.Provisional(parameters.Paths);
        provisional.IsProvisional.ShouldBeTrue();
        roll.Set(provisional, 0, ReadoutChange.Discrete, reducedMotion: true);

        foreach (var readout in DrawDependent)
        {
            roll.IsProvisional(readout).ShouldBeTrue(readout.ToString());
            Lab15ReadoutRoll.CanBeProvisional(readout).ShouldBeTrue(readout.ToString());
        }

        roll.IsProvisional(Lab15Readout.FellerLeft).ShouldBeFalse();
    }

    [Fact]
    public void Check_SemiClosedFormCarriesNoErrorBar()
    {
        var parameters = OnPaths(Defaults);
        var run = Lab15Run.Unfilled(parameters, Seed.Default);
        run.Fill(parameters.Paths, 10 * Lab15.StepCount(parameters.Maturity, parameters.StepsPerYear));
        var provisional = run.Provisional(parameters.Paths);

        var roll = new Lab15ReadoutRoll(provisional, En.Lab15);

        // The semi-closed form is the theory's: never provisional, never undefined, no error of its
        // own; the one error bar is the Monte Carlo price's "± SE".
        roll.Target(Lab15Readout.SemiClosedPrice).ShouldBe(provisional.Theory.CheckPrice);
        roll.IsProvisional(Lab15Readout.SemiClosedPrice).ShouldBeFalse();
        roll.Reason(Lab15Readout.SemiClosedPrice).ShouldBeNull();
        Lab15ReadoutRoll.CanBeProvisional(Lab15Readout.SemiClosedPrice).ShouldBeFalse();
        roll.IsProvisional(Lab15Readout.MonteCarloPrice).ShouldBeTrue();
        roll.Target(Lab15Readout.StandardError).ShouldNotBeNull();

        var names = Lab15ReadoutRoll.ReadoutsOf(Lab15Tab.Paths)
            .Where(readout => readout is not (Lab15Readout.FellerLeft or Lab15Readout.FellerRight))
            .Select(readout => Lab15ReadoutRoll.Name(readout, En.Lab15))
            .ToList();
        names.Count(name => name == En.Lab15.PlusMinusStandardError).ShouldBe(1);
        names.IndexOf(En.Lab15.PlusMinusStandardError)
            .ShouldBe(names.IndexOf(En.Lab15.MonteCarloPrice) + 1);
        names.IndexOf(En.Lab15.SemiClosedPrice).ShouldBe(names.IndexOf(En.Lab15.PlusMinusStandardError) + 1);
    }

    [Fact]
    public void PathsReadouts_TruncationBoundZero_ShowsNoQuadratureLine()
    {
        var snapshot = PathsAt(Defaults, 100);
        snapshot.Theory.CheckTruncationBound.ShouldBe(0.0);

        new Lab15ReadoutRoll(snapshot, En.Lab15).QuadratureLine.ShouldBeNull();
        Lab15ReadoutRoll.QuadratureLineOf(snapshot.Theory.CheckPrice, 0, En.Lab15).ShouldBeNull();
    }

    [Fact]
    public void PathsReadouts_TruncationBoundPositive_ShowsQuadratureLineInPriceFormat()
    {
        // A bound of 0.0123 under a price of 8.755 (shown to 0.001): in the price readout's format.
        Lab15ReadoutRoll.QuadratureLineOf(8.755, 0.0123, En.Lab15)
            .ShouldBe($"Quadrature error at most {Lab15ReadoutRoll.Format(Lab15Readout.SemiClosedPrice, 0.0123)}");
        Lab15ReadoutRoll.Format(Lab15Readout.SemiClosedPrice, 0.0123).ShouldBe(NumberFormat.Real(0.0123));

        // The last digit a price of 0.1234 shows is 0.0001: a bound of 0.0002 shows there.
        Lab15ReadoutRoll.QuadratureLineOf(0.1234, 0.0002, En.Lab15).ShouldNotBeNull();

        // On Smile the line is never shown.
        new Lab15ReadoutRoll(Complete(Capped), En.Lab15).QuadratureLine.ShouldBeNull();
    }

    [Fact]
    public void PathsReadouts_TruncationBoundBelowPriceResolution_ShowsNoQuadratureLine()
    {
        // A price of 8.755 shows to 0.001: a bound that rounds to 0 there shows nothing.
        Lab15ReadoutRoll.QuadratureLineOf(8.755, 0.0004, En.Lab15).ShouldBeNull();
        Lab15ReadoutRoll.QuadratureLineOf(8.755, 0.0006, En.Lab15).ShouldNotBeNull();

        // A price of 9.9996 shows as 10.00, to 0.01.
        Lab15ReadoutRoll.QuadratureLineOf(9.9996, 0.004, En.Lab15).ShouldBeNull();
        Lab15ReadoutRoll.QuadratureLineOf(9.9996, 0.006, En.Lab15).ShouldNotBeNull();

        // The capped corner: a positive bound far below its price's last digit.
        var snapshot = PathsAt(Capped, 100);
        snapshot.Theory.CheckTruncationBound.ShouldBeGreaterThan(0.0);
        snapshot.Theory.CheckTruncationBound.ShouldBeLessThan(1e-6);
        new Lab15ReadoutRoll(snapshot, En.Lab15).QuadratureLine.ShouldBeNull();
    }

    [Fact]
    public void PathsReadouts_TruncationBoundPositive_ErrorInStandardErrorsUnchanged()
    {
        var snapshot = PathsAt(Capped, 100);
        var paths = snapshot.Paths.ShouldNotBeNull();
        snapshot.Theory.CheckTruncationBound.ShouldBeGreaterThan(0.0);

        var roll = new Lab15ReadoutRoll(snapshot, En.Lab15);

        // |Monte Carlo - semi-closed form| over the standard error, the bound neither added nor
        // subtracted (DEC-588).
        var estimate = paths.CheckEstimate.Value;
        var standardError = paths.CheckStandardError.Value;
        roll.Target(Lab15Readout.ErrorInStandardErrors).ShouldBe(paths.CheckErrorInStandardErrors.Value);
        roll.Target(Lab15Readout.ErrorInStandardErrors)
            .ShouldNotBeNull().ShouldBe(Math.Abs(estimate - snapshot.Theory.CheckPrice) / standardError, 1e-12);
        roll.Target(Lab15Readout.SemiClosedPrice).ShouldBe(snapshot.Theory.CheckPrice);
    }

    [Fact]
    public void PathsReadouts_UndefinedBeforeFill_WithReason()
    {
        // No path yet: the semi-closed form and the Feller readout are shown, the rest "—".
        var roll = new Lab15ReadoutRoll(PathsAt(Defaults, 0), En.Lab15);

        roll.Shown(Lab15Readout.MonteCarloPrice, 0).ShouldBe(new Lab15ReadoutValue(null, false, "Needs at least 1 path."));
        roll.Shown(Lab15Readout.StandardError, 0).ShouldBe(new Lab15ReadoutValue(null, false, "Needs at least 2 paths."));
        roll.Shown(Lab15Readout.ErrorInStandardErrors, 0).ShouldBe(new Lab15ReadoutValue(null, false, "Needs at least 2 paths."));
        roll.Shown(Lab15Readout.ZeroShare, 0).ShouldBe(new Lab15ReadoutValue(null, false, "Needs at least 1 path."));
        roll.Target(Lab15Readout.SemiClosedPrice).ShouldNotBeNull();
        roll.Target(Lab15Readout.FellerLeft).ShouldNotBeNull();

        // One path: the price and the share, not yet the standard error.
        roll.Set(PathsAt(Defaults, 1), 0, ReadoutChange.Discrete, reducedMotion: true);

        roll.Target(Lab15Readout.MonteCarloPrice).ShouldNotBeNull();
        roll.Reason(Lab15Readout.MonteCarloPrice).ShouldBeNull();
        roll.Reason(Lab15Readout.ZeroShare).ShouldBeNull();
        roll.Reason(Lab15Readout.StandardError).ShouldBe(En.Lab15.NeedsTwoPaths);
        roll.Reason(Lab15Readout.ErrorInStandardErrors).ShouldBe(En.Lab15.NeedsTwoPaths);

        // K at twice S0 over T 0.1: every path pays 0, so the error has no spread to be measured in.
        var deep = PathsAt(With((Lab15.CheckMoneynessId, 2), (Lab15.MaturityId, 0.1)), 100);
        deep.Paths.ShouldNotBeNull().CheckEstimate.Value.ShouldBe(0.0);
        roll.Set(deep, 0, ReadoutChange.Discrete, reducedMotion: true);

        roll.Target(Lab15Readout.ErrorInStandardErrors).ShouldBeNull();
        roll.Reason(Lab15Readout.ErrorInStandardErrors)
            .ShouldBe("The discounted payoffs have no spread: every path pays the same.");
        En.Lab15.PayoffsNoSpread.ShouldBe(En.Lab10.PayoffsNoSpread);
    }

    [Fact]
    public void PathsReadouts_AboveLevel_MonteCarloDashSemiClosedAndFellerShown()
    {
        var parameters = OnPaths(With((Lab15.VolOfVolId, 1))) with { Paths = 20_000, StepsPerYear = 504 };
        var theory = Lab15Theory.For(parameters);

        var roll = Lab15ReadoutRoll.AboveLevel(parameters, En.Lab, En.Lab15);

        roll.Tab.ShouldBe(Lab15Tab.Paths);
        foreach (var readout in DrawDependent)
        {
            roll.Shown(readout, 0).ShouldBe(new Lab15ReadoutValue(null, false, En.Lab.AboveLevelReason), readout.ToString());
        }

        roll.Target(Lab15Readout.SemiClosedPrice).ShouldBe(theory.CheckPrice);
        roll.Reason(Lab15Readout.SemiClosedPrice).ShouldBeNull();
        roll.Target(Lab15Readout.FellerLeft).ShouldBe(theory.FellerLeft);
        roll.Target(Lab15Readout.FellerRight).ShouldBe(theory.FellerRight);
        roll.FellerHolds.ShouldBeFalse();
        roll.FellerLine.ShouldBe("Feller condition violated: variance can reach 0");

        // Live, before the first complete frame: "Computing…"; a computed snapshot then replaces it.
        roll.SetAboveLevel(parameters, computing: true, En.Lab, 0, ReadoutChange.Discrete, reducedMotion: true);

        foreach (var readout in DrawDependent)
        {
            roll.Reason(readout).ShouldBe(En.Lab.Computing, readout.ToString());
        }

        roll.Set(PathsAt(Defaults, 100), 0, ReadoutChange.Discrete, reducedMotion: true);

        roll.Target(Lab15Readout.MonteCarloPrice).ShouldNotBeNull();
        roll.Reason(Lab15Readout.MonteCarloPrice).ShouldBeNull();

        // Only Paths has a work-warning level.
        Should.Throw<ArgumentException>(() => Lab15ReadoutRoll.AboveLevel(Defaults, En.Lab, En.Lab15));
    }

    [Fact]
    public void PathsReadouts_FellerUnderTheQBadge()
    {
        // One block, one Q badge on both tabs; the Feller sides close the Paths block and have no
        // name (nor badge) of their own (Q-069 P4).
        Lab15ReadoutRoll.Badge.ShouldBe(LabMeasure.Q);
        Lab15ReadoutRoll.ReadoutsOf(Lab15Tab.Paths).TakeLast(2).ShouldBe([Lab15Readout.FellerLeft, Lab15Readout.FellerRight]);
        Lab15ReadoutRoll.ReadoutsOf(Lab15Tab.Smile).TakeLast(2).ShouldBe([Lab15Readout.FellerLeft, Lab15Readout.FellerRight]);
        Should.Throw<ArgumentOutOfRangeException>(() => Lab15ReadoutRoll.Name(Lab15Readout.FellerLeft, En.Lab15));

        var roll = new Lab15ReadoutRoll(PathsAt(Defaults, 100), En.Lab15);

        roll.FellerHolds.ShouldBeTrue();
        roll.FellerLine.ShouldBe("Feller condition holds");
        roll.FellerComparison(0).ShouldBe("2κθ = 0.1600 vs ξ² = 0.09000");
    }

    [Fact]
    public void PhoneStrip_Paths_IsMonteCarloSemiClosedAndZeroShare()
    {
        // No Feller line and no quadrature line on the Paths strip (DEC-588).
        Lab15ReadoutRoll.PhoneStrip(Lab15Tab.Paths, En.Lab15).ShouldBe(
        [
            new Lab15StripEntry("Monte Carlo price at K", Lab15Readout.MonteCarloPrice),
            new Lab15StripEntry("Semi-closed-form price at K", Lab15Readout.SemiClosedPrice),
            new Lab15StripEntry("Paths whose variance reached 0", Lab15Readout.ZeroShare),
        ]);
    }
}
