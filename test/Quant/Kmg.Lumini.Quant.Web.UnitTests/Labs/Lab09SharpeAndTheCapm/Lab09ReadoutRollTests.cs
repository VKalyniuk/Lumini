using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB09's readouts, their marks and LAB09-2's label from the shown snapshot (spec Q-031, *LAB09
// copy*, Readouts and *Undefined*; rule 5; DEC-45, DEC-54).
public class Lab09ReadoutRollTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private static readonly Lab09Readout[] Empirical =
    [
        Lab09Readout.BetaEstimate, Lab09Readout.BetaStandardError, Lab09Readout.AlphaEstimate,
        Lab09Readout.AlphaStandardError, Lab09Readout.AlphaT, Lab09Readout.AlphaPValue, Lab09Readout.RSquared,
    ];

    private static readonly Lab09Readout[] NeedThree =
    [
        Lab09Readout.BetaStandardError, Lab09Readout.AlphaStandardError, Lab09Readout.AlphaT, Lab09Readout.AlphaPValue,
    ];

    private static readonly Lab09Readout[] PeriodsAndTheory =
    [
        Lab09Readout.Periods, Lab09Readout.TrueBeta, Lab09Readout.TrueAlpha, Lab09Readout.TheoryRSquared,
    ];

    private static Lab09Parameters ParametersOf(params (string Id, double Value)[] values)
    {
        var parameterValues = Lab09.Definition.Defaults();
        foreach (var (id, value) in values)
        {
            parameterValues = parameterValues.With(id, value);
        }

        return Lab09Parameters.From(parameterValues);
    }

    private static Lab09Snapshot SnapshotOf(Lab09Parameters parameters, int k, uint seed = 0) =>
        new Lab09Run(parameters, seed == 0 ? Seed.Default : new Seed(seed)).Snapshot(k);

    // The first seed from 1 whose full run satisfies the condition: the engine is deterministic, so
    // the search always ends at the same seed.
    private static Lab09Snapshot FirstFull(Lab09Parameters parameters, Func<Lab09Snapshot, bool> condition)
    {
        for (var seed = 1u; seed <= 1_000; seed++)
        {
            var snapshot = SnapshotOf(parameters, parameters.Periods, seed);
            if (condition(snapshot))
            {
                return snapshot;
            }
        }

        throw new InvalidOperationException("No seed in 1..1000 satisfies the condition.");
    }

    [Fact]
    public void Readouts_AreBetaAlphaAndRSquaredAgainstTheory()
    {
        var parameters = ParametersOf((Lab09.AlphaId, 0.002));
        var snapshot = SnapshotOf(parameters, 120);

        var roll = new Lab09ReadoutRoll(snapshot, En.Lab09);

        // The periods and the theory.
        roll.Target(Lab09Readout.Periods).ShouldBe(120);
        roll.PeriodsLine(0).ShouldBe(En.Lab09.PeriodsProgress(120, 120));
        roll.TotalPeriods.ShouldBe(120);
        roll.Target(Lab09Readout.TrueBeta).ShouldBe(1.2);
        roll.Target(Lab09Readout.TrueAlpha).ShouldBe(0.002);
        roll.Target(Lab09Readout.TheoryRSquared).ShouldBe(snapshot.Theory.RSquared.Value);
        var systematic = 1.2 * 1.2 * 0.045 * 0.045;
        roll.Target(Lab09Readout.TheoryRSquared)!.Value.ShouldBe(systematic / (systematic + (0.05 * 0.05)), 1e-12);

        // The estimates, the snapshot's own.
        roll.Target(Lab09Readout.BetaEstimate).ShouldBe(snapshot.Beta.Value);
        roll.Target(Lab09Readout.BetaStandardError).ShouldBe(snapshot.BetaStandardError.Value);
        roll.Target(Lab09Readout.AlphaEstimate).ShouldBe(snapshot.Alpha.Value);
        roll.Target(Lab09Readout.AlphaStandardError).ShouldBe(snapshot.AlphaStandardError.Value);
        roll.Target(Lab09Readout.AlphaT).ShouldBe(snapshot.AlphaT.Value);
        roll.Target(Lab09Readout.AlphaPValue).ShouldBe(snapshot.AlphaPValue.Value);
        roll.Target(Lab09Readout.RSquared).ShouldBe(snapshot.RSquared.Value);
        foreach (var readout in Enum.GetValues<Lab09Readout>())
        {
            roll.Reason(readout).ShouldBeNull(readout.ToString());
            roll.IsProvisional(readout).ShouldBeFalse(readout.ToString());
        }

        // The alpha's second line.
        roll.AlphaTestLine(0).ShouldBe(En.Lab09.AlphaTest(
            NumberFormat.Real(snapshot.AlphaT.Value), NumberFormat.Real(snapshot.AlphaPValue.Value)));

        // Each estimate sits beside its theory, with the copy's names and tooltips; the alphas in percent.
        Lab09ReadoutRoll.Name(Lab09Readout.Periods, En.Lab09).ShouldBe("Periods");
        Lab09ReadoutRoll.Name(Lab09Readout.BetaEstimate, En.Lab09).ShouldBe("β̂");
        Lab09ReadoutRoll.Name(Lab09Readout.TrueBeta, En.Lab09).ShouldBe("β");
        Lab09ReadoutRoll.Name(Lab09Readout.AlphaEstimate, En.Lab09).ShouldBe("α̂");
        Lab09ReadoutRoll.Name(Lab09Readout.TrueAlpha, En.Lab09).ShouldBe("α");
        Lab09ReadoutRoll.Name(Lab09Readout.RSquared, En.Lab09).ShouldBe("R² (market share of variance)");
        Lab09ReadoutRoll.Name(Lab09Readout.TheoryRSquared, En.Lab09).ShouldBe("R²");
        Lab09ReadoutRoll.Tooltip(Lab09Readout.BetaEstimate, En.Lab09).ShouldBe("Least-squares slope with its standard error.");
        Lab09ReadoutRoll.Tooltip(Lab09Readout.TrueBeta, En.Lab09).ShouldBe("The true beta.");
        Lab09ReadoutRoll.Tooltip(Lab09Readout.TrueAlpha, En.Lab09).ShouldBe("The true alpha.");
        Lab09ReadoutRoll.Tooltip(Lab09Readout.RSquared, En.Lab09).ShouldBe(En.Lab09.RSquaredTooltip);
        Lab09ReadoutRoll.Tooltip(Lab09Readout.TheoryRSquared, En.Lab09).ShouldBe(Lab09Text.TheoryRSquaredTooltip);
        Lab09ReadoutRoll.Unit(Lab09Readout.AlphaEstimate).ShouldBe("%");
        Lab09ReadoutRoll.Unit(Lab09Readout.AlphaStandardError).ShouldBe("%");
        Lab09ReadoutRoll.Unit(Lab09Readout.TrueAlpha).ShouldBe("%");
        Lab09ReadoutRoll.Unit(Lab09Readout.BetaEstimate).ShouldBeNull();
        Lab09ReadoutRoll.Unit(Lab09Readout.RSquared).ShouldBeNull();
        Lab09ReadoutRoll.Format(Lab09Readout.TrueAlpha, 0.002).ShouldBe(NumberFormat.Real(0.2));
        Lab09ReadoutRoll.Format(Lab09Readout.TrueBeta, 1.2).ShouldBe(NumberFormat.Real(1.2));
        Lab09ReadoutRoll.Format(Lab09Readout.Periods, 120).ShouldBe("120");
        Should.Throw<ArgumentOutOfRangeException>(() => Lab09ReadoutRoll.Name(Lab09Readout.AlphaT, En.Lab09));
        Should.Throw<ArgumentOutOfRangeException>(() => Lab09ReadoutRoll.Name(Lab09Readout.BetaStandardError, En.Lab09));

        // A provisional snapshot marks the estimates only (DEC-45).
        var run = Lab09Run.Unfilled(parameters, Seed.Default);
        run.Fill(50, int.MaxValue);
        var provisional = new Lab09ReadoutRoll(run.Provisional(120), En.Lab09);
        foreach (var readout in Empirical)
        {
            provisional.IsProvisional(readout).ShouldBeTrue(readout.ToString());
            Lab09ReadoutRoll.CanBeProvisional(readout).ShouldBeTrue(readout.ToString());
        }

        foreach (var readout in PeriodsAndTheory)
        {
            provisional.IsProvisional(readout).ShouldBeFalse(readout.ToString());
            Lab09ReadoutRoll.CanBeProvisional(readout).ShouldBeFalse(readout.ToString());
        }

        provisional.Target(Lab09Readout.Periods).ShouldBe(120);
    }

    [Fact]
    public void Readouts_AlphaLabel_FollowsSignificanceAndTrueAlpha()
    {
        var zeroAlpha = ParametersOf((Lab09.PeriodsId, 24));
        var trueAlpha = ParametersOf((Lab09.AlphaId, 0.01), (Lab09.PeriodsId, 24));
        var cases = new[]
        {
            (FirstFull(zeroAlpha, s => s.AlphaSignificant == false), En.Lab09.AlphaNoiseLabel),
            (FirstFull(trueAlpha, s => s.AlphaSignificant == false), En.Lab09.AlphaMissedLabel),
            (FirstFull(trueAlpha, s => s.AlphaSignificant == true), En.Lab09.AlphaFoundLabel),
            (FirstFull(zeroAlpha, s => s.AlphaSignificant == true), En.Lab09.AlphaFalsePositiveLabel),
        };

        foreach (var (snapshot, label) in cases)
        {
            var roll = new Lab09ReadoutRoll(snapshot, En.Lab09);

            // Three lines: the value, the test, the label.
            roll.Target(Lab09Readout.AlphaEstimate).ShouldBe(snapshot.Alpha.Value);
            roll.AlphaTestLine(0).ShouldNotBeNull();
            roll.AlphaLabel.ShouldBe(label);
        }

        // Set moves the label with the values; with no significance there is none and the reason shows.
        var moving = new Lab09ReadoutRoll(cases[0].Item1, En.Lab09);
        moving.Set(cases[3].Item1, 0, ReadoutChange.Discrete, reducedMotion: true);
        moving.AlphaLabel.ShouldBe(En.Lab09.AlphaFalsePositiveLabel);

        moving.Set(SnapshotOf(zeroAlpha, 2), 16, ReadoutChange.Discrete, reducedMotion: true);

        moving.AlphaLabel.ShouldBeNull();
        moving.AlphaTestLine(16).ShouldBeNull();
        moving.Reason(Lab09Readout.AlphaT).ShouldBe("Needs at least 3 months.");
    }

    [Fact]
    public void Readouts_UndefinedReasons_NeedTwoOrThreeMonthsOrNoSpread()
    {
        var parameters = ParametersOf((Lab09.PeriodsId, 60));

        // k = 0: every estimate needs two months (the engine's one-period reason reads the same).
        var none = new Lab09ReadoutRoll(SnapshotOf(parameters, 0), En.Lab09);
        foreach (var readout in Empirical)
        {
            none.Shown(readout, 0).ShouldBe(new Lab09ReadoutValue(null, false, "Needs at least 2 months."), readout.ToString());
        }

        foreach (var readout in PeriodsAndTheory)
        {
            none.Reason(readout).ShouldBeNull(readout.ToString());
        }

        none.Target(Lab09Readout.Periods).ShouldBe(0);
        none.AlphaLabel.ShouldBeNull();

        // k = 1: the estimates need two months, the standard errors, t and p three.
        var one = new Lab09ReadoutRoll(SnapshotOf(parameters, 1), En.Lab09);
        one.Reason(Lab09Readout.BetaEstimate).ShouldBe(En.Lab09.NeedsTwoMonths);
        one.Reason(Lab09Readout.AlphaEstimate).ShouldBe(En.Lab09.NeedsTwoMonths);
        one.Reason(Lab09Readout.RSquared).ShouldBe(En.Lab09.NeedsTwoMonths);
        foreach (var readout in NeedThree)
        {
            one.Reason(readout).ShouldBe(En.Lab09.NeedsThreeMonths, readout.ToString());
        }

        // k = 2: the estimates are defined, the standard errors, t and p need three months.
        var two = new Lab09ReadoutRoll(SnapshotOf(parameters, 2), En.Lab09);
        two.Reason(Lab09Readout.BetaEstimate).ShouldBeNull();
        two.Reason(Lab09Readout.RSquared).ShouldBeNull();
        foreach (var readout in NeedThree)
        {
            two.Shown(readout, 0).ShouldBe(new Lab09ReadoutValue(null, false, "Needs at least 3 months."), readout.ToString());
        }

        // s_eps = 0: the residuals have no spread, so the alpha's t and p are undefined; its
        // standard error is 0.
        var exact = new Lab09ReadoutRoll(SnapshotOf(ParametersOf((Lab09.IdiosyncraticVolatilityId, 0), (Lab09.PeriodsId, 60)), 60), En.Lab09);
        exact.Reason(Lab09Readout.AlphaT).ShouldBe("The residuals have no spread.");
        exact.Reason(Lab09Readout.AlphaPValue).ShouldBe("The residuals have no spread.");
        exact.Target(Lab09Readout.AlphaStandardError).ShouldBe(0);
        exact.Reason(Lab09Readout.BetaEstimate).ShouldBeNull();
        exact.AlphaLabel.ShouldBeNull();
    }

    [Fact]
    public void Readouts_AssetVarianceNoSpread_NamesSampleOrTheoryCase()
    {
        var parameters = ParametersOf((Lab09.BetaId, 0), (Lab09.IdiosyncraticVolatilityId, 0), (Lab09.PeriodsId, 60));

        var roll = new Lab09ReadoutRoll(SnapshotOf(parameters, 60), En.Lab09);

        // The sample R² names the sample asset; the theory R² the theory's (beta 0 and s_eps 0).
        roll.Shown(Lab09Readout.RSquared, 0).ShouldBe(new Lab09ReadoutValue(null, false, "The asset returns have no spread."));
        roll.Shown(Lab09Readout.TheoryRSquared, 0).ShouldBe(
            new Lab09ReadoutValue(null, false, "The asset has no variance: β = 0 and s_ε = 0."));

        // Above the level the same reasons hold whatever the draws.
        var above = Lab09ReadoutRoll.AboveLevel(parameters, 60, En.Lab, En.Lab09);
        above.Reason(Lab09Readout.RSquared).ShouldBe(En.Lab09.AssetNoSpread);
        above.Reason(Lab09Readout.TheoryRSquared).ShouldBe(En.Lab09.AssetNoVariance);
        above.Reason(Lab09Readout.AlphaT).ShouldBe(En.Lab09.ResidualsNoSpread);
        above.Reason(Lab09Readout.BetaEstimate).ShouldBe(En.Lab.AboveLevelReason);
    }

    [Fact]
    public void Readouts_AlphaTooltip_SaysKMinusTwoDegreesOfFreedom()
    {
        Lab09ReadoutRoll.Tooltip(Lab09Readout.AlphaEstimate, En.Lab09).ShouldBe(
            "Least-squares intercept with its standard error, t-statistic and two-sided p-value, from Student's t "
            + "with k − 2 degrees of freedom over the k months so far.");
        Should.Throw<ArgumentOutOfRangeException>(() => Lab09ReadoutRoll.Tooltip(Lab09Readout.AlphaPValue, En.Lab09));
    }

    [Fact]
    public void Readouts_AboveLevelPrerender_DashWithReasonTheoryShown()
    {
        var parameters = ParametersOf((Lab09.AlphaId, 0.002), (Lab09.PeriodsId, 2_000));

        var roll = Lab09ReadoutRoll.AboveLevel(parameters, 2_000, En.Lab, En.Lab09);

        roll.Target(Lab09Readout.Periods).ShouldBe(2_000);
        roll.TotalPeriods.ShouldBe(2_000);
        roll.Target(Lab09Readout.TrueBeta).ShouldBe(1.2);
        roll.Target(Lab09Readout.TrueAlpha).ShouldBe(0.002);
        roll.Target(Lab09Readout.TheoryRSquared).ShouldBe(Lab09Theory.For(parameters).RSquared.Value);
        foreach (var readout in PeriodsAndTheory)
        {
            roll.Reason(readout).ShouldBeNull(readout.ToString());
        }

        foreach (var readout in Empirical)
        {
            roll.Shown(readout, 0).ShouldBe(new Lab09ReadoutValue(null, false, En.Lab.AboveLevelReason), readout.ToString());
        }

        roll.AlphaLabel.ShouldBeNull();
        roll.AlphaTestLine(0).ShouldBeNull();

        // Live before the first complete frame, "Computing…".
        var computing = Lab09ReadoutRoll.AboveLevel(parameters, 2_000, En.Lab, En.Lab09, computing: true);
        computing.Reason(Lab09Readout.BetaEstimate).ShouldBe(En.Lab.Computing);

        // A reason that holds whatever the draws comes first.
        var start = Lab09ReadoutRoll.AboveLevel(parameters, 0, En.Lab, En.Lab09);
        start.Reason(Lab09Readout.BetaEstimate).ShouldBe(En.Lab09.NeedsTwoMonths);
        start.Reason(Lab09Readout.AlphaT).ShouldBe(En.Lab09.NeedsTwoMonths);
        var two = Lab09ReadoutRoll.AboveLevel(parameters, 2, En.Lab, En.Lab09);
        two.Reason(Lab09Readout.BetaEstimate).ShouldBe(En.Lab.AboveLevelReason);
        two.Reason(Lab09Readout.AlphaStandardError).ShouldBe(En.Lab09.NeedsThreeMonths);

        // SetAboveLevel moves an existing roll there and clears its marks and label.
        var reopened = new Lab09ReadoutRoll(SnapshotOf(ParametersOf((Lab09.PeriodsId, 60)), 60), En.Lab09);
        reopened.SetAboveLevel(parameters, 2_000, computing: false, En.Lab, 0, ReadoutChange.Discrete, reducedMotion: true);
        reopened.Target(Lab09Readout.BetaEstimate).ShouldBeNull();
        reopened.Reason(Lab09Readout.BetaEstimate).ShouldBe(En.Lab.AboveLevelReason);
        reopened.AlphaLabel.ShouldBeNull();
        reopened.TotalPeriods.ShouldBe(2_000);
        Should.Throw<ArgumentOutOfRangeException>(() => Lab09ReadoutRoll.AboveLevel(parameters, 2_001, En.Lab, En.Lab09));
    }

    [Fact]
    public void Readouts_RawToggle_ChangesNoReadout()
    {
        var excess = SnapshotOf(ParametersOf((Lab09.PeriodsId, 60)), 40);
        var raw = SnapshotOf(ParametersOf((Lab09.PeriodsId, 60), (Lab09.RawId, Lab09.On)), 40);

        var excessRoll = new Lab09ReadoutRoll(excess, En.Lab09);
        var rawRoll = new Lab09ReadoutRoll(raw, En.Lab09);

        foreach (var readout in Enum.GetValues<Lab09Readout>())
        {
            rawRoll.Target(readout).ShouldBe(excessRoll.Target(readout), readout.ToString());
            rawRoll.Reason(readout).ShouldBe(excessRoll.Reason(readout), readout.ToString());
        }

        rawRoll.AlphaLabel.ShouldBe(excessRoll.AlphaLabel);
        rawRoll.AlphaTestLine(0).ShouldBe(excessRoll.AlphaTestLine(0));
    }

    [Fact]
    public void PhoneStrip_IsPeriodsBetaAndAlphaT()
    {
        Lab09ReadoutRoll.PhoneStrip(En.Lab09).ShouldBe(
        [
            new Lab09StripEntry("Periods", Lab09Readout.Periods, null),
            new Lab09StripEntry("β̂ | β", Lab09Readout.BetaEstimate, Lab09Readout.TrueBeta),
            new Lab09StripEntry("α̂ t", Lab09Readout.AlphaT, null),
        ]);
    }
}
