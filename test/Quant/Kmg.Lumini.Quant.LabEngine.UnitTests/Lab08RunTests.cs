using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

// Values the run computes by the same IEEE operations as a test's reference are compared
// bitwise; values checked against an independent formula (a two-pass mean or variance) at
// relative 1e-12, or absolute 1e-12 near zero (spec Q-028 Acceptance).
public class Lab08RunTests
{
    private static readonly Lab08Parameters Defaults = Lab08Parameters.From(Lab08.Definition.Defaults());

    private static readonly Seed OtherSeed = new(0x5eed_0001);

    // Explicit K 250, M 1 000: the golden values stay pinned if the definition's default M changes.
    private static readonly Lab08Parameters PinnedDefaults = Defaults with { Steps = 250, Paths = 1_000 };

    // The size rule (spec Q-028, Acceptance): K <= 100 and M <= 50 for the sequence, chunk and
    // retarget tests.
    private static readonly Lab08Parameters Small = Defaults with { Steps = 100, Paths = 30 };

    // ---- Brownian and price paths ----

    [Fact]
    public void Brownian_PathJ_IsScaledSumOfTheLab08ZStreamJInOrder()
    {
        foreach (var seed in new[] { Seed.Default, new Seed(0), new Seed(0xffffffff) })
        {
            var parameters = Small with { Horizon = 2.5, Steps = 90, Paths = 7 };
            var run = new Lab08Run(parameters, seed);
            var scale = Math.Sqrt(parameters.Horizon / parameters.Steps);

            for (var j = 0; j < parameters.Paths; j++)
            {
                var sums = ReferenceSums(seed, j, parameters.Steps);
                for (var i = 0; i <= parameters.Steps; i++)
                {
                    Bits(run.Brownian(j, i)).ShouldBe(Bits(scale * sums[i]), $"seed {seed}, j = {j}, i = {i}");
                }
            }

            // No model parameter and not K enter the draws: the same sums under another transform.
            var other = new Lab08Run(parameters with { InitialPrice = 3, Volatility = 41, Drift = -7, Horizon = 0.3, Steps = 40 }, seed);
            var otherScale = Math.Sqrt(0.3 / 40);
            for (var j = 0; j < parameters.Paths; j++)
            {
                var sums = ReferenceSums(seed, j, 40);
                for (var i = 0; i <= 40; i++)
                {
                    Bits(other.Brownian(j, i)).ShouldBe(Bits(otherScale * sums[i]), $"seed {seed}, j = {j}, i = {i}");
                }
            }
        }
    }

    [Fact]
    public void Brownian_StepZero_IsZero()
    {
        foreach (var parameters in new[] { Small, Small with { InitialPrice = 0, Drift = -50 }, Small with { Horizon = 5 } })
        {
            var complete = new Lab08Run(parameters, Seed.Default);
            var unfilled = Lab08Run.Unfilled(parameters, Seed.Default);
            for (var j = 0; j < parameters.Paths; j++)
            {
                complete.Brownian(j, 0).ShouldBe(0);
                unfilled.Brownian(j, 0).ShouldBe(0);
                complete.Price(j, 0).ShouldBe(parameters.InitialPrice);
                unfilled.Price(j, 0).ShouldBe(parameters.InitialPrice);
            }
        }
    }

    [Fact]
    public void Price_IsInitialPricePlusDriftTimePlusSigmaW()
    {
        var cases = new[]
        {
            Small,
            Small with { InitialPrice = 10, Volatility = 20, Drift = 5, Horizon = 1, Steps = 50, Paths = 20 },
            Small with { InitialPrice = 200, Volatility = 0.5, Drift = -50, Horizon = 5 },
            Small with { InitialPrice = 37.25, Volatility = 50, Drift = 13.5, Horizon = 0.1, Steps = 10 },
        };

        foreach (var parameters in cases)
        {
            var run = new Lab08Run(parameters, Seed.Default);
            var scale = Math.Sqrt(parameters.Horizon / parameters.Steps);
            for (var j = 0; j < parameters.Paths; j++)
            {
                var sums = ReferenceSums(Seed.Default, j, parameters.Steps);
                for (var i = 0; i <= parameters.Steps; i++)
                {
                    var t = i * parameters.Horizon / parameters.Steps;
                    var expected = parameters.InitialPrice + parameters.Drift * t + parameters.Volatility * (scale * sums[i]);
                    Bits(run.Price(j, i)).ShouldBe(Bits(expected), $"{parameters}, j = {j}, i = {i}");
                }
            }
        }
    }

    [Fact]
    public void Price_NeverClipped_GoesNegative()
    {
        // LAB08-1: from S0 = 0 about half the paths are below zero at any step, and nothing floors them.
        foreach (var drift in new[] { 0.0, -50.0 })
        {
            var parameters = Small with { InitialPrice = 0, Drift = drift };
            var run = new Lab08Run(parameters, Seed.Default);
            var negative = 0;
            for (var j = 0; j < parameters.Paths; j++)
            {
                for (var i = 1; i <= parameters.Steps; i++)
                {
                    var t = i * parameters.Horizon / parameters.Steps;
                    var price = run.Price(j, i);
                    price.ShouldBe(drift * t + parameters.Volatility * run.Brownian(j, i));
                    if (price < 0)
                    {
                        negative += 1;
                    }
                }
            }

            negative.ShouldBeGreaterThan(0, $"drift {drift}");
            run.Snapshot(parameters.Steps).NegativeCount.ShouldBeGreaterThan(0);
        }
    }

    // ---- GBM overlay ----

    [Fact]
    public void TryGbmPrice_IsGeometricWithDriftOnTheSameW()
    {
        var cases = new[]
        {
            Small with { Drift = 0 },
            Small with { InitialPrice = 100, Volatility = 5, Drift = 20, Horizon = 0.25 },
            Small with { InitialPrice = 40, Volatility = 20, Drift = -20, Horizon = 5, Paths = 10 },
            Small with { InitialPrice = 200, Volatility = 50, Drift = 50, Horizon = 1, Steps = 10 },
        };

        foreach (var parameters in cases)
        {
            var run = new Lab08Run(parameters, Seed.Default);
            var s0 = parameters.InitialPrice;
            var sigmaG = parameters.Volatility / s0;
            var mu = parameters.Drift / s0;
            for (var j = 0; j < parameters.Paths; j++)
            {
                for (var i = 1; i <= parameters.Steps; i++)
                {
                    var t = i * parameters.Horizon / parameters.Steps;
                    var w = run.Brownian(j, i);
                    var expected = s0 * Math.Exp((mu - 0.5 * sigmaG * sigmaG) * t + sigmaG * w);

                    run.TryGbmPrice(j, i, out var price).ShouldBeTrue($"{parameters}, j = {j}, i = {i}");
                    Close(price, expected, what: $"{parameters}, j = {j}, i = {i}");
                }
            }
        }
    }

    [Fact]
    public void TryGbmPrice_AtStepZero_IsInitialPrice()
    {
        foreach (var initialPrice in new[] { 1e-150, 0.3, 20, 100, 200 })
        {
            var parameters = Small with { InitialPrice = initialPrice, Drift = -50, Paths = 5 };
            foreach (var run in new[] { new Lab08Run(parameters, Seed.Default), Lab08Run.Unfilled(parameters, Seed.Default) })
            {
                for (var j = 0; j < parameters.Paths; j++)
                {
                    run.TryGbmPrice(j, 0, out var price).ShouldBeTrue();
                    Bits(price).ShouldBe(Bits(initialPrice), $"s0 {initialPrice}");
                }
            }
        }
    }

    [Fact]
    public void TryGbmPrice_InitialPriceZero_IsFalse()
    {
        var parameters = Small with { InitialPrice = 0, Paths = 10 };
        var run = new Lab08Run(parameters, Seed.Default);

        run.Snapshot(0).Theory.GbmVolatility.Reason.ShouldBe(new NoGeometricVolatility());
        for (var j = 0; j < parameters.Paths; j++)
        {
            for (var i = 0; i <= parameters.Steps; i++)
            {
                run.TryGbmPrice(j, i, out var price).ShouldBeFalse($"j = {j}, i = {i}");
                price.ShouldBe(0);
            }
        }
    }

    [Theory]
    [InlineData(1e-310)]
    [InlineData(1e-200)]
    public void TryGbmPrice_SubnormalInitialPrice_IsFalseNotNaN(double initialPrice)
    {
        var parameters = Small with { InitialPrice = initialPrice, Paths = 10 };
        var run = new Lab08Run(parameters, Seed.Default);

        run.Snapshot(0).Theory.GbmVolatility.Reason.ShouldBe(new NoGeometricVolatility());
        for (var j = 0; j < parameters.Paths; j++)
        {
            for (var i = 0; i <= parameters.Steps; i++)
            {
                run.TryGbmPrice(j, i, out var price).ShouldBeFalse($"j = {j}, i = {i}");
                price.ShouldBe(0);
                double.IsFinite(run.Price(j, i)).ShouldBeTrue();
            }
        }
    }

    [Fact]
    public void TryGbmPrice_TinyInitialPrice_IsFiniteOrFalse()
    {
        // sigma_g^2 is finite at s0 1e-150, so the overlay is defined; a point is finite or false,
        // never NaN.
        foreach (var drift in new[] { -50.0, 0.0, 50.0 })
        {
            var parameters = Small with { InitialPrice = 1e-150, Volatility = 50, Drift = drift, Horizon = 5, Paths = 10 };
            var run = new Lab08Run(parameters, Seed.Default);
            run.Snapshot(0).Theory.GbmVolatility.IsDefined.ShouldBeTrue();

            for (var j = 0; j < parameters.Paths; j++)
            {
                for (var i = 0; i <= parameters.Steps; i++)
                {
                    if (run.TryGbmPrice(j, i, out var price))
                    {
                        double.IsFinite(price).ShouldBeTrue($"drift {drift}, j = {j}, i = {i}");
                    }
                    else
                    {
                        price.ShouldBe(0);
                    }
                }
            }
        }
    }

    // ---- Accessors ----

    [Fact]
    public void Accessors_OutOfRangeOrBeyondReady_Throw()
    {
        var run = Lab08Run.Unfilled(Small, Seed.Default);
        var paths = new Action<int>[]
        {
            j => run.Brownian(j, 0),
            j => run.Price(j, 0),
            j => run.TryGbmPrice(j, 0, out _),
        };
        var steps = new Action<int>[]
        {
            i => run.Brownian(0, i),
            i => run.Price(0, i),
            i => run.TryGbmPrice(0, i, out _),
            i => run.BrownianMeanAt(i),
            i => run.BrownianVarianceAt(i),
        };

        foreach (var access in paths)
        {
            Should.Throw<ArgumentOutOfRangeException>(() => access(-1)).ParamName.ShouldBe("path");
            Should.Throw<ArgumentOutOfRangeException>(() => access(Small.Paths)).ParamName.ShouldBe("path");
        }

        foreach (var access in steps)
        {
            Should.Throw<ArgumentOutOfRangeException>(() => access(-1)).ParamName.ShouldBe("step");
            Should.Throw<ArgumentOutOfRangeException>(() => access(Small.Steps + 1)).ParamName.ShouldBe("step");
            Should.Throw<InvalidOperationException>(() => access(1));
            Should.NotThrow(() => access(0));
        }

        run.Fill(10, int.MaxValue).ShouldBe(10);
        var complete = new Lab08Run(Small, Seed.Default);
        for (var j = 0; j < run.Paths; j++)
        {
            run.Brownian(j, 10).ShouldBe(complete.Brownian(j, 10));
            Should.Throw<InvalidOperationException>(() => run.Brownian(j, 11));
            Should.Throw<InvalidOperationException>(() => run.Price(j, 11));
            Should.Throw<InvalidOperationException>(() => run.TryGbmPrice(j, Small.Steps, out _));
        }

        Should.Throw<InvalidOperationException>(() => run.BrownianMeanAt(11));
        Should.Throw<InvalidOperationException>(() => run.BrownianVarianceAt(Small.Steps));

        // Beyond Steps stays ArgumentOutOfRangeException.
        Should.Throw<ArgumentOutOfRangeException>(() => complete.Price(0, Small.Steps + 1)).ParamName.ShouldBe("step");
        Should.Throw<ArgumentOutOfRangeException>(() => complete.BrownianMeanAt(Small.Steps + 1)).ParamName.ShouldBe("step");
    }

    [Fact]
    public void BrownianPriceAndTryGbmPrice_DoNotAllocate()
    {
        var run = new Lab08Run(Small with { Drift = 5 }, Seed.Default);

        var sum = 0.0;
        Allocations.Minimum(() => sum += Read(run)).ShouldBe(0L);
        double.IsFinite(sum).ShouldBeTrue();

        static double Read(Lab08Run run)
        {
            var total = 0.0;
            for (var j = 0; j < run.Paths; j++)
            {
                for (var i = 0; i <= run.Steps; i++)
                {
                    total += run.Brownian(j, i) + run.Price(j, i);
                    if (run.TryGbmPrice(j, i, out var price))
                    {
                        total += price;
                    }
                }
            }

            return total;
        }
    }

    [Fact]
    public void BrownianMeanAndVarianceAt_AreWelfordOverAllPathsScaled()
    {
        foreach (var parameters in new[] { Small, Small with { Horizon = 4.5, Steps = 37, Paths = 50 } })
        {
            var run = new Lab08Run(parameters, Seed.Default);
            var scale = Math.Sqrt(parameters.Horizon / parameters.Steps);
            var sums = Enumerable.Range(0, parameters.Paths)
                .Select(j => ReferenceSums(Seed.Default, j, parameters.Steps))
                .ToArray();

            for (var i = 1; i <= parameters.Steps; i++)
            {
                // RunningStatistics over B_i in path order (ENG-50), then scaled.
                var statistics = new RunningStatistics();
                foreach (var path in sums)
                {
                    statistics.Add(path[i]);
                }

                var mean = run.BrownianMeanAt(i);
                var variance = run.BrownianVarianceAt(i);
                Bits(mean.Value).ShouldBe(Bits(scale * statistics.Mean.Value), $"mean {i}");
                Bits(variance.Value).ShouldBe(Bits(scale * scale * statistics.Variance.Value), $"variance {i}");

                // And the two-pass moments of W over all paths, independently.
                var w = Enumerable.Range(0, parameters.Paths).Select(j => run.Brownian(j, i)).ToArray();
                var (twoPassMean, twoPassVariance) = TwoPass(w);
                Close(mean.Value, twoPassMean, what: $"two-pass mean {i}");
                Close(variance.Value, twoPassVariance, what: $"two-pass variance {i}");
            }
        }
    }

    [Fact]
    public void BrownianMeanAndVarianceAt_StepZeroOrOnePath_AreUndefined()
    {
        var run = new Lab08Run(Small, Seed.Default);
        run.BrownianMeanAt(0).Reason.ShouldBe(new NeedsAtLeastObservations(1));
        run.BrownianVarianceAt(0).Reason.ShouldBe(new NeedsAtLeastObservations(1));
        Lab08Run.Unfilled(Small, Seed.Default).BrownianMeanAt(0).Reason.ShouldBe(new NeedsAtLeastObservations(1));

        var one = new Lab08Run(Small with { Paths = 1 }, Seed.Default);
        one.BrownianMeanAt(0).Reason.ShouldBe(new NeedsAtLeastObservations(1));
        one.BrownianVarianceAt(0).Reason.ShouldBe(new NeedsAtLeastObservations(1));
        for (var i = 1; i <= one.Steps; i++)
        {
            Bits(one.BrownianMeanAt(i).Value).ShouldBe(Bits(one.Brownian(0, i)), $"mean {i}");
            one.BrownianVarianceAt(i).Reason.ShouldBe(new NeedsAtLeastObservations(2), $"variance {i}");
        }
    }

    // ---- Snapshot values ----

    [Fact]
    public void Snapshot_MomentsOfWAndS_FollowTheStatedFormulas()
    {
        var cases = new[]
        {
            Small,
            Small with { InitialPrice = 10, Volatility = 20, Drift = 5, Horizon = 1, Steps = 50, Paths = 20 },
            Small with { InitialPrice = 200, Volatility = 0.5, Drift = -50, Horizon = 5, Steps = 64 },
        };

        foreach (var parameters in cases)
        {
            var run = new Lab08Run(parameters, Seed.Default);
            var steps = parameters.Steps;
            foreach (var k in new[] { 1, 2, steps / 2, steps })
            {
                var snapshot = run.Snapshot(k);
                var t = k * parameters.Horizon / steps;
                var what = $"{parameters}, k {k}";

                Bits(snapshot.Time).ShouldBe(Bits(t), what);
                AssertEstimateEqual(run.BrownianMeanAt(k), snapshot.BrownianMean, what);
                AssertEstimateEqual(run.BrownianVarianceAt(k), snapshot.BrownianVariance, what);

                var brownianMean = snapshot.BrownianMean.Value;
                var brownianVariance = snapshot.BrownianVariance.Value;
                Bits(snapshot.PriceMean.Value).ShouldBe(
                    Bits(parameters.InitialPrice + parameters.Drift * t + parameters.Volatility * brownianMean), what);
                Bits(snapshot.PriceVariance.Value).ShouldBe(
                    Bits(parameters.Volatility * parameters.Volatility * brownianVariance), what);

                // The two-pass moments of S over all paths, independently.
                var prices = Enumerable.Range(0, parameters.Paths).Select(j => run.Price(j, k)).ToArray();
                var w = Enumerable.Range(0, parameters.Paths).Select(j => run.Brownian(j, k)).ToArray();
                Close(snapshot.PriceMean.Value, prices.Average(), what: what);
                Close(snapshot.PriceVariance.Value, parameters.Volatility * parameters.Volatility * TwoPass(w).Variance, what: what);
            }
        }
    }

    [Fact]
    public void Snapshot_StatisticsUseAllPaths_NotTheFirst200()
    {
        // 400 paths, above the 200 the page draws; s0 10 so that about a third end below zero.
        var parameters = Defaults with { InitialPrice = 10, Steps = 20, Paths = 400 };
        var run = new Lab08Run(parameters, Seed.Default);
        var snapshot = run.Snapshot(20);

        snapshot.Paths.ShouldBe(400);
        var w = Enumerable.Range(0, 400).Select(j => run.Brownian(j, 20)).ToArray();
        var prices = Enumerable.Range(0, 400).Select(j => run.Price(j, 20)).ToArray();
        var (mean, variance) = TwoPass(w);
        Close(snapshot.BrownianMean.Value, mean);
        Close(snapshot.BrownianVariance.Value, variance);
        snapshot.NegativeCount.ShouldBe(prices.Count(s => s < 0));
        snapshot.Prices.Total.ShouldBe(400);
        (snapshot.IncrementCounts.Sum() + snapshot.IncrementsBelow + snapshot.IncrementsAbove).ShouldBe(20L * 400);

        // The first 200 alone give other values.
        var (firstMean, firstVariance) = TwoPass(w[..200]);
        snapshot.BrownianMean.Value.ShouldNotBe(firstMean);
        snapshot.BrownianVariance.Value.ShouldNotBe(firstVariance);
        snapshot.NegativeCount.ShouldNotBe(prices[..200].Count(s => s < 0));
    }

    [Fact]
    public void Snapshot_NegativeShare_IsStrictlyBelowZeroOverAllPaths()
    {
        // S0 chosen so that one path ends exactly at zero: S0 + 0 t + sigma W = 0 in IEEE. It is
        // not negative.
        var probe = new Lab08Run(Small with { InitialPrice = 0 }, Seed.Default);
        var steps = Small.Steps;
        var path = Enumerable.Range(0, Small.Paths).First(j => probe.Brownian(j, steps) < 0);
        var initialPrice = -(Small.Volatility * probe.Brownian(path, steps));
        initialPrice.ShouldBeInRange(0, 200);

        var parameters = Small with { InitialPrice = initialPrice };
        var run = new Lab08Run(parameters, Seed.Default);
        run.Price(path, steps).ShouldBe(0);

        foreach (var k in new[] { 1, 2, 50, steps })
        {
            var snapshot = run.Snapshot(k);
            var negative = Enumerable.Range(0, Small.Paths).Count(j => run.Price(j, k) < 0);
            snapshot.NegativeCount.ShouldBe(negative, $"k {k}");
            Bits(snapshot.NegativeShare.Value).ShouldBe(Bits((double)negative / Small.Paths), $"k {k}");
        }

        var atEnd = run.Snapshot(steps);
        atEnd.NegativeCount.ShouldBe(Enumerable.Range(0, Small.Paths).Count(j => run.Price(j, steps) <= 0) - 1);
    }

    [Fact]
    public void Snapshot_AtZero_EveryEstimateNeedsOneStepAndPricesHoldS0()
    {
        foreach (var initialPrice in new[] { 0.0, 20, 100, 200 })
        {
            var parameters = Small with { InitialPrice = initialPrice, Drift = 50 };
            foreach (var run in new[] { new Lab08Run(parameters, Seed.Default), Lab08Run.Unfilled(parameters, Seed.Default) })
            {
                var snapshot = run.Snapshot(0);
                var needsOne = new NeedsAtLeastObservations(1);

                snapshot.Progress.ShouldBe(0);
                snapshot.Prefix.ShouldBe(0);
                snapshot.Time.ShouldBe(0);
                snapshot.BrownianMean.Reason.ShouldBe(needsOne);
                snapshot.BrownianVariance.Reason.ShouldBe(needsOne);
                snapshot.PriceMean.Reason.ShouldBe(needsOne);
                snapshot.PriceVariance.Reason.ShouldBe(needsOne);
                snapshot.NegativeShare.Reason.ShouldBe(needsOne);
                snapshot.NegativeCount.ShouldBe(0);

                // Every path at S0, in S0's bin of the run's range.
                var reference = new ContinuousHistogram(snapshot.Theory.PriceRange.Lower, snapshot.Theory.PriceRange.Upper, Lab08.PriceBinCount);
                reference.Add(initialPrice);
                var bin = reference.Counts.ToArray().ToList().IndexOf(1);
                bin.ShouldBeGreaterThanOrEqualTo(0);
                snapshot.Prices.Counts[bin].ShouldBe(Small.Paths);
                snapshot.Prices.Total.ShouldBe(Small.Paths);
                snapshot.Prices.Below.ShouldBe(0);
                snapshot.Prices.Above.ShouldBe(0);

                snapshot.IncrementCounts.Count.ShouldBe(Lab08.IncrementBinCount);
                snapshot.IncrementCounts.ShouldAllBe(c => c == 0);
                snapshot.IncrementsBelow.ShouldBe(0);
                snapshot.IncrementsAbove.ShouldBe(0);
            }
        }
    }

    [Fact]
    public void Snapshot_OnePath_VariancesNeedTwo()
    {
        var parameters = Small with { InitialPrice = 10, Paths = 1 };
        var run = new Lab08Run(parameters, Seed.Default);

        foreach (var k in new[] { 1, 2, 50, 100 })
        {
            var snapshot = run.Snapshot(k);
            snapshot.BrownianVariance.Reason.ShouldBe(new NeedsAtLeastObservations(2));
            snapshot.PriceVariance.Reason.ShouldBe(new NeedsAtLeastObservations(2));
            Bits(snapshot.BrownianMean.Value).ShouldBe(Bits(run.Brownian(0, k)));
            snapshot.PriceMean.IsDefined.ShouldBeTrue();
            snapshot.NegativeShare.Value.ShouldBe(run.Price(0, k) < 0 ? 1 : 0);
            snapshot.Prices.Total.ShouldBe(1);
        }
    }

    [Fact]
    public void Snapshot_Prices_UseTheHorizonRangeAtEveryStep()
    {
        var parameters = Small with { InitialPrice = 10, Drift = 5 };
        var run = new Lab08Run(parameters, Seed.Default);
        var range = Lab08Theory.For(parameters).PriceRange;

        foreach (var k in new[] { 0, 1, 2, 50, 100 })
        {
            var prices = run.Snapshot(k).Prices;
            prices.Counts.Length.ShouldBe(Lab08.PriceBinCount);
            Bits(prices.Edge(0)).ShouldBe(Bits(range.Lower), $"k {k}");
            Bits(prices.Edge(Lab08.PriceBinCount)).ShouldBe(Bits(range.Upper), $"k {k}");

            var reference = new ContinuousHistogram(range.Lower, range.Upper, Lab08.PriceBinCount);
            for (var j = 0; j < parameters.Paths; j++)
            {
                reference.Add(run.Price(j, k));
            }

            prices.Counts.ToArray().ShouldBe(reference.Counts.ToArray(), $"k {k}");
            prices.Below.ShouldBe(reference.Below, $"k {k}");
            prices.Above.ShouldBe(reference.Above, $"k {k}");
            prices.Total.ShouldBe(parameters.Paths);
        }

        // The range follows the model values only, never K or progress.
        var other = new Lab08Run(parameters with { Steps = 30, Paths = 5 }, OtherSeed).Snapshot(17).Prices;
        Bits(other.Edge(0)).ShouldBe(Bits(range.Lower));
        Bits(other.Edge(Lab08.PriceBinCount)).ShouldBe(Bits(range.Upper));
    }

    [Fact]
    public void Snapshot_IncrementCounts_AreEveryZUpToKOverAllPaths()
    {
        foreach (var seed in new[] { Seed.Default, OtherSeed })
        {
            var parameters = Small with { Steps = 80, Paths = 50 };
            var run = new Lab08Run(parameters, seed);
            var normals = Enumerable.Range(0, parameters.Paths)
                .Select(j => BaseNormals(seed, j, parameters.Steps))
                .ToArray();

            foreach (var k in new[] { 0, 1, 2, 40, 80 })
            {
                var reference = new ContinuousHistogram(-4, 4, 40);
                foreach (var z in normals)
                {
                    for (var i = 0; i < k; i++)
                    {
                        reference.Add(z[i]);
                    }
                }

                var snapshot = run.Snapshot(k);
                snapshot.IncrementCounts.ToArray().ShouldBe(reference.Counts.ToArray(), $"seed {seed}, k {k}");
                snapshot.IncrementsBelow.ShouldBe(reference.Below);
                snapshot.IncrementsAbove.ShouldBe(reference.Above);
                (snapshot.IncrementCounts.Sum() + snapshot.IncrementsBelow + snapshot.IncrementsAbove)
                    .ShouldBe((long)k * parameters.Paths);
            }
        }
    }

    [Fact]
    public void Snapshot_IncrementCounts_EdgeValueGoesToUpperBin()
    {
        // The run bins every Z through IndexOf on the fixed [-4, 4] histogram, so DEC-22's edge
        // rule holds by construction: an inner edge goes to the upper bin and 4 to the last.
        var bins = new ContinuousHistogram(-Lab08.IncrementRange, Lab08.IncrementRange, Lab08.IncrementBinCount);
        for (var i = 1; i < Lab08.IncrementBinCount; i++)
        {
            bins.IndexOf(bins.Edge(i)).ShouldBe(i, $"edge {i}");
            bins.IndexOf(Math.BitDecrement(bins.Edge(i))).ShouldBe(i - 1, $"below edge {i}");
        }

        bins.IndexOf(-4).ShouldBe(0);
        bins.IndexOf(4).ShouldBe(Lab08.IncrementBinCount - 1);
        bins.IndexOf(Math.BitDecrement(-4.0)).ShouldBe(-1);
        bins.IndexOf(Math.BitIncrement(4.0)).ShouldBe(Lab08.IncrementBinCount);

        // Each drawn Z counts in the largest bin whose lower edge is at or below it, read from the
        // edges directly rather than through IndexOf.
        var parameters = Small with { Steps = 10, Paths = 50 };
        var run = new Lab08Run(parameters, Seed.Default);
        var expected = new long[Lab08.IncrementBinCount];
        long below = 0;
        long above = 0;
        for (var j = 0; j < parameters.Paths; j++)
        {
            foreach (var z in BaseNormals(Seed.Default, j, parameters.Steps))
            {
                if (z < -4)
                {
                    below += 1;
                }
                else if (z > 4)
                {
                    above += 1;
                }
                else
                {
                    var bin = Lab08.IncrementBinCount - 1;
                    while (bin > 0 && z < bins.Edge(bin))
                    {
                        bin -= 1;
                    }

                    expected[bin] += 1;
                }
            }
        }

        var snapshot = run.Snapshot(parameters.Steps);
        snapshot.IncrementCounts.ToArray().ShouldBe(expected);
        snapshot.IncrementsBelow.ShouldBe(below);
        snapshot.IncrementsAbove.ShouldBe(above);
    }

    [Fact]
    public void Snapshot_ProgressOutOfRange_Throws()
    {
        var run = new Lab08Run(Small, Seed.Default);

        Should.Throw<ArgumentOutOfRangeException>(() => run.Snapshot(-1)).ParamName.ShouldBe("progress");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Snapshot(Small.Steps + 1)).ParamName.ShouldBe("progress");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Snapshot(int.MaxValue)).ParamName.ShouldBe("progress");
        Should.NotThrow(() => run.Snapshot(0));
        Should.NotThrow(() => run.Snapshot(Small.Steps));
    }

    [Fact]
    public void Snapshot_BeyondReady_Throws()
    {
        var run = Lab08Run.Unfilled(Small, Seed.Default);
        Should.Throw<InvalidOperationException>(() => run.Snapshot(1));
        Should.NotThrow(() => run.Snapshot(0));

        run.Fill(60, int.MaxValue);
        Should.NotThrow(() => run.Snapshot(60));
        Should.Throw<InvalidOperationException>(() => run.Snapshot(61));
        Should.Throw<InvalidOperationException>(() => run.Snapshot(Small.Steps));

        // Beyond Steps stays ArgumentOutOfRangeException.
        Should.Throw<ArgumentOutOfRangeException>(() => run.Snapshot(Small.Steps + 1)).ParamName.ShouldBe("progress");
    }

    [Fact]
    public void Snapshot_EachCall_ReturnsFreshObjects()
    {
        var run = new Lab08Run(Small, Seed.Default);

        var first = run.Snapshot(60);
        var second = run.Snapshot(60);

        first.ShouldNotBeSameAs(second);
        first.Prices.ShouldNotBeSameAs(second.Prices);
        first.IncrementCounts.ShouldNotBeSameAs(second.IncrementCounts);
        first.Theory.ShouldNotBeSameAs(second.Theory);
        first.BrownianMean.ShouldNotBeSameAs(second.BrownianMean);
        AssertSnapshotEqual(first, second);

        // The list is a read-only view: the caller cannot write into the run through it.
        ((ICollection<long>)first.IncrementCounts).IsReadOnly.ShouldBeTrue();

        // The histogram is the caller's: adding to it changes no later snapshot.
        first.Prices.Add(100);
        AssertSnapshotEqual(second, run.Snapshot(60));

        // A later change of the run leaves an earlier snapshot as it was.
        run.Update(Small with { InitialPrice = 3, Steps = 70, Paths = 2 }, OtherSeed);
        second.Paths.ShouldBe(Small.Paths);
        second.Prices.Total.ShouldBe(Small.Paths);
        AssertSnapshotEqual(new Lab08Run(Small, Seed.Default).Snapshot(60), second);
    }

    [Fact]
    public void Snapshot_ProgressVisitedInAnyOrder_EqualsDirectSnapshot()
    {
        foreach (var parameters in new[] { Small, Small with { InitialPrice = 10, Drift = 5, Steps = 50, Paths = 20 } })
        {
            var run = new Lab08Run(parameters, Seed.Default);

            foreach (var k in new[] { parameters.Steps, 10, 40, 0, parameters.Steps - 1, 1, 40, 31 })
            {
                AssertSnapshotEqual(new Lab08Run(parameters, Seed.Default).Snapshot(k), run.Snapshot(k));
                AssertSnapshotEqual(new Lab08Run(parameters, Seed.Default).Snapshot(k), run.Provisional(k));
            }
        }
    }

    // ---- Provisional ----

    [Fact]
    public void Provisional_AtOrBelowReady_EqualsSnapshot()
    {
        var run = Lab08Run.Unfilled(Small, Seed.Default);
        run.Fill(63, int.MaxValue);

        foreach (var k in new[] { 0, 1, 2, 40, 62, 63 })
        {
            var provisional = run.Provisional(k);
            AssertSnapshotEqual(run.Snapshot(k), provisional);
            provisional.IsProvisional.ShouldBeFalse();
        }
    }

    [Fact]
    public void Provisional_AboveReady_TakesValuesAtReady()
    {
        var run = Lab08Run.Unfilled(Small, Seed.Default);

        // Nothing ready: every provisional value is the one at 0.
        var none = run.Provisional(80);
        none.Progress.ShouldBe(80);
        none.Prefix.ShouldBe(0);
        none.IsProvisional.ShouldBeTrue();
        AssertValuesEqual(run.Snapshot(0), none);

        run.Fill(63, int.MaxValue);
        var atReady = run.Snapshot(63);
        foreach (var k in new[] { 64, 90, 100 })
        {
            var provisional = run.Provisional(k);
            provisional.Progress.ShouldBe(k);
            provisional.Prefix.ShouldBe(63);
            provisional.IsProvisional.ShouldBeTrue();
            Bits(provisional.Time).ShouldBe(Bits(63 * Small.Horizon / Small.Steps));
            AssertValuesEqual(atReady, provisional);
        }

        // Provisional writes nothing: the run still fills to the fresh run's values.
        run.Ready.ShouldBe(63);
        run.Fill(run.Max, int.MaxValue);
        AssertSnapshotEqual(new Lab08Run(Small, Seed.Default).Snapshot(100), run.Provisional(100));
    }

    [Fact]
    public void Provisional_OutsideZeroToMax_Throws()
    {
        var run = Lab08Run.Unfilled(Small, Seed.Default);
        run.Fill(50, int.MaxValue);

        Should.Throw<ArgumentOutOfRangeException>(() => run.Provisional(-1)).ParamName.ShouldBe("progress");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Provisional(Small.Steps + 1)).ParamName.ShouldBe("progress");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Provisional(int.MaxValue)).ParamName.ShouldBe("progress");
        Should.NotThrow(() => run.Provisional(0));
        Should.NotThrow(() => run.Provisional(Small.Steps));
    }

    // ---- Fill ----

    [Fact]
    public void Fill_StopsAtTargetAndMaxItems_ReturnsReady()
    {
        var parameters = Small with { Steps = 100, Paths = 5 };
        var run = Lab08Run.Unfilled(parameters, Seed.Default);
        run.Ready.ShouldBe(0);
        run.Max.ShouldBe(100);
        run.IsComplete.ShouldBeFalse();
        var items = run.ItemsComputed;

        run.Fill(40, int.MaxValue).ShouldBe(40);
        (run.ItemsComputed - items).ShouldBe(40 * 5);
        run.Fill(20, int.MaxValue).ShouldBe(40);
        run.Fill(100, 0).ShouldBe(40);

        // M = 5: a cap of 12 items completes two steps, and 4 completes none.
        items = run.ItemsComputed;
        run.Fill(100, 12).ShouldBe(42);
        (run.ItemsComputed - items).ShouldBe(10);
        run.Fill(100, 4).ShouldBe(42);
        run.Fill(77, int.MaxValue).ShouldBe(77);
        run.IsComplete.ShouldBeFalse();

        // The target is capped at Max, and maxItems near int.MaxValue does not overflow.
        run.Fill(int.MaxValue, int.MaxValue).ShouldBe(100);
        run.IsComplete.ShouldBeTrue();
        run.Fill(int.MaxValue, int.MaxValue).ShouldBe(100);

        // After growing M by one every step costs M again: the new path is drawn and the five
        // complete ones re-folded.
        run.Retarget(parameters with { Paths = 6 }, Seed.Default);
        run.Ready.ShouldBe(0);
        items = run.ItemsComputed;
        run.Fill(100, 13).ShouldBe(2);
        (run.ItemsComputed - items).ShouldBe(12);
        run.Fill(100, int.MaxValue).ShouldBe(100);
        (run.ItemsComputed - items).ShouldBe(100 * 6);
        AssertSameValues(new Lab08Run(parameters with { Paths = 6 }, Seed.Default), run);
    }

    [Fact]
    public void Fill_InChunksOfAnySize_EqualsUpdate()
    {
        var parameters = Small with { InitialPrice = 10, Drift = 5, Steps = 97, Paths = 7 };
        var updated = new Lab08Run(parameters, Seed.Default);

        foreach (var chunk in new[] { 1, 6, 7, 8, 333, 7_000, int.MaxValue })
        {
            var run = Lab08Run.Unfilled(parameters, Seed.Default);
            while (!run.IsComplete)
            {
                var before = run.Ready;
                var ready = run.Fill(run.Max, chunk);
                ready.ShouldBe(run.Ready);
                if (chunk < 7)
                {
                    ready.ShouldBe(before, $"chunk {chunk}");
                    break;
                }

                (ready - before).ShouldBe((int)Math.Min(chunk / 7, (long)run.Max - before), $"chunk {chunk}");
            }

            if (chunk < 7)
            {
                continue;
            }

            AssertSameValues(updated, run);
            run.ItemsComputed.ShouldBe(updated.ItemsComputed);
            foreach (var k in new[] { 0, 1, 50, 97 })
            {
                AssertSnapshotEqual(updated.Snapshot(k), run.Snapshot(k));
            }
        }

        // Chunks after a paths change, where some paths are drawn and all re-folded, give the
        // same values too.
        var grown = parameters with { Paths = 10 };
        foreach (var chunk in new[] { 10, 11, 29, 50 })
        {
            var run = Lab08Run.Unfilled(parameters, Seed.Default);
            run.Fill(60, int.MaxValue);
            run.Retarget(grown, Seed.Default);
            while (!run.IsComplete)
            {
                var before = run.Ready;
                run.Fill(run.Max, chunk).ShouldBeGreaterThan(before, $"chunk {chunk}");
            }

            AssertSameValues(new Lab08Run(grown, Seed.Default), run);
        }
    }

    [Fact]
    public void Fill_NegativeArguments_Throw()
    {
        var run = Lab08Run.Unfilled(Small, Seed.Default);
        Should.Throw<ArgumentOutOfRangeException>(() => run.Fill(-1, 10)).ParamName.ShouldBe("target");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Fill(10, -1)).ParamName.ShouldBe("maxItems");
        run.Ready.ShouldBe(0);
        run.ItemsComputed.ShouldBe(0);
    }

    [Fact]
    public void Fill_MaxItemsBelowOneStepCost_ComputesNothing()
    {
        var parameters = Small with { Paths = 7 };
        var run = Lab08Run.Unfilled(parameters, Seed.Default);

        foreach (var maxItems in new[] { 0, 1, 6 })
        {
            run.Fill(run.Max, maxItems).ShouldBe(0);
            run.ItemsComputed.ShouldBe(0);
            Should.Throw<InvalidOperationException>(() => run.Brownian(0, 1));
        }

        // With two new paths behind seven complete ones a step costs 9: a cap of 8 computes nothing.
        run.Fill(run.Max, int.MaxValue);
        run.Retarget(parameters with { Paths = 9 }, Seed.Default);
        var items = run.ItemsComputed;
        run.Fill(run.Max, 8).ShouldBe(0);
        run.ItemsComputed.ShouldBe(items);
        run.Fill(run.Max, 26).ShouldBe(2);
        (run.ItemsComputed - items).ShouldBe(18);
    }

    // ---- Construction ----

    [Fact]
    public void Constructor_LeavesRunComplete()
    {
        var run = new Lab08Run(Small, Seed.Default);
        run.Max.ShouldBe(Small.Steps);
        run.Steps.ShouldBe(Small.Steps);
        run.Paths.ShouldBe(Small.Paths);
        run.Ready.ShouldBe(run.Max);
        run.IsComplete.ShouldBeTrue();
        run.ItemsComputed.ShouldBe((long)Small.Steps * Small.Paths);
        run.Parameters.ShouldBe(Small);
        run.Seed.ShouldBe(Seed.Default);
        run.Snapshot(run.Max).Prefix.ShouldBe(Small.Steps);
    }

    [Fact]
    public void Unfilled_ReadyIsZeroAndComputesNothing()
    {
        // The ceiling itself: an unfilled run holds no path buffer, so it is cheap.
        foreach (var parameters in new[] { Small, Defaults, Defaults with { Steps = 1_000, Paths = 5_000 } })
        {
            var run = Lab08Run.Unfilled(parameters, Seed.Default);

            run.Parameters.ShouldBe(parameters);
            run.Seed.ShouldBe(Seed.Default);
            run.Steps.ShouldBe(parameters.Steps);
            run.Paths.ShouldBe(parameters.Paths);
            run.Max.ShouldBe(parameters.Steps);
            run.Ready.ShouldBe(0);
            run.IsComplete.ShouldBeFalse();
            run.ItemsComputed.ShouldBe(0);
            Should.Throw<InvalidOperationException>(() => run.Brownian(0, 1));
            run.Snapshot(0).Paths.ShouldBe(parameters.Paths);
        }

        Should.Throw<ArgumentNullException>(() => Lab08Run.Unfilled(null!, Seed.Default));
        Should.Throw<ArgumentException>(() => Lab08Run.Unfilled(Small with { Steps = 9 }, Seed.Default));
        Should.Throw<ArgumentException>(() => Lab08Run.Unfilled(Small with { Paths = 5_001 }, Seed.Default));
    }

    [Fact]
    public void Unfilled_ThenFill_EqualsUpdate()
    {
        var parameters = Small with { InitialPrice = 10, Drift = 5, Steps = 97, Paths = 7 };
        var updated = new Lab08Run(parameters, Seed.Default);

        var run = Lab08Run.Unfilled(parameters, Seed.Default);
        run.Fill(40, int.MaxValue).ShouldBe(40);
        run.Fill(run.Max, int.MaxValue).ShouldBe(run.Max);

        AssertSameValues(updated, run);
        run.ItemsComputed.ShouldBe(updated.ItemsComputed);
        foreach (var k in new[] { 0, 1, 2, 40, 80, 97 })
        {
            AssertSnapshotEqual(updated.Snapshot(k), run.Snapshot(k));
        }
    }

    // ---- Retarget ----

    [Fact]
    public void Retarget_InvalidParameters_ThrowsAndLeavesRunUnchanged()
    {
        var run = Lab08Run.Unfilled(Small, Seed.Default);
        run.Fill(70, int.MaxValue);
        var items = run.ItemsComputed;
        var expected = run.Snapshot(70);

        Should.Throw<ArgumentNullException>(() => run.Retarget(null!, OtherSeed));
        Should.Throw<ArgumentNullException>(() => run.Update(null!, OtherSeed));
        var invalid = new[]
        {
            Small with { InitialPrice = -1 },
            Small with { InitialPrice = 201 },
            Small with { InitialPrice = double.NaN },
            Small with { Volatility = 0.4 },
            Small with { Volatility = double.PositiveInfinity },
            Small with { Drift = -51 },
            Small with { Horizon = 0.05 },
            Small with { Horizon = 5.5 },
            Small with { Steps = 9 },
            Small with { Steps = 1_001 },
            Small with { Paths = 0 },
            Small with { Paths = 5_001 },
        };

        foreach (var parameters in invalid)
        {
            Should.Throw<ArgumentException>(() => run.Retarget(parameters, OtherSeed));
            Should.Throw<ArgumentException>(() => run.Update(parameters, OtherSeed));
            AssertUnchanged(run, expected, items);
        }

        run.Fill(run.Max, int.MaxValue);
        AssertSameValues(new Lab08Run(Small, Seed.Default), run);
    }

    [Fact]
    public void Retarget_ModelOrViewChange_ComputesNothingAndKeepsReady()
    {
        var changes = new[]
        {
            Small with { InitialPrice = 0 },
            Small with { Volatility = 50 },
            Small with { Drift = -20 },
            Small with { Horizon = 4 },
            Small with { ShowGbm = true },
            Small with { ShowIncrements = true },
            Small with { InitialPrice = 1e-310, Volatility = 0.5, Drift = 50, Horizon = 0.1, ShowGbm = true, ShowIncrements = true },
        };

        foreach (var changed in changes)
        {
            var run = Lab08Run.Unfilled(Small, Seed.Default);
            run.Fill(60, int.MaxValue);
            var items = run.ItemsComputed;

            run.Retarget(changed, Seed.Default);
            run.Ready.ShouldBe(60);
            run.ItemsComputed.ShouldBe(items);
            run.Parameters.ShouldBe(changed);

            // LAB08-4: a T change rescales the same B; every value is the new run's at once.
            var scale = Math.Sqrt(changed.Horizon / changed.Steps);
            for (var j = 0; j < changed.Paths; j++)
            {
                var sums = ReferenceSums(Seed.Default, j, 60);
                for (var i = 0; i <= 60; i++)
                {
                    Bits(run.Brownian(j, i)).ShouldBe(Bits(scale * sums[i]), $"{changed}, j = {j}, i = {i}");
                }
            }

            var fresh = new Lab08Run(changed, Seed.Default);
            foreach (var k in new[] { 0, 1, 30, 60 })
            {
                AssertSnapshotEqual(fresh.Snapshot(k), run.Snapshot(k));
            }

            run.Fill(run.Max, int.MaxValue);
            (run.ItemsComputed - items).ShouldBe(40L * Small.Paths);
            AssertSameValues(fresh, run);
        }
    }

    [Fact]
    public void Retarget_SeedChange_ResetsReadyToZero()
    {
        var run = new Lab08Run(Small, Seed.Default);
        run.Retarget(Small, OtherSeed);
        run.Ready.ShouldBe(0);
        run.Seed.ShouldBe(OtherSeed);
        run.Fill(run.Max, int.MaxValue);
        AssertSameValues(new Lab08Run(Small, OtherSeed), run);

        // With the size changing at the same time, the seed still wins.
        var shrunk = new Lab08Run(Small, Seed.Default);
        shrunk.Update(Small with { Steps = 50, Paths = 3 }, Seed.Default);
        shrunk.Retarget(Small, OtherSeed);
        shrunk.Ready.ShouldBe(0);
        shrunk.Fill(shrunk.Max, int.MaxValue);
        AssertSameValues(new Lab08Run(Small, OtherSeed), shrunk);

        // And with only K changing, so that the aggregates are not dropped by an M change.
        var steps = new Lab08Run(Small, Seed.Default);
        steps.Retarget(Small with { Steps = 60 }, OtherSeed);
        steps.Ready.ShouldBe(0);
        steps.Fill(steps.Max, int.MaxValue);
        AssertSameValues(new Lab08Run(Small with { Steps = 60 }, OtherSeed), steps);
    }

    [Fact]
    public void Retarget_StepsGrown_KeepsReadyAndAggregates()
    {
        var shorter = Small with { Steps = 60 };
        var complete = new Lab08Run(shorter, Seed.Default);
        var items = complete.ItemsComputed;
        complete.Retarget(Small, Seed.Default);
        complete.Ready.ShouldBe(60);
        complete.IsComplete.ShouldBeFalse();
        complete.ItemsComputed.ShouldBe(items);

        // The kept aggregates, under the new scale, are the new run's.
        var fresh = new Lab08Run(Small, Seed.Default);
        for (var i = 0; i <= 60; i++)
        {
            AssertEstimateEqual(fresh.BrownianMeanAt(i), complete.BrownianMeanAt(i), $"mean {i}");
            AssertEstimateEqual(fresh.BrownianVarianceAt(i), complete.BrownianVarianceAt(i), $"variance {i}");
        }

        foreach (var k in new[] { 0, 1, 60 })
        {
            AssertSnapshotEqual(fresh.Snapshot(k), complete.Snapshot(k));
        }

        var partial = Lab08Run.Unfilled(shorter, Seed.Default);
        partial.Fill(35, int.MaxValue);
        partial.Retarget(Small, Seed.Default);
        partial.Ready.ShouldBe(35);
        partial.Fill(partial.Max, int.MaxValue);
        AssertSameValues(fresh, partial);
    }

    [Fact]
    public void Retarget_StepsShrunk_ReadyIsMinOfReadyAndK()
    {
        var run = Lab08Run.Unfilled(Small, Seed.Default);
        run.Fill(60, int.MaxValue);

        run.Retarget(Small with { Steps = 80 }, Seed.Default);
        run.Ready.ShouldBe(60);
        run.Retarget(Small with { Steps = 40 }, Seed.Default);
        run.Ready.ShouldBe(40);
        run.IsComplete.ShouldBeTrue();
        AssertSameValues(new Lab08Run(Small with { Steps = 40 }, Seed.Default), run);

        // The steps kept beyond K count again on a regrow: Ready rises back to them.
        run.Retarget(Small, Seed.Default);
        run.Ready.ShouldBe(60);

        var complete = new Lab08Run(Small, Seed.Default);
        complete.Retarget(Small with { Steps = 70 }, Seed.Default);
        complete.Ready.ShouldBe(70);
        complete.IsComplete.ShouldBeTrue();
    }

    [Fact]
    public void Retarget_PathsGrownOrShrunk_ResetsAggregatesAndRefoldEqualsNewRun()
    {
        var run = new Lab08Run(Small, Seed.Default);

        foreach (var paths in new[] { 40, 20, 30, 50, 1, 30 })
        {
            var changed = Small with { Paths = paths };
            var items = run.ItemsComputed;

            run.Retarget(changed, Seed.Default);
            run.Ready.ShouldBe(0, $"M {paths}");
            run.ItemsComputed.ShouldBe(items);

            // Every step is drawn or re-folded for every current path: M items each.
            run.Fill(run.Max, int.MaxValue);
            (run.ItemsComputed - items).ShouldBe((long)Small.Steps * paths, $"M {paths}");
            AssertSameValues(new Lab08Run(changed, Seed.Default), run);
        }
    }

    [Fact]
    public void Retarget_DuringPartialFill_SupersedesOldInputs()
    {
        var final = Small with { InitialPrice = 10, Drift = 5, Steps = 90, Paths = 12 };
        var fresh = new Lab08Run(final, Seed.Default);

        var starts = new (Lab08Parameters Parameters, Seed Seed)[]
        {
            (final, OtherSeed),
            (final with { InitialPrice = 100, Horizon = 3 }, Seed.Default),
            (final with { Steps = 30 }, Seed.Default),
            (final with { Steps = 100 }, Seed.Default),
            (final with { Paths = 4 }, Seed.Default),
            (final with { Paths = 30 }, Seed.Default),
        };

        foreach (var (parameters, seed) in starts)
        {
            var run = Lab08Run.Unfilled(parameters, seed);
            run.Fill(run.Max, run.Paths * 20 + 1);
            run.Ready.ShouldBe(Math.Min(20, run.Max));

            run.Retarget(final, Seed.Default);
            run.Fill(run.Max, 101);
            run.Update(final, Seed.Default);
            AssertSameValues(fresh, run);
        }
    }

    // ---- Update ----

    [Fact]
    public void Update_StepsGrown_KeepsStoredSumsAndDrawsOnlyNewSteps()
    {
        var shorter = Small with { Steps = 60 };
        var run = new Lab08Run(shorter, Seed.Default);
        var items = run.ItemsComputed;

        run.Update(Small, Seed.Default);
        (run.ItemsComputed - items).ShouldBe(40L * Small.Paths);

        // Every value equals a new run at the new K (ENG-15): the same sums, rescaled.
        var scale = Math.Sqrt(Small.Horizon / Small.Steps);
        for (var j = 0; j < Small.Paths; j++)
        {
            var sums = ReferenceSums(Seed.Default, j, Small.Steps);
            for (var i = 0; i <= Small.Steps; i++)
            {
                Bits(run.Brownian(j, i)).ShouldBe(Bits(scale * sums[i]), $"j = {j}, i = {i}");
            }
        }

        AssertSameValues(new Lab08Run(Small, Seed.Default), run);
        var fresh = new Lab08Run(Small, Seed.Default);
        foreach (var k in new[] { 0, 1, 60, 61, 100 })
        {
            AssertSnapshotEqual(fresh.Snapshot(k), run.Snapshot(k));
        }
    }

    [Fact]
    public void Update_StepsShrunkThenGrown_DrawsOnlyNewSteps()
    {
        var run = new Lab08Run(Small with { Steps = 60 }, Seed.Default);
        var items = run.ItemsComputed;

        run.Update(Small with { Steps = 30 }, Seed.Default);
        run.ItemsComputed.ShouldBe(items);
        run.Update(Small with { Steps = 60 }, Seed.Default);
        run.ItemsComputed.ShouldBe(items);
        run.Update(Small, Seed.Default);
        (run.ItemsComputed - items).ShouldBe(40L * Small.Paths);

        AssertSameValues(new Lab08Run(Small, Seed.Default), run);
    }

    [Fact]
    public void Update_PathsGrownThenShrunk_RestoresIdenticalSnapshots()
    {
        var original = new Lab08Run(Small, Seed.Default);
        var run = new Lab08Run(Small, Seed.Default);

        run.Update(Small with { Paths = 50 }, Seed.Default);
        for (var j = 0; j < Small.Paths; j++)
        {
            Bits(run.Brownian(j, Small.Steps)).ShouldBe(Bits(original.Brownian(j, Small.Steps)));
        }

        run.Update(Small, Seed.Default);
        run.Update(Small with { Paths = 3 }, Seed.Default);
        run.Update(Small with { Paths = 50 }, Seed.Default);
        run.Update(Small, Seed.Default);

        AssertSameValues(original, run);
        foreach (var k in new[] { 0, 1, 2, 50, 100 })
        {
            AssertSnapshotEqual(original.Snapshot(k), run.Snapshot(k));
        }
    }

    [Fact]
    public void Update_AnySequenceOfChanges_EqualsNewRunWithFinalInputs()
    {
        var changes = new (Func<Lab08Parameters, Lab08Parameters> Change, Seed Seed)[]
        {
            (p => p with { InitialPrice = 10, Drift = 5 }, Seed.Default),
            (p => p with { Steps = 90 }, Seed.Default),
            (p => p with { Paths = 47 }, new Seed(7)),
            (p => p with { Horizon = 3, Steps = 40 }, new Seed(7)),
            (p => p with { Steps = 10, Paths = 2 }, new Seed(7)),
            (p => p with { Volatility = 50, Paths = 50 }, new Seed(7)),
            (p => p with { Steps = 80, ShowGbm = true }, Seed.Default),
            (p => p with { InitialPrice = 0, Steps = 10, Paths = 1 }, new Seed(0xdeadbeef)),
            (p => p with { InitialPrice = 100, Steps = 71, Paths = 13 }, new Seed(0xdeadbeef)),
            (p => p with { Paths = 40, Steps = 99 }, new Seed(0xdeadbeef)),
            (p => p with { Drift = -50, ShowIncrements = true }, new Seed(1)),
            (p => p, Seed.Default),
        };

        var run = new Lab08Run(Small, Seed.Default);
        foreach (var (change, seed) in changes)
        {
            var parameters = change(run.Parameters);
            run.Update(parameters, seed);

            var fresh = new Lab08Run(parameters, seed);
            AssertSameValues(fresh, run);
            foreach (var k in new[] { 0, 1, parameters.Steps / 2, parameters.Steps })
            {
                AssertSnapshotEqual(fresh.Snapshot(k), run.Snapshot(k));
            }
        }
    }

    [Fact]
    public void Update_ParameterRangeCorners_DoNotThrowAndValuesAreFiniteOrUndefined()
    {
        var corners = (
            from s0 in new[] { 0.0, 200 }
            from sigma in new[] { 0.5, 50 }
            from nu in new[] { -50.0, 50 }
            from horizon in new[] { 0.1, 5 }
            select (s0, sigma, nu, horizon)).Append((1e-310, 20, 0, 1)).ToArray();
        corners.Length.ShouldBe(17);

        foreach (var (steps, paths) in new[] { (10, 1), (1_000, 1), (10, 5_000), (1_000, 50) })
        {
            var run = Lab08Run.Unfilled(Defaults with { Steps = steps, Paths = paths }, Seed.Default);
            foreach (var (s0, sigma, nu, horizon) in corners)
            {
                var parameters = Defaults with
                {
                    InitialPrice = s0, Volatility = sigma, Drift = nu, Horizon = horizon, Steps = steps, Paths = paths,
                };
                var what = $"({steps}, {paths}, s0 {s0}, sigma {sigma}, nu {nu}, T {horizon})";
                Should.NotThrow(() => run.Update(parameters, Seed.Default));
                run.IsComplete.ShouldBeTrue();

                foreach (var k in new[] { 0, 1, steps / 2, steps })
                {
                    var snapshot = run.Snapshot(k);
                    double.IsFinite(snapshot.Time).ShouldBeTrue(what);
                    AssertFiniteOrUndefined(snapshot.BrownianMean, $"{what} k {k} W mean");
                    AssertFiniteOrUndefined(snapshot.BrownianVariance, $"{what} k {k} W variance");
                    AssertFiniteOrUndefined(snapshot.PriceMean, $"{what} k {k} S mean");
                    AssertFiniteOrUndefined(snapshot.PriceVariance, $"{what} k {k} S variance");
                    AssertFiniteOrUndefined(snapshot.NegativeShare, $"{what} k {k} share");
                    AssertFiniteOrUndefined(run.BrownianMeanAt(k), $"{what} k {k} mean at");
                    AssertFiniteOrUndefined(run.BrownianVarianceAt(k), $"{what} k {k} variance at");
                    snapshot.Prices.Total.ShouldBe(paths);
                    (snapshot.IncrementCounts.Sum() + snapshot.IncrementsBelow + snapshot.IncrementsAbove)
                        .ShouldBe((long)k * paths);

                    foreach (var j in new[] { 0, paths - 1 })
                    {
                        double.IsFinite(run.Brownian(j, k)).ShouldBeTrue(what);
                        double.IsFinite(run.Price(j, k)).ShouldBeTrue(what);
                        if (run.TryGbmPrice(j, k, out var gbm))
                        {
                            double.IsFinite(gbm).ShouldBeTrue(what);
                        }
                        else
                        {
                            gbm.ShouldBe(0);
                        }
                    }

                    var theory = snapshot.Theory;
                    double.IsFinite(theory.PriceMeanAt(k)).ShouldBeTrue(what);
                    double.IsFinite(theory.PriceVarianceAt(k)).ShouldBeTrue(what);
                    double.IsFinite(theory.BandHalfWidthAt(k)).ShouldBeTrue(what);
                    double.IsFinite(theory.NegativeShareAt(k)).ShouldBeTrue(what);
                    AssertFiniteOrUndefined(theory.GbmVolatility, $"{what} gbm volatility");
                    AssertFiniteOrUndefined(theory.GbmDrift, $"{what} gbm drift");
                }
            }
        }
    }

    // ---- Pinned v1 values ----

    // Engine v1, seed 3f9a01c2, generated once by this implementation and pinned (spec Q-028).
    // Doubles are compared at relative 1e-12 (W at absolute 1e-11 where |W| < 1: a sum of up to
    // 1 000 normals), counts exactly after a golden-margin assert: no Z within 1e-9 relative of an
    // increment edge, no S_k within 1e-9 of a price edge or of 0. GBM values are at s0 100.
    [Fact]
    public void Snapshot_Defaults_MatchesPinnedV1GoldenValues()
    {
        AssertMatchesGolden(
            PinnedDefaults,
            [
                new GoldenPath(0,
                    [-0.00370602820199372, 0.03227555634029546, -0.2961630785598213, -0.23072786444783647],
                    [99.92587943596013, 100.64551112680591, 94.07673842880358, 95.38544271104327],
                    [99.91791314566714, 100.63149671240723, 93.31095988772482, 93.59945989352023]),
                new GoldenPath(1,
                    [-0.04047066463847367, 0.06739226934244319, 1.5276221129811127, 1.4880427524611661],
                    [99.19058670723052, 101.34784538684886, 130.55244225962224, 129.76085504922332],
                    [99.18591844548234, 101.34075395303009, 134.38309092233177, 131.99693946948292]),
                new GoldenPath(999,
                    [0.008317842378938525, 0.1518903996124768, -0.6401147194027402, -0.8606690680683476],
                    [100.16635684757877, 103.03780799224954, 87.1977056119452, 82.78661863863304],
                    [100.15848229824581, 103.06792799038153, 87.10787055907502, 82.51964385859004]),
            ],
            [
                new GoldenAt(1,
                    4.540575719199212E-07, 0.003899684263850689, 100.00000908115143, 1.5598737055402756,
                    0, 0, 38.195353876643736, 161.80464612335626,
                    [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 9, 474, 511, 6, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0], 0, 0,
                    [0, 0, 1, 0, 2, 0, 2, 4, 1, 13, 11, 22, 22, 35, 55, 45, 56, 79, 64, 71, 92, 85, 74, 59, 49, 44, 32, 29, 25, 11, 8, 2, 2, 4, 0, 0, 1, 0, 0, 0], 0, 0),
                new GoldenAt(2,
                    0.00029318233159228516, 0.007952314832586627, 100.00586364663185, 3.1809259330346507,
                    0, 0, 38.195353876643736, 161.80464612335626,
                    [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 42, 464, 457, 37, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0], 0, 0,
                    [0, 0, 1, 0, 3, 2, 4, 6, 4, 23, 22, 50, 37, 78, 96, 107, 114, 145, 137, 160, 172, 155, 150, 115, 97, 77, 66, 65, 46, 25, 19, 7, 9, 5, 0, 0, 2, 1, 0, 0], 0, 0),
                new GoldenAt(125,
                    -0.02820974105373878, 0.49183946908163634, 99.43580517892522, 196.73578763265454,
                    0, 0, 38.195353876643736, 161.80464612335626,
                    [0, 0, 0, 0, 1, 2, 1, 1, 6, 5, 6, 24, 22, 30, 44, 62, 64, 75, 84, 94, 79, 81, 75, 56, 55, 42, 36, 24, 13, 6, 7, 0, 4, 1, 0, 0, 0, 0, 0, 0], 0, 0,
                    [6, 12, 14, 46, 84, 144, 247, 451, 703, 1125, 1658, 2388, 3222, 4274, 5505, 6714, 7781, 8797, 9561, 9910, 9880, 9639, 8910, 7684, 6660, 5414, 4201, 3182, 2344, 1604, 1091, 720, 452, 287, 129, 83, 35, 24, 11, 3], 0, 5),
                new GoldenAt(250,
                    -0.03243889582412623, 0.9429158835415358, 99.35122208351747, 377.1663534166143,
                    0, 0, 38.195353876643736, 161.80464612335626,
                    [1, 0, 0, 3, 2, 1, 5, 10, 16, 19, 35, 30, 32, 30, 38, 46, 56, 60, 64, 63, 54, 71, 58, 60, 43, 34, 34, 38, 22, 22, 13, 12, 9, 4, 7, 3, 3, 0, 0, 1], 1, 0,
                    [10, 19, 33, 93, 157, 292, 467, 887, 1399, 2282, 3235, 4770, 6531, 8617, 10894, 13362, 15672, 17584, 19101, 19698, 19736, 19286, 17786, 15447, 13315, 10785, 8437, 6519, 4682, 3271, 2219, 1390, 879, 542, 265, 167, 77, 51, 26, 6], 4, 7),
            ]);
    }

    // s0 10, sigma 20, nu 5, horizon 1, K 50, M 20.
    [Fact]
    public void Snapshot_SmallDriftRun_MatchesPinnedV1GoldenValues()
    {
        AssertMatchesGolden(
            Defaults with { InitialPrice = 10, Volatility = 20, Drift = 5, Horizon = 1, Steps = 50, Paths = 20 },
            [
                new GoldenPath(0,
                    [-0.008286930986189281, 0.07217033798852499, -0.5945212939906328, -0.29402159554875845],
                    [9.934261380276213, 11.6434067597705, 0.609574120187343, 9.119568089024831],
                    [99.89431726385615, 101.57569190200351, 90.13115859449562, 97.16065707046458]),
                new GoldenPath(1,
                    [-0.09049515722622409, 0.15069369540767805, 0.15034856553637263, 0.5777671969149459],
                    [8.290096855475518, 13.21387390815356, 15.506971310727453, 26.55534393829892],
                    [98.26531874180297, 103.18349675238807, 104.61007843029904, 115.66795451718248]),
                new GoldenPath(19,
                    [-0.2410895548573169, -0.28606788681004397, 0.08564364366684427, 0.35499953530511713],
                    [5.278208902853661, 4.47864226379912, 14.212872873336885, 22.099990706102343],
                    [95.34980386241028, 94.5526298050407, 103.2650428531093, 110.62765389472094]),
            ],
            [
                new GoldenAt(1,
                    0.004461345355871225, 0.02296682570332398, 10.189226907117424, 9.186730281329591,
                    0, 0, -46.804646123356264, 76.80464612335626,
                    [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 2, 4, 9, 4, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0], 0, 0,
                    [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 0, 1, 1, 2, 1, 2, 2, 2, 2, 0, 0, 1, 1, 0, 1, 1, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0], 0, 0),
                new GoldenAt(2,
                    0.001861032970815291, 0.04176382830677011, 10.237220659416305, 16.705531322708044,
                    0, 0, -46.804646123356264, 76.80464612335626,
                    [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 3, 4, 6, 4, 3, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0], 0, 0,
                    [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 3, 1, 1, 1, 2, 3, 3, 5, 5, 3, 2, 1, 0, 2, 2, 0, 1, 3, 0, 0, 0, 1, 1, 0, 0, 0, 0, 0, 0], 0, 0),
                new GoldenAt(25,
                    0.14700605995138394, 0.4600848052166394, 15.44012119902768, 184.03392208665576,
                    2, 0.1, -46.804646123356264, 76.80464612335626,
                    [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 0, 2, 2, 0, 0, 2, 5, 2, 2, 0, 0, 0, 1, 1, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0], 0, 0,
                    [0, 1, 0, 0, 0, 0, 0, 2, 1, 2, 10, 12, 14, 16, 23, 26, 31, 34, 37, 35, 37, 40, 29, 21, 43, 25, 18, 8, 9, 9, 5, 5, 3, 3, 0, 1, 0, 0, 0, 0], 0, 0),
                new GoldenAt(50,
                    0.028644635605325073, 0.5756774953489692, 15.572892712106501, 230.27099813958768,
                    4, 0.2, -46.804646123356264, 76.80464612335626,
                    [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 2, 2, 0, 0, 4, 2, 0, 2, 2, 2, 0, 1, 0, 1, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0], 0, 0,
                    [0, 1, 1, 1, 0, 1, 0, 2, 9, 3, 17, 25, 25, 30, 42, 48, 65, 67, 84, 78, 83, 74, 65, 50, 67, 52, 32, 19, 19, 16, 11, 5, 4, 3, 0, 1, 0, 0, 0, 0], 0, 0),
            ]);
    }

    // ---- Statistics ----

    // LAB08-2 at the defaults, seeds 0..3 (4 000 paths, 1 M draws): the mean of S_K within 4 SE
    // of 100 (SE = sigma sqrt(T / N)) and the sample variance within 4 SE of 400 (Var(s^2) =
    // 2 (sigma^2 T)^2 / (N - 1), exact for normal S_K).
    [Fact]
    public void Snapshot_DefaultsPooledMeanAndVarianceWithinFourStandardErrors()
    {
        var pooled = DefaultsPool.Value;
        var expectedVariance = 20.0 * 20.0 * 1.0;
        Math.Abs(pooled.Mean - 100).ShouldBeLessThanOrEqualTo(
            4 * Math.Sqrt(expectedVariance / pooled.Count), $"mean {pooled.Mean:R}");
        Math.Abs(pooled.Variance - expectedVariance).ShouldBeLessThanOrEqualTo(
            4 * Math.Sqrt(2 * expectedVariance * expectedVariance / (pooled.Count - 1)), $"variance {pooled.Variance:R}");
    }

    // S_100 over s0 10, sigma 20, nu 5, K 100, M 500 and seeds 0..9 (5 000 paths): mean 15.
    [Fact]
    public void Snapshot_PooledMeanOver10SeedsWithinFourStandardErrors()
    {
        var pooled = DriftPool.Value;
        Math.Abs(pooled.Mean - 15).ShouldBeLessThanOrEqualTo(
            4 * Math.Sqrt(400.0 / pooled.Count), $"mean {pooled.Mean:R}");
    }

    // The pooled variance of S_100 within 4 SE of 400.
    [Fact]
    public void Snapshot_PooledVarianceOver10SeedsWithinFourStandardErrors()
    {
        var pooled = DriftPool.Value;
        Math.Abs(pooled.Variance - 400).ShouldBeLessThanOrEqualTo(
            4 * Math.Sqrt(2 * 400.0 * 400.0 / (pooled.Count - 1)), $"variance {pooled.Variance:R}");
    }

    // The pooled share of paths with S_100 < 0 within 4 binomial SE of Phi(-0.75).
    [Fact]
    public void Snapshot_PooledNegativeShareWithinFourBinomialStandardErrors()
    {
        var pooled = DriftPool.Value;
        var expected = Normal.Cdf(-0.75);
        Lab08Theory.For(DriftPoolParameters).NegativeShareAt(PooledSteps).ShouldBe(expected, 1e-12);
        var share = (double)pooled.Negative / pooled.Count;
        Math.Abs(share - expected).ShouldBeLessThanOrEqualTo(
            4 * Math.Sqrt(expected * (1 - expected) / pooled.Count), $"share {share:R} against {expected:R}");
    }

    // Each of the 42 increment cells of Z_1..Z_100 over every path and seed (500 000 draws)
    // within 4 binomial SE of its Normal.Cdf difference.
    [Fact]
    public void Snapshot_PooledIncrementBinsWithinFourBinomialStandardErrors()
    {
        var pooled = DriftPool.Value;
        var draws = (double)pooled.Count * PooledSteps;
        pooled.Increments.Length.ShouldBe(Lab08.IncrementBinCount + 2);
        pooled.Increments.Sum().ShouldBe((long)draws);

        var cdf = new double[Lab08.IncrementBinCount + 1];
        for (var i = 0; i <= Lab08.IncrementBinCount; i++)
        {
            cdf[i] = Normal.Cdf(-Lab08.IncrementRange + 2 * Lab08.IncrementRange * i / Lab08.IncrementBinCount);
        }

        for (var cell = 0; cell < pooled.Increments.Length; cell++)
        {
            var expected = cell == 0 ? cdf[0]
                : cell == Lab08.IncrementBinCount + 1 ? Normal.Cdf(-Lab08.IncrementRange)
                : cdf[cell] - cdf[cell - 1];
            var share = pooled.Increments[cell] / draws;
            Math.Abs(share - expected).ShouldBeLessThanOrEqualTo(
                4 * Math.Sqrt(expected * (1 - expected) / draws), $"cell {cell}: {share:R} against {expected:R}");
        }
    }

    // ---- Pinned-value and pool helpers ----

    // A path's W, S and GBM (s0 100) values at the steps 1, 2, K / 2 and K.
    private sealed record GoldenPath(int Path, double[] W, double[] S, double[] Gbm);

    private sealed record GoldenAt(
        int P, double WMean, double WVariance, double SMean, double SVariance,
        int Negative, double Share, double RangeLower, double RangeUpper,
        long[] Prices, long PricesBelow, long PricesAbove,
        long[] Increments, long IncrementsBelow, long IncrementsAbove);

    private static void AssertMatchesGolden(Lab08Parameters parameters, GoldenPath[] paths, GoldenAt[] at)
    {
        var run = new Lab08Run(parameters, Seed.Default);
        var gbmRun = new Lab08Run(parameters with { InitialPrice = 100 }, Seed.Default);
        int[] progress = [1, 2, parameters.Steps / 2, parameters.Steps];

        // Golden margin: no Z near an increment edge, no S_k near a price edge or 0.
        var incrementEdges = new ContinuousHistogram(-Lab08.IncrementRange, Lab08.IncrementRange, Lab08.IncrementBinCount);
        for (var j = 0; j < parameters.Paths; j++)
        {
            foreach (var z in BaseNormals(Seed.Default, j, parameters.Steps))
            {
                for (var e = 0; e <= Lab08.IncrementBinCount; e++)
                {
                    NearEdge(z, incrementEdges.Edge(e)).ShouldBeFalse($"Z {z:R} near edge {e}");
                }
            }
        }

        foreach (var golden in paths)
        {
            for (var n = 0; n < progress.Length; n++)
            {
                var what = $"j = {golden.Path}, i = {progress[n]}";
                CloseW(run.Brownian(golden.Path, progress[n]), golden.W[n], what);
                Close(run.Price(golden.Path, progress[n]), golden.S[n], what: what);
                gbmRun.TryGbmPrice(golden.Path, progress[n], out var gbm).ShouldBeTrue(what);
                Close(gbm, golden.Gbm[n], what: what);
            }
        }

        at.Select(g => g.P).ShouldBe(progress);
        foreach (var golden in at)
        {
            var snapshot = run.Snapshot(golden.P);
            var what = $"k = {golden.P}";
            snapshot.Prefix.ShouldBe(golden.P, what);
            Close(snapshot.BrownianMean.Value, golden.WMean, what: $"{what}, W mean");
            Close(snapshot.BrownianVariance.Value, golden.WVariance, what: $"{what}, W variance");
            Close(snapshot.PriceMean.Value, golden.SMean, what: $"{what}, S mean");
            Close(snapshot.PriceVariance.Value, golden.SVariance, what: $"{what}, S variance");
            Close(snapshot.NegativeShare.Value, golden.Share, what: $"{what}, share");
            Close(snapshot.Theory.PriceRange.Lower, golden.RangeLower, what: $"{what}, range lower");
            Close(snapshot.Theory.PriceRange.Upper, golden.RangeUpper, what: $"{what}, range upper");

            for (var j = 0; j < parameters.Paths; j++)
            {
                var s = run.Price(j, golden.P);
                NearEdge(s, 0).ShouldBeFalse($"{what}, S {s:R} near 0");
                for (var e = 0; e <= Lab08.PriceBinCount; e++)
                {
                    NearEdge(s, snapshot.Prices.Edge(e)).ShouldBeFalse($"{what}, S {s:R} near price edge {e}");
                }
            }

            snapshot.NegativeCount.ShouldBe(golden.Negative, $"{what}, negative count");
            snapshot.Prices.Counts.ToArray().ShouldBe(golden.Prices, $"{what}, prices");
            snapshot.Prices.Below.ShouldBe(golden.PricesBelow, $"{what}, prices below");
            snapshot.Prices.Above.ShouldBe(golden.PricesAbove, $"{what}, prices above");
            snapshot.Prices.Total.ShouldBe(parameters.Paths, $"{what}, price total");
            snapshot.IncrementCounts.ToArray().ShouldBe(golden.Increments, $"{what}, increments");
            snapshot.IncrementsBelow.ShouldBe(golden.IncrementsBelow, $"{what}, increments below");
            snapshot.IncrementsAbove.ShouldBe(golden.IncrementsAbove, $"{what}, increments above");
            (golden.Increments.Sum() + golden.IncrementsBelow + golden.IncrementsAbove)
                .ShouldBe((long)golden.P * parameters.Paths, $"{what}, increment total");
        }
    }

    // Within 1e-9 relative of an edge, absolute 1e-9 near zero.
    private static bool NearEdge(double x, double edge) =>
        Math.Abs(x - edge) <= 1e-9 * Math.Max(1, Math.Abs(edge));

    // W is a scaled sum of up to 1 000 normals: absolute 1e-11 where |W| < 1.
    private static void CloseW(double actual, double expected, string what) =>
        Close(actual, expected, Math.Abs(expected) < 1 ? 1e-11 : 1e-12, what);

    private const int PooledSteps = 100;

    private const int PooledPaths = 500;

    private const int PooledSeeds = 10;

    private static readonly Lab08Parameters DriftPoolParameters =
        Defaults with { InitialPrice = 10, Volatility = 20, Drift = 5, Horizon = 1, Steps = PooledSteps, Paths = PooledPaths };

    // Two pools, each paid once and shared by the statistical tests.
    private static readonly Lazy<PooledRun> DefaultsPool = new(() => RunPooled(PinnedDefaults, 4));

    private static readonly Lazy<PooledRun> DriftPool = new(() => RunPooled(DriftPoolParameters, PooledSeeds));

    private sealed record PooledRun(long Count, double Mean, double Variance, int Negative, long[] Increments);

    // S_K of every path over seeds 0..seeds-1, with the increment cells (below, 40 bins, above)
    // summed over seeds.
    private static PooledRun RunPooled(Lab08Parameters parameters, int seeds)
    {
        var run = Lab08Run.Unfilled(parameters, new Seed(0));
        var values = new List<double>();
        var negative = 0;
        var increments = new long[Lab08.IncrementBinCount + 2];

        for (var s = 0; s < seeds; s++)
        {
            run.Update(parameters, new Seed((uint)s));
            var snapshot = run.Snapshot(parameters.Steps);
            negative += snapshot.NegativeCount;
            increments[0] += snapshot.IncrementsBelow;
            for (var b = 0; b < Lab08.IncrementBinCount; b++)
            {
                increments[b + 1] += snapshot.IncrementCounts[b];
            }

            increments[Lab08.IncrementBinCount + 1] += snapshot.IncrementsAbove;
            for (var j = 0; j < parameters.Paths; j++)
            {
                values.Add(run.Price(j, parameters.Steps));
            }
        }

        var (mean, variance) = TwoPass(values.ToArray());
        return new PooledRun(values.Count, mean, variance, negative, increments);
    }
    private static void AssertFiniteOrUndefined(Estimate estimate, string what)
    {
        if (estimate.IsDefined)
        {
            double.IsFinite(estimate.Value).ShouldBeTrue(what);
        }
        else
        {
            estimate.Reason.ShouldNotBeNull(what);
        }
    }

    // A failed Retarget left the inputs, the ready prefix and every value as they were.
    private static void AssertUnchanged(Lab08Run run, Lab08Snapshot expected, long items)
    {
        run.Parameters.ShouldBe(Small);
        run.Seed.ShouldBe(Seed.Default);
        run.Steps.ShouldBe(Small.Steps);
        run.Paths.ShouldBe(Small.Paths);
        run.Ready.ShouldBe(expected.Prefix);
        run.ItemsComputed.ShouldBe(items);
        AssertSnapshotEqual(expected, run.Snapshot(expected.Prefix));
    }

    // The same inputs, ready prefix and every ready value of every path and step, bitwise.
    private static void AssertSameValues(Lab08Run expected, Lab08Run actual)
    {
        actual.Parameters.ShouldBe(expected.Parameters);
        actual.Seed.ShouldBe(expected.Seed);
        actual.Steps.ShouldBe(expected.Steps);
        actual.Paths.ShouldBe(expected.Paths);
        actual.Ready.ShouldBe(expected.Ready);
        for (var i = 0; i <= expected.Ready; i++)
        {
            AssertEstimateEqual(expected.BrownianMeanAt(i), actual.BrownianMeanAt(i), $"mean {i}");
            AssertEstimateEqual(expected.BrownianVarianceAt(i), actual.BrownianVarianceAt(i), $"variance {i}");
            for (var j = 0; j < expected.Paths; j++)
            {
                Bits(actual.Brownian(j, i)).ShouldBe(Bits(expected.Brownian(j, i)), $"W path {j}, step {i}");
                Bits(actual.Price(j, i)).ShouldBe(Bits(expected.Price(j, i)), $"S path {j}, step {i}");
                var defined = expected.TryGbmPrice(j, i, out var gbm);
                actual.TryGbmPrice(j, i, out var actualGbm).ShouldBe(defined, $"GBM path {j}, step {i}");
                Bits(actualGbm).ShouldBe(Bits(gbm), $"GBM path {j}, step {i}");
            }
        }

        AssertSnapshotEqual(expected.Snapshot(expected.Ready), actual.Snapshot(actual.Ready));
    }

    // Every value of two snapshots, bitwise, with their progress and prefix.
    private static void AssertSnapshotEqual(Lab08Snapshot expected, Lab08Snapshot actual)
    {
        actual.Progress.ShouldBe(expected.Progress);
        actual.Prefix.ShouldBe(expected.Prefix);
        actual.IsProvisional.ShouldBe(expected.IsProvisional);
        AssertValuesEqual(expected, actual);
    }

    // Every value of two snapshots, bitwise, whatever their progress.
    private static void AssertValuesEqual(Lab08Snapshot expected, Lab08Snapshot actual)
    {
        actual.Paths.ShouldBe(expected.Paths);
        Bits(actual.Time).ShouldBe(Bits(expected.Time), "time");
        AssertEstimateEqual(expected.BrownianMean, actual.BrownianMean, "W mean");
        AssertEstimateEqual(expected.BrownianVariance, actual.BrownianVariance, "W variance");
        AssertEstimateEqual(expected.PriceMean, actual.PriceMean, "S mean");
        AssertEstimateEqual(expected.PriceVariance, actual.PriceVariance, "S variance");
        actual.NegativeCount.ShouldBe(expected.NegativeCount, "negative count");
        AssertEstimateEqual(expected.NegativeShare, actual.NegativeShare, "negative share");
        actual.Prices.Counts.ToArray().ShouldBe(expected.Prices.Counts.ToArray(), "prices");
        Bits(actual.Prices.Edge(0)).ShouldBe(Bits(expected.Prices.Edge(0)), "prices lower");
        Bits(actual.Prices.Edge(Lab08.PriceBinCount)).ShouldBe(Bits(expected.Prices.Edge(Lab08.PriceBinCount)), "prices upper");
        actual.Prices.Below.ShouldBe(expected.Prices.Below, "below");
        actual.Prices.Above.ShouldBe(expected.Prices.Above, "above");
        actual.Prices.Total.ShouldBe(expected.Prices.Total, "total");
        actual.IncrementCounts.ShouldBe(expected.IncrementCounts, "increments");
        actual.IncrementsBelow.ShouldBe(expected.IncrementsBelow, "increments below");
        actual.IncrementsAbove.ShouldBe(expected.IncrementsAbove, "increments above");
        AssertTheoryEqual(expected.Theory, actual.Theory);
    }

    // Member by member: Estimate has no value equality (Lab02's precedent).
    private static void AssertTheoryEqual(Lab08Theory expected, Lab08Theory actual)
    {
        actual.InitialPrice.ShouldBe(expected.InitialPrice, "theory s0");
        actual.Volatility.ShouldBe(expected.Volatility, "theory sigma");
        actual.Drift.ShouldBe(expected.Drift, "theory nu");
        actual.Horizon.ShouldBe(expected.Horizon, "theory T");
        actual.Steps.ShouldBe(expected.Steps, "theory K");
        Bits(actual.PriceRange.Lower).ShouldBe(Bits(expected.PriceRange.Lower), "theory range lower");
        Bits(actual.PriceRange.Upper).ShouldBe(Bits(expected.PriceRange.Upper), "theory range upper");
        AssertEstimateEqual(expected.GbmVolatility, actual.GbmVolatility, "theory gbm volatility");
        AssertEstimateEqual(expected.GbmDrift, actual.GbmDrift, "theory gbm drift");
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

    private static long Bits(double x) => BitConverter.DoubleToInt64Bits(x);

    private static void Close(double actual, double expected, double relative = 1e-12, string? what = null)
    {
        var tolerance = Math.Abs(expected) < 1 ? relative : relative * Math.Abs(expected);
        actual.ShouldBe(expected, tolerance, what);
    }

    // The two-pass mean and sample variance (divisor n - 1).
    private static (double Mean, double Variance) TwoPass(double[] values)
    {
        var mean = values.Average();
        var squares = values.Sum(x => (x - mean) * (x - mean));
        return (mean, squares / (values.Length - 1));
    }

    private static double[] BaseNormals(Seed seed, int j, int count)
    {
        var generator = new Xoshiro256StarStar(StreamKey.Item(StreamKey.Base(seed, "lab08", "z"), (ulong)j));
        var z = new double[count];
        for (var i = 0; i < count; i++)
        {
            z[i] = generator.NextNormal();
        }

        return z;
    }

    // B_0 .. B_count of path j, summed in order from the stream directly.
    private static double[] ReferenceSums(Seed seed, int j, int count)
    {
        var z = BaseNormals(seed, j, count);
        var b = new double[count + 1];
        for (var i = 1; i <= count; i++)
        {
            b[i] = b[i - 1] + z[i - 1];
        }

        return b;
    }
}
