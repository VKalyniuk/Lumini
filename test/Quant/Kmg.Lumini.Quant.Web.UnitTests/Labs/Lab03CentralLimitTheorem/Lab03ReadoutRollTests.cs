using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB03's readouts and their marks from the shown snapshot (spec Q-014, rule 5; DEC-45, DEC-54, DEC-60).
public class Lab03ReadoutRollTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private static readonly Lab03Readout[] Moments =
        [Lab03Readout.Mean, Lab03Readout.StandardDeviation, Lab03Readout.Skewness, Lab03Readout.ExcessKurtosis];

    private static readonly Lab03Readout[] Empirical =
        [.. Moments, Lab03Readout.BelowRange, Lab03Readout.AboveRange];

    private static readonly Lab03Readout[] TheoryAndReplicates =
    [
        Lab03Readout.Replicates, Lab03Readout.MeanTheory, Lab03Readout.StandardDeviationTheory,
        Lab03Readout.SkewnessTheory, Lab03Readout.ExcessKurtosisTheory,
    ];

    private static Lab03Parameters ParametersOf(params (string Id, double Value)[] values)
    {
        var parameterValues = Lab03.Definition.Defaults();
        foreach (var (id, value) in values)
        {
            parameterValues = parameterValues.With(id, value);
        }

        return Lab03Parameters.From(parameterValues);
    }

    // Exponential, rate 1 (mu 1, sigma 1, g1 2, g2 6), n = 5, R = 4 000.
    private static Lab03Run ExponentialRun() =>
        new(ParametersOf((Lab03.ObservationsId, 5)), Seed.Default);

    [Fact]
    public void Readouts_ZMode_AreMomentsOfZAgainstZeroOneAndScaledSourceMoments()
    {
        var run = ExponentialRun();
        var snapshot = run.Snapshot(4_000);

        var roll = new Lab03ReadoutRoll(snapshot, Lab03Show.Z, En.Lab03);

        roll.Show.ShouldBe(Lab03Show.Z);
        var zs = Enumerable.Range(0, 4_000).Select(run.Z).ToArray();
        roll.Target(Lab03Readout.Mean)!.Value.ShouldBe(zs.Average(), 1e-12);
        roll.Target(Lab03Readout.Mean).ShouldBe(snapshot.Z.Mean.Value);
        roll.Target(Lab03Readout.StandardDeviation).ShouldBe(snapshot.Z.StandardDeviation.Value);
        roll.Target(Lab03Readout.Skewness).ShouldBe(snapshot.Z.Skewness.Value);
        roll.Target(Lab03Readout.ExcessKurtosis).ShouldBe(snapshot.Z.ExcessKurtosis.Value);

        roll.Target(Lab03Readout.MeanTheory).ShouldBe(0);
        roll.Target(Lab03Readout.StandardDeviationTheory).ShouldBe(1);
        roll.Target(Lab03Readout.SkewnessTheory)!.Value.ShouldBe(2 / Math.Sqrt(5), 1e-12);
        roll.Target(Lab03Readout.ExcessKurtosisTheory)!.Value.ShouldBe(6.0 / 5, 1e-12);

        foreach (var readout in Enum.GetValues<Lab03Readout>())
        {
            roll.Reason(readout).ShouldBeNull(readout.ToString());
            roll.IsProvisional(readout).ShouldBeFalse(readout.ToString());
        }
    }

    [Fact]
    public void Readouts_RawMode_AreMomentsOfMeansAgainstMuAndStandardError()
    {
        var run = new Lab03Run(
            ParametersOf((Lab03.ExponentialRateId, 2), (Lab03.ObservationsId, 4)), Seed.Default);
        var snapshot = run.Snapshot(2_000);

        var roll = new Lab03ReadoutRoll(snapshot, Lab03Show.Mean, En.Lab03);

        roll.Show.ShouldBe(Lab03Show.Mean);
        roll.Target(Lab03Readout.Mean).ShouldBe(snapshot.RawMeans.Mean.Value);
        roll.Target(Lab03Readout.StandardDeviation).ShouldBe(snapshot.RawMeans.StandardDeviation.Value);

        // The raw means are the affine image of Z: mu + (sigma / sqrt(n)) Z, here 0.5 + 0.25 Z.
        roll.Target(Lab03Readout.Mean)!.Value.ShouldBe(0.5 + (0.25 * snapshot.Z.Mean.Value), 1e-12);
        roll.Target(Lab03Readout.StandardDeviation)!.Value.ShouldBe(0.25 * snapshot.Z.StandardDeviation.Value, 1e-12);

        roll.Target(Lab03Readout.MeanTheory)!.Value.ShouldBe(0.5, 1e-12);
        roll.Target(Lab03Readout.StandardDeviationTheory)!.Value.ShouldBe(0.25, 1e-12);
        roll.Target(Lab03Readout.MeanTheory).ShouldBe(snapshot.Theory.SourceMean);
        roll.Target(Lab03Readout.StandardDeviationTheory).ShouldBe(snapshot.Theory.MeanStandardError);

        // The theory of skewness and kurtosis is Z's in raw mode too.
        roll.Target(Lab03Readout.SkewnessTheory).ShouldBe(snapshot.Theory.ZSkewness);
        roll.Target(Lab03Readout.ExcessKurtosisTheory).ShouldBe(snapshot.Theory.ZExcessKurtosis);

        // A Show change moves the same roll to Z's values in one set.
        roll.Set(snapshot, Lab03Show.Z, 0, ReadoutChange.Discrete, reducedMotion: true);
        roll.Show.ShouldBe(Lab03Show.Z);
        roll.Target(Lab03Readout.Mean).ShouldBe(snapshot.Z.Mean.Value);
        roll.Target(Lab03Readout.MeanTheory).ShouldBe(0);
        roll.Target(Lab03Readout.StandardDeviationTheory).ShouldBe(1);
    }

    [Fact]
    public void Readouts_SkewnessAndKurtosis_SameInBothModes()
    {
        var snapshot = ExponentialRun().Snapshot(4_000);

        var z = new Lab03ReadoutRoll(snapshot, Lab03Show.Z, En.Lab03);
        var raw = new Lab03ReadoutRoll(snapshot, Lab03Show.Mean, En.Lab03);

        foreach (var readout in new[]
        {
            Lab03Readout.Skewness, Lab03Readout.ExcessKurtosis,
            Lab03Readout.SkewnessTheory, Lab03Readout.ExcessKurtosisTheory,
        })
        {
            raw.Target(readout).ShouldBe(z.Target(readout), readout.ToString());
        }

        // The mean and standard deviation differ between the modes.
        raw.Target(Lab03Readout.Mean).ShouldNotBe(z.Target(Lab03Readout.Mean));
    }

    [Fact]
    public void Readouts_BelowThreeOrFourReplicates_AreUndefinedWithCount()
    {
        var run = ExponentialRun();

        var none = new Lab03ReadoutRoll(run.Snapshot(0), Lab03Show.Z, En.Lab03);
        none.Target(Lab03Readout.Replicates).ShouldBe(0);
        none.Reason(Lab03Readout.Mean).ShouldBe("Needs at least 1 replicate.");
        none.Reason(Lab03Readout.StandardDeviation).ShouldBe("Needs at least 2 replicates.");

        var one = new Lab03ReadoutRoll(run.Snapshot(1), Lab03Show.Z, En.Lab03);
        one.Target(Lab03Readout.Replicates).ShouldBe(1);
        one.Target(Lab03Readout.Mean).ShouldBe(run.Z(0));
        one.Reason(Lab03Readout.StandardDeviation).ShouldBe("Needs at least 2 replicates.");

        var two = new Lab03ReadoutRoll(run.Snapshot(2), Lab03Show.Mean, En.Lab03);
        two.Target(Lab03Readout.Replicates).ShouldBe(2);
        two.Target(Lab03Readout.StandardDeviation).ShouldNotBeNull();
        two.Shown(Lab03Readout.Skewness, 0).ShouldBe(new Lab03ReadoutValue(null, false, "Needs at least 3 replicates."));
        two.Shown(Lab03Readout.ExcessKurtosis, 0).ShouldBe(new Lab03ReadoutValue(null, false, "Needs at least 4 replicates."));

        var three = new Lab03ReadoutRoll(run.Snapshot(3), Lab03Show.Z, En.Lab03);
        three.Target(Lab03Readout.Skewness).ShouldNotBeNull();
        three.Reason(Lab03Readout.Skewness).ShouldBeNull();
        three.Reason(Lab03Readout.ExcessKurtosis).ShouldBe("Needs at least 4 replicates.");

        var four = new Lab03ReadoutRoll(run.Snapshot(4), Lab03Show.Z, En.Lab03);
        four.Target(Lab03Readout.ExcessKurtosis).ShouldNotBeNull();
        four.Reason(Lab03Readout.ExcessKurtosis).ShouldBeNull();

        // The theory is always shown, whatever the count.
        foreach (var readout in TheoryAndReplicates)
        {
            none.Target(readout).ShouldNotBeNull(readout.ToString());
            none.Reason(readout).ShouldBeNull(readout.ToString());
        }
    }

    [Fact]
    public void Readouts_NoSpread_SkewnessAndKurtosisUndefined()
    {
        // One toss of a 1-in-100 coin per replicate: the first replicates are all 0, so their Z are equal.
        var run = new Lab03Run(
            ParametersOf(
                (Lab03.DistributionId, (int)Lab03Distribution.Binomial),
                (Lab03.TrialsId, 1),
                (Lab03.ProbabilityId, 0.01),
                (Lab03.ObservationsId, 1)),
            Seed.Default);
        Enumerable.Range(0, 4).Select(run.Z).Distinct().Count().ShouldBe(1);

        foreach (var show in new[] { Lab03Show.Z, Lab03Show.Mean })
        {
            var roll = new Lab03ReadoutRoll(run.Snapshot(4), show, En.Lab03);

            roll.Shown(Lab03Readout.Skewness, 0).ShouldBe(new Lab03ReadoutValue(null, false, "Undefined - all replicate means are equal."));
            roll.Shown(Lab03Readout.ExcessKurtosis, 0).ShouldBe(new Lab03ReadoutValue(null, false, En.Lab03.NoSpreadReason));
            roll.Target(Lab03Readout.StandardDeviation).ShouldBe(0);
            roll.Target(Lab03Readout.Mean).ShouldNotBeNull();
        }
    }

    [Fact]
    public void Readouts_Provisional_MarksEmpiricalValuesOnly()
    {
        var parameters = ParametersOf((Lab03.ObservationsId, 5));
        var run = Lab03Run.Unfilled(parameters, Seed.Default);
        run.Fill(100, int.MaxValue);
        var provisional = run.Provisional(1_000);
        provisional.IsProvisional.ShouldBeTrue();

        var roll = new Lab03ReadoutRoll(provisional, Lab03Show.Z, En.Lab03);

        foreach (var readout in Empirical)
        {
            roll.Target(readout).ShouldNotBeNull(readout.ToString());
            roll.IsProvisional(readout).ShouldBeTrue(readout.ToString());
            Lab03ReadoutRoll.CanBeProvisional(readout).ShouldBeTrue(readout.ToString());
        }

        foreach (var readout in TheoryAndReplicates)
        {
            roll.IsProvisional(readout).ShouldBeFalse(readout.ToString());
            Lab03ReadoutRoll.CanBeProvisional(readout).ShouldBeFalse(readout.ToString());
        }

        // The empirical values are at the prefix; Replicates at the progress.
        roll.Target(Lab03Readout.Mean).ShouldBe(run.Snapshot(100).Z.Mean.Value);
        roll.Target(Lab03Readout.Replicates).ShouldBe(1_000);

        // An undefined value is never marked: a provisional frame with nothing ready shows "—".
        var none = Lab03Run.Unfilled(parameters, Seed.Default).Provisional(1_000);
        var dashes = new Lab03ReadoutRoll(none, Lab03Show.Z, En.Lab03);
        foreach (var readout in Moments)
        {
            dashes.Target(readout).ShouldBeNull(readout.ToString());
            dashes.IsProvisional(readout).ShouldBeFalse(readout.ToString());
        }

        // The first complete snapshot clears every mark in the same set.
        run.Fill(1_000, int.MaxValue);
        roll.Set(run.Snapshot(1_000), Lab03Show.Z, 0, ReadoutChange.Drag, reducedMotion: false);
        foreach (var readout in Enum.GetValues<Lab03Readout>())
        {
            roll.IsProvisional(readout).ShouldBeFalse(readout.ToString());
        }

        roll.Target(Lab03Readout.Mean).ShouldBe(run.Snapshot(1_000).Z.Mean.Value);
    }

    [Fact]
    public void Readouts_AboveLevelPrerender_DashWithReasonTheoryShown()
    {
        var parameters = ParametersOf((Lab03.ObservationsId, 500), (Lab03.ReplicatesId, 4_000));
        ((long)parameters.Observations * parameters.Replicates).ShouldBeGreaterThan(Lab03.WorkWarningLevel);
        var theory = Lab03Theory.For(parameters);

        var roll = Lab03ReadoutRoll.AboveLevel(parameters, 4_000, En.Lab, En.Lab03);

        foreach (var readout in Empirical)
        {
            roll.Shown(readout, 0).ShouldBe(new Lab03ReadoutValue(null, false, En.Lab.AboveLevelReason), readout.ToString());
        }

        roll.Target(Lab03Readout.Replicates).ShouldBe(4_000);
        roll.Target(Lab03Readout.MeanTheory).ShouldBe(0);
        roll.Target(Lab03Readout.StandardDeviationTheory).ShouldBe(1);
        roll.Target(Lab03Readout.SkewnessTheory).ShouldBe(theory.ZSkewness);
        roll.Target(Lab03Readout.ExcessKurtosisTheory).ShouldBe(theory.ZExcessKurtosis);
        foreach (var readout in TheoryAndReplicates)
        {
            roll.Reason(readout).ShouldBeNull(readout.ToString());
            roll.IsProvisional(readout).ShouldBeFalse(readout.ToString());
        }

        // Raw mode shows mu and sigma / sqrt(n) as the theory.
        var raw = Lab03ReadoutRoll.AboveLevel(parameters with { Show = Lab03Show.Mean }, 4_000, En.Lab, En.Lab03);
        raw.Show.ShouldBe(Lab03Show.Mean);
        raw.Target(Lab03Readout.MeanTheory).ShouldBe(theory.SourceMean);
        raw.Target(Lab03Readout.StandardDeviationTheory).ShouldBe(theory.MeanStandardError);

        // Live, until the first complete frame, the reason is "Computing…".
        var live = Lab03ReadoutRoll.AboveLevel(parameters, 4_000, En.Lab, En.Lab03, computing: true);
        foreach (var readout in Empirical)
        {
            live.Reason(readout).ShouldBe(En.Lab.Computing, readout.ToString());
        }

        // At every progress, 0 included, every empirical readout - the moments and the range
        // counts - keeps DEC-54's reason; Replicates and the theory keep showing.
        foreach (var progress in new[] { 0, 2 })
        {
            var early = Lab03ReadoutRoll.AboveLevel(parameters, progress, En.Lab, En.Lab03);
            var earlyLive = Lab03ReadoutRoll.AboveLevel(parameters, progress, En.Lab, En.Lab03, computing: true);
            foreach (var readout in Empirical)
            {
                early.Shown(readout, 0).ShouldBe(
                    new Lab03ReadoutValue(null, false, En.Lab.AboveLevelReason), $"{readout} at {progress}");
                earlyLive.Shown(readout, 0).ShouldBe(
                    new Lab03ReadoutValue(null, false, En.Lab.Computing), $"{readout} at {progress}");
            }

            early.Target(Lab03Readout.Replicates).ShouldBe(progress);
            early.Target(Lab03Readout.SkewnessTheory).ShouldBe(theory.ZSkewness);
            foreach (var readout in TheoryAndReplicates)
            {
                early.Reason(readout).ShouldBeNull($"{readout} at {progress}");
            }
        }

        // SetAboveLevel brings a roll back to the same state.
        var reopened = new Lab03ReadoutRoll(ExponentialRun().Snapshot(10), Lab03Show.Mean, En.Lab03);
        reopened.SetAboveLevel(parameters, 4_000, computing: false, En.Lab, 0, ReadoutChange.Discrete, reducedMotion: true);
        reopened.Show.ShouldBe(Lab03Show.Z);
        foreach (var readout in Enum.GetValues<Lab03Readout>())
        {
            reopened.Shown(readout, 0).ShouldBe(roll.Shown(readout, 0), readout.ToString());
        }

        Should.Throw<ArgumentOutOfRangeException>(() => Lab03ReadoutRoll.AboveLevel(parameters, 4_001, En.Lab, En.Lab03));
    }

    [Fact]
    public void Readouts_ReplicatesAndRangeCounts()
    {
        // Exponential at n = 1: Z = X - 1 >= -1, and its long right tail passes 4 for some replicates.
        var run = new Lab03Run(ParametersOf(), Seed.Default);
        var snapshot = run.Snapshot(4_000);
        var zs = Enumerable.Range(0, 4_000).Select(run.Z).ToArray();

        var roll = new Lab03ReadoutRoll(snapshot, Lab03Show.Z, En.Lab03);

        roll.Target(Lab03Readout.Replicates).ShouldBe(4_000);
        roll.Target(Lab03Readout.BelowRange).ShouldBe(zs.Count(z => z < snapshot.Bins.Lower));
        roll.Target(Lab03Readout.AboveRange).ShouldBe(zs.Count(z => z > snapshot.Bins.Upper));
        roll.Target(Lab03Readout.BelowRange).ShouldBe(0);
        roll.Target(Lab03Readout.AboveRange)!.Value.ShouldBeGreaterThan(0);
        roll.Target(Lab03Readout.AboveRange).ShouldBe(snapshot.Histogram.Above);

        // The counts are the same in raw mode: the switch changes the scale, not the data.
        var raw = new Lab03ReadoutRoll(snapshot, Lab03Show.Mean, En.Lab03);
        raw.Target(Lab03Readout.BelowRange).ShouldBe(roll.Target(Lab03Readout.BelowRange));
        raw.Target(Lab03Readout.AboveRange).ShouldBe(roll.Target(Lab03Readout.AboveRange));

        // At no replicate the counts are 0, with no reason.
        var empty = new Lab03ReadoutRoll(run.Snapshot(0), Lab03Show.Z, En.Lab03);
        empty.Shown(Lab03Readout.BelowRange, 0).ShouldBe(new Lab03ReadoutValue(0, false, null));
        empty.Shown(Lab03Readout.AboveRange, 0).ShouldBe(new Lab03ReadoutValue(0, false, null));

        // A later progress moves Replicates and the counts in one set.
        roll.Set(run.Snapshot(10), Lab03Show.Z, 0, ReadoutChange.Playback, reducedMotion: true);
        roll.Target(Lab03Readout.Replicates).ShouldBe(10);
        roll.Target(Lab03Readout.AboveRange).ShouldBe(zs.Take(10).Count(z => z > snapshot.Bins.Upper));
    }
}
