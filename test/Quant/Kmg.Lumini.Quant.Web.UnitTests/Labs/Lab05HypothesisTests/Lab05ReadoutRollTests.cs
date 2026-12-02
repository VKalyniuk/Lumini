using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB05's readouts and their marks from the shown snapshot (spec Q-020, rule 5; DEC-45, DEC-54, DEC-104, DEC-120).
public class Lab05ReadoutRollTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private static readonly Lab05Readout[] Empirical =
    [
        Lab05Readout.RejectionRate, Lab05Readout.Rejections, Lab05Readout.Completed,
        Lab05Readout.FamilyRate, Lab05Readout.FamilyRejections, Lab05Readout.CompleteBlocks,
        Lab05Readout.LatestPValue,
    ];

    private static readonly Lab05Readout[] TheoryAndReplicates =
    [
        Lab05Readout.Replicates, Lab05Readout.ExpectedRejectionRate, Lab05Readout.ExpectedFamilyRate,
    ];

    private static Lab05Parameters ParametersOf(params (string Id, double Value)[] values)
    {
        var parameterValues = Lab05.Definition.Defaults();
        foreach (var (id, value) in values)
        {
            parameterValues = parameterValues.With(id, value);
        }

        return Lab05Parameters.From(parameterValues);
    }

    // Small sizes: n 10, R 200, family 20; mu0 0, sigma 1, alpha 0.05.
    private static Lab05Parameters Small(params (string Id, double Value)[] values) =>
        ParametersOf([(Lab05.ObservationsId, 10), (Lab05.ReplicatesId, 200), .. values]);

    private static Lab05Run RunOf(Lab05Parameters parameters) => new(parameters, Seed.Default);

    private static bool LatestRejected(Lab05Run run, Lab05Snapshot snapshot) => run.Test(snapshot.Prefix - 1).Rejected;

    [Fact]
    public void Readouts_RateLabelSwitchesOnIsNullTrue()
    {
        var nullRun = RunOf(Small());
        var nullSnapshot = nullRun.Snapshot(100);

        var roll = new Lab05ReadoutRoll(nullSnapshot, LatestRejected(nullRun, nullSnapshot), En.Lab05);

        roll.IsNullTrue.ShouldBeTrue();
        roll.Name(Lab05Readout.RejectionRate).ShouldBe("False rejection rate");
        roll.Tooltip(Lab05Readout.RejectionRate).ShouldBe(En.Lab05.FalseRejectionRateTooltip);
        roll.Name(Lab05Readout.ExpectedRejectionRate).ShouldBe("α");
        roll.Tooltip(Lab05Readout.ExpectedRejectionRate).ShouldBe(En.Lab05.AlphaTooltip);
        roll.Name(Lab05Readout.FamilyRate).ShouldBe("Families with a false rejection");
        roll.Name(Lab05Readout.ExpectedFamilyRate).ShouldBe("1 − (1 − α)ᵐ");
        roll.Target(Lab05Readout.ExpectedRejectionRate).ShouldBe(0.05);
        roll.Target(Lab05Readout.ExpectedFamilyRate)!.Value.ShouldBe(1 - Math.Pow(0.95, 20), 1e-12);
        roll.Strip[1].Label.ShouldBe("False rejections | α");

        // Off H0 the same readouts are named for the power, against the theory power.
        var powerRun = RunOf(Small((Lab05.MuId, 0.5)));
        var powerSnapshot = powerRun.Snapshot(100);
        roll.Set(powerSnapshot, LatestRejected(powerRun, powerSnapshot), 0, ReadoutChange.Drag, reducedMotion: false);

        roll.IsNullTrue.ShouldBeFalse();
        roll.Name(Lab05Readout.RejectionRate).ShouldBe("Empirical power");
        roll.Tooltip(Lab05Readout.RejectionRate).ShouldBe(En.Lab05.EmpiricalPowerTooltip);
        roll.Name(Lab05Readout.ExpectedRejectionRate).ShouldBe("Power");
        roll.Tooltip(Lab05Readout.ExpectedRejectionRate).ShouldBe(En.Lab05.PowerTooltip);
        roll.Name(Lab05Readout.FamilyRate).ShouldBe("Families with at least one rejection");
        roll.Name(Lab05Readout.ExpectedFamilyRate).ShouldBe("1 − (1 − power)ᵐ");
        roll.Target(Lab05Readout.ExpectedRejectionRate).ShouldBe(powerSnapshot.Theory.Power);
        roll.Target(Lab05Readout.ExpectedFamilyRate).ShouldBe(powerSnapshot.Theory.ExpectedFamilyRate);
        roll.Strip[1].Label.ShouldBe("Power | theory");

        // The names that never switch, and the DEC-54 state switching on its own parameters.
        roll.Name(Lab05Readout.Replicates).ShouldBe("Replicates");
        roll.Name(Lab05Readout.LatestPValue).ShouldBe("Latest p-value");
        Should.Throw<ArgumentOutOfRangeException>(() => roll.Name(Lab05Readout.Rejections));
        Lab05ReadoutRoll.AboveLevel(Small(), 0, En.Lab, En.Lab05).IsNullTrue.ShouldBeTrue();
        Lab05ReadoutRoll.AboveLevel(Small((Lab05.MuId, 0.5)), 0, En.Lab, En.Lab05).IsNullTrue.ShouldBeFalse();
    }

    [Fact]
    public void Readouts_RejectionsFromSnapshotOnly()
    {
        var run = RunOf(Small((Lab05.MuId, 0.3)));
        var snapshot = run.Snapshot(120);
        var rejections = Enumerable.Range(0, 120).Count(i => run.Test(i).Rejected);
        var familyRejections = Enumerable.Range(0, 6).Count(run.FamilyHasRejection);

        var roll = new Lab05ReadoutRoll(snapshot, LatestRejected(run, snapshot), En.Lab05);

        // The counts are each test's own Rejected flag, through the snapshot (R3).
        roll.Target(Lab05Readout.Rejections).ShouldBe(rejections);
        roll.Target(Lab05Readout.Rejections).ShouldBe(snapshot.Rejections);
        roll.Target(Lab05Readout.Completed).ShouldBe(120);
        roll.Target(Lab05Readout.RejectionRate).ShouldBe(snapshot.RejectionRate.Value);
        roll.Target(Lab05Readout.RejectionRate)!.Value.ShouldBe(rejections / 120.0, 1e-12);
        roll.Target(Lab05Readout.FamilyRejections).ShouldBe(familyRejections);
        roll.Target(Lab05Readout.CompleteBlocks).ShouldBe(6);
        roll.Target(Lab05Readout.FamilyRate).ShouldBe(snapshot.FamilyRate.Value);
        roll.Target(Lab05Readout.Replicates).ShouldBe(120);

        foreach (var readout in Enum.GetValues<Lab05Readout>())
        {
            roll.Reason(readout).ShouldBeNull(readout.ToString());
            roll.IsProvisional(readout).ShouldBeFalse(readout.ToString());
        }
    }

    [Fact]
    public void Readouts_LatestPValueSecondLineFromRejectedFlag()
    {
        var run = RunOf(Small((Lab05.MuId, 0.3)));
        var snapshot = run.Snapshot(50);
        var latest = run.Test(49);

        var roll = new Lab05ReadoutRoll(snapshot, latest.Rejected, En.Lab05);

        roll.Target(Lab05Readout.LatestPValue).ShouldBe(latest.PValue);
        roll.Target(Lab05Readout.LatestPValue).ShouldBe(snapshot.LatestPValue.Value);
        roll.Decision.ShouldBe(latest.Rejected ? "Rejected" : "Not rejected");

        // The line is the flag the caller passes, never re-derived from p < alpha.
        new Lab05ReadoutRoll(snapshot, latestRejected: true, En.Lab05).Decision.ShouldBe("Rejected");
        new Lab05ReadoutRoll(snapshot, latestRejected: false, En.Lab05).Decision.ShouldBe("Not rejected");
        new Lab05ReadoutRoll(snapshot, latestRejected: null, En.Lab05).Decision.ShouldBeNull();

        // Not shown at r = 0, even with a flag; Set moves it with the value.
        roll.Set(run.Snapshot(0), latestRejected: true, 0, ReadoutChange.Discrete, reducedMotion: true);
        roll.Decision.ShouldBeNull();
        roll.Target(Lab05Readout.LatestPValue).ShouldBeNull();
    }

    [Fact]
    public void Readouts_PValueBelowFloor_IsLessThanOneEMinus99()
    {
        // Delta = sqrt(25) * 0.5 / 0.1 = 25, so every p is about 1e-137.
        var parameters = ParametersOf((Lab05.MuId, 0.5), (Lab05.SigmaId, 0.1), (Lab05.ReplicatesId, 20));
        var run = RunOf(parameters);
        var snapshot = run.Snapshot(20);

        var roll = new Lab05ReadoutRoll(snapshot, LatestRejected(run, snapshot), En.Lab05);

        var p = roll.Target(Lab05Readout.LatestPValue)!.Value;
        p.ShouldBeLessThan(Lab05Text.PValueFloor);
        Lab05ReadoutRoll.Format(Lab05Readout.LatestPValue, p, En.Lab05).ShouldBe("< 1e−99");
        Lab05ReadoutRoll.FormatSpoken(Lab05Readout.LatestPValue, p, En.Lab05).ShouldStartWith("less than ");
        Lab05ReadoutRoll.FormatSpoken(Lab05Readout.LatestPValue, p, En.Lab05).ShouldNotContain("1e");
        Lab05ReadoutRoll.Format(Lab05Readout.LatestPValue, 0, En.Lab05).ShouldBe("< 1e−99");
        roll.Decision.ShouldBe("Rejected");

        // At and above the floor the p-value is a number, 4 significant digits.
        Lab05ReadoutRoll.Format(Lab05Readout.LatestPValue, 1e-99, En.Lab05).ShouldBe(NumberFormat.Real(1e-99));
        Lab05ReadoutRoll.Format(Lab05Readout.LatestPValue, 0.3711, En.Lab05).ShouldBe(NumberFormat.Real(0.3711));
        Lab05ReadoutRoll.Format(Lab05Readout.RejectionRate, 1e-120, En.Lab05).ShouldBe(NumberFormat.Real(1e-120));
        Lab05ReadoutRoll.Format(Lab05Readout.Rejections, 48, En.Lab05).ShouldBe("48");
    }

    [Fact]
    public void Readouts_FamilyRateUndefinedBelowM()
    {
        var run = RunOf(Small());
        var family = new[] { Lab05Readout.FamilyRate, Lab05Readout.FamilyRejections, Lab05Readout.CompleteBlocks };

        var below = new Lab05ReadoutRoll(run.Snapshot(19), LatestRejected(run, run.Snapshot(19)), En.Lab05);
        foreach (var readout in family)
        {
            below.Shown(readout, 0).ShouldBe(
                new Lab05ReadoutValue(null, false, "Needs at least 20 replicates for one family."), readout.ToString());
        }

        // The rate per test is already defined; its theory always is.
        below.Target(Lab05Readout.RejectionRate).ShouldNotBeNull();
        below.Target(Lab05Readout.ExpectedFamilyRate).ShouldNotBeNull();

        // From m replicates, one complete family.
        var one = new Lab05ReadoutRoll(run.Snapshot(20), LatestRejected(run, run.Snapshot(20)), En.Lab05);
        foreach (var readout in family)
        {
            one.Target(readout).ShouldNotBeNull(readout.ToString());
            one.Reason(readout).ShouldBeNull(readout.ToString());
        }

        one.Target(Lab05Readout.CompleteBlocks).ShouldBe(1);

        // At m = 1 the reason names one replicate.
        var single = new Lab05ReadoutRoll(RunOf(Small((Lab05.FamilySizeId, 1))).Snapshot(0), null, En.Lab05);
        single.Reason(Lab05Readout.FamilyRate).ShouldBe("Needs at least 1 replicate for one family.");
    }

    [Fact]
    public void Readouts_AtZeroReplicates_UndefinedNeedingOne()
    {
        var none = new Lab05ReadoutRoll(RunOf(Small()).Snapshot(0), null, En.Lab05);

        foreach (var readout in new[]
                 {
                     Lab05Readout.RejectionRate, Lab05Readout.Rejections, Lab05Readout.Completed, Lab05Readout.LatestPValue,
                 })
        {
            none.Shown(readout, 0).ShouldBe(
                new Lab05ReadoutValue(null, false, "Needs at least 1 replicate."), readout.ToString());
        }

        none.Reason(Lab05Readout.FamilyRate).ShouldBe("Needs at least 20 replicates for one family.");
        none.Decision.ShouldBeNull();
        none.Target(Lab05Readout.Replicates).ShouldBe(0);
        foreach (var readout in TheoryAndReplicates)
        {
            none.Target(readout).ShouldNotBeNull(readout.ToString());
            none.Reason(readout).ShouldBeNull(readout.ToString());
        }

        // From 1 replicate the rate, its counts and the p-value are defined.
        var run = RunOf(Small());
        var one = new Lab05ReadoutRoll(run.Snapshot(1), LatestRejected(run, run.Snapshot(1)), En.Lab05);
        foreach (var readout in new[]
                 {
                     Lab05Readout.RejectionRate, Lab05Readout.Rejections, Lab05Readout.Completed, Lab05Readout.LatestPValue,
                 })
        {
            one.Target(readout).ShouldNotBeNull(readout.ToString());
            one.Reason(readout).ShouldBeNull(readout.ToString());
        }

        one.Target(Lab05Readout.Completed).ShouldBe(1);
        one.Decision.ShouldNotBeNull();
    }

    [Fact]
    public void Readouts_Provisional_MarksEmpiricalValuesOnly()
    {
        var parameters = Small();
        var run = Lab05Run.Unfilled(parameters, Seed.Default);
        run.Fill(40, int.MaxValue);
        var provisional = run.Provisional(150);
        provisional.IsProvisional.ShouldBeTrue();

        var roll = new Lab05ReadoutRoll(provisional, run.Test(39).Rejected, En.Lab05);

        foreach (var readout in Empirical)
        {
            roll.Target(readout).ShouldNotBeNull(readout.ToString());
            roll.IsProvisional(readout).ShouldBeTrue(readout.ToString());
            Lab05ReadoutRoll.CanBeProvisional(readout).ShouldBeTrue(readout.ToString());
        }

        foreach (var readout in TheoryAndReplicates)
        {
            roll.IsProvisional(readout).ShouldBeFalse(readout.ToString());
            Lab05ReadoutRoll.CanBeProvisional(readout).ShouldBeFalse(readout.ToString());
        }

        // The empirical values are at the prefix; Replicates at the progress.
        var final40 = RunOf(parameters).Snapshot(40);
        roll.Target(Lab05Readout.RejectionRate).ShouldBe(final40.RejectionRate.Value);
        roll.Target(Lab05Readout.LatestPValue).ShouldBe(final40.LatestPValue.Value);
        roll.Target(Lab05Readout.Completed).ShouldBe(40);
        roll.Target(Lab05Readout.CompleteBlocks).ShouldBe(2);
        roll.Target(Lab05Readout.Replicates).ShouldBe(150);

        // An undefined value is never marked: a provisional frame with nothing ready shows "—".
        var dashes = new Lab05ReadoutRoll(Lab05Run.Unfilled(parameters, Seed.Default).Provisional(150), null, En.Lab05);
        foreach (var readout in Empirical)
        {
            dashes.Target(readout).ShouldBeNull(readout.ToString());
            dashes.IsProvisional(readout).ShouldBeFalse(readout.ToString());
        }

        // The first complete snapshot clears every mark in the same set.
        run.Fill(150, int.MaxValue);
        roll.Set(run.Snapshot(150), run.Test(149).Rejected, 0, ReadoutChange.Drag, reducedMotion: false);
        foreach (var readout in Enum.GetValues<Lab05Readout>())
        {
            roll.IsProvisional(readout).ShouldBeFalse(readout.ToString());
        }

        roll.Target(Lab05Readout.Completed).ShouldBe(150);
    }

    [Fact]
    public void Readouts_AboveLevelPrerender_DashWithReasonTheoryShown()
    {
        // The roll takes the DEC-54 state from its caller; the level itself is the session's.
        var parameters = ParametersOf((Lab05.MuId, 0.2), (Lab05.ObservationsId, 200), (Lab05.ReplicatesId, 2_000));
        var theory = Lab05Theory.For(parameters);

        var roll = Lab05ReadoutRoll.AboveLevel(parameters, 2_000, En.Lab, En.Lab05);

        foreach (var readout in Empirical)
        {
            roll.Shown(readout, 0).ShouldBe(new Lab05ReadoutValue(null, false, En.Lab.AboveLevelReason), readout.ToString());
        }

        roll.Decision.ShouldBeNull();
        roll.Target(Lab05Readout.Replicates).ShouldBe(2_000);
        roll.Target(Lab05Readout.ExpectedRejectionRate).ShouldBe(theory.ExpectedRejectionRate);
        roll.Target(Lab05Readout.ExpectedFamilyRate).ShouldBe(theory.ExpectedFamilyRate);
        foreach (var readout in TheoryAndReplicates)
        {
            roll.Reason(readout).ShouldBeNull(readout.ToString());
            roll.IsProvisional(readout).ShouldBeFalse(readout.ToString());
        }

        // Live, until the first complete frame, the reason is "Computing…"; at every progress, 0 included.
        foreach (var progress in new[] { 0, 2, 2_000 })
        {
            var live = Lab05ReadoutRoll.AboveLevel(parameters, progress, En.Lab, En.Lab05, computing: true);
            foreach (var readout in Empirical)
            {
                live.Shown(readout, 0).ShouldBe(new Lab05ReadoutValue(null, false, En.Lab.Computing), $"{readout} at {progress}");
            }

            live.Target(Lab05Readout.Replicates).ShouldBe(progress);
        }

        // SetAboveLevel brings a roll back to the same state.
        var run = RunOf(Small());
        var reopened = new Lab05ReadoutRoll(run.Snapshot(10), run.Test(9).Rejected, En.Lab05);
        reopened.SetAboveLevel(parameters, 2_000, computing: false, En.Lab, 0, ReadoutChange.Discrete, reducedMotion: true);
        foreach (var readout in Enum.GetValues<Lab05Readout>())
        {
            reopened.Shown(readout, 0).ShouldBe(roll.Shown(readout, 0), readout.ToString());
        }

        reopened.Decision.ShouldBeNull();
        reopened.IsNullTrue.ShouldBeFalse();
        Should.Throw<ArgumentOutOfRangeException>(() => Lab05ReadoutRoll.AboveLevel(parameters, 2_001, En.Lab, En.Lab05));
    }

    [Fact]
    public void PhoneStrip_IsReplicatesRateFamilies()
    {
        Lab05ReadoutRoll.PhoneStrip(isNullTrue: true, En.Lab05).ShouldBe(
        [
            new Lab05StripEntry("Replicates", Lab05Readout.Replicates, null),
            new Lab05StripEntry("False rejections | α", Lab05Readout.RejectionRate, Lab05Readout.ExpectedRejectionRate),
            new Lab05StripEntry("Families | theory", Lab05Readout.FamilyRate, Lab05Readout.ExpectedFamilyRate),
        ]);
        Lab05ReadoutRoll.PhoneStrip(isNullTrue: false, En.Lab05).ShouldBe(
        [
            new Lab05StripEntry("Replicates", Lab05Readout.Replicates, null),
            new Lab05StripEntry("Power | theory", Lab05Readout.RejectionRate, Lab05Readout.ExpectedRejectionRate),
            new Lab05StripEntry("Families | theory", Lab05Readout.FamilyRate, Lab05Readout.ExpectedFamilyRate),
        ]);
    }
}
