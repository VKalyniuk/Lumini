using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

public class Lab07RunTests
{
    private static readonly Lab07Parameters Defaults = Lab07Parameters.From(Lab07.Definition.Defaults());

    private static readonly Seed OtherSeed = new(0x5eed_0001);

    // The size rule (spec Q-023, Acceptance): n <= 200 and reps <= 20 for the sequence, chunk and
    // retarget tests. N 100 passes the checkpoints at 32 and 64; R 6: a point costs up to 6 items.
    private static readonly Lab07Parameters Small = new(100, Lab07Estimator.HitOrMiss, 6);

    // Progress values around the replicate checkpoints (every 32 points) and the ends.
    private static readonly int[] AroundCheckpoints = [0, 1, 2, 31, 32, 33, 63, 64, 65, 99, 100];

    // ---- Point ----

    [Fact]
    public void Point_MainRun_ReadsTheLab07PointsStreamItemIFirstTwoUniforms()
    {
        foreach (var seed in new[] { Seed.Default, new Seed(0), new Seed(0xffffffff) })
        {
            var run = new Lab07Run(Small, seed);
            foreach (var i in new[] { 0, 1, 2, 31, 32, 99 })
            {
                var generator = new Xoshiro256StarStar(StreamKey.Item(StreamKey.Base(seed, "lab07", "points"), (ulong)i));
                var u1 = generator.NextUniform();
                var u2 = generator.NextUniform();
                var point = run.Point(i);
                Bits(point.U1).ShouldBe(Bits(u1), $"seed {seed}, i = {i}, U1");
                Bits(point.U2).ShouldBe(Bits(u2), $"seed {seed}, i = {i}, U2");
            }
        }
    }

    [Fact]
    public void Point_IsPureAndIndependentOfReadyAndR()
    {
        var full = new Lab07Run(Small, Seed.Default);
        var unfilled = Lab07Run.Unfilled(Small, Seed.Default);
        var otherR = new Lab07Run(Small with { Replicates = 1, Estimator = Lab07Estimator.MeanValue }, Seed.Default);
        var other = new Lab07Run(Small, OtherSeed);
        var differs = 0;
        for (var i = 0; i < Small.Points; i++)
        {
            var expected = full.Point(i);
            unfilled.Point(i).ShouldBe(expected, $"i = {i}");
            unfilled.Point(i).ShouldBe(expected, $"i = {i}, again");
            otherR.Point(i).ShouldBe(expected, $"i = {i}");
            differs += other.Point(i) == expected ? 0 : 1;
        }

        // Point computes nothing that Fill counts, and the seed decides the points.
        unfilled.Ready.ShouldBe(0);
        unfilled.PairsComputed.ShouldBe(0);
        unfilled.ItemsComputed.ShouldBe(0);
        differs.ShouldBe(Small.Points);
    }

    [Fact]
    public void Point_HitIsPlainSumOfSquaresAtMostOne()
    {
        var run = Lab07Run.Unfilled(Small with { Points = 200 }, Seed.Default);
        var hits = 0;
        for (var i = 0; i < run.Points; i++)
        {
            var point = run.Point(i);
            var u1Squared = point.U1 * point.U1;
            var u2Squared = point.U2 * point.U2;
            point.Hit.ShouldBe(u1Squared + u2Squared <= 1.0, $"i = {i}");
            hits += point.Hit ? 1 : 0;
        }

        // Both outcomes occur, so the test is not vacuous.
        hits.ShouldBeGreaterThan(0);
        hits.ShouldBeLessThan(run.Points);
    }

    [Fact]
    public void Point_HeightIsFourRootOneMinusU1Squared()
    {
        var run = Lab07Run.Unfilled(Small with { Points = 200 }, Seed.Default);
        for (var i = 0; i < run.Points; i++)
        {
            var point = run.Point(i);
            Bits(point.Height).ShouldBe(Bits(4 * Math.Sqrt(1 - point.U1 * point.U1)), $"i = {i}");
            point.Height.ShouldBeInRange(0, 4, $"i = {i}");
        }
    }

    [Fact]
    public void Point_OutOfRange_Throws()
    {
        var run = Lab07Run.Unfilled(Small, Seed.Default);
        Should.Throw<ArgumentOutOfRangeException>(() => run.Point(-1)).ParamName.ShouldBe("i");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Point(Small.Points)).ParamName.ShouldBe("i");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Point(int.MinValue)).ParamName.ShouldBe("i");
        Should.NotThrow(() => run.Point(Small.Points - 1));

        // The range follows N, not Ready.
        run.Retarget(Small with { Points = 40 }, Seed.Default);
        Should.Throw<ArgumentOutOfRangeException>(() => run.Point(40)).ParamName.ShouldBe("i");
        Should.NotThrow(() => run.Point(39));
    }

    // ---- Snapshots ----

    [Fact]
    public void Snapshot_ReplicateR_ReadsTheLab07RepsStreamRInPairs()
    {
        foreach (var seed in new[] { Seed.Default, OtherSeed })
        {
            var run = new Lab07Run(Small with { Replicates = 3 }, seed);
            foreach (var k in new[] { 1, 2, 33, 100 })
            {
                // Run r takes uniforms (2i + 1, 2i + 2) of item r of ("lab07", "reps").
                var piHats = new[]
                {
                    run.RunningEstimate(k).Value,
                    StreamPiHat(seed, 1, k),
                    StreamPiHat(seed, 2, k),
                };
                var statistics = new RunningStatistics();
                foreach (var piHat in piHats)
                {
                    statistics.Add(piHat);
                }

                var snapshot = run.Snapshot(k);
                var what = $"seed {seed}, k = {k}";
                Bits(snapshot.ReplicateMean.Value).ShouldBe(Bits(statistics.Mean.Value), what);
                Bits(snapshot.ReplicateStandardDeviation.Value).ShouldBe(Bits(statistics.StandardDeviation.Value), what);
            }

            // Item 0 is never used: with it in place of item 1 or 2 the spread differs.
            var final = run.Snapshot(100);
            var withItemZero = new RunningStatistics();
            withItemZero.Add(run.RunningEstimate(100).Value);
            withItemZero.Add(StreamPiHat(seed, 0, 100));
            withItemZero.Add(StreamPiHat(seed, 1, 100));
            Bits(final.ReplicateStandardDeviation.Value).ShouldNotBe(Bits(withItemZero.StandardDeviation.Value));
        }
    }

    [Fact]
    public void Snapshot_ReplicatesDoNotDependOnR()
    {
        // Every R reads the same R-independent runs; a run shrunk from a larger R equals a new run.
        var largest = new Lab07Run(Small with { Replicates = 20 }, Seed.Default);
        foreach (var replicates in new[] { 1, 2, 6, 20 })
        {
            var parameters = Small with { Replicates = replicates };
            var run = new Lab07Run(parameters, Seed.Default);
            largest.Retarget(parameters, Seed.Default);
            foreach (var k in new[] { 1, 33, 100 })
            {
                AssertMatchesRecompute(run, k, $"R = {replicates}");
                AssertSnapshotEqual(run.Snapshot(k), largest.Snapshot(k));
            }
        }
    }

    [Fact]
    public void Snapshot_AtZero_EstimateErrorAndSpreadUndefinedHistogramEmpty()
    {
        foreach (var estimator in new[] { Lab07Estimator.HitOrMiss, Lab07Estimator.MeanValue })
        {
            foreach (var replicates in new[] { 1, 6 })
            {
                var parameters = Small with { Estimator = estimator, Replicates = replicates };
                foreach (var run in new[] { new Lab07Run(parameters, Seed.Default), Lab07Run.Unfilled(parameters, Seed.Default) })
                {
                    var snapshot = run.Snapshot(0);
                    var needsOne = new NeedsAtLeastObservations(1);
                    snapshot.Progress.ShouldBe(0);
                    snapshot.Prefix.ShouldBe(0);
                    snapshot.Points.ShouldBe(0);
                    snapshot.IsProvisional.ShouldBeFalse();
                    snapshot.Hits.ShouldBe(0);
                    snapshot.Estimate.Reason.ShouldBe(needsOne);
                    snapshot.AbsoluteError.Reason.ShouldBe(needsOne);
                    snapshot.StandardError.Reason.ShouldBe(needsOne);
                    snapshot.ReplicateMean.Reason.ShouldBe(needsOne);
                    snapshot.ReplicateStandardDeviation.Reason.ShouldBe(needsOne);
                    snapshot.SpreadScale.ShouldBe(0);
                    snapshot.Spread.Total.ShouldBe(0);
                    snapshot.Spread.Counts.ToArray().ShouldAllBe(c => c == 0);
                    snapshot.Theory.ShouldBe(Lab07Theory.For(parameters));
                }
            }
        }
    }

    [Fact]
    public void Snapshot_AtOne_EstimateIsDefined()
    {
        foreach (var estimator in new[] { Lab07Estimator.HitOrMiss, Lab07Estimator.MeanValue })
        {
            var run = new Lab07Run(Small with { Estimator = estimator }, Seed.Default);
            var snapshot = run.Snapshot(1);
            snapshot.Points.ShouldBe(1);
            snapshot.Estimate.IsDefined.ShouldBeTrue();
            snapshot.AbsoluteError.IsDefined.ShouldBeTrue();
            snapshot.StandardError.IsDefined.ShouldBeTrue();
            snapshot.ReplicateMean.IsDefined.ShouldBeTrue();
            snapshot.ReplicateStandardDeviation.IsDefined.ShouldBeTrue();
            snapshot.Spread.Total.ShouldBe(Small.Replicates);
            snapshot.Estimate.Value.ShouldBeInRange(0, 4);
        }
    }

    [Fact]
    public void Snapshot_HitsAndPoints_CountEveryMainRunPoint()
    {
        var run = new Lab07Run(Small, Seed.Default);
        var hits = 0;
        for (var k = 0; k <= run.Max; k++)
        {
            var snapshot = run.Snapshot(k);
            snapshot.Points.ShouldBe(k);
            snapshot.Hits.ShouldBe(hits, $"k = {k}");
            if (k < run.Max)
            {
                hits += run.Point(k).Hit ? 1 : 0;
            }
        }

        // The mean-value estimator counts the same hits.
        run.Retarget(Small with { Estimator = Lab07Estimator.MeanValue }, Seed.Default);
        run.Snapshot(run.Max).Hits.ShouldBe(hits);
    }

    [Fact]
    public void Snapshot_HitOrMissEstimate_IsFourHitsOverK()
    {
        var run = new Lab07Run(Small, Seed.Default);
        for (var k = 1; k <= run.Max; k++)
        {
            var snapshot = run.Snapshot(k);
            Bits(snapshot.Estimate.Value).ShouldBe(Bits(4.0 * snapshot.Hits / k), $"k = {k}");
            Bits(snapshot.AbsoluteError.Value).ShouldBe(Bits(Math.Abs(snapshot.Estimate.Value - Math.PI)), $"k = {k}");
            Bits(snapshot.StandardError.Value).ShouldBe(Bits(Math.Sqrt(Lab07Theory.HitVariance / k)), $"k = {k}");
        }
    }

    [Fact]
    public void Snapshot_MeanValueEstimate_IsHeightSumOverK()
    {
        var run = new Lab07Run(Small with { Estimator = Lab07Estimator.MeanValue }, Seed.Default);
        var sum = 0.0;
        for (var k = 1; k <= run.Max; k++)
        {
            sum += run.Point(k - 1).Height;
            var snapshot = run.Snapshot(k);
            Bits(snapshot.Estimate.Value).ShouldBe(Bits(sum / k), $"k = {k}");
            Bits(snapshot.AbsoluteError.Value).ShouldBe(Bits(Math.Abs(sum / k - Math.PI)), $"k = {k}");
            Bits(snapshot.StandardError.Value).ShouldBe(Bits(Math.Sqrt(Lab07Theory.MeanValueVariance / k)), $"k = {k}");
        }
    }

    [Fact]
    public void Snapshot_ReplicateMeanAndSd_AreOverAllRRunsIncludingTheMainRun()
    {
        foreach (var estimator in new[] { Lab07Estimator.HitOrMiss, Lab07Estimator.MeanValue })
        {
            var run = new Lab07Run(Small with { Estimator = estimator }, Seed.Default);
            foreach (var k in AroundCheckpoints.Where(k => k > 0))
            {
                // The fold over R runs starts with the main run's estimate.
                var piHats = ReferencePiHats(Seed.Default, estimator, Small.Replicates, k);
                Bits(piHats[0]).ShouldBe(Bits(run.Snapshot(k).Estimate.Value), $"k = {k}");
                AssertMatchesRecompute(run, k, $"{estimator}");

                // Without the main run the fold differs (from k 31 on: below it hit-or-miss
                // values sit on a coarse lattice and may coincide).
                if (k < 31)
                {
                    continue;
                }

                var withoutMain = new RunningStatistics();
                foreach (var piHat in piHats.Skip(1))
                {
                    withoutMain.Add(piHat);
                }

                var snapshot = run.Snapshot(k);
                (Bits(snapshot.ReplicateMean.Value) == Bits(withoutMain.Mean.Value)
                    && Bits(snapshot.ReplicateStandardDeviation.Value) == Bits(withoutMain.StandardDeviation.Value))
                    .ShouldBeFalse($"{estimator}, k = {k}");
            }
        }
    }

    [Fact]
    public void Snapshot_OneRun_SdNeedsTwo()
    {
        foreach (var estimator in new[] { Lab07Estimator.HitOrMiss, Lab07Estimator.MeanValue })
        {
            var run = new Lab07Run(Small with { Estimator = estimator, Replicates = 1 }, Seed.Default);
            foreach (var k in new[] { 1, 32, 100 })
            {
                var snapshot = run.Snapshot(k);
                Bits(snapshot.ReplicateMean.Value).ShouldBe(Bits(snapshot.Estimate.Value), $"k = {k}");
                snapshot.ReplicateStandardDeviation.IsDefined.ShouldBeFalse();
                snapshot.ReplicateStandardDeviation.Reason.ShouldBe(new NeedsAtLeastObservations(2));
                snapshot.Spread.Total.ShouldBe(1);
            }
        }
    }

    [Fact]
    public void Snapshot_SpreadIsOverTInHitScale_ForBothEstimators()
    {
        var parameters = Small with { Replicates = 20 };
        var hit = new Lab07Run(parameters, Seed.Default);
        var mean = new Lab07Run(parameters with { Estimator = Lab07Estimator.MeanValue }, Seed.Default);
        foreach (var k in new[] { 1, 33, 100 })
        {
            foreach (var run in new[] { hit, mean })
            {
                var snapshot = run.Snapshot(k);
                var what = $"{run.Parameters.Estimator}, k = {k}";
                Bits(snapshot.SpreadScale).ShouldBe(Bits(Math.Sqrt(Lab07Theory.HitVariance / k)), what);
                for (var i = 0; i <= Lab07.SpreadBinCount; i++)
                {
                    snapshot.Spread.Edge(i).ShouldBe(-Lab07.SpreadRange + 0.2 * i, 1e-12, $"{what}, edge {i}");
                }

                // T_r = (pi-hat_r - pi) / SpreadScale, binned.
                var expected = new ContinuousHistogram(-4, 4, 40);
                foreach (var piHat in ReferencePiHats(Seed.Default, run.Parameters.Estimator, parameters.Replicates, k))
                {
                    expected.Add((piHat - Math.PI) / snapshot.SpreadScale);
                }

                AssertHistogramEqual(expected, snapshot.Spread, what);
            }
        }

        // The mean-value estimator narrows on the same axis.
        var hitSpread = hit.Snapshot(100).ReplicateStandardDeviation.Value;
        var meanSpread = mean.Snapshot(100).ReplicateStandardDeviation.Value;
        meanSpread.ShouldBeLessThan(hitSpread);
    }

    [Fact]
    public void Snapshot_AcrossCheckpoints_EqualsRecomputeFromZero()
    {
        var updated = new Lab07Run(Small, Seed.Default);
        foreach (var k in AroundCheckpoints)
        {
            AssertMatchesRecompute(updated, k, "updated");
        }

        foreach (var chunk in new[] { 7, 1 })
        {
            var run = Lab07Run.Unfilled(Small, Seed.Default);
            while (!run.IsComplete)
            {
                run.Fill(run.Ready + chunk, int.MaxValue);

                // Mid-fill, at Ready every replicate reads its live state; below, a checkpoint.
                foreach (var k in AroundCheckpoints.Where(k => k <= run.Ready && k > run.Ready - chunk - 2))
                {
                    AssertMatchesRecompute(run, k, $"chunk {chunk}, ready {run.Ready}");
                }
            }

            foreach (var k in AroundCheckpoints)
            {
                AssertSnapshotEqual(updated.Snapshot(k), run.Snapshot(k));
            }
        }

        // Runs 0..2 at 70 points, runs 3..5 at 45, then R shrunk to 4: Ready 45 is run 3's
        // computed count (its live state), while runs 1 and 2 replay from a checkpoint.
        var mixed = Lab07Run.Unfilled(Small with { Replicates = 3 }, Seed.Default);
        mixed.Fill(70, int.MaxValue);
        mixed.Retarget(Small, Seed.Default);
        mixed.Ready.ShouldBe(0);
        mixed.Fill(45, int.MaxValue).ShouldBe(45);
        mixed.Retarget(Small with { Replicates = 4 }, Seed.Default);
        mixed.Ready.ShouldBe(45);
        foreach (var k in new[] { 45, 44, 33, 32, 31, 1, 0 })
        {
            AssertMatchesRecompute(mixed, k, "after the R shrink");
        }
    }

    [Fact]
    public void Snapshot_ProgressOutOfRange_Throws()
    {
        var run = new Lab07Run(Small, Seed.Default);
        Should.Throw<ArgumentOutOfRangeException>(() => run.Snapshot(-1)).ParamName.ShouldBe("progress");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Snapshot(Small.Points + 1)).ParamName.ShouldBe("progress");
        Should.NotThrow(() => run.Snapshot(Small.Points));
    }

    [Fact]
    public void Snapshot_BeyondReady_Throws()
    {
        var run = Lab07Run.Unfilled(Small, Seed.Default);
        run.Fill(40, int.MaxValue);
        Should.NotThrow(() => run.Snapshot(40));
        Should.Throw<InvalidOperationException>(() => run.Snapshot(41));
        Should.Throw<InvalidOperationException>(() => run.Snapshot(Small.Points));
    }

    [Fact]
    public void Snapshot_EachCall_ReturnsFreshObjects()
    {
        var run = new Lab07Run(Small, Seed.Default);
        foreach (var p in new[] { 0, 33, Small.Points })
        {
            var first = run.Snapshot(p);
            var second = run.Snapshot(p);
            first.ShouldNotBeSameAs(second);
            first.Spread.ShouldNotBeSameAs(second.Spread);
            run.Provisional(p).Spread.ShouldNotBeSameAs(second.Spread);
            AssertSnapshotEqual(first, second);

            // Adding to the caller's copy changes neither the run nor a later snapshot.
            first.Spread.Add(0);
            AssertSnapshotEqual(second, run.Snapshot(p));
        }

        AssertSnapshotEqual(new Lab07Run(Small, Seed.Default).Snapshot(Small.Points), run.Snapshot(Small.Points));
    }

    [Fact]
    public void Snapshot_ProgressVisitedInAnyOrder_EqualsDirectSnapshot()
    {
        var run = new Lab07Run(Small, Seed.Default);
        foreach (var p in new[] { 100, 0, 64, 1, 65, 32, 31, 99, 32, 100, 17 })
        {
            AssertSnapshotEqual(new Lab07Run(Small, Seed.Default).Snapshot(p), run.Snapshot(p));
        }
    }

    // ---- RunningEstimate ----

    [Fact]
    public void RunningEstimate_AtK_EqualsSnapshotEstimateAtK()
    {
        foreach (var estimator in new[] { Lab07Estimator.HitOrMiss, Lab07Estimator.MeanValue })
        {
            var run = new Lab07Run(Small with { Estimator = estimator }, Seed.Default);
            for (var k = 1; k <= run.Max; k++)
            {
                AssertEstimateEqual(run.Snapshot(k).Estimate, run.RunningEstimate(k), $"{estimator}, k = {k}");
            }
        }
    }

    [Fact]
    public void RunningEstimate_OutOfRangeOrBeyondReady_Throws()
    {
        var run = Lab07Run.Unfilled(Small, Seed.Default);
        Should.Throw<InvalidOperationException>(() => run.RunningEstimate(1));

        run.Fill(40, int.MaxValue);
        Should.NotThrow(() => run.RunningEstimate(1));
        Should.NotThrow(() => run.RunningEstimate(40));
        Should.Throw<InvalidOperationException>(() => run.RunningEstimate(41));
        Should.Throw<InvalidOperationException>(() => run.RunningEstimate(Small.Points));
        Should.Throw<ArgumentOutOfRangeException>(() => run.RunningEstimate(0)).ParamName.ShouldBe("k");
        Should.Throw<ArgumentOutOfRangeException>(() => run.RunningEstimate(-1)).ParamName.ShouldBe("k");
        Should.Throw<ArgumentOutOfRangeException>(() => run.RunningEstimate(Small.Points + 1)).ParamName.ShouldBe("k");
    }

    // ---- Provisional ----

    [Fact]
    public void Provisional_AtOrBelowReady_EqualsSnapshot()
    {
        var run = Lab07Run.Unfilled(Small, Seed.Default);
        run.Fill(40, int.MaxValue);
        foreach (var p in new[] { 0, 1, 31, 32, 33, 39, 40 })
        {
            var provisional = run.Provisional(p);
            provisional.IsProvisional.ShouldBeFalse();
            AssertSnapshotEqual(run.Snapshot(p), provisional);
        }
    }

    [Fact]
    public void Provisional_AboveReady_TakesValuesAtReady()
    {
        var run = Lab07Run.Unfilled(Small, Seed.Default);
        foreach (var ready in new[] { 0, 40 })
        {
            run.Fill(ready, int.MaxValue);
            var atReady = run.Snapshot(ready);
            foreach (var p in new[] { ready + 1, 70, run.Max })
            {
                var provisional = run.Provisional(p);
                provisional.Progress.ShouldBe(p);
                provisional.Prefix.ShouldBe(ready);
                provisional.Points.ShouldBe(ready);
                provisional.IsProvisional.ShouldBeTrue();
                AssertValuesEqual(atReady, provisional);
            }
        }
    }

    [Fact]
    public void Provisional_OutsideZeroToMax_Throws()
    {
        var run = Lab07Run.Unfilled(Small, Seed.Default);
        Should.Throw<ArgumentOutOfRangeException>(() => run.Provisional(-1)).ParamName.ShouldBe("progress");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Provisional(run.Max + 1)).ParamName.ShouldBe("progress");
        Should.NotThrow(() => run.Provisional(run.Max));
    }

    // ---- Fill ----

    [Fact]
    public void Fill_StopsAtTargetAndMaxItems_ReturnsReady()
    {
        var run = Lab07Run.Unfilled(Small, Seed.Default);
        run.Ready.ShouldBe(0);
        run.Max.ShouldBe(100);
        run.IsComplete.ShouldBeFalse();

        // R = 6: a point costs one pair per run.
        run.Fill(10, int.MaxValue).ShouldBe(10);
        run.ItemsComputed.ShouldBe(10 * 6);
        run.PairsComputed.ShouldBe(10 * 6);
        run.Fill(5, int.MaxValue).ShouldBe(10);
        run.Fill(100, 0).ShouldBe(10);
        var items = run.ItemsComputed;
        run.Fill(100, 17).ShouldBe(12);
        (run.ItemsComputed - items).ShouldBe(12);
        run.Fill(100, 5).ShouldBe(12);
        run.Fill(70, int.MaxValue).ShouldBe(70);
        run.IsComplete.ShouldBeFalse();

        // The target is capped at Max, and maxItems near int.MaxValue does not overflow.
        run.Fill(int.MaxValue, int.MaxValue).ShouldBe(100);
        run.IsComplete.ShouldBeTrue();
        run.Fill(int.MaxValue, int.MaxValue).ShouldBe(100);
        run.PairsComputed.ShouldBe(100 * 6);
        run.ItemsComputed.ShouldBe(run.PairsComputed);
    }

    [Fact]
    public void Fill_InChunksOfAnySize_EqualsUpdate()
    {
        var updated = new Lab07Run(Small, Seed.Default);
        foreach (var chunk in new[] { 1, 5, 6, 7, 13, 192, 193, 3_000, int.MaxValue })
        {
            var run = Lab07Run.Unfilled(Small, Seed.Default);
            while (!run.IsComplete)
            {
                var before = run.Ready;
                var ready = run.Fill(run.Max, chunk);
                ready.ShouldBe(run.Ready);
                if (chunk < 6)
                {
                    ready.ShouldBe(before, $"chunk {chunk}");
                    break;
                }

                (ready - before).ShouldBe((int)Math.Min(chunk / 6, (long)run.Max - before), $"chunk {chunk}");
            }

            if (chunk < 6)
            {
                continue;
            }

            AssertSameValues(updated, run);
            run.ItemsComputed.ShouldBe(updated.ItemsComputed);
            run.PairsComputed.ShouldBe(updated.PairsComputed);
        }
    }

    [Fact]
    public void Fill_NegativeArguments_Throw()
    {
        var run = Lab07Run.Unfilled(Small, Seed.Default);
        Should.Throw<ArgumentOutOfRangeException>(() => run.Fill(-1, 10)).ParamName.ShouldBe("target");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Fill(10, -1)).ParamName.ShouldBe("maxItems");
        run.Ready.ShouldBe(0);
        run.PairsComputed.ShouldBe(0);
    }

    [Fact]
    public void Fill_MaxItemsBelowOnePointCost_ComputesNothing()
    {
        var run = Lab07Run.Unfilled(Small, Seed.Default);
        foreach (var cap in new[] { 0, 1, 5 })
        {
            run.Fill(run.Max, cap).ShouldBe(0);
            run.PairsComputed.ShouldBe(0);
            run.ItemsComputed.ShouldBe(0);
            run.Snapshot(0).Spread.Total.ShouldBe(0);
        }

        run.Fill(run.Max, 6).ShouldBe(1);
        run.Fill(run.Max, 5).ShouldBe(1);
        run.Fill(run.Max, 11).ShouldBe(2);
        run.Fill(run.Max, 12).ShouldBe(4);
        run.PairsComputed.ShouldBe(24);
        run.ItemsComputed.ShouldBe(24);
    }

    [Fact]
    public void Fill_PointCost_IsRunsBehindReady()
    {
        // Runs 0..2 complete, then R grown to 6: a point costs only the 3 new runs.
        var run = new Lab07Run(Small with { Replicates = 3 }, Seed.Default);
        var pairs = run.PairsComputed;
        pairs.ShouldBe(300);
        run.Retarget(Small, Seed.Default);
        run.Ready.ShouldBe(0);
        run.Fill(run.Max, 3).ShouldBe(1);
        run.Fill(run.Max, 8).ShouldBe(3);
        (run.PairsComputed - pairs).ShouldBe(9);
        run.ItemsComputed.ShouldBe(run.PairsComputed);
        run.Fill(run.Max, int.MaxValue).ShouldBe(100);
        (run.PairsComputed - pairs).ShouldBe(300);

        // Mixed: runs 0..2 at 100, runs 3..5 at 40, run 6 new; at N 150 the points 40..99 cost
        // 4 and 100..149 cost 7.
        var mixed = new Lab07Run(Small with { Replicates = 3 }, Seed.Default);
        mixed.Retarget(Small, Seed.Default);
        mixed.Fill(40, int.MaxValue);
        mixed.Retarget(new Lab07Parameters(150, Lab07Estimator.HitOrMiss, 7), Seed.Default);
        mixed.Ready.ShouldBe(0);
        mixed.Fill(mixed.Max, 40).ShouldBe(40);
        var items = mixed.ItemsComputed;
        mixed.Fill(mixed.Max, 60 * 4 + 6).ShouldBe(100);
        (mixed.ItemsComputed - items).ShouldBe(240);
        mixed.Fill(mixed.Max, 7).ShouldBe(101);
        mixed.Fill(mixed.Max, int.MaxValue).ShouldBe(150);
        AssertSameValues(new Lab07Run(mixed.Parameters, Seed.Default), mixed);
    }

    [Fact]
    public void Constructor_LeavesRunComplete()
    {
        var run = new Lab07Run(Small, Seed.Default);
        run.Ready.ShouldBe(Small.Points);
        run.Max.ShouldBe(Small.Points);
        run.IsComplete.ShouldBeTrue();
        run.Parameters.ShouldBe(Small);
        run.Seed.ShouldBe(Seed.Default);
        run.Points.ShouldBe(Small.Points);
        run.Replicates.ShouldBe(Small.Replicates);
        run.PairsComputed.ShouldBe((long)Small.Points * Small.Replicates);
        run.ItemsComputed.ShouldBe((long)Small.Points * Small.Replicates);
        run.Snapshot(run.Max).Points.ShouldBe(Small.Points);
        Should.Throw<ArgumentNullException>(() => new Lab07Run(null!, Seed.Default));
        Should.Throw<ArgumentException>(() => new Lab07Run(Small with { Points = 0 }, Seed.Default));
    }

    [Fact]
    public void Unfilled_ReadyIsZeroAndComputesNothing()
    {
        foreach (var parameters in new[] { Defaults, new Lab07Parameters(1_000_000, Lab07Estimator.MeanValue, 5), new Lab07Parameters(5_000, Lab07Estimator.HitOrMiss, 1_000) })
        {
            var run = Lab07Run.Unfilled(parameters, Seed.Default);
            run.Parameters.ShouldBe(parameters);
            run.Seed.ShouldBe(Seed.Default);
            run.Points.ShouldBe(parameters.Points);
            run.Replicates.ShouldBe(parameters.Replicates);
            run.Max.ShouldBe(parameters.Points);
            run.Ready.ShouldBe(0);
            run.IsComplete.ShouldBeFalse();
            run.PairsComputed.ShouldBe(0);
            run.ItemsComputed.ShouldBe(0);
            Should.Throw<InvalidOperationException>(() => run.RunningEstimate(1));
            run.Snapshot(0).Points.ShouldBe(0);
            run.Snapshot(0).Theory.ShouldBe(Lab07Theory.For(parameters));
        }

        Should.Throw<ArgumentNullException>(() => Lab07Run.Unfilled(null!, Seed.Default));
        Should.Throw<ArgumentException>(() => Lab07Run.Unfilled(Defaults with { Points = 0 }, Seed.Default));
    }

    [Fact]
    public void Unfilled_ThenFill_EqualsUpdate()
    {
        var updated = new Lab07Run(Small, Seed.Default);
        var run = Lab07Run.Unfilled(Small, Seed.Default);
        run.Fill(33, int.MaxValue).ShouldBe(33);
        run.Fill(run.Max, int.MaxValue).ShouldBe(run.Max);
        AssertSameValues(updated, run);
        run.PairsComputed.ShouldBe(updated.PairsComputed);
        run.ItemsComputed.ShouldBe(updated.ItemsComputed);
    }

    // ---- Retarget ----

    [Fact]
    public void Retarget_InvalidParameters_ThrowsAndLeavesRunUnchanged()
    {
        var run = Lab07Run.Unfilled(Small, Seed.Default);
        run.Fill(45, int.MaxValue);
        var snapshot = run.Snapshot(45);
        var pairs = run.PairsComputed;

        Should.Throw<ArgumentNullException>(() => run.Retarget(null!, OtherSeed));
        AssertUnchanged(run, Small, Seed.Default, 45, snapshot);

        var invalid = new[]
        {
            Small with { Points = 0 },
            Small with { Points = 1_000_001 },
            Small with { Estimator = (Lab07Estimator)2 },
            Small with { Estimator = (Lab07Estimator)(-1) },
            Small with { Replicates = 0 },
            Small with { Replicates = 1_001 },
        };
        foreach (var parameters in invalid)
        {
            Should.Throw<ArgumentException>(() => run.Retarget(parameters, OtherSeed));
            Should.Throw<ArgumentException>(() => run.Update(parameters, OtherSeed));
            AssertUnchanged(run, Small, Seed.Default, 45, snapshot);
            run.PairsComputed.ShouldBe(pairs);
        }

        run.Fill(run.Max, int.MaxValue);
        AssertSameValues(new Lab07Run(Small, Seed.Default), run);
    }

    [Fact]
    public void Retarget_OverTheProductLimit_ThrowsAndLeavesRunUnchanged()
    {
        var run = Lab07Run.Unfilled(Small, Seed.Default);
        run.Fill(45, int.MaxValue);
        var snapshot = run.Snapshot(45);
        var pairs = run.PairsComputed;
        foreach (var parameters in new[]
        {
            Small with { Points = 1_000_000, Replicates = 6 },
            Small with { Points = 5_001, Replicates = 1_000 },
        })
        {
            ((long)parameters.Points * parameters.Replicates).ShouldBeGreaterThan(Lab07.WorkLimit);
            Should.Throw<ArgumentException>(() => run.Retarget(parameters, Seed.Default));
            Should.Throw<ArgumentException>(() => run.Update(parameters, OtherSeed));
            Should.Throw<ArgumentException>(() => new Lab07Run(parameters, Seed.Default));
            Should.Throw<ArgumentException>(() => Lab07Run.Unfilled(parameters, Seed.Default));
            AssertUnchanged(run, Small, Seed.Default, 45, snapshot);
            run.PairsComputed.ShouldBe(pairs);
        }

        // On the limit is valid; a retarget computes nothing.
        Should.NotThrow(() => run.Retarget(Small with { Points = 1_000_000, Replicates = 5 }, Seed.Default));
        Should.NotThrow(() => run.Retarget(Small with { Points = 5_000, Replicates = 1_000 }, Seed.Default));
        run.PairsComputed.ShouldBe(pairs);
    }

    [Fact]
    public void Retarget_EstimatorChange_KeepsReadyAndDrawsNothing()
    {
        foreach (var fill in new[] { 45, Small.Points })
        {
            var run = Lab07Run.Unfilled(Small, Seed.Default);
            run.Fill(fill, int.MaxValue);
            var pairs = run.PairsComputed;
            var items = run.ItemsComputed;
            foreach (var estimator in new[] { Lab07Estimator.MeanValue, Lab07Estimator.HitOrMiss, Lab07Estimator.MeanValue })
            {
                run.Retarget(Small with { Estimator = estimator }, Seed.Default);
                run.Ready.ShouldBe(fill);
                run.PairsComputed.ShouldBe(pairs);
                run.ItemsComputed.ShouldBe(items);
                run.Fill(fill, int.MaxValue).ShouldBe(fill);
                run.PairsComputed.ShouldBe(pairs);
                run.Snapshot(fill).Theory.ShouldBe(Lab07Theory.For(Small with { Estimator = estimator }));
            }
        }
    }

    [Fact]
    public void Retarget_EstimatorChange_EqualsNewRun()
    {
        foreach (var (from, to) in new[] { (Lab07Estimator.HitOrMiss, Lab07Estimator.MeanValue), (Lab07Estimator.MeanValue, Lab07Estimator.HitOrMiss) })
        {
            var run = Lab07Run.Unfilled(Small with { Estimator = from }, Seed.Default);
            run.Fill(45, int.MaxValue);
            var final = Small with { Estimator = to };
            run.Retarget(final, Seed.Default);
            var expected = new Lab07Run(final, Seed.Default);
            AssertSameValues(expected, run, 45);
            run.Fill(run.Max, int.MaxValue);
            AssertSameValues(expected, run);
        }
    }

    [Fact]
    public void Retarget_SeedChange_ResetsReadyToZero()
    {
        var run = new Lab07Run(Small, Seed.Default);
        var pairs = run.PairsComputed;
        run.Retarget(Small, OtherSeed);
        run.Ready.ShouldBe(0);
        run.Seed.ShouldBe(OtherSeed);
        run.PairsComputed.ShouldBe(pairs);
        run.Snapshot(0).Points.ShouldBe(0);
        run.Snapshot(0).Spread.Total.ShouldBe(0);
        run.Fill(run.Max, int.MaxValue);
        run.PairsComputed.ShouldBe(2 * pairs);
        AssertSameValues(new Lab07Run(Small, OtherSeed), run);
    }

    [Fact]
    public void Retarget_PointsGrown_KeepsReady()
    {
        var grown = Small with { Points = 150 };
        foreach (var fill in new[] { 40, Small.Points })
        {
            var run = Lab07Run.Unfilled(Small, Seed.Default);
            run.Fill(fill, int.MaxValue);
            var pairs = run.PairsComputed;
            run.Retarget(grown, Seed.Default);
            run.Ready.ShouldBe(fill);
            run.Max.ShouldBe(150);
            run.IsComplete.ShouldBeFalse();
            run.PairsComputed.ShouldBe(pairs);
            AssertSameValues(new Lab07Run(grown, Seed.Default), run, fill);
            run.Fill(run.Max, int.MaxValue);
            run.PairsComputed.ShouldBe(150L * Small.Replicates);
            AssertSameValues(new Lab07Run(grown, Seed.Default), run);
        }
    }

    [Fact]
    public void Retarget_PointsShrunk_ReadyIsMinOfReadyAndN()
    {
        var run = Lab07Run.Unfilled(Small, Seed.Default);
        run.Fill(70, int.MaxValue);
        var pairs = run.PairsComputed;
        run.Retarget(Small with { Points = 80 }, Seed.Default);
        run.Ready.ShouldBe(70);
        run.Retarget(Small with { Points = 50 }, Seed.Default);
        run.Ready.ShouldBe(50);
        run.IsComplete.ShouldBeTrue();
        AssertSameValues(new Lab07Run(Small with { Points = 50 }, Seed.Default), run);
        run.Retarget(Small with { Points = 1 }, Seed.Default);
        run.Ready.ShouldBe(1);
        run.PairsComputed.ShouldBe(pairs);

        // The points beyond N were kept: back to 100, Ready is the computed 70 again.
        run.Retarget(Small, Seed.Default);
        run.Ready.ShouldBe(70);
        run.PairsComputed.ShouldBe(pairs);
        AssertSameValues(new Lab07Run(Small, Seed.Default), run, 70);
    }

    [Fact]
    public void Retarget_ReplicatesGrown_ReadyIsMinimumComputedAndOldRunsKept()
    {
        var run = Lab07Run.Unfilled(Small with { Replicates = 3 }, Seed.Default);
        run.Fill(70, int.MaxValue);
        var pairs = run.PairsComputed;
        run.Retarget(Small, Seed.Default);
        run.Ready.ShouldBe(0);
        run.Replicates.ShouldBe(6);
        run.PairsComputed.ShouldBe(pairs);

        // The new runs start at 0: up to 70 a point costs 3, after it 6.
        run.Fill(50, int.MaxValue).ShouldBe(50);
        (run.PairsComputed - pairs).ShouldBe(150);
        run.Fill(run.Max, int.MaxValue);
        (run.PairsComputed - pairs).ShouldBe(3 * 100 + 3 * 30);
        AssertSameValues(new Lab07Run(Small, Seed.Default), run);
    }

    [Fact]
    public void Retarget_ReplicatesShrunk_ReadyMayRise()
    {
        var run = Lab07Run.Unfilled(Small with { Replicates = 3 }, Seed.Default);
        run.Fill(70, int.MaxValue);
        run.Retarget(Small, Seed.Default);
        run.Fill(20, int.MaxValue).ShouldBe(20);
        var pairs = run.PairsComputed;

        run.Retarget(Small with { Replicates = 4 }, Seed.Default);
        run.Ready.ShouldBe(20);
        run.Retarget(Small with { Replicates = 3 }, Seed.Default);
        run.Ready.ShouldBe(70);
        run.Retarget(Small with { Replicates = 1 }, Seed.Default);
        run.Ready.ShouldBe(70);
        run.PairsComputed.ShouldBe(pairs);
        AssertSameValues(new Lab07Run(Small with { Replicates = 1 }, Seed.Default), run, 70);
        run.Retarget(Small with { Replicates = 3 }, Seed.Default);
        AssertSameValues(new Lab07Run(Small with { Replicates = 3 }, Seed.Default), run, 70);
    }

    [Fact]
    public void Retarget_DuringPartialFill_SupersedesOldInputs()
    {
        var final = new Lab07Parameters(130, Lab07Estimator.MeanValue, 9);
        foreach (var seed in new[] { Seed.Default, OtherSeed })
        {
            var run = Lab07Run.Unfilled(Small, Seed.Default);
            run.Fill(45, int.MaxValue);
            run.Retarget(final, seed);
            run.Fill(33, int.MaxValue);
            run.Fill(run.Max, int.MaxValue);
            AssertSameValues(new Lab07Run(final, seed), run);
        }
    }

    // ---- Update ----

    [Fact]
    public void Update_PointsGrownThenShrunk_RestoresIdenticalSnapshots()
    {
        var run = new Lab07Run(Small, Seed.Default);
        var expected = run.Snapshot(run.Max);
        var pairs = run.PairsComputed;
        run.Update(Small with { Points = 200 }, Seed.Default);
        run.Update(Small, Seed.Default);
        AssertSnapshotEqual(expected, run.Snapshot(run.Max));
        AssertSameValues(new Lab07Run(Small, Seed.Default), run);
        run.PairsComputed.ShouldBe(pairs + 100L * Small.Replicates);

        // Shrunk and grown back within computed points: nothing new.
        pairs = run.PairsComputed;
        run.Update(Small with { Points = 33 }, Seed.Default);
        run.Update(Small, Seed.Default);
        run.PairsComputed.ShouldBe(pairs);
        AssertSnapshotEqual(expected, run.Snapshot(run.Max));
    }

    [Fact]
    public void Update_ReplicatesGrownThenShrunk_RestoresIdenticalSnapshots()
    {
        var run = new Lab07Run(Small, Seed.Default);
        var expected = run.Snapshot(run.Max);
        var pairs = run.PairsComputed;
        run.Update(Small with { Replicates = 12 }, Seed.Default);
        run.Update(Small, Seed.Default);
        AssertSnapshotEqual(expected, run.Snapshot(run.Max));
        AssertSameValues(new Lab07Run(Small, Seed.Default), run);
        run.PairsComputed.ShouldBe(pairs + 6L * Small.Points);

        pairs = run.PairsComputed;
        run.Update(Small with { Replicates = 2 }, Seed.Default);
        run.Update(Small, Seed.Default);
        run.PairsComputed.ShouldBe(pairs);
        AssertSnapshotEqual(expected, run.Snapshot(run.Max));
    }

    [Fact]
    public void Update_SeedChangeAfterReplicatesShrunkThenGrown_EqualsNewRun()
    {
        // The seed change invalidates the runs retained beyond R and the points beyond N.
        var run = new Lab07Run(Small with { Points = 150 }, Seed.Default);
        run.Update(Small with { Points = 40, Replicates = 2 }, Seed.Default);
        run.Update(Small with { Points = 40, Replicates = 2 }, OtherSeed);
        run.Update(Small, OtherSeed);
        AssertSameValues(new Lab07Run(Small, OtherSeed), run);
    }

    [Fact]
    public void Update_AnySequenceOfChanges_EqualsNewRunWithFinalInputs()
    {
        var steps = new (Lab07Parameters Parameters, Seed Seed, int Fill)[]
        {
            (Small, Seed.Default, int.MaxValue),
            (Small with { Points = 150 }, Seed.Default, 120),
            (Small with { Points = 150, Replicates = 3 }, Seed.Default, int.MaxValue),
            (Small with { Points = 150, Replicates = 9, Estimator = Lab07Estimator.MeanValue }, Seed.Default, 40),
            (Small with { Points = 60, Replicates = 12 }, Seed.Default, 33),
            (Small with { Points = 200, Replicates = 2 }, OtherSeed, 170),
            (Small with { Points = 200, Replicates = 20, Estimator = Lab07Estimator.MeanValue }, OtherSeed, 65),
            (Small with { Points = 90, Replicates = 4 }, OtherSeed, 64),
            (Small with { Points = 130, Replicates = 7, Estimator = Lab07Estimator.MeanValue }, Seed.Default, 0),
        };
        var run = Lab07Run.Unfilled(Defaults, Seed.Default);
        foreach (var (parameters, seed, fill) in steps)
        {
            run.Retarget(parameters, seed);
            run.Fill(fill, int.MaxValue);
        }

        var (final, finalSeed, _) = steps[^1];
        run.Fill(run.Max, int.MaxValue);
        AssertSameValues(new Lab07Run(final, finalSeed), run);
    }

    [Fact]
    public void Update_ParameterRangeCorners_DoNotThrowAndValuesAreFinite()
    {
        // The corners filled completely (about 11 000 pairs); (5 000, 1 000) is skipped (5 M pairs).
        foreach (var (n, replicates) in new[] { (1, 1), (1, 1_000), (1_000, 10) })
        {
            foreach (var estimator in new[] { Lab07Estimator.HitOrMiss, Lab07Estimator.MeanValue })
            {
                var parameters = new Lab07Parameters(n, estimator, replicates);
                var run = Lab07Run.Unfilled(Defaults, Seed.Default);
                Should.NotThrow(() => run.Update(parameters, Seed.Default));
                run.IsComplete.ShouldBeTrue();
                var what = $"{parameters}";
                AssertFinite(run, n, what);
                var snapshot = run.Snapshot(n);
                snapshot.Spread.Total.ShouldBe(replicates, what);
                snapshot.ReplicateMean.Value.ShouldBeInRange(0, 4, what);
                if (replicates >= 2)
                {
                    double.IsFinite(snapshot.ReplicateStandardDeviation.Value).ShouldBeTrue(what);
                }
            }
        }

        // (1 000 000, 1) unfilled, read by Point and RunningEstimate only up to 2 000.
        var large = Lab07Run.Unfilled(new Lab07Parameters(1_000_000, Lab07Estimator.MeanValue, 1), Seed.Default);
        Should.NotThrow(() => large.Fill(2_000, int.MaxValue)).ShouldBe(2_000);
        large.PairsComputed.ShouldBe(2_000);
        AssertFinite(large, 2_000, "N 1 000 000");
        var last = large.Point(999_999);
        last.U1.ShouldBeInRange(0, 1);
        last.Height.ShouldBeInRange(0, 4);
    }

    // ---- Pinned v1 values ----

    // Engine v1, seed 3f9a01c2, generated once by this implementation and pinned (spec Q-023).
    // Margins at pinning: the nearest u1^2 + u2^2 is 9.3e-6 from 1, the nearest T_r 7.5e-4 from
    // a bin edge.
    [Fact]
    public void Snapshot_HitFixture_MatchesPinnedV1GoldenValues()
    {
        AssertMatchesGolden(
            new Lab07Parameters(2_000, Lab07Estimator.HitOrMiss, 50),
            [
                new GoldenPoint(0, 0.19298094886836836, 0.3263679009416006, true, 3.92481001501752),
                new GoldenPoint(1, 0.6602635043743587, 0.6159206463805121, true, 3.004136094896611),
                new GoldenPoint(1_999, 0.3538753160752247, 0.812101148731951, true, 3.741170427922598),
            ],
            [
                new GoldenAt(1, 1, 4, 2.88, 1.8142294704442907),
                new GoldenAt(2, 2, 4, 2.919999999999999, 1.1577599765345603),
                new GoldenAt(31, 29, 3.7419354838709675, 3.1122580645161295, 0.29219933228290296),
                new GoldenAt(32, 30, 3.75, 3.1125, 0.27577580734786605),
                new GoldenAt(33, 31, 3.757575757575758, 3.107878787878788, 0.2842781695754963),
                new GoldenAt(100, 86, 3.44, 3.128, 0.13303367687797496),
                new GoldenAt(2_000, 1_598, 3.196, 3.13968, 0.03630564132248235),
            ],
            [0, 0, 0, 0, 0, 0, 0, 0, 0, 2, 0, 1, 2, 0, 3, 4, 3, 5, 2, 4, 3, 5, 4, 1, 4, 2, 2, 2, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0],
            0,
            0);
    }

    // Margins at pinning: the nearest u1^2 + u2^2 is 1.2e-3 from 1, the nearest T_r 1.2e-3 from a
    // bin edge.
    [Fact]
    public void Snapshot_MeanValueFixture_MatchesPinnedV1GoldenValues()
    {
        AssertMatchesGolden(
            new Lab07Parameters(100, Lab07Estimator.MeanValue, 3),
            [
                new GoldenPoint(0, 0.19298094886836836, 0.3263679009416006, true, 3.92481001501752),
                new GoldenPoint(1, 0.6602635043743587, 0.6159206463805121, true, 3.004136094896611),
                new GoldenPoint(99, 0.4150111023512545, 0.7405810752817622, true, 3.639265387245501),
            ],
            [
                new GoldenAt(1, 1, 3.92481001501752, 3.9449354243326544, 0.044342395077869357),
                new GoldenAt(2, 2, 3.4644730549570655, 3.7666250066578812, 0.26455935965821853),
                new GoldenAt(31, 29, 3.447053629978738, 3.375579091225149, 0.08116332938315018),
                new GoldenAt(32, 30, 3.432237956954856, 3.3802337463833445, 0.06355740660186192),
                new GoldenAt(33, 31, 3.437696605153319, 3.3883792406337863, 0.054270425608248025),
                new GoldenAt(100, 86, 3.315390465085899, 3.269220358380899, 0.06465808723557218),
            ],
            [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 1, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0],
            0,
            0);
    }

    // ---- Statistics ----

    // 3.8: the hit share over all N x R pairs of the pool.
    [Fact]
    public void Snapshot_PooledHitShareWithinFourBinomialStandardErrorsOfQuarterPi()
    {
        var pooled = Pooled.Value;
        var pairs = PooledParameters.Points * PooledParameters.Replicates;
        var share = (double)pooled.Hits / pairs;
        var quarterPi = Math.PI / 4;
        var standardError = Math.Sqrt(quarterPi * (1 - quarterPi) / pairs);
        Math.Abs(share - quarterPi).ShouldBeLessThanOrEqualTo(4 * standardError, $"hit share {share:R} against {quarterPi:R}");
    }

    // LAB07-5: the sd over R runs estimates sigma_k = sqrt(v / k). The standard error of a sample
    // sd over R runs is (sigma_k / 2) sqrt(g2 / (k R) + 2 / (R - 1)), with g2 the per-point excess
    // kurtosis (a run's mean over k points has excess kurtosis g2 / k). g2 from mpmath (spec Q-023,
    // Acceptance): hit-or-miss (1 - 6 p q) / (p q) at p = pi / 4, mean value that of
    // 4 sqrt(1 - U^2) from its moments pi / 4, 2 / 3, 3 pi / 16 and 8 / 15.
    [Theory]
    [InlineData(Lab07Estimator.HitOrMiss, -0.066968)]
    [InlineData(Lab07Estimator.MeanValue, 0.493943)]
    public void Snapshot_ReplicateSdWithinFourStandardErrorsOfRootVOverK_BothEstimators(Lab07Estimator estimator, double excessKurtosis)
    {
        var snapshot = Pooled.Value.Of(estimator);
        var k = PooledParameters.Points;
        var replicates = PooledParameters.Replicates;
        var sigma = Math.Sqrt(Lab07Theory.For(PooledParameters with { Estimator = estimator }).VariancePerPoint / k);
        var standardError = sigma / 2 * Math.Sqrt(excessKurtosis / ((double)k * replicates) + 2.0 / (replicates - 1));
        var sd = snapshot.ReplicateStandardDeviation.Value;
        Math.Abs(sd - sigma).ShouldBeLessThanOrEqualTo(4 * standardError, $"{estimator}: sd {sd:R} against {sigma:R}");
    }

    [Theory]
    [InlineData(Lab07Estimator.HitOrMiss)]
    [InlineData(Lab07Estimator.MeanValue)]
    public void Snapshot_ReplicateMeanWithinFourStandardErrorsOfPi_BothEstimators(Lab07Estimator estimator)
    {
        var snapshot = Pooled.Value.Of(estimator);
        var k = PooledParameters.Points;
        var sigma = Math.Sqrt(Lab07Theory.For(PooledParameters with { Estimator = estimator }).VariancePerPoint / k);
        var mean = snapshot.ReplicateMean.Value;
        Math.Abs(mean - Math.PI).ShouldBeLessThanOrEqualTo(4 * sigma / Math.Sqrt(PooledParameters.Replicates), $"{estimator}: mean {mean:R}");
    }

    // ---- Helpers ----

    // One pinned main-run point.
    private sealed record GoldenPoint(int I, double U1, double U2, bool Hit, double Height);

    // The pinned main-run readouts and replicate statistics at progress P.
    private sealed record GoldenAt(int P, int Hits, double Estimate, double ReplicateMean, double ReplicateStandardDeviation);

    private static void AssertMatchesGolden(Lab07Parameters parameters, GoldenPoint[] points, GoldenAt[] at, long[] counts, long below, long above)
    {
        var run = new Lab07Run(parameters, Seed.Default);

        // Golden margin first (08-Testing-Strategy.md): no pair of any run within 1e-12 of the
        // circle, so no hit can flip on a device that rounds differently ...
        for (var r = 0; r < run.Replicates; r++)
        {
            var generator = new Xoshiro256StarStar(StreamKey.Item(StreamKey.Base(Seed.Default, "lab07", "reps"), (ulong)r));
            for (var i = 0; i < run.Points; i++)
            {
                double u1, u2;
                if (r == 0)
                {
                    var point = run.Point(i);
                    (u1, u2) = (point.U1, point.U2);
                }
                else
                {
                    u1 = generator.NextUniform();
                    u2 = generator.NextUniform();
                }

                var distance = Math.Abs(u1 * u1 + u2 * u2 - 1);
                if (distance <= 1e-12)
                {
                    distance.ShouldBeGreaterThan(1e-12, $"run {r}, i = {i}: ({u1:R}, {u2:R}) is on the circle");
                }
            }
        }

        // ... and over the pinned snapshots no T_r within 1e-9 of a bin edge.
        foreach (var golden in at)
        {
            var spread = run.Snapshot(golden.P).Spread;
            var scale = Math.Sqrt(Lab07Theory.HitVariance / golden.P);
            foreach (var piHat in ReferencePiHats(Seed.Default, parameters.Estimator, parameters.Replicates, golden.P))
            {
                var t = (piHat - Math.PI) / scale;
                for (var i = 0; i <= Lab07.SpreadBinCount; i++)
                {
                    var edge = spread.Edge(i);
                    var margin = 1e-9 * Math.Max(1, Math.Abs(edge));
                    if (Math.Abs(t - edge) <= margin)
                    {
                        Math.Abs(t - edge).ShouldBeGreaterThan(margin, $"p = {golden.P}: T = {t:R} is at bin edge {edge:R}");
                    }
                }
            }
        }

        // Every value is bit-exact (spec Q-023, item 4).
        foreach (var golden in points)
        {
            var point = run.Point(golden.I);
            var what = $"i = {golden.I}";
            Bits(point.U1).ShouldBe(Bits(golden.U1), $"{what}, U1");
            Bits(point.U2).ShouldBe(Bits(golden.U2), $"{what}, U2");
            point.Hit.ShouldBe(golden.Hit, $"{what}, hit");
            Bits(point.Height).ShouldBe(Bits(golden.Height), $"{what}, height");
        }

        foreach (var golden in at)
        {
            var snapshot = run.Snapshot(golden.P);
            var what = $"p = {golden.P}";
            snapshot.Progress.ShouldBe(golden.P, what);
            snapshot.Points.ShouldBe(golden.P, what);
            snapshot.Hits.ShouldBe(golden.Hits, $"{what}, hits");
            AssertEstimateEqual(Estimate.Of(golden.Estimate), snapshot.Estimate, $"{what}, estimate");
            AssertEstimateEqual(Estimate.Of(golden.ReplicateMean), snapshot.ReplicateMean, $"{what}, replicate mean");
            AssertEstimateEqual(Estimate.Of(golden.ReplicateStandardDeviation), snapshot.ReplicateStandardDeviation, $"{what}, replicate sd");
        }

        var histogram = run.Snapshot(run.Points).Spread;
        histogram.Counts.ToArray().ShouldBe(counts, "counts");
        histogram.Below.ShouldBe(below, "below");
        histogram.Above.ShouldBe(above, "above");
        histogram.Total.ShouldBe(run.Replicates);
    }

    // n 400, reps 1 000 at the default seed (400 000 pairs, paid once), read at N for hit-or-miss,
    // then retargeted to the mean value (no draws) and read again: shared by the statistical tests.
    private static readonly Lab07Parameters PooledParameters = new(400, Lab07Estimator.HitOrMiss, 1_000);

    private static readonly Lazy<PooledRun> Pooled = new(RunPooled);

    private sealed record PooledRun(Lab07Snapshot HitOrMiss, Lab07Snapshot MeanValue, long Hits)
    {
        public Lab07Snapshot Of(Lab07Estimator estimator) => estimator == Lab07Estimator.MeanValue ? MeanValue : HitOrMiss;
    }

    private static PooledRun RunPooled()
    {
        var run = new Lab07Run(PooledParameters, Seed.Default);
        var k = PooledParameters.Points;
        var replicates = PooledParameters.Replicates;
        var hitOrMiss = run.Snapshot(k);

        var pairs = run.PairsComputed;
        run.Retarget(PooledParameters with { Estimator = Lab07Estimator.MeanValue }, Seed.Default);
        run.Ready.ShouldBe(k, "an estimator change keeps every point");
        run.PairsComputed.ShouldBe(pairs, "an estimator change draws nothing");
        var meanValue = run.Snapshot(k);

        // Each run's hit-or-miss pi-hat is 4 H_r / k, so the hits over all pairs are
        // mean x R x k / 4, an integer up to the fold's rounding.
        var hits = hitOrMiss.ReplicateMean.Value * replicates * k / 4;
        Math.Abs(hits - Math.Round(hits)).ShouldBeLessThan(1e-6, "the pooled hit count");
        return new PooledRun(hitOrMiss, meanValue, (long)Math.Round(hits));
    }

    // Every main-run point and running estimate up to k, and the snapshot at k, are finite;
    // pi-hat is in [0, 4].
    private static void AssertFinite(Lab07Run run, int k, string what)
    {
        for (var i = 0; i < k; i++)
        {
            var point = run.Point(i);
            if (!(point.U1 > 0 && point.U1 < 1 && point.U2 > 0 && point.U2 < 1 && point.Height >= 0 && point.Height <= 4))
            {
                false.ShouldBeTrue($"{what}, i = {i}: {point}");
            }
        }

        for (var j = 1; j <= k; j++)
        {
            var estimate = run.RunningEstimate(j).Value;
            if (!(estimate >= 0 && estimate <= 4))
            {
                estimate.ShouldBeInRange(0, 4, $"{what}, k = {j}");
            }
        }

        var snapshot = run.Snapshot(k);
        snapshot.Estimate.Value.ShouldBeInRange(0, 4, what);
        double.IsFinite(snapshot.AbsoluteError.Value).ShouldBeTrue(what);
        double.IsFinite(snapshot.StandardError.Value).ShouldBeTrue(what);
        double.IsFinite(snapshot.SpreadScale).ShouldBeTrue(what);
        snapshot.SpreadScale.ShouldBeGreaterThan(0, what);
    }

    // Replicate run r's pi-hat after k points, from item r of ("lab07", "reps") in pairs.
    private static double StreamPiHat(Seed seed, int r, int k, Lab07Estimator estimator = Lab07Estimator.HitOrMiss)
    {
        var generator = new Xoshiro256StarStar(StreamKey.Item(StreamKey.Base(seed, "lab07", "reps"), (ulong)r));
        var hits = 0;
        var sum = 0.0;
        for (var i = 0; i < k; i++)
        {
            var u1 = generator.NextUniform();
            var u2 = generator.NextUniform();
            hits += u1 * u1 + u2 * u2 <= 1.0 ? 1 : 0;
            sum += 4 * Math.Sqrt(1 - u1 * u1);
        }

        return estimator == Lab07Estimator.MeanValue ? sum / k : 4.0 * hits / k;
    }

    // The main run's pi-hat after k points, from item i of ("lab07", "points") per point.
    private static (int Hits, double PiHat) MainPiHat(Seed seed, int k, Lab07Estimator estimator)
    {
        var baseKey = StreamKey.Base(seed, "lab07", "points");
        var hits = 0;
        var sum = 0.0;
        for (var i = 0; i < k; i++)
        {
            var generator = new Xoshiro256StarStar(StreamKey.Item(baseKey, (ulong)i));
            var u1 = generator.NextUniform();
            var u2 = generator.NextUniform();
            hits += u1 * u1 + u2 * u2 <= 1.0 ? 1 : 0;
            sum += 4 * Math.Sqrt(1 - u1 * u1);
        }

        return (hits, estimator == Lab07Estimator.MeanValue ? sum / k : 4.0 * hits / k);
    }

    // pi-hat of runs 0..R-1 after k >= 1 points, recomputed from zero from the streams.
    private static double[] ReferencePiHats(Seed seed, Lab07Estimator estimator, int replicates, int k)
    {
        var piHats = new double[replicates];
        piHats[0] = MainPiHat(seed, k, estimator).PiHat;
        for (var r = 1; r < replicates; r++)
        {
            piHats[r] = StreamPiHat(seed, r, k, estimator);
        }

        return piHats;
    }

    // The run's snapshot at k equals every value recomputed from zero from the streams, bitwise.
    private static void AssertMatchesRecompute(Lab07Run run, int k, string what)
    {
        what = $"{what}, k = {k}";
        var snapshot = run.Snapshot(k);
        snapshot.Points.ShouldBe(k, what);
        snapshot.Theory.ShouldBe(Lab07Theory.For(run.Parameters), what);
        if (k == 0)
        {
            snapshot.Hits.ShouldBe(0, what);
            snapshot.Estimate.IsDefined.ShouldBeFalse(what);
            snapshot.Spread.Total.ShouldBe(0, what);
            return;
        }

        var estimator = run.Parameters.Estimator;
        var statistics = new RunningStatistics();
        var spread = new ContinuousHistogram(-Lab07.SpreadRange, Lab07.SpreadRange, Lab07.SpreadBinCount);
        var scale = Math.Sqrt(Lab07Theory.HitVariance / k);
        foreach (var piHat in ReferencePiHats(run.Seed, estimator, run.Replicates, k))
        {
            statistics.Add(piHat);
            spread.Add((piHat - Math.PI) / scale);
        }

        var (hits, estimate) = MainPiHat(run.Seed, k, estimator);
        snapshot.Hits.ShouldBe(hits, what);
        Bits(snapshot.Estimate.Value).ShouldBe(Bits(estimate), $"{what}, estimate");
        Bits(snapshot.AbsoluteError.Value).ShouldBe(Bits(Math.Abs(estimate - Math.PI)), $"{what}, error");
        AssertEstimateEqual(Lab07Theory.For(run.Parameters).StandardErrorAt(k), snapshot.StandardError, $"{what}, standard error");
        AssertEstimateEqual(statistics.Mean, snapshot.ReplicateMean, $"{what}, mean");
        AssertEstimateEqual(statistics.StandardDeviation, snapshot.ReplicateStandardDeviation, $"{what}, sd");
        Bits(snapshot.SpreadScale).ShouldBe(Bits(scale), $"{what}, scale");
        AssertHistogramEqual(spread, snapshot.Spread, what);
    }

    // Every value of two snapshots, bitwise, with their progress and prefix.
    private static void AssertSnapshotEqual(Lab07Snapshot expected, Lab07Snapshot actual)
    {
        actual.Progress.ShouldBe(expected.Progress);
        actual.Prefix.ShouldBe(expected.Prefix);
        actual.IsProvisional.ShouldBe(expected.IsProvisional);
        AssertValuesEqual(expected, actual);
    }

    // Every value of two snapshots, bitwise, whatever their progress.
    private static void AssertValuesEqual(Lab07Snapshot expected, Lab07Snapshot actual)
    {
        actual.Points.ShouldBe(expected.Points, "points");
        actual.Hits.ShouldBe(expected.Hits, "hits");
        AssertEstimateEqual(expected.Estimate, actual.Estimate, "estimate");
        AssertEstimateEqual(expected.AbsoluteError, actual.AbsoluteError, "absolute error");
        AssertEstimateEqual(expected.StandardError, actual.StandardError, "standard error");
        AssertEstimateEqual(expected.ReplicateMean, actual.ReplicateMean, "replicate mean");
        AssertEstimateEqual(expected.ReplicateStandardDeviation, actual.ReplicateStandardDeviation, "replicate sd");
        Bits(actual.SpreadScale).ShouldBe(Bits(expected.SpreadScale), "spread scale");
        AssertHistogramEqual(expected.Spread, actual.Spread, "spread");
        actual.Theory.ShouldBe(expected.Theory, "theory");
    }

    private static void AssertHistogramEqual(ContinuousHistogram expected, ContinuousHistogram actual, string what)
    {
        actual.Counts.ToArray().ShouldBe(expected.Counts.ToArray(), $"{what}, counts");
        actual.Below.ShouldBe(expected.Below, $"{what}, below");
        actual.Above.ShouldBe(expected.Above, $"{what}, above");
        actual.Total.ShouldBe(expected.Total, $"{what}, total");
        for (var i = 0; i <= expected.Counts.Length; i++)
        {
            Bits(actual.Edge(i)).ShouldBe(Bits(expected.Edge(i)), $"{what}, edge {i}");
        }
    }

    private static void AssertEstimateEqual(Estimate expected, Estimate actual, string what)
    {
        actual.IsDefined.ShouldBe(expected.IsDefined, what);
        if (expected.IsDefined)
        {
            Bits(actual.Value).ShouldBe(Bits(expected.Value), what);
        }
        else
        {
            actual.Reason.ShouldBe(expected.Reason, what);
        }
    }

    // The run still has its inputs, its Ready and its snapshot at Ready.
    private static void AssertUnchanged(Lab07Run run, Lab07Parameters parameters, Seed seed, int ready, Lab07Snapshot snapshot)
    {
        run.Parameters.ShouldBe(parameters);
        run.Seed.ShouldBe(seed);
        run.Points.ShouldBe(parameters.Points);
        run.Replicates.ShouldBe(parameters.Replicates);
        run.Ready.ShouldBe(ready);
        AssertSnapshotEqual(snapshot, run.Snapshot(ready));
    }

    // The same inputs and Ready, and the same values up to Ready, bitwise.
    private static void AssertSameValues(Lab07Run expected, Lab07Run actual)
    {
        actual.Ready.ShouldBe(expected.Ready);
        AssertSameValues(expected, actual, expected.Ready);
    }

    // The same inputs, every running estimate up to count and the snapshots around the
    // checkpoints up to count, bitwise.
    private static void AssertSameValues(Lab07Run expected, Lab07Run actual, int count)
    {
        actual.Parameters.ShouldBe(expected.Parameters);
        actual.Seed.ShouldBe(expected.Seed);
        actual.Points.ShouldBe(expected.Points);
        actual.Replicates.ShouldBe(expected.Replicates);
        actual.Ready.ShouldBeGreaterThanOrEqualTo(count);
        for (var k = 1; k <= count; k++)
        {
            if (Bits(actual.RunningEstimate(k).Value) != Bits(expected.RunningEstimate(k).Value))
            {
                Bits(actual.RunningEstimate(k).Value).ShouldBe(Bits(expected.RunningEstimate(k).Value), $"estimate at {k}");
            }
        }

        foreach (var k in AroundCheckpoints.Where(k => k < count).Append(count))
        {
            AssertSnapshotEqual(expected.Snapshot(k), actual.Snapshot(k));
        }
    }

    private static long Bits(double value) => BitConverter.DoubleToInt64Bits(value);
}
