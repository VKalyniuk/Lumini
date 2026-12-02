using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

public class Lab04RunTests
{
    private static readonly Lab04Parameters Defaults = Lab04Parameters.From(Lab04.Definition.Defaults());

    private static readonly Seed OtherSeed = new(0x5eed_0001);

    // The size rule (spec Q-015, Acceptance): n <= 20 and R <= 300 for the sequence, chunk and
    // retarget tests. n 7: a replicate costs 7 observations and 1 fold.
    private static readonly Lab04Parameters Small = Defaults with { Observations = 7, Replicates = 260 };

    // ---- Intervals ----

    [Fact]
    public void Interval_ReplicateR_ReadsTheLab04ObsStreamRInOrder()
    {
        foreach (var seed in new[] { Seed.Default, new Seed(0), new Seed(0xffffffff) })
        {
            // mu 0 and sigma 1 give the standard-form bounds m - h0 and m + h0 exactly.
            var parameters = Defaults with { Mu = 0, Sigma = 1, Observations = 20, Replicates = 7 };
            var run = new Lab04Run(parameters, seed);
            var q = Lab04Theory.For(parameters).Quantile;

            for (var r = 0; r < parameters.Replicates; r++)
            {
                var (m, m2) = StandardForm(seed, r, parameters.Observations);
                var s0 = Math.Sqrt(m2 / (parameters.Observations - 1));
                var h0 = q * s0 / Math.Sqrt(parameters.Observations);

                var interval = run.Interval(r);
                interval.Replicate.ShouldBe(r);
                Bits(interval.Lower).ShouldBe(Bits(m - h0), $"seed {seed}, r = {r}, lower");
                Bits(interval.Upper).ShouldBe(Bits(m + h0), $"seed {seed}, r = {r}, upper");
                interval.Covered.ShouldBe(Math.Abs(m) <= h0, $"seed {seed}, r = {r}, covered");
            }
        }
    }

    [Fact]
    public void Interval_IsXbarPlusMinusQSOverRootNFromTheObservations()
    {
        foreach (var (mu, sigma, n) in new[] { (3.7, 2.3, 10), (-10.0, 0.1, 2), (10.0, 5.0, 20) })
        {
            var parameters = Defaults with { Mu = mu, Sigma = sigma, Observations = n, Replicates = 50 };
            var run = new Lab04Run(parameters, Seed.Default);
            var q = Lab04Theory.For(parameters).Quantile;

            for (var r = 0; r < parameters.Replicates; r++)
            {
                // The data-only interval (LAB04-2), by two passes over x_j = mu + sigma e_j.
                var x = StandardValues(Seed.Default, r, n).Select(e => mu + sigma * e).ToArray();
                var xbar = x.Average();
                var s = Math.Sqrt(x.Sum(v => (v - xbar) * (v - xbar)) / (n - 1));
                var half = q * s / Math.Sqrt(n);

                var interval = run.Interval(r);
                interval.Lower.ShouldBe(xbar - half, Relative(xbar - half), $"r = {r}, lower");
                interval.Upper.ShouldBe(xbar + half, Relative(xbar + half), $"r = {r}, upper");
            }
        }
    }

    [Fact]
    public void Interval_Covered_IsStandardFormTestAndAgreesWithBoundsOffTheEdge()
    {
        foreach (var method in new[] { Lab04Method.StudentT, Lab04Method.NaiveZ })
        {
            var parameters = Defaults with { Mu = 3.7, Sigma = 2.3, Observations = 10, Method = method, Replicates = 300 };
            var run = new Lab04Run(parameters, Seed.Default);
            var q = Lab04Theory.For(parameters).Quantile;
            var rootN = Math.Sqrt(parameters.Observations);
            var covered = 0;

            for (var r = 0; r < parameters.Replicates; r++)
            {
                var (m, m2) = StandardForm(Seed.Default, r, parameters.Observations);
                var s0 = Math.Sqrt(m2 / (parameters.Observations - 1));
                var h0 = q * s0 / rootN;
                var interval = run.Interval(r);
                interval.Covered.ShouldBe(Math.Abs(m) <= h0, $"{method}, r = {r}");
                covered += interval.Covered ? 1 : 0;

                // Off the edge, the bounds tell the same story.
                if (Math.Abs(Math.Abs(m) - h0) > 1e-9 * h0)
                {
                    var inBounds = interval.Lower <= parameters.Mu && parameters.Mu <= interval.Upper;
                    inBounds.ShouldBe(interval.Covered, $"{method}, r = {r}");
                }
            }

            // Both outcomes occur, so the test is not vacuous.
            covered.ShouldBeGreaterThan(0);
            covered.ShouldBeLessThan(parameters.Replicates);
            run.Snapshot(run.Max).Covered.ShouldBe(covered);
        }
    }

    [Fact]
    public void Interval_OutOfRangeOrBeyondReady_Throws()
    {
        var run = Lab04Run.Unfilled(Small, Seed.Default);
        Should.Throw<InvalidOperationException>(() => run.Interval(0));

        run.Fill(10, int.MaxValue).ShouldBe(10);
        Should.NotThrow(() => run.Interval(9));
        Should.Throw<InvalidOperationException>(() => run.Interval(10));
        Should.Throw<InvalidOperationException>(() => run.Interval(run.Replicates - 1));
        Should.Throw<ArgumentOutOfRangeException>(() => run.Interval(-1)).ParamName.ShouldBe("replicate");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Interval(run.Replicates)).ParamName.ShouldBe("replicate");
    }

    [Fact]
    public void RunningAccessors_OutOfRangeOrBeyondReady_Throw()
    {
        var run = Lab04Run.Unfilled(Small, Seed.Default);
        run.Fill(10, int.MaxValue);
        var accessors = new Func<int, double>[] { run.RunningCoverage, run.RunningUnbiasedVariance, run.RunningBiasedVariance };

        foreach (var accessor in accessors)
        {
            Should.NotThrow(() => accessor(1));
            Should.NotThrow(() => accessor(10));
            Should.Throw<InvalidOperationException>(() => accessor(11));
            Should.Throw<InvalidOperationException>(() => accessor(run.Replicates));
            Should.Throw<ArgumentOutOfRangeException>(() => accessor(0)).ParamName.ShouldBe("k");
            Should.Throw<ArgumentOutOfRangeException>(() => accessor(-1)).ParamName.ShouldBe("k");
            Should.Throw<ArgumentOutOfRangeException>(() => accessor(run.Replicates + 1)).ParamName.ShouldBe("k");
        }
    }

    // ---- Snapshots ----

    [Fact]
    public void Snapshot_AtZero_EveryEstimateUndefinedNeedingOne()
    {
        foreach (var run in new[] { new Lab04Run(Small, Seed.Default), Lab04Run.Unfilled(Small, Seed.Default) })
        {
            var snapshot = run.Snapshot(0);
            snapshot.Progress.ShouldBe(0);
            snapshot.Prefix.ShouldBe(0);
            snapshot.IsProvisional.ShouldBeFalse();
            snapshot.Covered.ShouldBe(0);
            snapshot.Completed.ShouldBe(0);
            snapshot.RecentIntervals.ShouldBeEmpty();
            foreach (var estimate in new[] { snapshot.Coverage, snapshot.MeanWidth, snapshot.MeanUnbiasedVariance, snapshot.MeanBiasedVariance })
            {
                estimate.IsDefined.ShouldBeFalse();
                estimate.Reason.ShouldBe(new NeedsAtLeastObservations(1));
            }

            snapshot.Theory.ShouldBe(Lab04Theory.For(Small));
        }
    }

    [Fact]
    public void Snapshot_CoverageMeanWidthAndVariances_AreOverTheFirstPReplicates()
    {
        var parameters = Small with { Mu = 3.7, Sigma = 2.3 };
        var run = new Lab04Run(parameters, Seed.Default);
        var n = parameters.Observations;

        foreach (var p in new[] { 1, 2, 99, 100, 101, run.Max })
        {
            var covered = 0;
            var width = 0.0;
            var unbiased = 0.0;
            var biased = 0.0;
            for (var r = 0; r < p; r++)
            {
                var interval = run.Interval(r);
                covered += interval.Covered ? 1 : 0;
                width += interval.Upper - interval.Lower;
                var x = StandardValues(Seed.Default, r, n).Select(e => parameters.Mu + parameters.Sigma * e).ToArray();
                var xbar = x.Average();
                var ss = x.Sum(v => (v - xbar) * (v - xbar));
                unbiased += ss / (n - 1);
                biased += ss / n;
            }

            var snapshot = run.Snapshot(p);
            snapshot.Progress.ShouldBe(p);
            snapshot.Prefix.ShouldBe(p);
            snapshot.Covered.ShouldBe(covered, $"p = {p}");
            snapshot.Completed.ShouldBe(p);
            snapshot.Coverage.Value.ShouldBe((double)covered / p);
            snapshot.MeanWidth.Value.ShouldBe(width / p, Relative(width / p), $"p = {p}, width");
            snapshot.MeanUnbiasedVariance.Value.ShouldBe(unbiased / p, Relative(unbiased / p), $"p = {p}, s^2_(n-1)");
            snapshot.MeanBiasedVariance.Value.ShouldBe(biased / p, Relative(biased / p), $"p = {p}, s^2_n");
            snapshot.Theory.ShouldBe(Lab04Theory.For(parameters));
        }
    }

    [Fact]
    public void Snapshot_AtK_EqualsAccessorsAtK()
    {
        var run = new Lab04Run(Small with { Mu = -2, Sigma = 0.7 }, Seed.Default);
        for (var k = 1; k <= run.Max; k++)
        {
            var snapshot = run.Snapshot(k);
            Bits(snapshot.Coverage).ShouldBe(Bits(run.RunningCoverage(k)), $"k = {k}, coverage");
            Bits(snapshot.MeanUnbiasedVariance).ShouldBe(Bits(run.RunningUnbiasedVariance(k)), $"k = {k}, unbiased");
            Bits(snapshot.MeanBiasedVariance).ShouldBe(Bits(run.RunningBiasedVariance(k)), $"k = {k}, biased");
        }
    }

    [Fact]
    public void Snapshot_RecentIntervals_AreTheLastHundredInOrder()
    {
        var run = new Lab04Run(Small, Seed.Default);
        foreach (var p in new[] { 100, 101, 250, run.Max })
        {
            var recent = run.Snapshot(p).RecentIntervals;
            recent.Count.ShouldBe(Lab04.IntervalStackSize);
            for (var i = 0; i < recent.Count; i++)
            {
                recent[i].ShouldBe(run.Interval(p - Lab04.IntervalStackSize + i), $"p = {p}, i = {i}");
            }
        }
    }

    [Fact]
    public void Snapshot_RecentIntervals_BelowHundred_StartsAtZero()
    {
        var run = new Lab04Run(Small, Seed.Default);
        foreach (var p in new[] { 1, 2, 57, 99 })
        {
            var recent = run.Snapshot(p).RecentIntervals;
            recent.Count.ShouldBe(p);
            for (var r = 0; r < p; r++)
            {
                recent[r].ShouldBe(run.Interval(r), $"p = {p}, r = {r}");
            }
        }
    }

    [Fact]
    public void Snapshot_ProgressOutOfRange_Throws()
    {
        var run = new Lab04Run(Small, Seed.Default);
        Should.Throw<ArgumentOutOfRangeException>(() => run.Snapshot(-1)).ParamName.ShouldBe("progress");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Snapshot(run.Replicates + 1)).ParamName.ShouldBe("progress");
        Should.NotThrow(() => run.Snapshot(run.Replicates));
    }

    [Fact]
    public void Snapshot_BeyondReady_Throws()
    {
        var run = Lab04Run.Unfilled(Small, Seed.Default);
        run.Fill(150, int.MaxValue);
        Should.NotThrow(() => run.Snapshot(150));
        Should.Throw<InvalidOperationException>(() => run.Snapshot(151));
        Should.Throw<InvalidOperationException>(() => run.Snapshot(run.Replicates));
    }

    [Fact]
    public void Snapshot_EachCall_ReturnsFreshObjects()
    {
        var run = new Lab04Run(Small, Seed.Default);
        foreach (var p in new[] { 0, 150, run.Replicates })
        {
            var first = run.Snapshot(p);
            var second = run.Snapshot(p);
            first.ShouldNotBeSameAs(second);
            first.RecentIntervals.ShouldNotBeSameAs(second.RecentIntervals);
            run.Provisional(p).RecentIntervals.ShouldNotBeSameAs(second.RecentIntervals);
            for (var i = 0; i < first.RecentIntervals.Count; i++)
            {
                first.RecentIntervals[i].ShouldNotBeSameAs(second.RecentIntervals[i]);
            }

            AssertSnapshotEqual(first, second);
        }

        AssertSnapshotEqual(new Lab04Run(Small, Seed.Default).Snapshot(run.Replicates), run.Snapshot(run.Replicates));
    }

    [Fact]
    public void Snapshot_ProgressVisitedInAnyOrder_EqualsDirectSnapshot()
    {
        var run = new Lab04Run(Small, Seed.Default);
        foreach (var p in new[] { 260, 0, 199, 1, 200, 100, 99, 201, 100, 260, 17 })
        {
            AssertSnapshotEqual(new Lab04Run(Small, Seed.Default).Snapshot(p), run.Snapshot(p));
        }
    }

    [Fact]
    public void Provisional_AtOrBelowReady_EqualsSnapshot()
    {
        var run = Lab04Run.Unfilled(Small, Seed.Default);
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
        var run = Lab04Run.Unfilled(Small, Seed.Default);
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
        var run = Lab04Run.Unfilled(Small, Seed.Default);
        Should.Throw<ArgumentOutOfRangeException>(() => run.Provisional(-1)).ParamName.ShouldBe("progress");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Provisional(run.Max + 1)).ParamName.ShouldBe("progress");
        Should.NotThrow(() => run.Provisional(run.Max));
    }

    // ---- Fill ----

    [Fact]
    public void Fill_StopsAtTargetAndMaxItems_ReturnsReady()
    {
        var run = Lab04Run.Unfilled(Small, Seed.Default);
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
        var updated = new Lab04Run(Small, Seed.Default);

        foreach (var chunk in new[] { 1, 7, 8, 9, 17, 3_000, int.MaxValue })
        {
            var run = Lab04Run.Unfilled(Small, Seed.Default);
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
        var run = Lab04Run.Unfilled(Small, Seed.Default);
        Should.Throw<ArgumentOutOfRangeException>(() => run.Fill(-1, 10)).ParamName.ShouldBe("target");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Fill(10, -1)).ParamName.ShouldBe("maxItems");
        run.Ready.ShouldBe(0);
    }

    [Fact]
    public void Fill_MaxItemsBelowOneReplicateCost_ComputesNothing()
    {
        var parameters = Small with { Observations = 20 };
        var run = Lab04Run.Unfilled(parameters, Seed.Default);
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
        var run = new Lab04Run(Small, Seed.Default);
        run.Ready.ShouldBe(Small.Replicates);
        run.Max.ShouldBe(Small.Replicates);
        run.IsComplete.ShouldBeTrue();
        run.Parameters.ShouldBe(Small);
        run.Seed.ShouldBe(Seed.Default);
        run.Observations.ShouldBe(Small.Observations);
        run.Replicates.ShouldBe(Small.Replicates);
        run.ObservationsComputed.ShouldBe((long)Small.Observations * Small.Replicates);
        run.Snapshot(run.Max).Completed.ShouldBe(Small.Replicates);

        Should.Throw<ArgumentNullException>(() => new Lab04Run(null!, Seed.Default));
        Should.Throw<ArgumentException>(() => new Lab04Run(Small with { Observations = 1 }, Seed.Default));
    }

    [Fact]
    public void Unfilled_ReadyIsZeroAndComputesNothing()
    {
        foreach (var parameters in new[] { Defaults, Defaults with { Observations = 200, Replicates = 2_000 } })
        {
            var run = Lab04Run.Unfilled(parameters, Seed.Default);
            run.Parameters.ShouldBe(parameters);
            run.Seed.ShouldBe(Seed.Default);
            run.Observations.ShouldBe(parameters.Observations);
            run.Replicates.ShouldBe(parameters.Replicates);
            run.Ready.ShouldBe(0);
            run.IsComplete.ShouldBeFalse();
            run.ObservationsComputed.ShouldBe(0);
            run.ItemsComputed.ShouldBe(0);
            Should.Throw<InvalidOperationException>(() => run.Interval(0));
            run.Snapshot(0).Completed.ShouldBe(0);
            run.Snapshot(0).Theory.ShouldBe(Lab04Theory.For(parameters));
        }

        Should.Throw<ArgumentNullException>(() => Lab04Run.Unfilled(null!, Seed.Default));
        Should.Throw<ArgumentException>(() => Lab04Run.Unfilled(Defaults with { Observations = 1 }, Seed.Default));
    }

    [Fact]
    public void Unfilled_ThenFill_EqualsUpdate()
    {
        var updated = new Lab04Run(Small, Seed.Default);

        var run = Lab04Run.Unfilled(Small, Seed.Default);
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
        var run = Lab04Run.Unfilled(Small, Seed.Default);
        run.Fill(170, int.MaxValue);
        var expected = Values(run);
        var items = run.ItemsComputed;
        var computed = run.ObservationsComputed;

        Should.Throw<ArgumentNullException>(() => run.Retarget(null!, OtherSeed));
        AssertUnchanged(expected, run);
        var invalid = new[]
        {
            Small with { Observations = 201 },
            Small with { Replicates = 0 },
            Small with { Replicates = 2_001 },
            Small with { Mu = 10.5 },
            Small with { Mu = double.NaN },
            Small with { Sigma = 0 },
            Small with { Sigma = 5.1 },
            Small with { Confidence = 0.4999 },
            Small with { Confidence = 0.9995 },
            Small with { Confidence = 1 },
            Small with { Method = (Lab04Method)2 },
        };

        foreach (var parameters in invalid)
        {
            Should.Throw<ArgumentException>(() => run.Retarget(parameters, OtherSeed));
            Should.Throw<ArgumentException>(() => run.Update(parameters, OtherSeed));
            AssertUnchanged(expected, run);
            run.ItemsComputed.ShouldBe(items);
            run.ObservationsComputed.ShouldBe(computed);
        }

        run.Fill(run.Max, int.MaxValue);
        AssertSameValues(new Lab04Run(Small, Seed.Default), run);
    }

    [Fact]
    public void Retarget_NBelowTwo_ThrowsAndChangesNothing()
    {
        var run = Lab04Run.Unfilled(Small, Seed.Default);
        run.Fill(170, int.MaxValue);
        var expected = Values(run);
        var items = run.ItemsComputed;
        var computed = run.ObservationsComputed;

        foreach (var n in new[] { 1, 0, -1 })
        {
            Should.Throw<ArgumentException>(() => run.Retarget(Small with { Observations = n }, Seed.Default));
            Should.Throw<ArgumentException>(() => run.Update(Small with { Observations = n }, OtherSeed));
            AssertUnchanged(expected, run);
            run.ItemsComputed.ShouldBe(items);
            run.ObservationsComputed.ShouldBe(computed);
        }

        // The run continues as if the call had never happened.
        run.Fill(run.Max, int.MaxValue);
        AssertSameValues(new Lab04Run(Small, Seed.Default), run);
        run.ObservationsComputed.ShouldBe((long)Small.Observations * Small.Replicates);
    }

    [Fact]
    public void Retarget_MuOrSigmaChange_RebuildsNothingAndKeepsEveryCoveredFlag()
    {
        var run = Lab04Run.Unfilled(Small, Seed.Default);
        run.Fill(170, int.MaxValue);
        var flags = Flags(run);
        var before = run.Snapshot(170);
        var items = run.ItemsComputed;
        var computed = run.ObservationsComputed;

        foreach (var (mu, sigma) in new[] { (3.7, 1.0), (3.7, 2.3), (-10.0, 0.1), (10.0, 5.0), (0.0, 1.0) })
        {
            var changed = Small with { Mu = mu, Sigma = sigma };
            run.Retarget(changed, Seed.Default);
            run.Ready.ShouldBe(170);
            run.ItemsComputed.ShouldBe(items);
            run.ObservationsComputed.ShouldBe(computed);
            Flags(run).ShouldBe(flags, $"mu {mu}, sigma {sigma}");

            var snapshot = run.Snapshot(170);
            snapshot.Covered.ShouldBe(before.Covered);
            Bits(snapshot.Coverage).ShouldBe(Bits(before.Coverage));
            snapshot.Theory.ShouldBe(Lab04Theory.For(changed));
            AssertSnapshotEqual(new Lab04Run(changed, Seed.Default).Snapshot(170), snapshot);
        }
    }

    [Fact]
    public void Retarget_ConfidenceChange_KeepsReadyAndComputesNoObservation()
    {
        var run = Lab04Run.Unfilled(Small, Seed.Default);
        run.Fill(170, int.MaxValue);
        var items = run.ItemsComputed;
        var computed = run.ObservationsComputed;

        foreach (var confidence in new[] { 0.5, 0.8, 0.999, 0.95 })
        {
            var changed = Small with { Confidence = confidence };
            run.Retarget(changed, Seed.Default);
            run.Ready.ShouldBe(170);
            run.ItemsComputed.ShouldBe(items);
            run.ObservationsComputed.ShouldBe(computed);

            var expected = new Lab04Run(changed, Seed.Default);
            AssertSameValues(expected, run, 170);
            foreach (var p in new[] { 0, 1, 100, 170 })
            {
                AssertSnapshotEqual(expected.Snapshot(p), run.Snapshot(p));
            }
        }
    }

    [Fact]
    public void Retarget_MethodChange_RecountsCoverEqualToNewRun()
    {
        // n 3 makes the two methods differ widely, so the recount changes flags.
        var start = Small with { Observations = 3 };
        var run = new Lab04Run(start, Seed.Default);
        var computed = run.ObservationsComputed;
        var items = run.ItemsComputed;
        var tCovered = run.Snapshot(run.Max).Covered;

        foreach (var (method, confidence) in new[] { (Lab04Method.NaiveZ, 0.95), (Lab04Method.StudentT, 0.95), (Lab04Method.NaiveZ, 0.99) })
        {
            var changed = start with { Method = method, Confidence = confidence };
            run.Retarget(changed, Seed.Default);
            run.Ready.ShouldBe(run.Max);
            run.ObservationsComputed.ShouldBe(computed);
            run.ItemsComputed.ShouldBe(items);

            var expected = new Lab04Run(changed, Seed.Default);
            AssertSameValues(expected, run);
            foreach (var p in new[] { 0, 1, 100, run.Max })
            {
                AssertSnapshotEqual(expected.Snapshot(p), run.Snapshot(p));
            }
        }

        new Lab04Run(start with { Method = Lab04Method.NaiveZ }, Seed.Default).Snapshot(start.Replicates).Covered
            .ShouldBeLessThan(tCovered);
    }

    [Fact]
    public void Retarget_ConfidenceChangeWithReplicatesShrunk_EqualsNewRun()
    {
        foreach (var replicates in new[] { 120, 200 })
        {
            var run = Lab04Run.Unfilled(Small, Seed.Default);
            run.Fill(170, int.MaxValue);
            var computed = run.ObservationsComputed;

            var changed = Small with { Confidence = 0.8, Method = Lab04Method.NaiveZ, Replicates = replicates };
            run.Retarget(changed, Seed.Default);
            run.Ready.ShouldBe(Math.Min(170, replicates));
            run.ObservationsComputed.ShouldBe(computed);

            var expected = new Lab04Run(changed, Seed.Default);
            AssertSameValues(expected, run, run.Ready);
            AssertSnapshotEqual(expected.Snapshot(run.Ready), run.Snapshot(run.Ready));

            run.Fill(run.Max, int.MaxValue);
            AssertSameValues(expected, run);
            AssertSnapshotEqual(expected.Snapshot(run.Max), run.Snapshot(run.Max));
        }
    }

    [Fact]
    public void Retarget_SeedChange_ResetsReadyToZero()
    {
        var run = new Lab04Run(Small, Seed.Default);
        var computed = run.ObservationsComputed;
        run.Retarget(Small, OtherSeed);
        run.Ready.ShouldBe(0);
        run.Seed.ShouldBe(OtherSeed);
        run.ObservationsComputed.ShouldBe(computed);
        run.Snapshot(0).Completed.ShouldBe(0);

        run.Fill(run.Max, int.MaxValue);
        run.ObservationsComputed.ShouldBe(2 * computed);
        var expected = new Lab04Run(Small, OtherSeed);
        AssertSameValues(expected, run);
        AssertSnapshotEqual(expected.Snapshot(123), run.Snapshot(123));
        AssertSnapshotEqual(expected.Snapshot(run.Max), run.Snapshot(run.Max));
    }

    [Fact]
    public void Retarget_NChange_ResetsReadyAndKeepsPrefixBelowSmallerN()
    {
        var run = new Lab04Run(Small, Seed.Default);
        var computed = run.ObservationsComputed;

        // A shrink computes no observation: the entries below the smaller n are the old ones.
        run.Retarget(Small with { Observations = 3 }, Seed.Default);
        run.Ready.ShouldBe(0);
        run.Fill(run.Max, int.MaxValue);
        run.ObservationsComputed.ShouldBe(computed);
        AssertSameValues(new Lab04Run(Small with { Observations = 3 }, Seed.Default), run);

        // A grow appends only the entries beyond the valid ones (7 here, not 3).
        run.Retarget(Small with { Observations = 12 }, Seed.Default);
        run.Ready.ShouldBe(0);
        run.Fill(run.Max, int.MaxValue);
        run.ObservationsComputed.ShouldBe(computed + 5L * Small.Replicates);
        AssertSameValues(new Lab04Run(Small with { Observations = 12 }, Seed.Default), run);
    }

    [Fact]
    public void Retarget_ReplicatesGrown_KeepsReady()
    {
        var run = new Lab04Run(Small, Seed.Default);
        var grown = Small with { Replicates = 300 };
        var computed = run.ObservationsComputed;
        run.Retarget(grown, Seed.Default);
        run.Ready.ShouldBe(Small.Replicates);
        run.Max.ShouldBe(300);
        run.IsComplete.ShouldBeFalse();
        run.ObservationsComputed.ShouldBe(computed);

        run.Fill(run.Max, int.MaxValue);
        run.ObservationsComputed.ShouldBe(computed + (300L - Small.Replicates) * Small.Observations);
        var expected = new Lab04Run(grown, Seed.Default);
        AssertSameValues(expected, run);
        AssertSnapshotEqual(expected.Snapshot(280), run.Snapshot(280));
    }

    [Fact]
    public void Retarget_ReplicatesShrunk_ReadyIsMinOfReadyAndR()
    {
        var run = Lab04Run.Unfilled(Small, Seed.Default);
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
        AssertSnapshotEqual(new Lab04Run(Small with { Replicates = 1 }, Seed.Default).Snapshot(1), run.Snapshot(1));
    }

    [Fact]
    public void Retarget_DuringPartialFill_SupersedesOldInputs()
    {
        var final = Small with { Mu = 2, Sigma = 3, Observations = 9, Confidence = 0.9, Method = Lab04Method.NaiveZ, Replicates = 200 };
        foreach (var seed in new[] { Seed.Default, OtherSeed })
        {
            var run = Lab04Run.Unfilled(Small, Seed.Default);
            run.Fill(123, int.MaxValue);
            run.Retarget(final, seed);
            run.Fill(77, int.MaxValue);
            run.Fill(run.Max, int.MaxValue);
            var expected = new Lab04Run(final, seed);
            AssertSameValues(expected, run);
            AssertSnapshotEqual(expected.Snapshot(150), run.Snapshot(150));
            AssertSnapshotEqual(expected.Snapshot(run.Max), run.Snapshot(run.Max));
        }
    }

    // ---- Update ----

    [Fact]
    public void Update_ObservationsGrownThenShrunk_RestoresIdenticalSnapshots()
    {
        var run = new Lab04Run(Small, Seed.Default);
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
        var run = new Lab04Run(start, Seed.Default);
        var computed = run.ObservationsComputed;

        run.Update(start with { Observations = 4 }, Seed.Default);
        run.ObservationsComputed.ShouldBe(computed);
        AssertSameValues(new Lab04Run(start with { Observations = 4 }, Seed.Default), run);

        // The regrow continues each generator where it stopped: entries 10..14 only.
        run.Update(start with { Observations = 15 }, Seed.Default);
        run.ObservationsComputed.ShouldBe(computed + 5L * start.Replicates);
        var expected = new Lab04Run(start with { Observations = 15 }, Seed.Default);
        AssertSameValues(expected, run);
        foreach (var p in new[] { 0, 1, 100, run.Max })
        {
            AssertSnapshotEqual(expected.Snapshot(p), run.Snapshot(p));
        }

        // Back to the start: nothing new.
        run.Update(start, Seed.Default);
        run.ObservationsComputed.ShouldBe(computed + 5L * start.Replicates);
        AssertSameValues(new Lab04Run(start, Seed.Default), run);
    }

    [Fact]
    public void Update_SeedChangeAfterReplicatesShrunkThenGrown_EqualsNewRun()
    {
        // The seed change invalidates the replicates retained beyond R and the entries beyond n.
        var run = new Lab04Run(Small with { Observations = 12 }, Seed.Default);
        run.Update(Small with { Observations = 4, Replicates = 30 }, Seed.Default);
        run.Update(Small with { Observations = 4, Replicates = 30 }, OtherSeed);
        run.Update(Small with { Observations = 12 }, OtherSeed);

        var expected = new Lab04Run(Small with { Observations = 12 }, OtherSeed);
        AssertSameValues(expected, run);
        foreach (var p in new[] { 0, 30, 31, 200, run.Max })
        {
            AssertSnapshotEqual(expected.Snapshot(p), run.Snapshot(p));
        }
    }

    [Fact]
    public void Update_ReplicatesGrownThenShrunk_RestoresIdenticalSnapshots()
    {
        var run = new Lab04Run(Small, Seed.Default);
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
        AssertSnapshotEqual(new Lab04Run(Small, Seed.Default).Snapshot(111), run.Snapshot(111));
    }

    [Fact]
    public void Update_AnySequenceOfChanges_EqualsNewRunWithFinalInputs()
    {
        var steps = new (Lab04Parameters Parameters, Seed Seed, int Fill)[]
        {
            (Small, Seed.Default, int.MaxValue),
            (Small with { Observations = 9 }, Seed.Default, 130),
            (Small with { Observations = 9, Replicates = 110 }, Seed.Default, int.MaxValue),
            (Small with { Observations = 9, Replicates = 110, Confidence = 0.9 }, Seed.Default, 70),
            (Small with { Observations = 2, Replicates = 300, Method = Lab04Method.NaiveZ }, OtherSeed, 250),
            (Small with { Mu = 3, Observations = 2, Replicates = 300, Method = Lab04Method.NaiveZ }, OtherSeed, 220),
            (Small with { Mu = -4, Sigma = 2, Observations = 2, Replicates = 210, Confidence = 0.999 }, OtherSeed, 200),
            (Small with { Observations = 16, Replicates = 210, Confidence = 0.5, Method = Lab04Method.NaiveZ }, OtherSeed, 105),
            (Small with { Sigma = 0.3, Observations = 5, Replicates = 260, Confidence = 0.5 }, Seed.Default, 0),
        };

        var run = Lab04Run.Unfilled(Defaults, Seed.Default);
        foreach (var (parameters, seed, fill) in steps)
        {
            run.Retarget(parameters, seed);
            run.Fill(fill, int.MaxValue);
        }

        var (final, finalSeed, _) = steps[^1];
        run.Fill(run.Max, int.MaxValue);
        var expected = new Lab04Run(final, finalSeed);
        AssertSameValues(expected, run);
        foreach (var p in new[] { 0, 1, 99, 100, 200, 260 })
        {
            AssertSnapshotEqual(expected.Snapshot(p), run.Snapshot(p));
        }
    }

    [Fact]
    public void Update_ParameterRangeCorners_DoNotThrowAndIntervalsAreFinite()
    {
        // One run per (n, R) corner, retargeted through the 16 model corners: pivotal, so only
        // the first update draws (about 404 000 draws in all).
        foreach (var (n, replicates) in new[] { (2, 1), (2, 2_000), (200, 2_000) })
        {
            var run = Lab04Run.Unfilled(Defaults with { Observations = n, Replicates = replicates }, Seed.Default);
            long? computed = null;
            foreach (var mu in new[] { -10.0, 10.0 })
            {
                foreach (var sigma in new[] { 0.1, 5.0 })
                {
                    foreach (var confidence in new[] { 0.5, 0.999 })
                    {
                        foreach (var method in new[] { Lab04Method.StudentT, Lab04Method.NaiveZ })
                        {
                            var parameters = new Lab04Parameters(mu, sigma, n, confidence, method, replicates);
                            Should.NotThrow(() => run.Update(parameters, Seed.Default));
                            run.IsComplete.ShouldBeTrue();
                            computed ??= run.ObservationsComputed;
                            run.ObservationsComputed.ShouldBe(computed.Value);

                            var what = $"n = {n}, R = {replicates}, {parameters}";
                            for (var r = 0; r < replicates; r++)
                            {
                                var interval = run.Interval(r);
                                if (!double.IsFinite(interval.Lower) || !double.IsFinite(interval.Upper) || interval.Lower > interval.Upper)
                                {
                                    false.ShouldBeTrue($"{what}, r = {r}: {interval}");
                                }
                            }

                            var snapshot = run.Snapshot(run.Max);
                            double.IsFinite(snapshot.Coverage.Value).ShouldBeTrue(what);
                            double.IsFinite(snapshot.MeanWidth.Value).ShouldBeTrue(what);
                            double.IsFinite(snapshot.MeanUnbiasedVariance.Value).ShouldBeTrue(what);
                            double.IsFinite(snapshot.MeanBiasedVariance.Value).ShouldBeTrue(what);
                            double.IsFinite(snapshot.Theory.Quantile).ShouldBeTrue(what);
                        }
                    }
                }
            }

            computed.ShouldBe((long)n * replicates);
        }
    }

    // ---- Pinned v1 values ----

    // Engine v1, seed 3f9a01c2, generated once by this implementation and pinned (spec Q-015).
    [Fact]
    public void Snapshot_Defaults_MatchesPinnedV1GoldenValues()
    {
        AssertMatchesGolden(
            Defaults,
            [
                new GoldenInterval(0, -0.3485386006807562, 0.8033001306893146, true),
                new GoldenInterval(1, -0.5778809300999068, 0.604159823069826, true),
                new GoldenInterval(199, -1.8901703364016305, 0.49725443149740833, true),
            ],
            [
                new GoldenAt(1, 1, 1, 1.1518387313700709, 0.6481534188628617, 0.5833380769765755),
                new GoldenAt(2, 2, 1, 1.1669397422699017, 0.6653712683836728, 0.5988341415453056),
                new GoldenAt(100, 91, 0.91, 1.3832458589921306, 0.9878734177574362, 0.8890860759816925),
                new GoldenAt(200, 185, 0.925, 1.3872869471790077, 0.9997184827395402, 0.8997466344655862),
            ]);
    }

    // try-naive-z: n 3, z, conf 0.95, R 2 000 over the defaults' mu 0 and sigma 1.
    [Fact]
    public void Snapshot_NaiveZNThree_MatchesPinnedV1GoldenValues()
    {
        AssertMatchesGolden(
            Defaults with { Method = Lab04Method.NaiveZ, Observations = 3, Confidence = 0.95, Replicates = 2_000 },
            [
                new GoldenInterval(0, 0.0036987953658219608, 1.1265880751326653, false),
                new GoldenInterval(1, -1.6339133364772565, 0.40451563682574765, true),
                new GoldenInterval(1_999, -2.99177126554945, 1.9473036373795578, true),
            ],
            [
                new GoldenAt(1, 0, 0, 1.1228892797668433, 0.2461721692465263, 0.1641147794976842),
                new GoldenAt(2, 1, 0.5, 1.5806591265349237, 0.5287125217221963, 0.3524750144814642),
                new GoldenAt(100, 77, 0.77, 1.9710207717365154, 0.9509338018928563, 0.6339558679285708),
                new GoldenAt(2_000, 1_594, 0.797, 1.9842442211814182, 0.9865297927486498, 0.6576865284990999),
            ]);
    }

    // ---- Statistics ----

    // 3.8, LAB04-5: 10 000 independent replicates per method, pooled over seeds 0..49.
    [Fact]
    public void Snapshot_DefaultsStudentT_PooledCoverageOver50SeedsWithinFourBinomialStandardErrors()
    {
        var pooled = PooledDefaults.Value;
        AssertWithinFourBinomialStandardErrors(pooled.StudentTCovered, pooled.Replicates, Defaults.Confidence, "t");
    }

    [Fact]
    public void Snapshot_DefaultsNaiveZ_PooledCoverageOver50SeedsWithinFourBinomialStandardErrors()
    {
        var pooled = PooledDefaults.Value;
        var expected = Lab04Theory.For(Defaults with { Method = Lab04Method.NaiveZ }).Coverage;
        AssertWithinFourBinomialStandardErrors(pooled.NaiveZCovered, pooled.Replicates, expected, "z");
    }

    // Part A: the same runs, one aggregate check per statistic.
    [Fact]
    public void Snapshot_Defaults_MeanWidthAndVarianceMeansOver50SeedsWithinFourStandardErrors()
    {
        var pooled = PooledDefaults.Value;
        var sigma2 = Defaults.Sigma * Defaults.Sigma;
        var n = Defaults.Observations;

        AssertWithinFourStandardErrors(pooled.MeanWidths, Lab04Theory.For(Defaults).ExpectedWidth, "mean width");
        AssertWithinFourStandardErrors(pooled.MeanUnbiasedVariances, sigma2, "mean s^2_(n-1)");
        AssertWithinFourStandardErrors(pooled.MeanBiasedVariances, (n - 1) * sigma2 / n, "mean s^2_n");
    }

    // ---- Helpers ----

    // One pinned interval at replicate R.
    private sealed record GoldenInterval(int Replicate, double Lower, double Upper, bool Covered);

    // The pinned cover count and running values at progress P.
    private sealed record GoldenAt(int P, int Covered, double Coverage, double MeanWidth, double MeanUnbiasedVariance, double MeanBiasedVariance);

    private static void AssertMatchesGolden(Lab04Parameters parameters, GoldenInterval[] intervals, GoldenAt[] at)
    {
        parameters.Mu.ShouldBe(0);
        parameters.Sigma.ShouldBe(1);
        var run = new Lab04Run(parameters, Seed.Default);

        // Golden margin first (08-Testing-Strategy.md): the pinned counts are cumulative, so no
        // replicate 0..R-1 has |m_r| within 1e-9 (relative) of h0_r. With mu 0 and sigma 1 the
        // public bounds are m - h0 and m + h0, within ulps the margin absorbs.
        for (var r = 0; r < run.Replicates; r++)
        {
            var interval = run.Interval(r);
            var m = (interval.Lower + interval.Upper) / 2;
            var h0 = (interval.Upper - interval.Lower) / 2;
            var distance = Math.Abs(Math.Abs(m) - h0);
            if (distance <= 1e-9 * h0)
            {
                distance.ShouldBeGreaterThan(1e-9 * h0, $"r = {r}: m = {m:R} is at the edge h0 = {h0:R}");
            }
        }

        // The bounds go through Normal.InverseCdf, Math.Sqrt and the t quantile: the Q-003
        // tolerance. The cover flags, the counts and the coverage (count / k) are exact.
        foreach (var golden in intervals)
        {
            var interval = run.Interval(golden.Replicate);
            interval.Replicate.ShouldBe(golden.Replicate);
            interval.Lower.ShouldBe(golden.Lower, Relative(golden.Lower), $"r = {golden.Replicate}, lower");
            interval.Upper.ShouldBe(golden.Upper, Relative(golden.Upper), $"r = {golden.Replicate}, upper");
            interval.Covered.ShouldBe(golden.Covered, $"r = {golden.Replicate}, covered");
        }

        foreach (var golden in at)
        {
            var snapshot = run.Snapshot(golden.P);
            var what = $"p = {golden.P}";
            snapshot.Progress.ShouldBe(golden.P, what);
            snapshot.Completed.ShouldBe(golden.P, what);
            snapshot.Covered.ShouldBe(golden.Covered, $"{what}, covered");
            snapshot.Coverage.IsDefined.ShouldBeTrue($"{what}, coverage");
            Bits(snapshot.Coverage).ShouldBe(Bits(golden.Coverage), $"{what}, coverage");
            AssertGoldenEstimate(snapshot.MeanWidth, golden.MeanWidth, $"{what}, mean width");
            AssertGoldenEstimate(snapshot.MeanUnbiasedVariance, golden.MeanUnbiasedVariance, $"{what}, mean s^2_(n-1)");
            AssertGoldenEstimate(snapshot.MeanBiasedVariance, golden.MeanBiasedVariance, $"{what}, mean s^2_n");
        }
    }

    private static void AssertGoldenEstimate(Estimate actual, double expected, string what)
    {
        actual.IsDefined.ShouldBeTrue(what);
        actual.Value.ShouldBe(expected, Relative(expected), what);
    }

    // The defaults over seeds 0..49, each seed's run read at R with t, then retargeted to z (no
    // new draws) and read again: shared by the statistical tests.
    private static readonly Lazy<PooledRun> PooledDefaults = new(RunPooledDefaults);

    private sealed record PooledRun(
        int Replicates,
        int StudentTCovered,
        int NaiveZCovered,
        double[] MeanWidths,
        double[] MeanUnbiasedVariances,
        double[] MeanBiasedVariances);

    private static PooledRun RunPooledDefaults()
    {
        const int seeds = 50;
        var naiveZ = Defaults with { Method = Lab04Method.NaiveZ };
        var replicates = Defaults.Replicates;
        var run = Lab04Run.Unfilled(Defaults, new Seed(0));
        int studentTCovered = 0, naiveZCovered = 0;
        var widths = new double[seeds];
        var unbiased = new double[seeds];
        var biased = new double[seeds];

        for (var s = 0; s < seeds; s++)
        {
            var seed = new Seed((uint)s);
            run.Update(Defaults, seed);
            var t = run.Snapshot(replicates);
            studentTCovered += t.Covered;
            widths[s] = t.MeanWidth.Value;
            unbiased[s] = t.MeanUnbiasedVariance.Value;
            biased[s] = t.MeanBiasedVariance.Value;

            run.Retarget(naiveZ, seed);
            run.Ready.ShouldBe(replicates, "a method change keeps every replicate");
            naiveZCovered += run.Snapshot(replicates).Covered;
        }

        return new PooledRun(seeds * replicates, studentTCovered, naiveZCovered, widths, unbiased, biased);
    }

    // The share covered lies within 4 x sqrt(c (1 - c) / count) of c.
    private static void AssertWithinFourBinomialStandardErrors(int covered, int count, double expected, string what)
    {
        var share = (double)covered / count;
        var standardError = Math.Sqrt(expected * (1 - expected) / count);
        Math.Abs(share - expected).ShouldBeLessThanOrEqualTo(4 * standardError, $"{what}: {share:R} against {expected:R}");
    }

    // The mean of the values lies within 4 x (their sample SD / sqrt(count)) of expected.
    private static void AssertWithinFourStandardErrors(double[] values, double expected, string what)
    {
        var mean = values.Average();
        var sumOfSquares = values.Sum(v => (v - mean) * (v - mean));
        var standardError = Math.Sqrt(sumOfSquares / (values.Length - 1)) / Math.Sqrt(values.Length);
        Math.Abs(mean - expected).ShouldBeLessThanOrEqualTo(4 * standardError, $"{what}: {mean:R} against {expected:R}");
    }

    // Every value of two snapshots, bitwise, with their progress and prefix.
    private static void AssertSnapshotEqual(Lab04Snapshot expected, Lab04Snapshot actual)
    {
        actual.Progress.ShouldBe(expected.Progress);
        actual.Prefix.ShouldBe(expected.Prefix);
        actual.IsProvisional.ShouldBe(expected.IsProvisional);
        AssertValuesEqual(expected, actual);
    }

    // Every value of two snapshots, bitwise, whatever their progress.
    private static void AssertValuesEqual(Lab04Snapshot expected, Lab04Snapshot actual)
    {
        actual.Covered.ShouldBe(expected.Covered, "covered");
        actual.Completed.ShouldBe(expected.Completed, "completed");
        AssertEstimateEqual(expected.Coverage, actual.Coverage, "coverage");
        AssertEstimateEqual(expected.MeanWidth, actual.MeanWidth, "mean width");
        AssertEstimateEqual(expected.MeanUnbiasedVariance, actual.MeanUnbiasedVariance, "mean s^2_(n-1)");
        AssertEstimateEqual(expected.MeanBiasedVariance, actual.MeanBiasedVariance, "mean s^2_n");
        actual.RecentIntervals.Select(IntervalBits).ToArray()
            .ShouldBe(expected.RecentIntervals.Select(IntervalBits).ToArray(), "recent intervals");
        actual.Theory.ShouldBe(expected.Theory, "theory");
    }

    private static void AssertEstimateEqual(Estimate expected, Estimate actual, string what)
    {
        actual.IsDefined.ShouldBe(expected.IsDefined, what);
        if (expected.IsDefined)
        {
            Bits(actual).ShouldBe(Bits(expected), what);
        }
        else
        {
            actual.Reason.ShouldBe(expected.Reason, what);
        }
    }

    private static (int Replicate, long Lower, long Upper, bool Covered) IntervalBits(Lab04Interval interval) =>
        (interval.Replicate, Bits(interval.Lower), Bits(interval.Upper), interval.Covered);

    private static long Bits(Estimate estimate) => BitConverter.DoubleToInt64Bits(estimate.Value);

    private static long Bits(double value) => BitConverter.DoubleToInt64Bits(value);

    private static bool[] Flags(Lab04Run run) =>
        Enumerable.Range(0, run.Ready).Select(r => run.Interval(r).Covered).ToArray();

    // The run's inputs, Ready and every interval it reports, bitwise.
    private static (Lab04Parameters Parameters, Seed Seed, int Ready, int Max, (int, long, long, bool)[] Intervals) Values(Lab04Run run) =>
        (run.Parameters, run.Seed, run.Ready, run.Max,
            Enumerable.Range(0, run.Ready).Select(r => IntervalBits(run.Interval(r))).ToArray());

    private static void AssertUnchanged(
        (Lab04Parameters Parameters, Seed Seed, int Ready, int Max, (int, long, long, bool)[] Intervals) expected,
        Lab04Run run)
    {
        var actual = Values(run);
        actual.Parameters.ShouldBe(expected.Parameters);
        actual.Seed.ShouldBe(expected.Seed);
        actual.Ready.ShouldBe(expected.Ready);
        actual.Max.ShouldBe(expected.Max);
        actual.Intervals.ShouldBe(expected.Intervals);
    }

    // The same inputs, Ready, every interval and every running value up to Ready, bitwise.
    private static void AssertSameValues(Lab04Run expected, Lab04Run actual)
    {
        actual.Ready.ShouldBe(expected.Ready);
        AssertSameValues(expected, actual, expected.Ready);
    }

    // The same inputs and every interval and running value over the first count replicates, bitwise.
    private static void AssertSameValues(Lab04Run expected, Lab04Run actual, int count)
    {
        actual.Parameters.ShouldBe(expected.Parameters);
        actual.Seed.ShouldBe(expected.Seed);
        actual.Observations.ShouldBe(expected.Observations);
        actual.Replicates.ShouldBe(expected.Replicates);
        for (var r = 0; r < count; r++)
        {
            if (IntervalBits(actual.Interval(r)) != IntervalBits(expected.Interval(r)))
            {
                actual.Interval(r).ShouldBe(expected.Interval(r), $"interval {r}");
            }
        }

        for (var k = 1; k <= count; k++)
        {
            if (Bits(actual.RunningCoverage(k)) != Bits(expected.RunningCoverage(k))
                || Bits(actual.RunningUnbiasedVariance(k)) != Bits(expected.RunningUnbiasedVariance(k))
                || Bits(actual.RunningBiasedVariance(k)) != Bits(expected.RunningBiasedVariance(k)))
            {
                actual.RunningCoverage(k).ShouldBe(expected.RunningCoverage(k), $"coverage at {k}");
                actual.RunningUnbiasedVariance(k).ShouldBe(expected.RunningUnbiasedVariance(k), $"s^2_(n-1) at {k}");
                actual.RunningBiasedVariance(k).ShouldBe(expected.RunningBiasedVariance(k), $"s^2_n at {k}");
                Bits(actual.RunningCoverage(k)).ShouldBe(Bits(expected.RunningCoverage(k)), $"bits at {k}");
            }
        }
    }

    // e_0 .. e_(count-1) of replicate r: Phi^-1 of the stream's uniforms in order.
    private static double[] StandardValues(Seed seed, int r, int count)
    {
        var generator = new Xoshiro256StarStar(StreamKey.Item(StreamKey.Base(seed, "lab04", "obs"), (ulong)r));
        var e = new double[count];
        for (var j = 0; j < count; j++)
        {
            e[j] = Normal.InverseCdf(generator.NextUniform());
        }

        return e;
    }

    // The Welford mean and second central sum of replicate r's standardised values, as
    // RunningStatistics folds them.
    private static (double Mean, double M2) StandardForm(Seed seed, int r, int count)
    {
        var statistics = new RunningStatistics();
        var mean = 0.0;
        var m2 = 0.0;
        var e = StandardValues(seed, r, count);
        for (var j = 0; j < count; j++)
        {
            statistics.Add(e[j]);
            var d = e[j] - mean;
            mean += d / (j + 1);
            m2 += d * (e[j] - mean);
        }

        Bits(statistics.Mean.Value).ShouldBe(Bits(mean));
        Bits(statistics.Variance.Value).ShouldBe(Bits(m2 / (count - 1)));
        return (mean, m2);
    }

    private static double Relative(double expected) => Math.Max(1e-12 * Math.Abs(expected), 1e-12);
}
