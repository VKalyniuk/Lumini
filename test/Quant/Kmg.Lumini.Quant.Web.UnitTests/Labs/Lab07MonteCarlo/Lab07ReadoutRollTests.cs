using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB07's readouts and their marks from the shown snapshot (spec Q-024, rule 5; DEC-45, DEC-54, DEC-158, DEC-167).
public class Lab07ReadoutRollTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private static readonly Lab07Readout[] Empirical =
    [
        Lab07Readout.Hits, Lab07Readout.HitsOutOf, Lab07Readout.Estimate, Lab07Readout.Error, Lab07Readout.Spread,
    ];

    private static readonly Lab07Readout[] TheoryAndPoints =
    [
        Lab07Readout.Points, Lab07Readout.Pi, Lab07Readout.StandardError, Lab07Readout.SpreadTheory,
    ];

    // Small sizes: N 200, R 4 unless given.
    private static Lab07Parameters Small(
        Lab07Estimator estimator = Lab07Estimator.HitOrMiss, int points = 200, int replicates = 4) =>
        new(points, estimator, replicates);

    private static Lab07Run RunOf(Lab07Parameters parameters) => new(parameters, Seed.Default);

    [Fact]
    public void Readouts_HitsOnlyUnderHitOrMiss()
    {
        var hitOrMiss = Small();
        var snapshot = RunOf(hitOrMiss).Snapshot(150);

        var roll = new Lab07ReadoutRoll(snapshot, hitOrMiss, En.Lab07);

        roll.ShowsHits.ShouldBeTrue();
        roll.HitsLine(0).ShouldBe(En.Lab07.HitsLine(snapshot.Hits, 150));
        Lab07ReadoutRoll.Name(Lab07Readout.Hits, En.Lab07).ShouldBe("Hits");
        Lab07ReadoutRoll.Tooltip(Lab07Readout.Hits, En.Lab07).ShouldBe(En.Lab07.HitsTooltip);
        Should.Throw<ArgumentOutOfRangeException>(() => Lab07ReadoutRoll.Name(Lab07Readout.HitsOutOf, En.Lab07));

        // Under mean value the row is absent: no hits line.
        var meanValue = Small(Lab07Estimator.MeanValue);
        var mean = new Lab07ReadoutRoll(RunOf(meanValue).Snapshot(150), meanValue, En.Lab07);
        mean.ShowsHits.ShouldBeFalse();
        mean.HitsLine(0).ShouldBeNull();

        // A switch moves the row in the same set.
        roll.Set(RunOf(meanValue).Snapshot(150), meanValue, 0, ReadoutChange.Discrete, reducedMotion: true);
        roll.ShowsHits.ShouldBeFalse();
        roll.HitsLine(0).ShouldBeNull();
        Lab07ReadoutRoll.AboveLevel(meanValue, 100, En.Lab, En.Lab07).ShowsHits.ShouldBeFalse();
        Lab07ReadoutRoll.AboveLevel(hitOrMiss, 100, En.Lab, En.Lab07).ShowsHits.ShouldBeTrue();
    }

    [Fact]
    public void Readouts_CountersFromSnapshotOnly()
    {
        var parameters = Small(points: 300);
        var run = RunOf(parameters);
        var snapshot = run.Snapshot(120);
        var inside = Enumerable.Range(0, 120).Count(i => run.Point(i).Hit);

        var roll = new Lab07ReadoutRoll(snapshot, parameters, En.Lab07);

        // k and the hits are the snapshot's, N the parameters'.
        roll.Target(Lab07Readout.Points).ShouldBe(snapshot.Progress);
        roll.Target(Lab07Readout.Hits).ShouldBe(snapshot.Hits);
        roll.Target(Lab07Readout.Hits).ShouldBe(inside);
        roll.Target(Lab07Readout.HitsOutOf).ShouldBe(snapshot.Points);
        roll.TotalPoints.ShouldBe(300);
        roll.Target(Lab07Readout.Estimate).ShouldBe(snapshot.Estimate.Value);
        roll.Target(Lab07Readout.Estimate)!.Value.ShouldBe(4.0 * inside / 120, 1e-12);
        roll.Target(Lab07Readout.Error).ShouldBe(snapshot.AbsoluteError.Value);
        roll.Target(Lab07Readout.Spread).ShouldBe(snapshot.ReplicateStandardDeviation.Value);
        roll.Target(Lab07Readout.Pi).ShouldBe(Math.PI);
        foreach (var readout in Enum.GetValues<Lab07Readout>())
        {
            roll.Reason(readout).ShouldBeNull(readout.ToString());
            roll.IsProvisional(readout).ShouldBeFalse(readout.ToString());
        }

        Lab07ReadoutRoll.Format(Lab07Readout.Points, 1_200).ShouldBe(NumberFormat.Integer(1_200));
    }

    [Fact]
    public void Readouts_AtZeroPoints_UndefinedNeedingOne()
    {
        var parameters = Small();
        var roll = new Lab07ReadoutRoll(RunOf(parameters).Snapshot(0), parameters, En.Lab07);

        foreach (var readout in Empirical)
        {
            roll.Shown(readout, 0).ShouldBe(new Lab07ReadoutValue(null, false, "Needs at least 1 point."), readout.ToString());
        }

        // No hits line at k = 0; Points and π are defined.
        roll.HitsLine(0).ShouldBeNull();
        roll.Target(Lab07Readout.Points).ShouldBe(0);
        roll.Target(Lab07Readout.Pi).ShouldBe(Math.PI);
    }

    [Fact]
    public void Readouts_OneReplicate_SpreadNeedsTwo()
    {
        var parameters = Small(replicates: 1);
        var roll = new Lab07ReadoutRoll(RunOf(parameters).Snapshot(50), parameters, En.Lab07);

        roll.Shown(Lab07Readout.Spread, 0).ShouldBe(new Lab07ReadoutValue(null, false, "Needs at least 2 replicates."));

        // The estimate, the error, the hits and the theory are defined with one replicate.
        roll.Target(Lab07Readout.Estimate).ShouldNotBeNull();
        roll.Target(Lab07Readout.Error).ShouldNotBeNull();
        roll.Target(Lab07Readout.Hits).ShouldNotBeNull();
        roll.Target(Lab07Readout.SpreadTheory).ShouldNotBeNull();
    }

    [Fact]
    public void Readouts_AtZeroPointsOneReplicate_SpreadNeedsOnePoint()
    {
        var parameters = Small(replicates: 1);
        var roll = new Lab07ReadoutRoll(RunOf(parameters).Snapshot(0), parameters, En.Lab07);

        // k = 0 takes precedence over R = 1.
        roll.Reason(Lab07Readout.Spread).ShouldBe("Needs at least 1 point.");
        foreach (var readout in Empirical)
        {
            roll.Reason(readout).ShouldBe(En.Lab07.NeedsOnePoint, readout.ToString());
        }
    }

    [Fact]
    public void Readouts_StandardErrorIsTheorySelectedEstimator()
    {
        foreach (var estimator in Enum.GetValues<Lab07Estimator>())
        {
            var parameters = Small(estimator);
            var run = Lab07Run.Unfilled(parameters, Seed.Default);
            run.Fill(40, int.MaxValue);
            var provisional = run.Provisional(160);

            var roll = new Lab07ReadoutRoll(provisional, parameters, En.Lab07);

            // At the progress, 160, for the selected estimator - never the snapshot's, at the prefix.
            var variance = estimator == Lab07Estimator.MeanValue ? Lab07Theory.MeanValueVariance : Lab07Theory.HitVariance;
            roll.Target(Lab07Readout.StandardError)!.Value.ShouldBe(Math.Sqrt(variance / 160), 1e-15, estimator.ToString());
            roll.Target(Lab07Readout.SpreadTheory).ShouldBe(roll.Target(Lab07Readout.StandardError));
            roll.Target(Lab07Readout.StandardError).ShouldNotBe(provisional.StandardError.Value);
        }

        Lab07ReadoutRoll.Name(Lab07Readout.StandardError, En.Lab07).ShouldBe("Standard error √(v/k)");
        Lab07ReadoutRoll.Name(Lab07Readout.SpreadTheory, En.Lab07).ShouldBe("√(v/k)");
    }

    [Fact]
    public void Readouts_Provisional_TheoryAndPointsAtProgress()
    {
        var parameters = Small();
        var run = Lab07Run.Unfilled(parameters, Seed.Default);
        run.Fill(30, int.MaxValue);
        var provisional = run.Provisional(80);
        provisional.Prefix.ShouldBe(30);

        var roll = new Lab07ReadoutRoll(provisional, parameters, En.Lab07);

        // Points and every theory value at the progress, 80, and never marked.
        var theory = Lab07Theory.For(parameters);
        roll.Target(Lab07Readout.Points).ShouldBe(80);
        roll.Target(Lab07Readout.StandardError).ShouldBe(theory.StandardErrorAt(80).Value);
        roll.Target(Lab07Readout.SpreadTheory).ShouldBe(theory.StandardErrorAt(80).Value);
        foreach (var readout in TheoryAndPoints)
        {
            roll.IsProvisional(readout).ShouldBeFalse(readout.ToString());
            Lab07ReadoutRoll.CanBeProvisional(readout).ShouldBeFalse(readout.ToString());
        }

        // The empirical values at the prefix, 30, marked.
        var final30 = RunOf(parameters).Snapshot(30);
        roll.Target(Lab07Readout.Estimate).ShouldBe(final30.Estimate.Value);
        roll.Target(Lab07Readout.Error).ShouldBe(final30.AbsoluteError.Value);
        roll.Target(Lab07Readout.Spread).ShouldBe(final30.ReplicateStandardDeviation.Value);
        foreach (var readout in Empirical)
        {
            roll.IsProvisional(readout).ShouldBeTrue(readout.ToString());
            Lab07ReadoutRoll.CanBeProvisional(readout).ShouldBeTrue(readout.ToString());
        }

        // The first complete snapshot clears every mark in the same set.
        run.Fill(80, int.MaxValue);
        roll.Set(run.Snapshot(80), parameters, 0, ReadoutChange.Drag, reducedMotion: false);
        foreach (var readout in Enum.GetValues<Lab07Readout>())
        {
            roll.IsProvisional(readout).ShouldBeFalse(readout.ToString());
        }
    }

    [Fact]
    public void Readouts_Provisional_HitsLineAtPrefix()
    {
        var parameters = Small();
        var run = Lab07Run.Unfilled(parameters, Seed.Default);
        run.Fill(30, int.MaxValue);
        var provisional = run.Provisional(80);
        var final30 = RunOf(parameters).Snapshot(30);

        var roll = new Lab07ReadoutRoll(provisional, parameters, En.Lab07);

        // Both numbers at the prefix, so the line agrees with pi-hat = 4 Hits / Points.
        roll.Target(Lab07Readout.Hits).ShouldBe(final30.Hits);
        roll.Target(Lab07Readout.HitsOutOf).ShouldBe(30);
        roll.HitsLine(0).ShouldBe(En.Lab07.HitsLine(final30.Hits, 30));
        (4.0 * roll.Target(Lab07Readout.Hits)!.Value / roll.Target(Lab07Readout.HitsOutOf)!.Value)
            .ShouldBe(roll.Target(Lab07Readout.Estimate)!.Value, 1e-12);
        roll.IsProvisional(Lab07Readout.Hits).ShouldBeTrue();
        roll.IsProvisional(Lab07Readout.HitsOutOf).ShouldBeTrue();

        // A provisional frame with nothing ready shows "—", unmarked.
        var dashes = new Lab07ReadoutRoll(Lab07Run.Unfilled(parameters, Seed.Default).Provisional(80), parameters, En.Lab07);
        dashes.HitsLine(0).ShouldBeNull();
        dashes.Shown(Lab07Readout.Hits, 0).ShouldBe(new Lab07ReadoutValue(null, false, En.Lab07.NeedsOnePoint));
    }

    [Fact]
    public void Readouts_AboveLevelPrerender_DashWithReasonTheoryShown()
    {
        // The roll takes the DEC-54 state from its caller; the level itself is the session's.
        var parameters = Small(points: 200_000, replicates: 5);
        var theory = Lab07Theory.For(parameters);

        var roll = Lab07ReadoutRoll.AboveLevel(parameters, 120_000, En.Lab, En.Lab07);

        foreach (var readout in Empirical)
        {
            roll.Shown(readout, 0).ShouldBe(new Lab07ReadoutValue(null, false, En.Lab.AboveLevelReason), readout.ToString());
        }

        roll.HitsLine(0).ShouldBeNull();
        roll.Target(Lab07Readout.Points).ShouldBe(120_000);
        roll.TotalPoints.ShouldBe(200_000);
        roll.Target(Lab07Readout.Pi).ShouldBe(Math.PI);
        roll.Target(Lab07Readout.StandardError).ShouldBe(theory.StandardErrorAt(120_000).Value);
        roll.Target(Lab07Readout.SpreadTheory).ShouldBe(theory.StandardErrorAt(120_000).Value);
        foreach (var readout in TheoryAndPoints)
        {
            roll.Reason(readout).ShouldBeNull(readout.ToString());
            roll.IsProvisional(readout).ShouldBeFalse(readout.ToString());
        }

        // Live, until the first complete frame, the reason is "Computing…".
        var live = Lab07ReadoutRoll.AboveLevel(parameters, 200_000, En.Lab, En.Lab07, computing: true);
        foreach (var readout in Empirical)
        {
            live.Shown(readout, 0).ShouldBe(new Lab07ReadoutValue(null, false, En.Lab.Computing), readout.ToString());
        }

        // The reasons that hold whatever the draws come first: k = 0, then R = 1 for the spread.
        Lab07ReadoutRoll.AboveLevel(parameters, 0, En.Lab, En.Lab07).Reason(Lab07Readout.Estimate).ShouldBe(En.Lab07.NeedsOnePoint);
        Lab07ReadoutRoll.AboveLevel(Small(points: 200_000, replicates: 1), 10, En.Lab, En.Lab07).Reason(Lab07Readout.Spread)
            .ShouldBe(En.Lab07.NeedsTwoReplicates);

        // SetAboveLevel brings a roll back to the same state.
        var small = Small();
        var reopened = new Lab07ReadoutRoll(RunOf(small).Snapshot(10), small, En.Lab07);
        reopened.SetAboveLevel(parameters, 120_000, computing: false, En.Lab, 0, ReadoutChange.Discrete, reducedMotion: true);
        foreach (var readout in Enum.GetValues<Lab07Readout>())
        {
            reopened.Shown(readout, 0).ShouldBe(roll.Shown(readout, 0), readout.ToString());
        }

        reopened.TotalPoints.ShouldBe(200_000);
        Should.Throw<ArgumentOutOfRangeException>(() => Lab07ReadoutRoll.AboveLevel(parameters, 200_001, En.Lab, En.Lab07));
    }

    [Fact]
    public void PhoneStrip_IsPointsEstimateSpread()
    {
        Lab07ReadoutRoll.PhoneStrip(En.Lab07).ShouldBe(
        [
            new Lab07StripEntry("Points", Lab07Readout.Points, null),
            new Lab07StripEntry("π̂ | π", Lab07Readout.Estimate, Lab07Readout.Pi),
            new Lab07StripEntry("Spread | √(v/k)", Lab07Readout.Spread, Lab07Readout.SpreadTheory),
        ]);
    }
}
