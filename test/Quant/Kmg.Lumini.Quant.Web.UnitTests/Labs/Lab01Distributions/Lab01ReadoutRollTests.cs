using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB01's readouts rolling together (spec Q-006, Readouts; UX-12).
public class Lab01ReadoutRollTests
{
    private static Lab01Snapshot SnapshotOf(int progress, params (string Id, double Value)[] values)
    {
        var parameterValues = Lab01.Definition.Defaults();
        foreach (var (id, value) in values)
        {
            parameterValues = parameterValues.With(id, value);
        }

        return new Lab01Run(Lab01Parameters.From(parameterValues), Seed.Default).Snapshot(progress);
    }

    [Fact]
    public void TargetOf_EveryReadout_ComesFromTheSnapshot()
    {
        var snapshot = SnapshotOf(1_000);
        var statistics = snapshot.Statistics;
        var histogram = snapshot.Continuous!;

        Lab01ReadoutRoll.TargetOf(Lab01Readout.Progress, snapshot).ShouldBe(1_000);
        Lab01ReadoutRoll.TargetOf(Lab01Readout.SampleMean, snapshot).ShouldBe(statistics.Mean.Value);
        Lab01ReadoutRoll.TargetOf(Lab01Readout.Mean, snapshot).ShouldBe(0);
        Lab01ReadoutRoll.TargetOf(Lab01Readout.MeanDifference, snapshot).ShouldBe(statistics.Mean.Value);
        Lab01ReadoutRoll.TargetOf(Lab01Readout.SampleVariance, snapshot).ShouldBe(statistics.Variance.Value);
        Lab01ReadoutRoll.TargetOf(Lab01Readout.Variance, snapshot).ShouldBe(1);
        Lab01ReadoutRoll.TargetOf(Lab01Readout.VarianceDifference, snapshot).ShouldBe(statistics.Variance.Value - 1);
        Lab01ReadoutRoll.TargetOf(Lab01Readout.SampleStandardDeviation, snapshot).ShouldBe(statistics.StandardDeviation.Value);
        Lab01ReadoutRoll.TargetOf(Lab01Readout.StandardDeviation, snapshot).ShouldBe(1);
        Lab01ReadoutRoll.TargetOf(Lab01Readout.Below, snapshot).ShouldBe(histogram.Below);
        Lab01ReadoutRoll.TargetOf(Lab01Readout.BelowShare, snapshot).ShouldBe(histogram.BelowShare.Value);
        Lab01ReadoutRoll.TargetOf(Lab01Readout.BelowProbability, snapshot).ShouldBe(snapshot.Theory.BelowRangeProbability);
        Lab01ReadoutRoll.TargetOf(Lab01Readout.Above, snapshot).ShouldBe(histogram.Above);
        Lab01ReadoutRoll.TargetOf(Lab01Readout.AboveShare, snapshot).ShouldBe(histogram.AboveShare.Value);
        Lab01ReadoutRoll.TargetOf(Lab01Readout.AboveProbability, snapshot).ShouldBe(snapshot.Theory.AboveRangeProbability);
    }

    [Fact]
    public void TargetOf_NoObservations_SampleStatisticsAndDifferencesAreUndefined()
    {
        var snapshot = SnapshotOf(0);

        Lab01ReadoutRoll.TargetOf(Lab01Readout.SampleMean, snapshot).ShouldBeNull();
        Lab01ReadoutRoll.TargetOf(Lab01Readout.MeanDifference, snapshot).ShouldBeNull();
        Lab01ReadoutRoll.TargetOf(Lab01Readout.SampleVariance, snapshot).ShouldBeNull();
        Lab01ReadoutRoll.TargetOf(Lab01Readout.VarianceDifference, snapshot).ShouldBeNull();
        Lab01ReadoutRoll.TargetOf(Lab01Readout.BelowShare, snapshot).ShouldBeNull();
        Lab01ReadoutRoll.TargetOf(Lab01Readout.Mean, snapshot).ShouldBe(0);
        Lab01ReadoutRoll.TargetOf(Lab01Readout.Progress, snapshot).ShouldBe(0);
    }

    [Fact]
    public void Set_DiscreteChange_RollsEveryChangedNumberToItsTarget()
    {
        var roll = new Lab01ReadoutRoll(SnapshotOf(1_000));
        var next = SnapshotOf(1_000, (Lab01.MuId, 2));

        roll.Set(next, 1_000, ReadoutChange.Discrete, reducedMotion: false);

        roll.IsRolling(1_000).ShouldBeTrue();
        roll.Target(Lab01Readout.Mean).ShouldBe(2);
        roll.ValueAt(Lab01Readout.Mean, 1_000).ShouldBe(0);
        var midway = roll.ValueAt(Lab01Readout.Mean, 1_100)!.Value;
        midway.ShouldBeGreaterThan(0);
        midway.ShouldBeLessThan(2);
        roll.ValueAt(Lab01Readout.Mean, 1_000 + ReadoutTween.DurationMs).ShouldBe(2);
        roll.IsRolling(1_000 + ReadoutTween.DurationMs).ShouldBeFalse();

        // The progress did not change, so it shows its value throughout.
        roll.ValueAt(Lab01Readout.Progress, 1_100).ShouldBe(1_000);
    }

    [Theory]
    [InlineData(ReadoutChange.Drag, false)]
    [InlineData(ReadoutChange.Playback, false)]
    [InlineData(ReadoutChange.Discrete, true)]
    public void Set_DragPlaybackOrReducedMotion_ShowsTargetsAtOnce(ReadoutChange change, bool reducedMotion)
    {
        var roll = new Lab01ReadoutRoll(SnapshotOf(1_000));

        roll.Set(SnapshotOf(2_000, (Lab01.MuId, 2)), 1_000, change, reducedMotion);

        roll.IsRolling(1_000).ShouldBeFalse();
        roll.ValueAt(Lab01Readout.Mean, 1_000).ShouldBe(2);
        roll.ValueAt(Lab01Readout.Progress, 1_000).ShouldBe(2_000);
    }

    [Fact]
    public void Set_UndefinedToNumber_DoesNotRoll()
    {
        var roll = new Lab01ReadoutRoll(SnapshotOf(0));
        var next = SnapshotOf(100);

        roll.Set(next, 0, ReadoutChange.Discrete, reducedMotion: false);

        roll.ValueAt(Lab01Readout.SampleMean, 0).ShouldBe(next.Statistics.Mean.Value);
        roll.ValueAt(Lab01Readout.MeanDifference, 0).ShouldBe(next.Statistics.Mean.Value);

        // The progress itself is a number on both sides, so it rolls.
        roll.ValueAt(Lab01Readout.Progress, 0).ShouldBe(0);
        roll.IsRolling(0).ShouldBeTrue();
    }

    // Provisional readouts (spec Q-009, rules 9 and 17; DEC-45).

    private const int LargeN = 100_000;

    private static readonly Lab01Readout[] Empirical =
    [
        Lab01Readout.SampleMean,
        Lab01Readout.MeanDifference,
        Lab01Readout.SampleVariance,
        Lab01Readout.VarianceDifference,
        Lab01Readout.SampleStandardDeviation,
        Lab01Readout.Below,
        Lab01Readout.BelowShare,
        Lab01Readout.Above,
        Lab01Readout.AboveShare,
    ];

    private static readonly Lab01Readout[] NeverMarked =
    [
        Lab01Readout.Progress,
        Lab01Readout.Mean,
        Lab01Readout.Variance,
        Lab01Readout.StandardDeviation,
        Lab01Readout.BelowProbability,
        Lab01Readout.AboveProbability,
    ];

    // Exponential at n = 100 000: about 0.1 % of the observations fall above the bin range.
    private static Lab01Parameters ExponentialOf(double rate, int bins) =>
        Lab01Parameters.From(Lab01.Definition.Defaults()
            .With(Lab01.DistributionId, (int)Lab01Distribution.Exponential)
            .With(Lab01.ExponentialRateId, rate)
            .With(Lab01.SampleSizeId, LargeN)
            .With(Lab01.BinsId, bins));

    // A model change during a drag: the statistics, the range counts and the histogram are all
    // at the ready prefix, below the progress.
    private static Lab01Snapshot ModelPreview(int ready)
    {
        var run = new Lab01Run(ExponentialOf(1, 40), Seed.Default);
        run.Retarget(ExponentialOf(2, 40), Seed.Default);
        run.Fill(LargeN, ready);
        return run.Provisional(LargeN);
    }

    // A bins change during a drag over a complete run: only the histogram is at the prefix.
    private static Lab01Snapshot BinsPreview()
    {
        var run = new Lab01Run(ExponentialOf(1, 40), Seed.Default);
        run.Retarget(ExponentialOf(1, 20), Seed.Default);
        run.Fill(LargeN, 1_000);
        return run.Provisional(LargeN);
    }

    // A bins change started while the statistics were still filling: the histogram at 500, the
    // statistics at 20 000, the progress at 100 000.
    private static Lab01Snapshot BinsPreviewOverIncompleteStatistics()
    {
        var run = new Lab01Run(ExponentialOf(1, 40), Seed.Default);
        run.Retarget(ExponentialOf(2, 40), Seed.Default);
        run.Fill(LargeN, 20_000);
        run.Retarget(ExponentialOf(2, 20), Seed.Default);
        run.Fill(LargeN, 500);
        return run.Provisional(LargeN);
    }

    [Fact]
    public void Readouts_Provisional_MarksEmpiricalValuesOnly()
    {
        var snapshot = ModelPreview(20_000);
        snapshot.StatisticsPrefix.ShouldBe(20_000);

        var roll = new Lab01ReadoutRoll(snapshot);

        foreach (var readout in Empirical)
        {
            roll.IsProvisional(readout).ShouldBeTrue(readout.ToString());
            roll.Shown(readout, 0).ShouldBe(new Lab01ReadoutValue(roll.Target(readout), true));
        }

        foreach (var readout in NeverMarked)
        {
            roll.IsProvisional(readout).ShouldBeFalse(readout.ToString());
        }

        roll.Target(Lab01Readout.Progress).ShouldBe(LargeN);
    }

    [Fact]
    public void Readouts_Provisional_RangeCountIsPrefixShareTimesProgress()
    {
        var snapshot = ModelPreview(20_000);
        var counts = snapshot.RangeCounts;
        counts.Total.ShouldBe(20_000);
        counts.Above.ShouldBeGreaterThan(0);

        Lab01ReadoutRoll.TargetOf(Lab01Readout.Above, snapshot)
            .ShouldBe(Math.Round(counts.AboveShare.Value * LargeN, MidpointRounding.AwayFromZero));
        Lab01ReadoutRoll.TargetOf(Lab01Readout.Below, snapshot)
            .ShouldBe(Math.Round(counts.BelowShare.Value * LargeN, MidpointRounding.AwayFromZero));

        // The share stays the prefix share; only the count is scaled to k.
        Lab01ReadoutRoll.TargetOf(Lab01Readout.AboveShare, snapshot).ShouldBe(counts.AboveShare.Value);
        Lab01ReadoutRoll.TargetOf(Lab01Readout.Above, snapshot).ShouldBe(counts.Above * 5.0);
    }

    [Fact]
    public void Readouts_BinsPreview_MarksNothing()
    {
        var snapshot = BinsPreview();
        snapshot.IsProvisional.ShouldBeTrue();
        snapshot.StatisticsPrefix.ShouldBe(snapshot.Progress);

        var roll = new Lab01ReadoutRoll(snapshot);

        foreach (var readout in Enum.GetValues<Lab01Readout>())
        {
            roll.IsProvisional(readout).ShouldBeFalse(readout.ToString());
        }

        // The counts are exact at k, not scaled.
        roll.Target(Lab01Readout.Above).ShouldBe(snapshot.RangeCounts.Above);
    }

    [Fact]
    public void Readouts_StatisticsPrefixBelowProgress_MarksEmpiricalValues()
    {
        var snapshot = BinsPreviewOverIncompleteStatistics();
        snapshot.Prefix.ShouldBe(500);
        snapshot.StatisticsPrefix.ShouldBe(20_000);

        var roll = new Lab01ReadoutRoll(snapshot);

        foreach (var readout in Empirical)
        {
            roll.IsProvisional(readout).ShouldBeTrue(readout.ToString());
        }

        foreach (var readout in NeverMarked)
        {
            roll.IsProvisional(readout).ShouldBeFalse(readout.ToString());
        }
    }

    [Fact]
    public void Readouts_RangeCounts_ReadFromSnapshotNotHistogram()
    {
        var snapshot = BinsPreview();
        var histogram = snapshot.Continuous!;
        histogram.Total.ShouldBe(1_000);
        snapshot.RangeCounts.Total.ShouldBe(LargeN);
        snapshot.RangeCounts.Above.ShouldNotBe(histogram.Above);

        Lab01ReadoutRoll.TargetOf(Lab01Readout.Below, snapshot).ShouldBe(snapshot.RangeCounts.Below);
        Lab01ReadoutRoll.TargetOf(Lab01Readout.BelowShare, snapshot).ShouldBe(snapshot.RangeCounts.BelowShare.Value);
        Lab01ReadoutRoll.TargetOf(Lab01Readout.Above, snapshot).ShouldBe(snapshot.RangeCounts.Above);
        Lab01ReadoutRoll.TargetOf(Lab01Readout.AboveShare, snapshot).ShouldBe(snapshot.RangeCounts.AboveShare.Value);
    }

    [Fact]
    public void Readouts_Undefined_NeverMarked()
    {
        // A model change zeroes the prefix: nothing ready yet, so every sample statistic, share
        // and scaled count is undefined.
        var snapshot = ModelPreview(0);
        snapshot.StatisticsPrefix.ShouldBe(0);
        snapshot.Progress.ShouldBe(LargeN);

        var roll = new Lab01ReadoutRoll(snapshot);

        foreach (var readout in Empirical)
        {
            roll.Target(readout).ShouldBeNull(readout.ToString());
            roll.IsProvisional(readout).ShouldBeFalse(readout.ToString());
            roll.Shown(readout, 0).ShouldBe(new Lab01ReadoutValue(null, false));
        }
    }

    [Fact]
    public void Readouts_FirstCompleteFrame_ClearsMarksInSameRender()
    {
        var run = new Lab01Run(ExponentialOf(1, 40), Seed.Default);
        run.Retarget(ExponentialOf(2, 40), Seed.Default);
        run.Fill(LargeN, 20_000);
        var roll = new Lab01ReadoutRoll(run.Provisional(LargeN));
        roll.IsProvisional(Lab01Readout.SampleMean).ShouldBeTrue();

        run.Fill(LargeN, int.MaxValue);
        var complete = run.Snapshot(LargeN);
        roll.Set(complete, 1_000, ReadoutChange.Discrete, reducedMotion: false);

        // The one Set that brings the final values clears every mark with them.
        foreach (var readout in Enum.GetValues<Lab01Readout>())
        {
            roll.IsProvisional(readout).ShouldBeFalse(readout.ToString());
            roll.Target(readout).ShouldBe(Lab01ReadoutRoll.TargetOf(readout, complete));
        }

        roll.Target(Lab01Readout.Above).ShouldBe(complete.Continuous!.Above);
    }
}
