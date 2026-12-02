using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

public class Lab05RunTests
{
    private static readonly Lab05Parameters Defaults = Lab05Parameters.From(Lab05.Definition.Defaults());

    private static readonly Seed OtherSeed = new(0x5eed_0001);

    // The size rule (spec Q-018, Acceptance): n <= 20 and R <= 300 for the sequence, chunk and
    // retarget tests, family in {1, 7, 20} so incomplete trailing blocks occur. n 7: a replicate
    // costs 7 observations and 1 fold; 260 = 37 x 7 + 1, so m 7 leaves a trailing block of 1.
    // mu 0.3 and alpha 0.1 give enough rejections that the families differ.
    private static readonly Lab05Parameters Small =
        Defaults with { Mu = 0.3, Observations = 7, Alpha = 0.1, Replicates = 260, FamilySize = 7 };

    // Checkpoint tests: R up to 2 500 at n 1 or 2 (at most 5 000 draws).
    private static readonly Lab05Parameters Checkpointed =
        Defaults with { Mu = 0.4, Observations = 2, Alpha = 0.1, Replicates = 2_500, FamilySize = 7 };

    // ---- Tests ----

    [Fact]
    public void Test_ReplicateR_ReadsTheLab05ObsStreamRInOrder()
    {
        foreach (var seed in new[] { Seed.Default, new Seed(0), new Seed(0xffffffff) })
        {
            var parameters = Small with { Mu = 0.6, Observations = 20, Replicates = 7 };
            var run = new Lab05Run(parameters, seed);
            var theory = Lab05Theory.For(parameters);

            for (var r = 0; r < parameters.Replicates; r++)
            {
                var w = Math.Sqrt(parameters.Observations) * WelfordMean(StandardValues(seed, r, parameters.Observations));
                var test = run.Test(r);
                test.Replicate.ShouldBe(r);
                Bits(test.Z).ShouldBe(Bits(w + theory.Delta), $"seed {seed}, r = {r}");
            }
        }
    }

    [Fact]
    public void Test_ZIsRootNXbarMinusMu0OverSigmaFromTheObservations()
    {
        foreach (var n in new[] { 1, 7, 20 })
        {
            var parameters = Small with { Mu0 = -1.2, Mu = 3.7, Sigma = 2.3, Observations = n, Replicates = 50 };
            var run = new Lab05Run(parameters, Seed.Default);

            for (var r = 0; r < parameters.Replicates; r++)
            {
                // The data form (doc 04): x_j = mu + sigma e_j, Z = sqrt(n) (xbar - mu0) / sigma.
                var xbar = StandardValues(Seed.Default, r, n).Select(e => parameters.Mu + parameters.Sigma * e).Average();
                var expected = Math.Sqrt(n) * (xbar - parameters.Mu0) / parameters.Sigma;
                run.Test(r).Z.ShouldBe(expected, 1e-9, $"n = {n}, r = {r}");
            }
        }
    }

    [Fact]
    public void Test_PValue_IsTwiceCdfOfMinusAbsZ()
    {
        foreach (var parameters in new[] { Small, Small with { Mu = 0 }, Small with { Mu0 = -5, Mu = 5, Sigma = 0.1, Observations = 20 } })
        {
            var run = new Lab05Run(parameters, Seed.Default);
            for (var r = 0; r < run.Replicates; r++)
            {
                var test = run.Test(r);
                Bits(test.PValue).ShouldBe(Bits(2 * Normal.Cdf(-Math.Abs(test.Z))), $"r = {r}");
                test.PValue.ShouldBeInRange(0, 1);
            }
        }
    }

    [Fact]
    public void Test_Rejected_IsStrictAbsZOverCriticalValue()
    {
        foreach (var parameters in new[] { Small, Small with { Mu = 0, Alpha = 0.5 }, Small with { Alpha = 0.001, Mu = 1 } })
        {
            var run = new Lab05Run(parameters, Seed.Default);
            var criticalValue = Lab05Theory.For(parameters).CriticalValue;
            var rejections = 0;
            for (var r = 0; r < run.Replicates; r++)
            {
                var test = run.Test(r);
                test.Rejected.ShouldBe(Math.Abs(test.Z) > criticalValue, $"{parameters}, r = {r}");
                rejections += test.Rejected ? 1 : 0;
            }

            // Both outcomes occur, so the test is not vacuous.
            rejections.ShouldBeGreaterThan(0);
            rejections.ShouldBeLessThan(run.Replicates);
            run.Snapshot(run.Max).Rejections.ShouldBe(rejections);
        }
    }

    [Fact]
    public void Test_OutOfRangeOrBeyondReady_Throws()
    {
        var run = Lab05Run.Unfilled(Small, Seed.Default);
        Should.Throw<InvalidOperationException>(() => run.Test(0));

        run.Fill(10, int.MaxValue).ShouldBe(10);
        Should.NotThrow(() => run.Test(9));
        Should.Throw<InvalidOperationException>(() => run.Test(10));
        Should.Throw<InvalidOperationException>(() => run.Test(run.Replicates - 1));
        Should.Throw<ArgumentOutOfRangeException>(() => run.Test(-1)).ParamName.ShouldBe("replicate");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Test(run.Replicates)).ParamName.ShouldBe("replicate");
    }

    [Fact]
    public void RunningRejectionRate_OutOfRangeOrBeyondReady_Throws()
    {
        var run = Lab05Run.Unfilled(Small, Seed.Default);
        Should.Throw<InvalidOperationException>(() => run.RunningRejectionRate(1));

        run.Fill(10, int.MaxValue);
        Should.NotThrow(() => run.RunningRejectionRate(1));
        Should.NotThrow(() => run.RunningRejectionRate(10));
        Should.Throw<InvalidOperationException>(() => run.RunningRejectionRate(11));
        Should.Throw<InvalidOperationException>(() => run.RunningRejectionRate(run.Replicates));
        Should.Throw<ArgumentOutOfRangeException>(() => run.RunningRejectionRate(0)).ParamName.ShouldBe("k");
        Should.Throw<ArgumentOutOfRangeException>(() => run.RunningRejectionRate(-1)).ParamName.ShouldBe("k");
        Should.Throw<ArgumentOutOfRangeException>(() => run.RunningRejectionRate(run.Replicates + 1)).ParamName.ShouldBe("k");
    }

    [Fact]
    public void FamilyHasRejection_OutOfRangeOrBeyondReady_Throws()
    {
        // m 7, R 260: blocks 0..36 exist; at Ready 20 blocks 0 and 1 are complete.
        var run = Lab05Run.Unfilled(Small, Seed.Default);
        Should.Throw<InvalidOperationException>(() => run.FamilyHasRejection(0));

        run.Fill(20, int.MaxValue);
        Should.NotThrow(() => run.FamilyHasRejection(0));
        Should.NotThrow(() => run.FamilyHasRejection(1));
        Should.Throw<InvalidOperationException>(() => run.FamilyHasRejection(2));
        Should.Throw<InvalidOperationException>(() => run.FamilyHasRejection(36));
        Should.Throw<ArgumentOutOfRangeException>(() => run.FamilyHasRejection(37)).ParamName.ShouldBe("b");
        Should.Throw<ArgumentOutOfRangeException>(() => run.FamilyHasRejection(-1)).ParamName.ShouldBe("b");

        // The trailing incomplete block is never addressable, even when the run is complete.
        run.Fill(run.Max, int.MaxValue);
        Should.NotThrow(() => run.FamilyHasRejection(36));
        Should.Throw<ArgumentOutOfRangeException>(() => run.FamilyHasRejection(37)).ParamName.ShouldBe("b");

        // R < m: no block exists, so every b throws out of range.
        var tooShort = new Lab05Run(Small with { Replicates = 5 }, Seed.Default);
        tooShort.IsComplete.ShouldBeTrue();
        Should.Throw<ArgumentOutOfRangeException>(() => tooShort.FamilyHasRejection(0)).ParamName.ShouldBe("b");
        Should.Throw<ArgumentOutOfRangeException>(() => tooShort.FamilyHasRejection(-1)).ParamName.ShouldBe("b");
    }

    [Fact]
    public void FamilyHasRejection_EqualsAnyRejectedTestInTheBlock()
    {
        foreach (var m in new[] { 7, 20 })
        {
            var final = Small with { FamilySize = m, Replicates = 141 };

            // A family change mid-fill, then an R shrink across a block start (140 starts a block
            // for m 7 and m 20), then the rest.
            var run = Lab05Run.Unfilled(Small with { FamilySize = m == 7 ? 20 : 7 }, Seed.Default);
            run.Fill(150, int.MaxValue);
            run.Retarget(Small with { FamilySize = m }, Seed.Default);
            run.Fill(200, int.MaxValue);
            run.Retarget(final, Seed.Default);
            run.Ready.ShouldBe(141);

            var expected = new Lab05Run(final, Seed.Default);
            AssertSameValues(expected, run);
            var holding = 0;
            for (var b = 0; b < run.Ready / m; b++)
            {
                var any = Enumerable.Range(b * m, m).Any(r => run.Test(r).Rejected);
                run.FamilyHasRejection(b).ShouldBe(any, $"m = {m}, b = {b}");
                run.FamilyHasRejection(b).ShouldBe(expected.FamilyHasRejection(b), $"m = {m}, b = {b}");
                holding += any ? 1 : 0;
            }

            holding.ShouldBeGreaterThan(0);
            run.Snapshot(run.Ready).FamilyRejections.ShouldBe(holding);
        }
    }

    // ---- Snapshots ----

    [Fact]
    public void Snapshot_AtZero_RateAndPValueNeedOneFamilyNeedsM()
    {
        foreach (var m in new[] { 1, 7, 20 })
        {
            var parameters = Small with { FamilySize = m };
            foreach (var run in new[] { new Lab05Run(parameters, Seed.Default), Lab05Run.Unfilled(parameters, Seed.Default) })
            {
                var snapshot = run.Snapshot(0);
                snapshot.Progress.ShouldBe(0);
                snapshot.Prefix.ShouldBe(0);
                snapshot.IsProvisional.ShouldBeFalse();
                snapshot.Rejections.ShouldBe(0);
                snapshot.Completed.ShouldBe(0);
                snapshot.FamilyRejections.ShouldBe(0);
                snapshot.CompleteBlocks.ShouldBe(0);
                snapshot.RejectionRate.Reason.ShouldBe(new NeedsAtLeastObservations(1));
                snapshot.LatestPValue.Reason.ShouldBe(new NeedsAtLeastObservations(1));
                snapshot.FamilyRate.Reason.ShouldBe(new NeedsAtLeastObservations(m));
                snapshot.Histogram.Total.ShouldBe(0);
                snapshot.Histogram.BelowShare.IsDefined.ShouldBeFalse();
                snapshot.Theory.ShouldBe(Lab05Theory.For(parameters));
            }

            // While no family is complete the family rate stays undefined, needing m.
            var partial = new Lab05Run(parameters, Seed.Default);
            for (var p = 1; p < m; p++)
            {
                var snapshot = partial.Snapshot(p);
                snapshot.RejectionRate.IsDefined.ShouldBeTrue();
                snapshot.LatestPValue.IsDefined.ShouldBeTrue();
                snapshot.CompleteBlocks.ShouldBe(0);
                snapshot.FamilyRate.Reason.ShouldBe(new NeedsAtLeastObservations(m), $"m = {m}, p = {p}");
            }

            partial.Snapshot(m).FamilyRate.IsDefined.ShouldBeTrue();
        }
    }

    [Fact]
    public void Snapshot_CountsRateFamiliesAndHistogram_AreOverTheFirstPReplicates()
    {
        var parameters = Small with { Mu0 = 0.5, Mu = -0.2, Sigma = 1.7 };
        var run = new Lab05Run(parameters, Seed.Default);
        var n = parameters.Observations;
        var m = parameters.FamilySize;
        var rootN = Math.Sqrt(n);

        foreach (var p in new[] { 1, 2, 6, 7, 8, 99, 100, 101, run.Max })
        {
            var rejections = 0;
            var histogram = new ContinuousHistogram(-Lab05.ZRange, Lab05.ZRange, Lab05.BinCount);
            for (var r = 0; r < p; r++)
            {
                rejections += run.Test(r).Rejected ? 1 : 0;
                histogram.Add(rootN * WelfordMean(StandardValues(Seed.Default, r, n)));
            }

            var families = 0;
            for (var b = 0; b < p / m; b++)
            {
                families += Enumerable.Range(b * m, m).Any(r => run.Test(r).Rejected) ? 1 : 0;
            }

            var snapshot = run.Snapshot(p);
            var what = $"p = {p}";
            snapshot.Progress.ShouldBe(p);
            snapshot.Prefix.ShouldBe(p);
            snapshot.Completed.ShouldBe(p);
            snapshot.Rejections.ShouldBe(rejections, what);
            Bits(snapshot.RejectionRate.Value).ShouldBe(Bits((double)rejections / p), what);
            snapshot.CompleteBlocks.ShouldBe(p / m, what);
            snapshot.FamilyRejections.ShouldBe(families, what);
            if (p >= m)
            {
                Bits(snapshot.FamilyRate.Value).ShouldBe(Bits((double)families / (p / m)), what);
            }

            Bits(snapshot.LatestPValue.Value).ShouldBe(Bits(run.Test(p - 1).PValue), what);
            snapshot.Histogram.Counts.ToArray().ShouldBe(histogram.Counts.ToArray(), what);
            snapshot.Histogram.Below.ShouldBe(histogram.Below, what);
            snapshot.Histogram.Above.ShouldBe(histogram.Above, what);
            snapshot.Histogram.Total.ShouldBe(p, what);
            snapshot.Theory.ShouldBe(Lab05Theory.For(parameters));
        }
    }

    [Fact]
    public void Snapshot_AtK_EqualsRunningRejectionRateAtK()
    {
        var run = new Lab05Run(Small with { Mu = -0.4, Sigma = 0.7 }, Seed.Default);
        for (var k = 1; k <= run.Max; k++)
        {
            Bits(run.Snapshot(k).RejectionRate.Value).ShouldBe(Bits(run.RunningRejectionRate(k)), $"k = {k}");
        }
    }

    [Fact]
    public void Snapshot_IncompleteTrailingBlock_IsExcluded()
    {
        // LAB05-4: at p not a multiple of m the trailing p mod m tests form no family, even when
        // one of them rejects.
        var run = new Lab05Run(Small, Seed.Default);
        var m = Small.FamilySize;
        var excludedRejection = false;
        for (var p = 1; p <= run.Max; p++)
        {
            var snapshot = run.Snapshot(p);
            var complete = p / m;
            snapshot.CompleteBlocks.ShouldBe(complete, $"p = {p}");
            var families = Enumerable.Range(0, complete).Count(run.FamilyHasRejection);
            snapshot.FamilyRejections.ShouldBe(families, $"p = {p}");

            var trailing = Enumerable.Range(complete * m, p - complete * m).Any(r => run.Test(r).Rejected);
            excludedRejection |= trailing && p % m != 0;
        }

        excludedRejection.ShouldBeTrue("some trailing block holds a rejection, so the exclusion is tested");
        run.Snapshot(run.Max).CompleteBlocks.ShouldBe(37);
    }

    [Fact]
    public void Snapshot_HistogramIsOverW_EdgesMapToZByDelta()
    {
        // At mu == mu0 Delta is 0 and Z is W; a model change moves every Z by Delta and keeps
        // every count.
        var atNull = new Lab05Run(Small with { Mu = 0 }, Seed.Default);
        var shifted = Small with { Mu0 = -0.3, Mu = 0.4, Sigma = 0.9 };
        var run = new Lab05Run(shifted, Seed.Default);
        var delta = Lab05Theory.For(shifted).Delta;
        delta.ShouldBeGreaterThan(1);

        var reference = atNull.Snapshot(atNull.Max).Histogram;
        var histogram = run.Snapshot(run.Max).Histogram;
        histogram.Counts.ToArray().ShouldBe(reference.Counts.ToArray());
        histogram.Below.ShouldBe(reference.Below);
        histogram.Above.ShouldBe(reference.Above);
        for (var i = 0; i <= Lab05.BinCount; i++)
        {
            histogram.Edge(i).ShouldBe(-Lab05.ZRange + 0.2 * i, 1e-12, $"edge {i}");
        }

        // In Z, bin i is [Delta + Edge(i), Delta + Edge(i + 1)): each Z falls in the bin its W
        // counts in (none of these Z lies within 1e-9 of a shifted edge).
        var counts = new long[Lab05.BinCount];
        long below = 0, above = 0;
        for (var r = 0; r < run.Replicates; r++)
        {
            var z = run.Test(r).Z;
            for (var i = 0; i <= Lab05.BinCount; i++)
            {
                Math.Abs(z - (delta + histogram.Edge(i))).ShouldBeGreaterThan(1e-9, $"r = {r} at edge {i}");
            }

            if (z < delta + histogram.Edge(0))
            {
                below++;
            }
            else if (z > delta + histogram.Edge(Lab05.BinCount))
            {
                above++;
            }
            else
            {
                var i = 0;
                while (z >= delta + histogram.Edge(i + 1))
                {
                    i++;
                }

                counts[i]++;
            }
        }

        histogram.Counts.ToArray().ShouldBe(counts);
        histogram.Below.ShouldBe(below);
        histogram.Above.ShouldBe(above);
    }

    [Fact]
    public void Snapshot_ProgressOutOfRange_Throws()
    {
        var run = new Lab05Run(Small, Seed.Default);
        Should.Throw<ArgumentOutOfRangeException>(() => run.Snapshot(-1)).ParamName.ShouldBe("progress");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Snapshot(run.Replicates + 1)).ParamName.ShouldBe("progress");
        Should.NotThrow(() => run.Snapshot(run.Replicates));
    }

    [Fact]
    public void Snapshot_BeyondReady_Throws()
    {
        var run = Lab05Run.Unfilled(Small, Seed.Default);
        run.Fill(150, int.MaxValue);
        Should.NotThrow(() => run.Snapshot(150));
        Should.Throw<InvalidOperationException>(() => run.Snapshot(151));
        Should.Throw<InvalidOperationException>(() => run.Snapshot(run.Replicates));
    }

    [Fact]
    public void Snapshot_EachCall_ReturnsFreshObjects()
    {
        var run = new Lab05Run(Small, Seed.Default);
        foreach (var p in new[] { 0, 150, run.Replicates })
        {
            var first = run.Snapshot(p);
            var second = run.Snapshot(p);
            first.ShouldNotBeSameAs(second);
            first.Histogram.ShouldNotBeSameAs(second.Histogram);
            run.Provisional(p).Histogram.ShouldNotBeSameAs(second.Histogram);
            AssertSnapshotEqual(first, second);

            // Adding to the caller's copy changes neither the run nor a later snapshot.
            first.Histogram.Add(0);
            AssertSnapshotEqual(second, run.Snapshot(p));
        }

        AssertSnapshotEqual(new Lab05Run(Small, Seed.Default).Snapshot(run.Replicates), run.Snapshot(run.Replicates));
    }

    [Fact]
    public void Snapshot_ProgressVisitedInAnyOrder_EqualsDirectSnapshot()
    {
        var run = new Lab05Run(Small, Seed.Default);
        foreach (var p in new[] { 260, 0, 199, 1, 200, 100, 99, 201, 100, 260, 17 })
        {
            AssertSnapshotEqual(new Lab05Run(Small, Seed.Default).Snapshot(p), run.Snapshot(p));
        }
    }

    [Fact]
    public void Snapshot_AcrossCheckpoints_EqualsRefoldFromZero()
    {
        // n 1, R 2 500: checkpoints 1 and 2 are written and read. mu == mu0, so Z is W bitwise
        // and the refold reads the public Z.
        var parameters = Checkpointed with { Mu = 0, Observations = 1 };
        var points = new[] { 0, 999, 1_000, 1_001, 1_999, 2_000, 2_500 };
        var updated = new Lab05Run(parameters, Seed.Default);
        var refolds = points.ToDictionary(p => p, p => Refold(updated, p));

        foreach (var p in points)
        {
            AssertHistogramEqual(refolds[p], updated.Snapshot(p).Histogram, $"updated, p = {p}");
        }

        foreach (var chunk in new[] { 333, 1 })
        {
            var run = Lab05Run.Unfilled(parameters, Seed.Default);
            while (!run.IsComplete)
            {
                run.Fill(run.Ready + chunk, int.MaxValue);

                // Mid-fill, a snapshot below Ready starts from a checkpoint and folds the rest.
                if (refolds.TryGetValue(run.Ready, out var atReady))
                {
                    AssertHistogramEqual(atReady, run.Snapshot(run.Ready).Histogram, $"chunk {chunk}, ready {run.Ready}");
                }

                foreach (var p in points.Where(p => p < run.Ready && p > run.Ready - chunk - 2))
                {
                    AssertHistogramEqual(refolds[p], run.Snapshot(p).Histogram, $"chunk {chunk}, ready {run.Ready}, p = {p}");
                }
            }

            foreach (var p in points)
            {
                AssertSnapshotEqual(updated.Snapshot(p), run.Snapshot(p));
            }
        }
    }

    [Fact]
    public void Provisional_AtOrBelowReady_EqualsSnapshot()
    {
        var run = Lab05Run.Unfilled(Small, Seed.Default);
        run.Fill(150, int.MaxValue);
        foreach (var p in new[] { 0, 1, 100, 149, 150 })
        {
            var provisional = run.Provisional(p);
            provisional.IsProvisional.ShouldBeFalse();
            AssertSnapshotEqual(run.Snapshot(p), provisional);
        }
    }

    [Fact]
    public void Provisional_AboveReady_TakesValuesAtReady()
    {
        var run = Lab05Run.Unfilled(Small, Seed.Default);
        foreach (var ready in new[] { 0, 150 })
        {
            run.Fill(ready, int.MaxValue);
            var atReady = run.Snapshot(ready);
            foreach (var p in new[] { ready + 1, 200, run.Max })
            {
                var provisional = run.Provisional(p);
                provisional.Progress.ShouldBe(p);
                provisional.Prefix.ShouldBe(ready);
                provisional.IsProvisional.ShouldBeTrue();
                AssertValuesEqual(atReady, provisional);
            }
        }
    }

    [Fact]
    public void Provisional_OutsideZeroToMax_Throws()
    {
        var run = Lab05Run.Unfilled(Small, Seed.Default);
        Should.Throw<ArgumentOutOfRangeException>(() => run.Provisional(-1)).ParamName.ShouldBe("progress");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Provisional(run.Max + 1)).ParamName.ShouldBe("progress");
        Should.NotThrow(() => run.Provisional(run.Max));
    }

    // ---- Fill ----

    [Fact]
    public void Fill_StopsAtTargetAndMaxItems_ReturnsReady()
    {
        var run = Lab05Run.Unfilled(Small, Seed.Default);
        run.Ready.ShouldBe(0);
        run.Max.ShouldBe(260);
        run.IsComplete.ShouldBeFalse();

        // n = 7: a replicate costs 7 observations and 1 fold.
        run.Fill(100, int.MaxValue).ShouldBe(100);
        run.ItemsComputed.ShouldBe(100 * 8);
        run.Fill(50, int.MaxValue).ShouldBe(100);
        run.Fill(260, 0).ShouldBe(100);

        var items = run.ItemsComputed;
        run.Fill(260, 23).ShouldBe(102);
        (run.ItemsComputed - items).ShouldBe(16);
        run.Fill(260, 7).ShouldBe(102);
        run.Fill(200, int.MaxValue).ShouldBe(200);
        run.IsComplete.ShouldBeFalse();

        // The target is capped at Max, and maxItems near int.MaxValue does not overflow.
        run.Fill(int.MaxValue, int.MaxValue).ShouldBe(260);
        run.IsComplete.ShouldBeTrue();
        run.Fill(int.MaxValue, int.MaxValue).ShouldBe(260);

        // A replicate whose entries are still valid costs only its fold: after an n shrink each
        // costs 1, after a regrow to 10 each costs 3 + 1.
        run.Retarget(Small with { Observations = 3 }, Seed.Default);
        run.Ready.ShouldBe(0);
        items = run.ItemsComputed;
        run.Fill(run.Max, 10).ShouldBe(10);
        (run.ItemsComputed - items).ShouldBe(10);

        run.Update(Small with { Observations = 3 }, Seed.Default);
        run.Retarget(Small with { Observations = 10 }, Seed.Default);
        items = run.ItemsComputed;
        run.Fill(run.Max, 10).ShouldBe(2);
        (run.ItemsComputed - items).ShouldBe(8);
    }

    [Fact]
    public void Fill_InChunksOfAnySize_EqualsUpdate()
    {
        var updated = new Lab05Run(Small, Seed.Default);

        foreach (var chunk in new[] { 1, 7, 8, 9, 17, 3_000, int.MaxValue })
        {
            var run = Lab05Run.Unfilled(Small, Seed.Default);
            while (!run.IsComplete)
            {
                var before = run.Ready;
                var ready = run.Fill(run.Max, chunk);
                ready.ShouldBe(run.Ready);
                if (chunk < 8)
                {
                    ready.ShouldBe(before, $"chunk {chunk}");
                    break;
                }

                (ready - before).ShouldBe((int)Math.Min(chunk / 8, (long)run.Max - before), $"chunk {chunk}");
            }

            if (chunk < 8)
            {
                continue;
            }

            AssertSameValues(updated, run);
            run.ItemsComputed.ShouldBe(updated.ItemsComputed);
            foreach (var p in new[] { 0, 1, 100, 199, run.Max })
            {
                AssertSnapshotEqual(updated.Snapshot(p), run.Snapshot(p));
            }
        }
    }

    [Fact]
    public void Fill_NegativeArguments_Throw()
    {
        var run = Lab05Run.Unfilled(Small, Seed.Default);
        Should.Throw<ArgumentOutOfRangeException>(() => run.Fill(-1, 10)).ParamName.ShouldBe("target");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Fill(10, -1)).ParamName.ShouldBe("maxItems");
        run.Ready.ShouldBe(0);
    }

    [Fact]
    public void Fill_MaxItemsBelowOneReplicateCost_ComputesNothing()
    {
        var parameters = Small with { Observations = 20 };
        var run = Lab05Run.Unfilled(parameters, Seed.Default);
        foreach (var cap in new[] { 0, 1, 20 })
        {
            run.Fill(run.Max, cap).ShouldBe(0);
            run.ObservationsComputed.ShouldBe(0);
            run.ItemsComputed.ShouldBe(0);
        }

        run.Fill(run.Max, 21).ShouldBe(1);
        run.Fill(run.Max, 41).ShouldBe(2);
        run.ObservationsComputed.ShouldBe(40);
        run.ItemsComputed.ShouldBe(42);
    }

    [Fact]
    public void Constructor_LeavesRunComplete()
    {
        var run = new Lab05Run(Small, Seed.Default);
        run.Ready.ShouldBe(Small.Replicates);
        run.Max.ShouldBe(Small.Replicates);
        run.IsComplete.ShouldBeTrue();
        run.Parameters.ShouldBe(Small);
        run.Seed.ShouldBe(Seed.Default);
        run.Observations.ShouldBe(Small.Observations);
        run.Replicates.ShouldBe(Small.Replicates);
        run.ObservationsComputed.ShouldBe((long)Small.Observations * Small.Replicates);
        run.ItemsComputed.ShouldBe((long)(Small.Observations + 1) * Small.Replicates);
        run.Snapshot(run.Max).Completed.ShouldBe(Small.Replicates);

        Should.Throw<ArgumentNullException>(() => new Lab05Run(null!, Seed.Default));
        Should.Throw<ArgumentException>(() => new Lab05Run(Small with { Observations = 0 }, Seed.Default));
    }

    [Fact]
    public void Unfilled_ReadyIsZeroAndComputesNothing()
    {
        foreach (var parameters in new[] { Defaults, Defaults with { Observations = 200, Replicates = 10_000 } })
        {
            var run = Lab05Run.Unfilled(parameters, Seed.Default);
            run.Parameters.ShouldBe(parameters);
            run.Seed.ShouldBe(Seed.Default);
            run.Observations.ShouldBe(parameters.Observations);
            run.Replicates.ShouldBe(parameters.Replicates);
            run.Ready.ShouldBe(0);
            run.IsComplete.ShouldBeFalse();
            run.ObservationsComputed.ShouldBe(0);
            run.ItemsComputed.ShouldBe(0);
            Should.Throw<InvalidOperationException>(() => run.Test(0));
            run.Snapshot(0).Completed.ShouldBe(0);
            run.Snapshot(0).Theory.ShouldBe(Lab05Theory.For(parameters));
        }

        Should.Throw<ArgumentNullException>(() => Lab05Run.Unfilled(null!, Seed.Default));
        Should.Throw<ArgumentException>(() => Lab05Run.Unfilled(Defaults with { Observations = 0 }, Seed.Default));
    }

    [Fact]
    public void Unfilled_ThenFill_EqualsUpdate()
    {
        var updated = new Lab05Run(Small, Seed.Default);

        var run = Lab05Run.Unfilled(Small, Seed.Default);
        run.Fill(50, int.MaxValue).ShouldBe(50);
        run.Fill(run.Max, int.MaxValue).ShouldBe(run.Max);

        AssertSameValues(updated, run);
        run.ObservationsComputed.ShouldBe(updated.ObservationsComputed);
        run.ItemsComputed.ShouldBe(updated.ItemsComputed);
        foreach (var p in new[] { 0, 1, 2, 50, 100, run.Max })
        {
            AssertSnapshotEqual(updated.Snapshot(p), run.Snapshot(p));
        }
    }

    // ---- Retarget ----

    [Fact]
    public void Retarget_InvalidParameters_ThrowsAndLeavesRunUnchanged()
    {
        var run = Lab05Run.Unfilled(Small, Seed.Default);
        run.Fill(170, int.MaxValue);
        var expected = Values(run);
        var snapshot = run.Snapshot(170);
        var items = run.ItemsComputed;
        var computed = run.ObservationsComputed;

        Should.Throw<ArgumentNullException>(() => run.Retarget(null!, OtherSeed));
        AssertUnchanged(expected, run);
        var invalid = new[]
        {
            Small with { Observations = 0 },
            Small with { Observations = 501 },
            Small with { Replicates = 0 },
            Small with { Replicates = 10_001 },
            Small with { Mu0 = 5.5 },
            Small with { Mu = -5.5 },
            Small with { Mu = double.NaN },
            Small with { Sigma = 0 },
            Small with { Sigma = 5.1 },
            Small with { Alpha = 0 },
            Small with { Alpha = 0.0009 },
            Small with { Alpha = 0.6 },
            Small with { Alpha = double.PositiveInfinity },
            Small with { FamilySize = 0 },
            Small with { FamilySize = 101 },
        };

        foreach (var parameters in invalid)
        {
            Should.Throw<ArgumentException>(() => run.Retarget(parameters, OtherSeed));
            Should.Throw<ArgumentException>(() => run.Update(parameters, OtherSeed));
            AssertUnchanged(expected, run);
            AssertSnapshotEqual(snapshot, run.Snapshot(170));
            run.ItemsComputed.ShouldBe(items);
            run.ObservationsComputed.ShouldBe(computed);
        }

        run.Fill(run.Max, int.MaxValue);
        AssertSameValues(new Lab05Run(Small, Seed.Default), run);
    }

    [Fact]
    public void Retarget_OverTheProductLimit_ThrowsAndLeavesRunUnchanged()
    {
        var run = Lab05Run.Unfilled(Small, Seed.Default);
        run.Fill(170, int.MaxValue);
        var expected = Values(run);
        var computed = run.ObservationsComputed;

        foreach (var parameters in new[]
        {
            Small with { Observations = 500, Replicates = 4_001 },
            Small with { Observations = 201, Replicates = 10_000 },
        })
        {
            (parameters.Observations * (long)parameters.Replicates).ShouldBeGreaterThan(Lab05.WorkLimit);
            Should.Throw<ArgumentException>(() => run.Retarget(parameters, Seed.Default));
            Should.Throw<ArgumentException>(() => run.Update(parameters, OtherSeed));
            Should.Throw<ArgumentException>(() => new Lab05Run(parameters, Seed.Default));
            AssertUnchanged(expected, run);
            run.ObservationsComputed.ShouldBe(computed);
        }

        // On the limit is valid; nothing is drawn by a retarget.
        Should.NotThrow(() => run.Retarget(Small with { Observations = 500, Replicates = 4_000 }, Seed.Default));
        run.ObservationsComputed.ShouldBe(computed);
    }

    [Fact]
    public void Retarget_ModelChange_KeepsHistogramAndDrawsNothing()
    {
        var run = Lab05Run.Unfilled(Small, Seed.Default);
        run.Fill(170, int.MaxValue);
        var before = run.Snapshot(170).Histogram;
        var items = run.ItemsComputed;
        var computed = run.ObservationsComputed;

        foreach (var (mu0, mu, sigma) in new[] { (0.0, 1.0, 1.0), (-1.2, 3.7, 2.3), (5.0, -5.0, 0.1), (-5.0, 5.0, 5.0), (0.0, 0.0, 1.0) })
        {
            var changed = Small with { Mu0 = mu0, Mu = mu, Sigma = sigma };
            run.Retarget(changed, Seed.Default);
            run.Ready.ShouldBe(170);
            run.ItemsComputed.ShouldBe(items);
            run.ObservationsComputed.ShouldBe(computed);

            var snapshot = run.Snapshot(170);
            AssertHistogramEqual(before, snapshot.Histogram, $"mu0 {mu0}, mu {mu}, sigma {sigma}");
            snapshot.Theory.ShouldBe(Lab05Theory.For(changed));

            var expected = new Lab05Run(changed, Seed.Default);
            AssertSameValues(expected, run, 170);
            AssertSnapshotEqual(expected.Snapshot(170), snapshot);
        }
    }

    [Fact]
    public void Retarget_AlphaChange_RecountsEqualToNewRun()
    {
        var run = new Lab05Run(Small, Seed.Default);
        var computed = run.ObservationsComputed;
        var items = run.ItemsComputed;
        var rejections = new HashSet<int>();

        foreach (var alpha in new[] { 0.5, 0.001, 0.05, 0.2, 0.1 })
        {
            var changed = Small with { Alpha = alpha };
            run.Retarget(changed, Seed.Default);
            run.Ready.ShouldBe(run.Max);
            run.ObservationsComputed.ShouldBe(computed);
            run.ItemsComputed.ShouldBe(items);

            var expected = new Lab05Run(changed, Seed.Default);
            AssertSameValues(expected, run);
            foreach (var p in new[] { 0, 1, 6, 7, 100, run.Max })
            {
                AssertSnapshotEqual(expected.Snapshot(p), run.Snapshot(p));
            }

            rejections.Add(run.Snapshot(run.Max).Rejections);
        }

        // The recount changed flags.
        rejections.Count.ShouldBeGreaterThanOrEqualTo(3);
    }

    [Fact]
    public void Retarget_FamilySizeChange_RegroupsEqualToNewRunAndDrawsNothing()
    {
        var run = new Lab05Run(Small, Seed.Default);
        var computed = run.ObservationsComputed;
        var items = run.ItemsComputed;
        var histogram = run.Snapshot(run.Max).Histogram;

        foreach (var m in new[] { 20, 1, 100, 13, 7 })
        {
            var changed = Small with { FamilySize = m };
            run.Retarget(changed, Seed.Default);
            run.Ready.ShouldBe(run.Max);
            run.ObservationsComputed.ShouldBe(computed);
            run.ItemsComputed.ShouldBe(items);

            var expected = new Lab05Run(changed, Seed.Default);
            AssertSameValues(expected, run);
            foreach (var p in new[] { 0, 1, 19, 20, 99, 100, 101, run.Max })
            {
                AssertSnapshotEqual(expected.Snapshot(p), run.Snapshot(p));
            }

            AssertHistogramEqual(histogram, run.Snapshot(run.Max).Histogram, $"m = {m}");
        }
    }

    [Fact]
    public void Retarget_ModelChangeWithReplicatesShrunk_EqualsNewRun()
    {
        foreach (var replicates in new[] { 120, 200 })
        {
            var run = Lab05Run.Unfilled(Small, Seed.Default);
            run.Fill(170, int.MaxValue);
            var computed = run.ObservationsComputed;

            var changed = Small with { Mu = -0.5, Alpha = 0.2, FamilySize = 20, Replicates = replicates };
            run.Retarget(changed, Seed.Default);
            run.Ready.ShouldBe(Math.Min(170, replicates));
            run.ObservationsComputed.ShouldBe(computed);

            var expected = new Lab05Run(changed, Seed.Default);
            AssertSameValues(expected, run, run.Ready);
            AssertSnapshotEqual(expected.Snapshot(run.Ready), run.Snapshot(run.Ready));

            run.Fill(run.Max, int.MaxValue);
            AssertSameValues(expected, run);
            AssertSnapshotEqual(expected.Snapshot(run.Max), run.Snapshot(run.Max));
        }
    }

    [Fact]
    public void Retarget_ReplicatesShrunkMidBlockThenGrown_FamiliesEqualNewRun()
    {
        foreach (var m in new[] { 7, 20 })
        {
            var parameters = Small with { FamilySize = m };
            var run = new Lab05Run(parameters, Seed.Default);

            // 141 is one past a block start for m 7 and m 20: the shrink cuts block 20 (m 7) or 7
            // (m 20) to one test, and the grow refills it from the rejection prefix.
            foreach (var replicates in new[] { 141, 3, 260 })
            {
                var changed = parameters with { Replicates = replicates };
                run.Retarget(changed, Seed.Default);
                AssertSameValues(new Lab05Run(changed, Seed.Default), run, run.Ready);
                run.Fill(run.Max, int.MaxValue);

                var expected = new Lab05Run(changed, Seed.Default);
                AssertSameValues(expected, run);
                foreach (var p in new[] { 0, 1, 140, replicates })
                {
                    if (p <= replicates)
                    {
                        AssertSnapshotEqual(expected.Snapshot(p), run.Snapshot(p));
                    }
                }
            }
        }
    }

    [Fact]
    public void Retarget_FamilySizeChangeDuringPartialFill_EqualsNewRun()
    {
        foreach (var (from, to) in new[] { (7, 20), (20, 7), (7, 1), (1, 20) })
        {
            var run = Lab05Run.Unfilled(Small with { FamilySize = from }, Seed.Default);
            run.Fill(53, int.MaxValue);
            var final = Small with { FamilySize = to };
            run.Retarget(final, Seed.Default);
            run.Ready.ShouldBe(53);

            var expected = new Lab05Run(final, Seed.Default);
            AssertSameValues(expected, run, 53);
            AssertSnapshotEqual(expected.Snapshot(53), run.Snapshot(53));

            run.Fill(170, int.MaxValue);
            run.Fill(run.Max, int.MaxValue);
            AssertSameValues(expected, run);
            foreach (var p in new[] { 0, 52, 53, 54, 140, run.Max })
            {
                AssertSnapshotEqual(expected.Snapshot(p), run.Snapshot(p));
            }
        }
    }

    [Fact]
    public void Retarget_ReplicatesShrunkAcrossCheckpointWithAlphaAndFamilyChange_EqualsNewRun()
    {
        var run = new Lab05Run(Checkpointed, Seed.Default);
        var computed = run.ObservationsComputed;

        var shrunk = Checkpointed with { Replicates = 1_500, Alpha = 0.05, FamilySize = 20 };
        run.Retarget(shrunk, Seed.Default);
        run.Ready.ShouldBe(1_500);
        run.ObservationsComputed.ShouldBe(computed);
        var expected = new Lab05Run(shrunk, Seed.Default);
        AssertSameValues(expected, run);
        foreach (var p in new[] { 1_500, 1_499, 1_000, 999, 0 })
        {
            AssertSnapshotEqual(expected.Snapshot(p), run.Snapshot(p));
        }

        // Back to 2 500: Ready stays, and the regrow recomputes nothing already drawn.
        var grown = shrunk with { Replicates = 2_500 };
        run.Retarget(grown, Seed.Default);
        run.Ready.ShouldBe(1_500);
        run.Fill(run.Max, int.MaxValue);
        run.ObservationsComputed.ShouldBe(computed);
        var full = new Lab05Run(grown, Seed.Default);
        AssertSameValues(full, run);
        foreach (var p in new[] { 2_500, 2_499, 2_000, 1_999, 1_500, 1_001 })
        {
            AssertSnapshotEqual(full.Snapshot(p), run.Snapshot(p));
        }
    }

    [Fact]
    public void Retarget_ObservationsChangeAfterCheckpoints_SnapshotsEqualNewRun()
    {
        var run = new Lab05Run(Checkpointed, Seed.Default);
        foreach (var n in new[] { 1, 2, 1 })
        {
            var changed = Checkpointed with { Observations = n };
            run.Retarget(changed, Seed.Default);
            run.Ready.ShouldBe(0);
            run.Snapshot(0).Histogram.Total.ShouldBe(0);
            run.Fill(2_100, int.MaxValue);
            run.Fill(run.Max, int.MaxValue);

            var expected = new Lab05Run(changed, Seed.Default);
            AssertSameValues(expected, run);
            foreach (var p in new[] { 0, 1, 999, 1_000, 2_100, 2_499, 2_500 })
            {
                AssertSnapshotEqual(expected.Snapshot(p), run.Snapshot(p));
            }
        }
    }

    [Fact]
    public void Retarget_SeedChange_ResetsReadyToZero()
    {
        var run = new Lab05Run(Small, Seed.Default);
        var computed = run.ObservationsComputed;
        run.Retarget(Small, OtherSeed);
        run.Ready.ShouldBe(0);
        run.Seed.ShouldBe(OtherSeed);
        run.ObservationsComputed.ShouldBe(computed);
        run.Snapshot(0).Completed.ShouldBe(0);
        run.Snapshot(0).Histogram.Total.ShouldBe(0);

        run.Fill(run.Max, int.MaxValue);
        run.ObservationsComputed.ShouldBe(2 * computed);
        var expected = new Lab05Run(Small, OtherSeed);
        AssertSameValues(expected, run);
        AssertSnapshotEqual(expected.Snapshot(123), run.Snapshot(123));
        AssertSnapshotEqual(expected.Snapshot(run.Max), run.Snapshot(run.Max));
    }

    [Fact]
    public void Retarget_NChange_ResetsReadyAndKeepsPrefixBelowSmallerN()
    {
        var run = new Lab05Run(Small, Seed.Default);
        var computed = run.ObservationsComputed;

        // A shrink computes no observation: the entries below the smaller n are the old ones.
        run.Retarget(Small with { Observations = 3 }, Seed.Default);
        run.Ready.ShouldBe(0);
        run.Snapshot(0).Histogram.Total.ShouldBe(0);
        run.Fill(run.Max, int.MaxValue);
        run.ObservationsComputed.ShouldBe(computed);
        AssertSameValues(new Lab05Run(Small with { Observations = 3 }, Seed.Default), run);

        // A grow appends only the entries beyond the valid ones (7 here, not 3).
        run.Retarget(Small with { Observations = 12 }, Seed.Default);
        run.Ready.ShouldBe(0);
        run.Fill(run.Max, int.MaxValue);
        run.ObservationsComputed.ShouldBe(computed + 5L * Small.Replicates);
        AssertSameValues(new Lab05Run(Small with { Observations = 12 }, Seed.Default), run);
    }

    [Fact]
    public void Retarget_ReplicatesGrown_KeepsReady()
    {
        var run = new Lab05Run(Small, Seed.Default);
        var grown = Small with { Replicates = 300 };
        var computed = run.ObservationsComputed;
        run.Retarget(grown, Seed.Default);
        run.Ready.ShouldBe(Small.Replicates);
        run.Max.ShouldBe(300);
        run.IsComplete.ShouldBeFalse();
        run.ObservationsComputed.ShouldBe(computed);

        run.Fill(run.Max, int.MaxValue);
        run.ObservationsComputed.ShouldBe(computed + (300L - Small.Replicates) * Small.Observations);
        var expected = new Lab05Run(grown, Seed.Default);
        AssertSameValues(expected, run);
        AssertSnapshotEqual(expected.Snapshot(280), run.Snapshot(280));
        AssertSnapshotEqual(expected.Snapshot(300), run.Snapshot(300));
    }

    [Fact]
    public void Retarget_ReplicatesShrunk_ReadyIsMinOfReadyAndR()
    {
        var run = Lab05Run.Unfilled(Small, Seed.Default);
        run.Fill(120, int.MaxValue);
        var computed = run.ObservationsComputed;

        run.Retarget(Small with { Replicates = 200 }, Seed.Default);
        run.Ready.ShouldBe(120);
        run.Retarget(Small with { Replicates = 120 }, Seed.Default);
        run.Ready.ShouldBe(120);
        run.Retarget(Small with { Replicates = 101 }, Seed.Default);
        run.Ready.ShouldBe(101);
        run.Retarget(Small with { Replicates = 1 }, Seed.Default);
        run.Ready.ShouldBe(1);
        run.IsComplete.ShouldBeTrue();
        run.ObservationsComputed.ShouldBe(computed);
        AssertSnapshotEqual(new Lab05Run(Small with { Replicates = 1 }, Seed.Default).Snapshot(1), run.Snapshot(1));
    }

    [Fact]
    public void Retarget_DuringPartialFill_SupersedesOldInputs()
    {
        var final = Small with { Mu0 = 1, Mu = 2, Sigma = 3, Observations = 9, Alpha = 0.2, Replicates = 200, FamilySize = 20 };
        foreach (var seed in new[] { Seed.Default, OtherSeed })
        {
            var run = Lab05Run.Unfilled(Small, Seed.Default);
            run.Fill(123, int.MaxValue);
            run.Retarget(final, seed);
            run.Fill(77, int.MaxValue);
            run.Fill(run.Max, int.MaxValue);
            var expected = new Lab05Run(final, seed);
            AssertSameValues(expected, run);
            AssertSnapshotEqual(expected.Snapshot(150), run.Snapshot(150));
            AssertSnapshotEqual(expected.Snapshot(run.Max), run.Snapshot(run.Max));
        }
    }

    // ---- Update ----

    [Fact]
    public void Update_ObservationsGrownThenShrunk_RestoresIdenticalSnapshots()
    {
        var run = new Lab05Run(Small, Seed.Default);
        var expected = run.Snapshot(run.Max);
        var expectedValues = Values(run);
        var computed = run.ObservationsComputed;

        run.Update(Small with { Observations = 20 }, Seed.Default);
        run.Update(Small, Seed.Default);
        AssertSnapshotEqual(expected, run.Snapshot(run.Max));
        AssertUnchanged(expectedValues, run);
        run.ObservationsComputed.ShouldBe(computed + 13L * Small.Replicates);
    }

    [Fact]
    public void Update_ObservationsShrunkThenGrown_EqualsNewRunAndComputesOnlyNewEntries()
    {
        var start = Small with { Observations = 10 };
        var run = new Lab05Run(start, Seed.Default);
        var computed = run.ObservationsComputed;

        run.Update(start with { Observations = 4 }, Seed.Default);
        run.ObservationsComputed.ShouldBe(computed);
        AssertSameValues(new Lab05Run(start with { Observations = 4 }, Seed.Default), run);

        // The regrow continues each generator where it stopped: entries 10..14 only.
        run.Update(start with { Observations = 15 }, Seed.Default);
        run.ObservationsComputed.ShouldBe(computed + 5L * start.Replicates);
        var expected = new Lab05Run(start with { Observations = 15 }, Seed.Default);
        AssertSameValues(expected, run);
        foreach (var p in new[] { 0, 1, 100, run.Max })
        {
            AssertSnapshotEqual(expected.Snapshot(p), run.Snapshot(p));
        }

        // Back to the start: nothing new.
        run.Update(start, Seed.Default);
        run.ObservationsComputed.ShouldBe(computed + 5L * start.Replicates);
        AssertSameValues(new Lab05Run(start, Seed.Default), run);
    }

    [Fact]
    public void Update_ReplicatesGrownThenShrunk_RestoresIdenticalSnapshots()
    {
        var run = new Lab05Run(Small, Seed.Default);
        var expected = run.Snapshot(run.Max);
        var expectedValues = Values(run);

        run.Update(Small with { Replicates = 300 }, Seed.Default);
        run.Update(Small, Seed.Default);
        AssertSnapshotEqual(expected, run.Snapshot(run.Max));
        AssertUnchanged(expectedValues, run);

        var computed = run.ObservationsComputed;
        run.Update(Small with { Replicates = 90 }, Seed.Default);
        run.Update(Small, Seed.Default);
        run.ObservationsComputed.ShouldBe(computed);
        AssertSnapshotEqual(expected, run.Snapshot(run.Max));
        AssertSnapshotEqual(new Lab05Run(Small, Seed.Default).Snapshot(111), run.Snapshot(111));
    }

    [Fact]
    public void Update_SeedChangeAfterReplicatesShrunkThenGrown_EqualsNewRun()
    {
        // The seed change invalidates the replicates retained beyond R and the entries beyond n.
        var run = new Lab05Run(Small with { Observations = 12 }, Seed.Default);
        run.Update(Small with { Observations = 4, Replicates = 30 }, Seed.Default);
        run.Update(Small with { Observations = 4, Replicates = 30 }, OtherSeed);
        run.Update(Small with { Observations = 12 }, OtherSeed);

        var expected = new Lab05Run(Small with { Observations = 12 }, OtherSeed);
        AssertSameValues(expected, run);
        foreach (var p in new[] { 0, 30, 31, 200, run.Max })
        {
            AssertSnapshotEqual(expected.Snapshot(p), run.Snapshot(p));
        }
    }

    [Fact]
    public void Update_AnySequenceOfChanges_EqualsNewRunWithFinalInputs()
    {
        var steps = new (Lab05Parameters Parameters, Seed Seed, int Fill)[]
        {
            (Small, Seed.Default, int.MaxValue),
            (Small with { Observations = 9 }, Seed.Default, 130),
            (Small with { Observations = 9, Replicates = 110 }, Seed.Default, int.MaxValue),
            (Small with { Observations = 9, Replicates = 110, Alpha = 0.01, FamilySize = 20 }, Seed.Default, 70),
            // A shrink across a block start (60 starts a block of 20) with a model change.
            (Small with { Mu = -1, Observations = 9, Replicates = 61, Alpha = 0.01, FamilySize = 20 }, Seed.Default, 61),
            (Small with { Observations = 2, Replicates = 300, FamilySize = 1 }, OtherSeed, 250),
            (Small with { Mu = 3, Observations = 2, Replicates = 300, FamilySize = 7 }, OtherSeed, 220),
            (Small with { Mu0 = -4, Sigma = 2, Observations = 2, Replicates = 210, Alpha = 0.5 }, OtherSeed, 200),
            (Small with { Observations = 16, Replicates = 210, Alpha = 0.3, FamilySize = 20 }, OtherSeed, 105),
            (Small with { Sigma = 0.3, Observations = 5, Replicates = 260, Alpha = 0.3 }, Seed.Default, 0),
        };

        var run = Lab05Run.Unfilled(Defaults, Seed.Default);
        foreach (var (parameters, seed, fill) in steps)
        {
            run.Retarget(parameters, seed);
            run.Fill(fill, int.MaxValue);
        }

        var (final, finalSeed, _) = steps[^1];
        run.Fill(run.Max, int.MaxValue);
        var expected = new Lab05Run(final, finalSeed);
        AssertSameValues(expected, run);
        foreach (var p in new[] { 0, 1, 6, 7, 99, 100, 200, 260 })
        {
            AssertSnapshotEqual(expected.Snapshot(p), run.Snapshot(p));
        }
    }

    [Fact]
    public void Update_ParameterRangeCorners_DoNotThrowAndValuesAreFinite()
    {
        // One run per (n, R) corner, retargeted through the 32 model corners by recount only
        // (about 510 000 draws in all).
        foreach (var (n, replicates) in new[] { (1, 1), (1, 10_000), (500, 1_000) })
        {
            var run = Lab05Run.Unfilled(Defaults with { Observations = n, Replicates = replicates }, Seed.Default);
            long? computed = null;
            foreach (var mu0 in new[] { -5.0, 5.0 })
            {
                foreach (var mu in new[] { -5.0, 5.0 })
                {
                    foreach (var sigma in new[] { 0.1, 5.0 })
                    {
                        foreach (var alpha in new[] { 0.001, 0.5 })
                        {
                            foreach (var m in new[] { 1, 100 })
                            {
                                var parameters = new Lab05Parameters(mu0, mu, sigma, n, alpha, replicates, m);
                                Should.NotThrow(() => run.Update(parameters, Seed.Default));
                                run.IsComplete.ShouldBeTrue();
                                computed ??= run.ObservationsComputed;
                                run.ObservationsComputed.ShouldBe(computed.Value);

                                var what = $"n = {n}, R = {replicates}, {parameters}";
                                for (var r = 0; r < replicates; r++)
                                {
                                    var test = run.Test(r);
                                    if (!double.IsFinite(test.Z) || !(test.PValue >= 0 && test.PValue <= 1))
                                    {
                                        false.ShouldBeTrue($"{what}, r = {r}: {test}");
                                    }
                                }

                                var snapshot = run.Snapshot(run.Max);
                                double.IsFinite(snapshot.RejectionRate.Value).ShouldBeTrue(what);
                                snapshot.LatestPValue.Value.ShouldBeInRange(0, 1, what);
                                if (snapshot.CompleteBlocks > 0)
                                {
                                    snapshot.FamilyRate.Value.ShouldBeInRange(0, 1, what);
                                }

                                snapshot.Histogram.Total.ShouldBe(replicates, what);
                                var theory = snapshot.Theory;
                                double.IsFinite(theory.CriticalValue).ShouldBeTrue(what);
                                double.IsFinite(theory.Delta).ShouldBeTrue(what);
                                theory.Power.ShouldBeInRange(0, 1, what);
                                theory.ExpectedRejectionRate.ShouldBeInRange(0, 1, what);
                                theory.ExpectedFamilyRate.ShouldBeInRange(0, 1, what);
                            }
                        }
                    }
                }
            }

            computed.ShouldBe((long)n * replicates);
        }
    }

    // ---- Pinned v1 values ----

    // Engine v1, seed 3f9a01c2, generated once by this implementation and pinned (spec Q-018).
    // Margins at pinning: the nearest |Z| is 2.8e-5 (relative) from the critical value, the
    // nearest W 1.5e-4 from a bin edge.
    [Fact]
    public void Snapshot_Defaults_MatchesPinnedV1GoldenValues()
    {
        AssertMatchesGolden(
            Defaults,
            [
                new GoldenTest(0, 0.08937977279592374, 0.9287800980954825, false),
                new GoldenTest(1, 1.0518351530492465, 0.2928751877836486, false),
                new GoldenTest(999, 0.05264282212733017, 0.9580164971298933, false),
            ],
            [
                new GoldenAt(1, 0, 0, 0, 0, 0.9287800980954825),
                new GoldenAt(2, 0, 0, 0, 0, 0.2928751877836486),
                new GoldenAt(100, 3, 0.03, 3, 5, 0.8072679231082456),
                new GoldenAt(1_000, 49, 0.049, 33, 50, 0.9580164971298933),
            ],
            [0, 0, 0, 0, 0, 1, 3, 4, 5, 8, 13, 25, 31, 38, 51, 48, 56, 64, 73, 68, 87, 67, 73, 66, 49, 49, 28, 35, 18, 20, 11, 3, 3, 0, 1, 0, 2, 0, 0, 0],
            0,
            0);
    }

    // mu 0.5, n 1, R 200 (Delta 0.5) over the defaults. Margins at pinning: the nearest |Z| is
    // 2.2e-3 (relative) from the critical value, the nearest W 2.0e-5 from a bin edge.
    [Fact]
    public void Snapshot_MuHalfNOne_MatchesPinnedV1GoldenValues()
    {
        AssertMatchesGolden(
            Defaults with { Mu = 0.5, Observations = 1, Replicates = 200 },
            [
                new GoldenTest(0, 0.5850239207528428, 0.5585316325940641, false),
                new GoldenTest(1, 1.6547268264525294, 0.0979799228377619, false),
                new GoldenTest(199, 1.4903121153015837, 0.13614218839716247, false),
            ],
            [
                new GoldenAt(1, 0, 0, 0, 0, 0.5585316325940641),
                new GoldenAt(2, 0, 0, 0, 0, 0.0979799228377619),
                new GoldenAt(100, 9, 0.09, 4, 5, 0.9429878163337859),
                new GoldenAt(200, 19, 0.095, 8, 10, 0.13614218839716247),
            ],
            [0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 3, 2, 1, 7, 10, 15, 10, 15, 12, 19, 17, 13, 8, 18, 10, 14, 5, 4, 3, 7, 1, 2, 0, 1, 2, 0, 0, 0, 0, 0],
            0,
            0);
    }

    // ---- Statistics ----

    // 3.8, LAB05-5: the defaults over seeds 0..39, 40 000 tests of H0.
    [Fact]
    public void Snapshot_Defaults_PooledRejectionRateOver40SeedsWithinFourBinomialStandardErrorsOfAlpha()
    {
        var pooled = PooledDefaults.Value;
        AssertWithinFourBinomialStandardErrors(pooled.NullRejections, pooled.Tests, Defaults.Alpha, "rejection rate under H0");
    }

    // The same runs retargeted to mu 0.5 (Delta 2.5): a recount, no draws.
    [Fact]
    public void Snapshot_MuHalf_PooledRejectionRateOver40SeedsWithinFourBinomialStandardErrorsOfPower()
    {
        var pooled = PooledDefaults.Value;
        var power = Lab05Theory.For(MuHalf).Power;
        AssertWithinFourBinomialStandardErrors(pooled.MuHalfRejections, pooled.Tests, power, "rejection rate at mu 0.5");
    }

    // The same runs' 2 000 families of 20 under H0.
    [Fact]
    public void Snapshot_Defaults_PooledFamilyRateWithinFourBinomialStandardErrors()
    {
        var pooled = PooledDefaults.Value;
        pooled.Families.ShouldBe(2_000);
        var expected = 1 - Math.Pow(1 - Defaults.Alpha, Defaults.FamilySize);
        Lab05Theory.For(Defaults).ExpectedFamilyRate.ShouldBe(expected, Relative(expected));
        AssertWithinFourBinomialStandardErrors(pooled.FamilyRejections, pooled.Families, expected, "family rate");
    }

    // ---- Helpers ----

    private static readonly Lab05Parameters MuHalf = Defaults with { Mu = 0.5 };

    // One pinned test at replicate R.
    private sealed record GoldenTest(int Replicate, double Z, double PValue, bool Rejected);

    // The pinned counts, rate and latest p-value at progress P.
    private sealed record GoldenAt(int P, int Rejections, double RejectionRate, int FamilyRejections, int CompleteBlocks, double LatestPValue);

    private static void AssertMatchesGolden(Lab05Parameters parameters, GoldenTest[] tests, GoldenAt[] at, long[] counts, long below, long above)
    {
        var run = new Lab05Run(parameters, Seed.Default);
        var theory = Lab05Theory.For(parameters);
        var edges = run.Snapshot(0).Histogram;

        // Golden margin first (08-Testing-Strategy.md): the flags and the counts are cumulative,
        // so no replicate 0..R-1 has |Z_r| within 1e-9 (relative) of the critical value, and no
        // W_r = Z_r - Delta within 1e-9 of a bin edge.
        for (var r = 0; r < run.Replicates; r++)
        {
            var z = run.Test(r).Z;
            var distance = Math.Abs(Math.Abs(z) - theory.CriticalValue);
            if (distance <= 1e-9 * theory.CriticalValue)
            {
                distance.ShouldBeGreaterThan(1e-9 * theory.CriticalValue, $"r = {r}: Z = {z:R} is at the rejection edge");
            }

            var w = z - theory.Delta;
            for (var i = 0; i <= Lab05.BinCount; i++)
            {
                var edge = edges.Edge(i);
                if (Math.Abs(w - edge) <= 1e-9)
                {
                    Math.Abs(w - edge).ShouldBeGreaterThan(1e-9, $"r = {r}: W = {w:R} is at bin edge {edge:R}");
                }
            }
        }

        // Z and the p-values go through Normal.InverseCdf, Math.Sqrt and Normal.Cdf: the Q-003
        // tolerance. The flags, the counts and the rate (count / k) are exact.
        foreach (var golden in tests)
        {
            var test = run.Test(golden.Replicate);
            var what = $"r = {golden.Replicate}";
            test.Replicate.ShouldBe(golden.Replicate);
            test.Z.ShouldBe(golden.Z, Relative(golden.Z), $"{what}, Z");
            test.PValue.ShouldBe(golden.PValue, Relative(golden.PValue), $"{what}, p-value");
            test.Rejected.ShouldBe(golden.Rejected, $"{what}, rejected");
        }

        foreach (var golden in at)
        {
            var snapshot = run.Snapshot(golden.P);
            var what = $"p = {golden.P}";
            snapshot.Progress.ShouldBe(golden.P, what);
            snapshot.Completed.ShouldBe(golden.P, what);
            snapshot.Rejections.ShouldBe(golden.Rejections, $"{what}, rejections");
            snapshot.RejectionRate.IsDefined.ShouldBeTrue($"{what}, rejection rate");
            Bits(snapshot.RejectionRate.Value).ShouldBe(Bits(golden.RejectionRate), $"{what}, rejection rate");
            snapshot.FamilyRejections.ShouldBe(golden.FamilyRejections, $"{what}, family rejections");
            snapshot.CompleteBlocks.ShouldBe(golden.CompleteBlocks, $"{what}, complete blocks");
            snapshot.LatestPValue.IsDefined.ShouldBeTrue($"{what}, latest p-value");
            snapshot.LatestPValue.Value.ShouldBe(golden.LatestPValue, Relative(golden.LatestPValue), $"{what}, latest p-value");
        }

        var histogram = run.Snapshot(run.Replicates).Histogram;
        histogram.Counts.ToArray().ShouldBe(counts, "counts");
        histogram.Below.ShouldBe(below, "below");
        histogram.Above.ShouldBe(above, "above");
        histogram.Total.ShouldBe(run.Replicates);
    }

    // The defaults over seeds 0..39 (1 000 000 draws, paid once), each seed's run read at R, then
    // retargeted to mu 0.5 (a recount, no draws) and read again: shared by the statistical tests.
    private static readonly Lazy<PooledRun> PooledDefaults = new(RunPooledDefaults);

    private sealed record PooledRun(int Tests, int NullRejections, int MuHalfRejections, int Families, int FamilyRejections);

    private static PooledRun RunPooledDefaults()
    {
        const int seeds = 40;
        var replicates = Defaults.Replicates;
        var run = Lab05Run.Unfilled(Defaults, new Seed(0));
        int nullRejections = 0, muHalfRejections = 0, families = 0, familyRejections = 0;

        for (var s = 0; s < seeds; s++)
        {
            var seed = new Seed((uint)s);
            run.Update(Defaults, seed);
            var null0 = run.Snapshot(replicates);
            nullRejections += null0.Rejections;
            families += null0.CompleteBlocks;
            familyRejections += null0.FamilyRejections;

            var items = run.ItemsComputed;
            var observations = run.ObservationsComputed;
            run.Retarget(MuHalf, seed);
            run.Ready.ShouldBe(replicates, "a mu change keeps every replicate");
            run.ItemsComputed.ShouldBe(items, "a mu change computes no item");
            run.ObservationsComputed.ShouldBe(observations, "a mu change draws nothing");
            muHalfRejections += run.Snapshot(replicates).Rejections;
        }

        return new PooledRun(seeds * replicates, nullRejections, muHalfRejections, families, familyRejections);
    }

    // The share lies within 4 x sqrt(p (1 - p) / count) of p.
    private static void AssertWithinFourBinomialStandardErrors(int hits, int count, double expected, string what)
    {
        var share = (double)hits / count;
        var standardError = Math.Sqrt(expected * (1 - expected) / count);
        Math.Abs(share - expected).ShouldBeLessThanOrEqualTo(4 * standardError, $"{what}: {share:R} against {expected:R}");
    }

    private static double Relative(double expected) => Math.Max(1e-12 * Math.Abs(expected), 1e-12);

    // The histogram of W_0 .. W_(p-1) refolded from 0 from the public Z; valid when Delta is 0.
    private static ContinuousHistogram Refold(Lab05Run run, int p)
    {
        run.Parameters.Mu.ShouldBe(run.Parameters.Mu0);
        var histogram = new ContinuousHistogram(-Lab05.ZRange, Lab05.ZRange, Lab05.BinCount);
        for (var r = 0; r < p; r++)
        {
            histogram.Add(run.Test(r).Z);
        }

        return histogram;
    }

    // Every value of two snapshots, bitwise, with their progress and prefix.
    private static void AssertSnapshotEqual(Lab05Snapshot expected, Lab05Snapshot actual)
    {
        actual.Progress.ShouldBe(expected.Progress);
        actual.Prefix.ShouldBe(expected.Prefix);
        actual.IsProvisional.ShouldBe(expected.IsProvisional);
        AssertValuesEqual(expected, actual);
    }

    // Every value of two snapshots, bitwise, whatever their progress.
    private static void AssertValuesEqual(Lab05Snapshot expected, Lab05Snapshot actual)
    {
        actual.Rejections.ShouldBe(expected.Rejections, "rejections");
        actual.Completed.ShouldBe(expected.Completed, "completed");
        AssertEstimateEqual(expected.RejectionRate, actual.RejectionRate, "rejection rate");
        actual.FamilyRejections.ShouldBe(expected.FamilyRejections, "family rejections");
        actual.CompleteBlocks.ShouldBe(expected.CompleteBlocks, "complete blocks");
        AssertEstimateEqual(expected.FamilyRate, actual.FamilyRate, "family rate");
        AssertEstimateEqual(expected.LatestPValue, actual.LatestPValue, "latest p-value");
        AssertHistogramEqual(expected.Histogram, actual.Histogram, "histogram");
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

    private static long Bits(double value) => BitConverter.DoubleToInt64Bits(value);

    private static (int Replicate, long Z, long PValue, bool Rejected) TestBits(Lab05Test test) =>
        (test.Replicate, Bits(test.Z), Bits(test.PValue), test.Rejected);

    // The run's inputs, Ready, every test and every complete block's flag, bitwise.
    private static (Lab05Parameters Parameters, Seed Seed, int Ready, int Max, (int, long, long, bool)[] Tests, bool[] Families) Values(Lab05Run run) =>
        (run.Parameters, run.Seed, run.Ready, run.Max,
            Enumerable.Range(0, run.Ready).Select(r => TestBits(run.Test(r))).ToArray(),
            Enumerable.Range(0, run.Ready / run.Parameters.FamilySize).Select(run.FamilyHasRejection).ToArray());

    private static void AssertUnchanged(
        (Lab05Parameters Parameters, Seed Seed, int Ready, int Max, (int, long, long, bool)[] Tests, bool[] Families) expected,
        Lab05Run run)
    {
        var actual = Values(run);
        actual.Parameters.ShouldBe(expected.Parameters);
        actual.Seed.ShouldBe(expected.Seed);
        actual.Ready.ShouldBe(expected.Ready);
        actual.Max.ShouldBe(expected.Max);
        actual.Tests.ShouldBe(expected.Tests);
        actual.Families.ShouldBe(expected.Families);
    }

    // The same inputs, Ready, every test, running rate and family flag up to Ready, bitwise.
    private static void AssertSameValues(Lab05Run expected, Lab05Run actual)
    {
        actual.Ready.ShouldBe(expected.Ready);
        AssertSameValues(expected, actual, expected.Ready);
    }

    // The same inputs and every test, running rate and complete block over the first count
    // replicates, bitwise.
    private static void AssertSameValues(Lab05Run expected, Lab05Run actual, int count)
    {
        actual.Parameters.ShouldBe(expected.Parameters);
        actual.Seed.ShouldBe(expected.Seed);
        actual.Observations.ShouldBe(expected.Observations);
        actual.Replicates.ShouldBe(expected.Replicates);
        for (var r = 0; r < count; r++)
        {
            if (TestBits(actual.Test(r)) != TestBits(expected.Test(r)))
            {
                actual.Test(r).ShouldBe(expected.Test(r), $"test {r}");
            }
        }

        for (var k = 1; k <= count; k++)
        {
            if (Bits(actual.RunningRejectionRate(k)) != Bits(expected.RunningRejectionRate(k)))
            {
                Bits(actual.RunningRejectionRate(k)).ShouldBe(Bits(expected.RunningRejectionRate(k)), $"rate at {k}");
            }
        }

        for (var b = 0; b < count / expected.Parameters.FamilySize; b++)
        {
            actual.FamilyHasRejection(b).ShouldBe(expected.FamilyHasRejection(b), $"block {b}");
        }
    }

    // e_0 .. e_(count-1) of replicate r: Phi^-1 of the stream's uniforms in order.
    private static double[] StandardValues(Seed seed, int r, int count)
    {
        var generator = new Xoshiro256StarStar(StreamKey.Item(StreamKey.Base(seed, "lab05", "obs"), (ulong)r));
        var e = new double[count];
        for (var j = 0; j < count; j++)
        {
            e[j] = Normal.InverseCdf(generator.NextUniform());
        }

        return e;
    }

    // The Welford mean of the values, as RunningStatistics folds it.
    private static double WelfordMean(double[] values)
    {
        var statistics = new RunningStatistics();
        var mean = 0.0;
        for (var j = 0; j < values.Length; j++)
        {
            statistics.Add(values[j]);
            mean += (values[j] - mean) / (j + 1);
        }

        Bits(statistics.Mean.Value).ShouldBe(Bits(mean));
        return mean;
    }
}
