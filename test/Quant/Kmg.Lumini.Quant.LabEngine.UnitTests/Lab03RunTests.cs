using Kmg.Lumini.Quant.LabEngine.Distributions;
using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

public class Lab03RunTests
{
    private static readonly Lab03Parameters Defaults = Lab03Parameters.From(Lab03.Definition.Defaults());

    private static readonly Seed OtherSeed = new(0x5eed_0001);

    // A small run every source fills in well under a millisecond.
    private static readonly Lab03Parameters Small = Defaults with { Observations = 5, Replicates = 2_345 };

    public static TheoryData<Lab03Distribution> Distributions =>
    [
        Lab03Distribution.Normal,
        Lab03Distribution.Uniform,
        Lab03Distribution.Exponential,
        Lab03Distribution.Binomial,
        Lab03Distribution.Poisson,
    ];

    public static TheoryData<Lab03Distribution> AffineDistributions =>
    [
        Lab03Distribution.Normal,
        Lab03Distribution.Uniform,
        Lab03Distribution.Exponential,
    ];

    public static TheoryData<Lab03Parameters> ParameterCorners =>
    [
        Defaults with { Distribution = Lab03Distribution.Normal, Mu = -10, Sigma = 0.05 },
        Defaults with { Distribution = Lab03Distribution.Normal, Mu = 10, Sigma = 0.05 },
        Defaults with { Distribution = Lab03Distribution.Uniform, A = -10, B = -9.99 },
        Defaults with { Distribution = Lab03Distribution.Uniform, A = 9.99, B = 10 },
        Defaults with { Distribution = Lab03Distribution.Exponential, ExponentialRate = 0.1 },
        Defaults with { Distribution = Lab03Distribution.Exponential, ExponentialRate = 5 },
        Defaults with { Distribution = Lab03Distribution.Binomial, Trials = 1, Probability = 0.01 },
        Defaults with { Distribution = Lab03Distribution.Binomial, Trials = 1, Probability = 0.99 },
        Defaults with { Distribution = Lab03Distribution.Binomial, Trials = 200, Probability = 0.01 },
        Defaults with { Distribution = Lab03Distribution.Binomial, Trials = 200, Probability = 0.99 },
        Defaults with { Distribution = Lab03Distribution.Poisson, PoissonRate = 0.1 },
        Defaults with { Distribution = Lab03Distribution.Poisson, PoissonRate = 50 },
    ];

    // ---- Observations and Z ----

    [Fact]
    public void Observation_ReplicateR_ReadsTheLab03ObsStreamRInOrder()
    {
        foreach (var seed in new[] { Seed.Default, new Seed(0), new Seed(0xffffffff) })
        {
            var small = Defaults with { Observations = 60, Replicates = 7 };

            // a 0, b 1 gives u exactly; mu 0, sigma 1 gives Phi^-1(u) exactly.
            var uniform = new Lab03Run(small with { Distribution = Lab03Distribution.Uniform, A = 0, B = 1 }, seed);
            var normal = new Lab03Run(small with { Distribution = Lab03Distribution.Normal, Mu = 0, Sigma = 1 }, seed);
            var binomial = new Lab03Run(small with { Distribution = Lab03Distribution.Binomial }, seed);
            var reference = new BinomialDistribution(small.Trials, small.Probability);

            for (var r = 0; r < small.Replicates; r++)
            {
                var u = BaseUniforms(seed, r, small.Observations);
                for (var j = 0; j < small.Observations; j++)
                {
                    uniform.Observation(r, j).ShouldBe(u[j], $"seed {seed}, r = {r}, j = {j}");
                    normal.Observation(r, j).ShouldBe(Normal.InverseCdf(u[j]), $"seed {seed}, r = {r}, j = {j}");
                    binomial.Observation(r, j).ShouldBe(reference.FromUniform(u[j]), $"seed {seed}, r = {r}, j = {j}");
                }
            }
        }

        var run = new Lab03Run(Small, Seed.Default);
        Should.Throw<ArgumentOutOfRangeException>(() => run.Observation(-1, 0)).ParamName.ShouldBe("replicate");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Observation(run.Replicates, 0)).ParamName.ShouldBe("replicate");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Observation(0, -1)).ParamName.ShouldBe("j");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Observation(0, run.Observations)).ParamName.ShouldBe("j");
    }

    [Fact]
    public void Observation_BeyondReady_Throws()
    {
        var run = Lab03Run.Unfilled(Small, Seed.Default);
        Should.Throw<InvalidOperationException>(() => run.Observation(0, 0));

        run.Fill(10, int.MaxValue).ShouldBe(10);
        var complete = new Lab03Run(Small, Seed.Default);
        for (var j = 0; j < run.Observations; j++)
        {
            run.Observation(9, j).ShouldBe(complete.Observation(9, j));
            Should.Throw<InvalidOperationException>(() => run.Observation(10, j));
        }

        // Outside 0..R-1 and 0..n-1 stays ArgumentOutOfRangeException.
        Should.Throw<ArgumentOutOfRangeException>(() => run.Observation(run.Replicates, 0));
        Should.Throw<ArgumentOutOfRangeException>(() => run.Observation(0, run.Observations));
    }

    public static TheoryData<Lab03Parameters> AffineCorners =>
    [
        Defaults with { Distribution = Lab03Distribution.Normal, Mu = -10, Sigma = 0.05 },
        Defaults with { Distribution = Lab03Distribution.Normal, Mu = 10, Sigma = 0.05 },
        Defaults with { Distribution = Lab03Distribution.Normal, Mu = 10, Sigma = 5 },
        Defaults with { Distribution = Lab03Distribution.Uniform, A = -10, B = -9.99 },
        Defaults with { Distribution = Lab03Distribution.Uniform, A = 9.99, B = 10 },
        Defaults with { Distribution = Lab03Distribution.Uniform, A = -10, B = 10 },
        Defaults with { Distribution = Lab03Distribution.Exponential, ExponentialRate = 0.1 },
        Defaults with { Distribution = Lab03Distribution.Exponential, ExponentialRate = 5 },
    ];

    [Theory]
    [MemberData(nameof(AffineCorners))]
    public void Z_AffineFamilies_AgreeWithObservationForm(Lab03Parameters corner)
    {
        foreach (var n in new[] { 1, 2, 37, 500 })
        {
            var parameters = corner with { Observations = n, Replicates = 30 };
            var run = new Lab03Run(parameters, Seed.Default);
            var source = Lab03Theory.For(parameters);
            for (var r = 0; r < run.Replicates; r++)
            {
                var mean = CompensatedSum(Enumerable.Range(0, n).Select(j => run.Observation(r, j))) / n;
                var expected = Math.Sqrt(n) * (mean - source.SourceMean) / source.SourceStandardDeviation;
                run.Z(r).ShouldBe(expected, 1e-9, $"{corner.Distribution}, n = {n}, r = {r}");
            }
        }
    }

    public static TheoryData<Lab03Parameters> DiscreteCases =>
    [
        Defaults with { Distribution = Lab03Distribution.Binomial, Observations = 1 },
        Defaults with { Distribution = Lab03Distribution.Binomial, Observations = 5 },
        Defaults with { Distribution = Lab03Distribution.Binomial, Trials = 1, Probability = 0.01, Observations = 30 },
        Defaults with { Distribution = Lab03Distribution.Binomial, Trials = 200, Probability = 0.99, Observations = 500 },
        Defaults with { Distribution = Lab03Distribution.Poisson, Observations = 1 },
        Defaults with { Distribution = Lab03Distribution.Poisson, Observations = 37 },
        Defaults with { Distribution = Lab03Distribution.Poisson, PoissonRate = 0.1, Observations = 3 },
        Defaults with { Distribution = Lab03Distribution.Poisson, PoissonRate = 50, Observations = 500 },
    ];

    [Theory]
    [MemberData(nameof(DiscreteCases))]
    public void Z_Discrete_IsExactlyOnTheLattice(Lab03Parameters discrete)
    {
        var n = discrete.Observations;
        var parameters = discrete with { Replicates = n >= 100 ? 300 : 2_000 };
        var run = new Lab03Run(parameters, Seed.Default);
        var theory = Lab03Theory.For(parameters);
        var mu = theory.Discrete!.Mean;
        var sigma = Math.Sqrt(theory.Discrete.Variance);
        var bins = run.Bins;
        bins.IsLattice.ShouldBeTrue();

        // The bins' lower edge is the half-integer sum E0 - 0.5; a sum S is in bin floor((S - E0) / k).
        var firstEdgeSum = (long)Math.Round(bins.Lower / bins.LatticeSpacing + n * mu + 0.5);
        var k = bins.PointsPerBin;
        var counts = new long[bins.Count];
        long below = 0, above = 0;

        for (var r = 0; r < run.Replicates; r++)
        {
            long sum = 0;
            for (var j = 0; j < n; j++)
            {
                sum += (long)run.Observation(r, j);
            }

            var z = run.Z(r);
            Math.Abs(z * sigma * Math.Sqrt(n) + n * mu - sum).ShouldBeLessThanOrEqualTo(1e-9, $"r = {r}, S = {sum}");

            var bin = FloorDiv(sum - firstEdgeSum, k);
            if (bin < 0)
            {
                below += 1;
            }
            else if (bin >= bins.Count)
            {
                above += 1;
            }
            else
            {
                counts[bin] += 1;
            }
        }

        var histogram = run.Snapshot(run.Replicates).Histogram;
        histogram.Counts.ToArray().ShouldBe(counts);
        histogram.Below.ShouldBe(below);
        histogram.Above.ShouldBe(above);
        histogram.Total.ShouldBe(run.Replicates);
    }

    [Theory]
    [MemberData(nameof(Distributions))]
    public void Z_NEqualsOne_EqualsStandardisedCatalogueValue(Lab03Distribution distribution)
    {
        foreach (var parameters in new[] { Defaults with { Distribution = distribution }, ModelChanged(Defaults with { Distribution = distribution }) })
        {
            var run = new Lab03Run(parameters with { Observations = 1, Replicates = 500 }, Seed.Default);
            var theory = Lab03Theory.For(parameters);
            for (var r = 0; r < run.Replicates; r++)
            {
                var expected = (run.Observation(r, 0) - theory.SourceMean) / theory.SourceStandardDeviation;
                run.Z(r).ShouldBe(expected, Relative(expected), $"{distribution}, r = {r}");
            }
        }
    }

    [Fact]
    public void Z_OutOfRangeOrBeyondReady_Throws()
    {
        var run = Lab03Run.Unfilled(Small, Seed.Default);
        Should.Throw<InvalidOperationException>(() => run.Z(0));
        run.Fill(10, int.MaxValue);
        Should.NotThrow(() => run.Z(9));
        Should.Throw<InvalidOperationException>(() => run.Z(10));
        Should.Throw<ArgumentOutOfRangeException>(() => run.Z(-1)).ParamName.ShouldBe("replicate");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Z(run.Replicates)).ParamName.ShouldBe("replicate");
    }

    // ---- Snapshots ----

    [Theory]
    [MemberData(nameof(Distributions))]
    public void Snapshot_ProgressZero_HistogramEmptyAndMomentsUndefined(Lab03Distribution distribution)
    {
        var parameters = Small with { Distribution = distribution };
        foreach (var run in new[] { new Lab03Run(parameters, Seed.Default), Lab03Run.Unfilled(parameters, Seed.Default) })
        {
            var snapshot = run.Snapshot(0);
            snapshot.Progress.ShouldBe(0);
            snapshot.Prefix.ShouldBe(0);
            var histogram = snapshot.Histogram;
            histogram.Total.ShouldBe(0);
            histogram.Below.ShouldBe(0);
            histogram.Above.ShouldBe(0);
            histogram.Counts.ToArray().ShouldAllBe(c => c == 0);
            histogram.Counts.Length.ShouldBe(run.Bins.Count);
            for (var i = 0; i < run.Bins.Count; i++)
            {
                histogram.Frequency(i).Reason.ShouldBe(new NeedsAtLeastObservations(1));
            }

            histogram.BelowShare.Reason.ShouldBe(new NeedsAtLeastObservations(1));
            foreach (var moments in new[] { snapshot.Z, snapshot.RawMeans })
            {
                moments.Mean.Reason.ShouldBe(new NeedsAtLeastObservations(1));
                moments.StandardDeviation.Reason.ShouldBe(new NeedsAtLeastObservations(2));
                moments.Skewness.Reason.ShouldBe(new NeedsAtLeastObservations(3));
                moments.ExcessKurtosis.Reason.ShouldBe(new NeedsAtLeastObservations(4));
            }
        }
    }

    [Theory]
    [MemberData(nameof(Distributions))]
    public void Snapshot_HistogramCountsAndMoments_AreOverTheFirstPReplicates(Lab03Distribution distribution)
    {
        var parameters = Small with { Distribution = distribution };
        var run = new Lab03Run(parameters, Seed.Default);
        foreach (var p in new[] { 1, 2, 3, 4, 5, 999, 1_000, 1_001, 2_000, 2_344, 2_345 })
        {
            var histogram = new ContinuousHistogram(run.Bins.Lower, run.Bins.Upper, run.Bins.Count);
            var moments = new RunningMoments();
            for (var r = 0; r < p; r++)
            {
                histogram.Add(run.Z(r));
                moments.Add(run.Z(r));
            }

            var snapshot = run.Snapshot(p);
            snapshot.Histogram.Counts.ToArray().ShouldBe(histogram.Counts.ToArray(), $"p = {p}");
            snapshot.Histogram.Below.ShouldBe(histogram.Below, $"p = {p}");
            snapshot.Histogram.Above.ShouldBe(histogram.Above, $"p = {p}");
            snapshot.Histogram.Total.ShouldBe(p);
            AssertEstimateEqual(moments.Mean, snapshot.Z.Mean, $"p = {p}: mean");
            AssertEstimateEqual(moments.StandardDeviation, snapshot.Z.StandardDeviation, $"p = {p}: sd");
            AssertEstimateEqual(moments.Skewness, snapshot.Z.Skewness, $"p = {p}: skewness");
            AssertEstimateEqual(moments.ExcessKurtosis, snapshot.Z.ExcessKurtosis, $"p = {p}: kurtosis");
        }
    }

    [Theory]
    [MemberData(nameof(Distributions))]
    public void Snapshot_RawMeans_AreTheAffineImageOfZ(Lab03Distribution distribution)
    {
        var parameters = ModelChanged(Small with { Distribution = distribution });
        var run = new Lab03Run(parameters, Seed.Default);
        var theory = Lab03Theory.For(parameters);
        foreach (var p in new[] { 0, 1, 2, 3, 4, 1_234, 2_345 })
        {
            var snapshot = run.Snapshot(p);
            var z = snapshot.Z;
            var raw = snapshot.RawMeans;
            if (z.Mean.IsDefined)
            {
                Bits(raw.Mean).ShouldBe(BitConverter.DoubleToInt64Bits(theory.SourceMean + theory.MeanStandardError * z.Mean.Value));
            }
            else
            {
                raw.Mean.Reason.ShouldBe(z.Mean.Reason);
            }

            if (z.StandardDeviation.IsDefined)
            {
                Bits(raw.StandardDeviation).ShouldBe(BitConverter.DoubleToInt64Bits(theory.MeanStandardError * z.StandardDeviation.Value));
            }
            else
            {
                raw.StandardDeviation.Reason.ShouldBe(z.StandardDeviation.Reason);
            }

            AssertEstimateEqual(z.Skewness, raw.Skewness, $"p = {p}: skewness");
            AssertEstimateEqual(z.ExcessKurtosis, raw.ExcessKurtosis, $"p = {p}: kurtosis");
        }

        // The image agrees with the moments of the raw means computed from the observations.
        var direct = new RunningMoments();
        for (var r = 0; r < run.Replicates; r++)
        {
            direct.Add(CompensatedSum(Enumerable.Range(0, run.Observations).Select(j => run.Observation(r, j))) / run.Observations);
        }

        var full = run.Snapshot(run.Replicates).RawMeans;
        full.Mean.Value.ShouldBe(direct.Mean.Value, 1e-9 * Math.Max(1, Math.Abs(direct.Mean.Value)));
        full.StandardDeviation.Value.ShouldBe(direct.StandardDeviation.Value, 1e-9 * direct.StandardDeviation.Value);
        full.Skewness.Value.ShouldBe(direct.Skewness.Value, 1e-6);
        full.ExcessKurtosis.Value.ShouldBe(direct.ExcessKurtosis.Value, 1e-6);
    }

    [Fact]
    public void Snapshot_AllZEqual_SkewnessAndKurtosisNoSpreadForZAndRawMeans()
    {
        var parameters = Defaults with
        {
            Distribution = Lab03Distribution.Binomial,
            Trials = 1,
            Probability = 0.01,
            Observations = 1,
            Replicates = 10,
        };
        var run = new Lab03Run(parameters, Seed.Default);

        // Precondition: every draw is 0, so every Z is the same.
        for (var r = 0; r < run.Replicates; r++)
        {
            run.Observation(r, 0).ShouldBe(0, $"precondition: draw {r}");
        }

        foreach (var p in new[] { 4, 10 })
        {
            var snapshot = run.Snapshot(p);
            foreach (var moments in new[] { snapshot.Z, snapshot.RawMeans })
            {
                moments.Mean.IsDefined.ShouldBeTrue();
                moments.StandardDeviation.Value.ShouldBe(0);
                moments.Skewness.Reason.ShouldBeOfType<NoSpread>();
                moments.ExcessKurtosis.Reason.ShouldBeOfType<NoSpread>();
            }
        }

        // Below their counts the count reason wins.
        var three = run.Snapshot(3);
        three.Z.Skewness.Reason.ShouldBeOfType<NoSpread>();
        three.Z.ExcessKurtosis.Reason.ShouldBe(new NeedsAtLeastObservations(4));
        three.RawMeans.ExcessKurtosis.Reason.ShouldBe(new NeedsAtLeastObservations(4));
    }

    [Fact]
    public void Snapshot_ProgressOutOfRange_Throws()
    {
        var run = new Lab03Run(Small, Seed.Default);
        Should.Throw<ArgumentOutOfRangeException>(() => run.Snapshot(-1)).ParamName.ShouldBe("progress");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Snapshot(run.Replicates + 1)).ParamName.ShouldBe("progress");
        Should.NotThrow(() => run.Snapshot(run.Replicates));
    }

    [Fact]
    public void Snapshot_BeyondReady_Throws()
    {
        var run = Lab03Run.Unfilled(Small, Seed.Default);
        run.Fill(1_500, int.MaxValue);
        Should.NotThrow(() => run.Snapshot(1_500));
        Should.Throw<InvalidOperationException>(() => run.Snapshot(1_501));
        Should.Throw<InvalidOperationException>(() => run.Snapshot(run.Replicates));
    }

    [Fact]
    public void Snapshot_EachCall_ReturnsFreshObjects()
    {
        var run = new Lab03Run(Small, Seed.Default);
        foreach (var p in new[] { 0, 1_500, run.Replicates })
        {
            var first = run.Snapshot(p);
            var second = run.Snapshot(p);
            first.ShouldNotBeSameAs(second);
            first.Histogram.ShouldNotBeSameAs(second.Histogram);

            // Changing one copy changes neither the other nor what the run returns next.
            first.Histogram.Add(0.1);
            second.Histogram.Total.ShouldBe(p);
            run.Snapshot(p).Histogram.Total.ShouldBe(p);
            run.Provisional(p).Histogram.ShouldNotBeSameAs(second.Histogram);
        }

        AssertSnapshotEqual(new Lab03Run(Small, Seed.Default).Snapshot(run.Replicates), run.Snapshot(run.Replicates));
    }

    [Fact]
    public void Snapshot_ProgressVisitedInAnyOrder_EqualsDirectSnapshot()
    {
        var parameters = Small with { Distribution = Lab03Distribution.Poisson };
        var run = new Lab03Run(parameters, Seed.Default);
        foreach (var p in new[] { 2_345, 0, 1_999, 1, 2_000, 1_000, 999, 2_001, 1_000, 2_345, 17 })
        {
            AssertSnapshotEqual(new Lab03Run(parameters, Seed.Default).Snapshot(p), run.Snapshot(p));
        }
    }

    [Theory]
    [MemberData(nameof(Distributions))]
    public void Snapshot_Theory_MatchesTheCatalogueOverRootN(Lab03Distribution distribution)
    {
        foreach (var n in new[] { 1, 7, 500 })
        {
            var parameters = Defaults with { Distribution = distribution, Observations = n, Replicates = 4 };
            var theory = new Lab03Run(parameters, Seed.Default).Snapshot(4).Theory;
            var (mean, variance, skewness, kurtosis) = CatalogueOf(parameters);
            var sigma = Math.Sqrt(variance);

            theory.ZMean.ShouldBe(0);
            theory.ZStandardDeviation.ShouldBe(1);
            theory.ZSkewness.ShouldBe(skewness / Math.Sqrt(n), Relative(skewness / Math.Sqrt(n)));
            theory.ZExcessKurtosis.ShouldBe(kurtosis / n, Relative(kurtosis / n));
            theory.SourceMean.ShouldBe(mean, Relative(mean));
            theory.SourceStandardDeviation.ShouldBe(sigma, Relative(sigma));
            theory.SourceSkewness.ShouldBe(skewness, Relative(skewness));
            theory.SourceExcessKurtosis.ShouldBe(kurtosis, Relative(kurtosis));
            theory.MeanStandardError.ShouldBe(sigma / Math.Sqrt(n), Relative(sigma / Math.Sqrt(n)));

            var discrete = distribution is Lab03Distribution.Binomial or Lab03Distribution.Poisson;
            (theory.Continuous is null).ShouldBe(discrete);
            (theory.Discrete is null).ShouldBe(!discrete);
        }
    }

    [Theory]
    [MemberData(nameof(Distributions))]
    public void TheoryFor_EqualsSnapshotTheory(Lab03Distribution distribution)
    {
        foreach (var parameters in new[] { Small with { Distribution = distribution }, ModelChanged(Small with { Distribution = distribution }) })
        {
            var theory = Lab03Theory.For(parameters);
            var run = new Lab03Run(parameters, Seed.Default);
            foreach (var expected in new[] { run.Snapshot(0).Theory, run.Snapshot(run.Max).Theory, Lab03Run.Unfilled(parameters, Seed.Default).Snapshot(0).Theory })
            {
                AssertTheoryEqual(expected, theory);
            }
        }

        Should.Throw<ArgumentNullException>(() => Lab03Theory.For(null!));
        Should.Throw<ArgumentException>(() => Lab03Theory.For(Defaults with { Observations = 0 }));
        Should.Throw<ArgumentException>(() => Lab03Theory.For(Defaults with { Observations = 500, Replicates = 4_001 }));
    }

    [Theory]
    [MemberData(nameof(Distributions))]
    public void Provisional_AtOrBelowReady_EqualsSnapshot(Lab03Distribution distribution)
    {
        var run = Lab03Run.Unfilled(Small with { Distribution = distribution }, Seed.Default);
        run.Fill(1_700, int.MaxValue);
        foreach (var p in new[] { 0, 1, 999, 1_000, 1_001, 1_700 })
        {
            AssertSnapshotEqual(run.Snapshot(p), run.Provisional(p));
        }
    }

    [Theory]
    [MemberData(nameof(Distributions))]
    public void Provisional_PrefixIsReadyProgressIsP(Lab03Distribution distribution)
    {
        var parameters = Small with { Distribution = distribution };
        var run = Lab03Run.Unfilled(parameters, Seed.Default);
        run.Fill(1_700, int.MaxValue);
        var expected = run.Snapshot(1_700);

        foreach (var p in new[] { 1_701, 2_000, run.Max })
        {
            var provisional = run.Provisional(p);
            provisional.Progress.ShouldBe(p);
            provisional.Prefix.ShouldBe(1_700);
            provisional.IsProvisional.ShouldBeTrue();
            AssertValuesEqual(expected, provisional);
        }

        run.Fill(run.Max, int.MaxValue);
        run.Provisional(run.Max).IsProvisional.ShouldBeFalse();
        AssertSnapshotEqual(new Lab03Run(parameters, Seed.Default).Snapshot(run.Max), run.Provisional(run.Max));
    }

    [Fact]
    public void Provisional_OutsideZeroToMax_Throws()
    {
        var run = Lab03Run.Unfilled(Small, Seed.Default);
        Should.Throw<ArgumentOutOfRangeException>(() => run.Provisional(-1)).ParamName.ShouldBe("progress");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Provisional(run.Max + 1)).ParamName.ShouldBe("progress");
        Should.NotThrow(() => run.Provisional(run.Max));
    }

    // ---- Fill ----

    [Fact]
    public void Fill_StopsAtTargetAndMaxItems_ReturnsReady()
    {
        var run = Lab03Run.Unfilled(Small, Seed.Default);
        run.Ready.ShouldBe(0);
        run.Max.ShouldBe(2_345);
        run.IsComplete.ShouldBeFalse();

        // n = 5: a replicate costs 5 observations and 1 fold.
        run.Fill(100, int.MaxValue).ShouldBe(100);
        run.ItemsComputed.ShouldBe(100 * 6);
        run.Fill(50, int.MaxValue).ShouldBe(100);
        run.Fill(2_345, 0).ShouldBe(100);

        var items = run.ItemsComputed;
        run.Fill(2_345, 17).ShouldBe(102);
        (run.ItemsComputed - items).ShouldBe(12);
        run.Fill(2_345, 5).ShouldBe(102);
        run.Fill(1_000, int.MaxValue).ShouldBe(1_000);
        run.IsComplete.ShouldBeFalse();

        // The target is capped at Max, and maxItems near int.MaxValue does not overflow.
        run.Fill(int.MaxValue, int.MaxValue).ShouldBe(2_345);
        run.IsComplete.ShouldBeTrue();
        run.Fill(int.MaxValue, int.MaxValue).ShouldBe(2_345);

        // A replicate whose prefix values are still valid costs only its fold: after an n shrink
        // each costs 1, after a regrow to 8 each costs 3 + 1.
        run.Retarget(Small with { Observations = 3 }, Seed.Default);
        run.Ready.ShouldBe(0);
        items = run.ItemsComputed;
        run.Fill(run.Max, 10).ShouldBe(10);
        (run.ItemsComputed - items).ShouldBe(10);

        run.Update(Small with { Observations = 3 }, Seed.Default);
        run.Retarget(Small with { Observations = 8 }, Seed.Default);
        items = run.ItemsComputed;
        run.Fill(run.Max, 10).ShouldBe(2);
        (run.ItemsComputed - items).ShouldBe(8);
    }

    [Theory]
    [MemberData(nameof(Distributions))]
    public void Fill_InChunksOfAnySize_EqualsUpdate(Lab03Distribution distribution)
    {
        var parameters = Small with { Distribution = distribution };
        var updated = new Lab03Run(parameters, Seed.Default);

        foreach (var chunk in new[] { 1, 5, 6, 7, 13, 6_000, int.MaxValue })
        {
            var run = Lab03Run.Unfilled(parameters, Seed.Default);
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
            foreach (var p in new[] { 0, 1, 1_000, 1_999, run.Max })
            {
                AssertSnapshotEqual(updated.Snapshot(p), run.Snapshot(p));
            }
        }
    }

    [Fact]
    public void Fill_NegativeArguments_Throw()
    {
        var run = Lab03Run.Unfilled(Small, Seed.Default);
        Should.Throw<ArgumentOutOfRangeException>(() => run.Fill(-1, 10)).ParamName.ShouldBe("target");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Fill(10, -1)).ParamName.ShouldBe("maxItems");
        run.Ready.ShouldBe(0);
    }

    [Fact]
    public void Fill_MaxItemsBelowOneReplicateCost_ComputesNothing()
    {
        var parameters = Small with { Observations = 40 };
        var run = Lab03Run.Unfilled(parameters, Seed.Default);
        foreach (var cap in new[] { 0, 1, 40 })
        {
            run.Fill(run.Max, cap).ShouldBe(0);
            run.UniformsDrawn.ShouldBe(0);
            run.ObservationsComputed.ShouldBe(0);
            run.ItemsComputed.ShouldBe(0);
        }

        run.Fill(run.Max, 41).ShouldBe(1);
        run.Fill(run.Max, 81).ShouldBe(2);
        run.UniformsDrawn.ShouldBe(80);
        run.ItemsComputed.ShouldBe(82);
    }

    [Theory]
    [MemberData(nameof(Distributions))]
    public void Constructor_LeavesRunComplete(Lab03Distribution distribution)
    {
        var parameters = Small with { Distribution = distribution };
        var run = new Lab03Run(parameters, Seed.Default);
        run.Ready.ShouldBe(parameters.Replicates);
        run.Max.ShouldBe(parameters.Replicates);
        run.IsComplete.ShouldBeTrue();
        run.Parameters.ShouldBe(parameters);
        run.Seed.ShouldBe(Seed.Default);
        run.Observations.ShouldBe(parameters.Observations);
        run.Replicates.ShouldBe(parameters.Replicates);
        run.Bins.ShouldBe(Lab03Bins.For(parameters));
        run.Snapshot(run.Max).Histogram.Total.ShouldBe(parameters.Replicates);
    }

    [Fact]
    public void Unfilled_ReadyIsZeroAndComputesNothing()
    {
        foreach (var parameters in new[] { Defaults, Defaults with { Observations = 100, Replicates = 20_000 } })
        {
            var run = Lab03Run.Unfilled(parameters, Seed.Default);
            run.Parameters.ShouldBe(parameters);
            run.Seed.ShouldBe(Seed.Default);
            run.Observations.ShouldBe(parameters.Observations);
            run.Replicates.ShouldBe(parameters.Replicates);
            run.Ready.ShouldBe(0);
            run.IsComplete.ShouldBeFalse();
            run.UniformsDrawn.ShouldBe(0);
            run.ItemsComputed.ShouldBe(0);
            run.ItemsFolded.ShouldBe(0);
            Should.Throw<InvalidOperationException>(() => run.Z(0));
            run.Snapshot(0).Histogram.Total.ShouldBe(0);
        }

        Should.Throw<ArgumentNullException>(() => Lab03Run.Unfilled(null!, Seed.Default));
        Should.Throw<ArgumentException>(() => Lab03Run.Unfilled(Defaults with { Observations = 0 }, Seed.Default));
    }

    [Theory]
    [MemberData(nameof(Distributions))]
    public void Unfilled_ThenFill_EqualsUpdate(Lab03Distribution distribution)
    {
        var parameters = Small with { Distribution = distribution };
        var updated = new Lab03Run(parameters, Seed.Default);

        var run = Lab03Run.Unfilled(parameters, Seed.Default);
        run.Fill(500, int.MaxValue).ShouldBe(500);
        run.Fill(run.Max, int.MaxValue).ShouldBe(run.Max);

        AssertSameValues(updated, run);
        run.UniformsDrawn.ShouldBe(updated.UniformsDrawn);
        run.ItemsComputed.ShouldBe(updated.ItemsComputed);
        foreach (var p in new[] { 0, 1, 2, 500, 1_000, run.Max })
        {
            AssertSnapshotEqual(updated.Snapshot(p), run.Snapshot(p));
        }
    }

    // ---- Retarget ----

    [Fact]
    public void Retarget_InvalidParameters_ThrowsAndLeavesRunUnchanged()
    {
        var run = Lab03Run.Unfilled(Small, Seed.Default);
        run.Fill(1_700, int.MaxValue);
        var expected = Values(run);

        Should.Throw<ArgumentNullException>(() => run.Retarget(null!, OtherSeed));
        var invalid = new[]
        {
            Small with { Observations = 0 },
            Small with { Observations = 501 },
            Small with { Replicates = 0 },
            Small with { Replicates = 20_001 },
            Small with { ExponentialRate = 0 },
            Small with { Distribution = Lab03Distribution.Normal, Sigma = 0 },
            Small with { Distribution = Lab03Distribution.Uniform, A = 1, B = 1.005 },
            Small with { Distribution = Lab03Distribution.Binomial, Probability = 0 },
            Small with { Distribution = Lab03Distribution.Binomial, Trials = 0 },
            Small with { Distribution = Lab03Distribution.Poisson, PoissonRate = 51 },
            Small with { Distribution = (Lab03Distribution)5 },
        };

        foreach (var parameters in invalid)
        {
            Should.Throw<ArgumentException>(() => run.Retarget(parameters, OtherSeed));
            Should.Throw<ArgumentException>(() => run.Update(parameters, OtherSeed));
            AssertUnchanged(expected, run);
        }

        run.Fill(run.Max, int.MaxValue);
        AssertSameValues(new Lab03Run(Small, Seed.Default), run);
    }

    [Fact]
    public void Retarget_OverTheProductLimit_ThrowsAndLeavesRunUnchanged()
    {
        var run = Lab03Run.Unfilled(Small, Seed.Default);
        run.Fill(1_700, int.MaxValue);
        var expected = Values(run);

        foreach (var parameters in new[]
        {
            Small with { Observations = 500, Replicates = 4_001 },
            Small with { Observations = 101, Replicates = 20_000 },
            Small with { Distribution = Lab03Distribution.Normal, Observations = 200, Replicates = 10_001 },
        })
        {
            (parameters.Observations * (long)parameters.Replicates).ShouldBeGreaterThan(Lab03.WorkLimit);
            Should.Throw<ArgumentException>(() => run.Retarget(parameters, Seed.Default));
            Should.Throw<ArgumentException>(() => run.Update(parameters, OtherSeed));
            Should.Throw<ArgumentException>(() => new Lab03Run(parameters, Seed.Default));
            AssertUnchanged(expected, run);
        }

        // On the limit is valid.
        Should.NotThrow(() => run.Retarget(Small with { Observations = 500, Replicates = 4_000 }, Seed.Default));
    }

    [Fact]
    public void Retarget_ReplicatesShrunkBelowReadyDuringPartialFill_EqualsNewRun()
    {
        var parameters = Small with { Replicates = 4_000 };
        var run = Lab03Run.Unfilled(parameters, Seed.Default);
        run.Fill(2_700, int.MaxValue).ShouldBe(2_700);

        var drawn = run.UniformsDrawn;
        var computed = run.ObservationsComputed;
        var shrunk = parameters with { Replicates = 1_500 };
        run.Retarget(shrunk, Seed.Default);
        run.Ready.ShouldBe(1_500);
        run.IsComplete.ShouldBeTrue();
        run.UniformsDrawn.ShouldBe(drawn);
        run.ObservationsComputed.ShouldBe(computed);

        var expected = new Lab03Run(shrunk, Seed.Default);
        foreach (var p in new[] { 1_500, 1_499, 1_000, 999, 0 })
        {
            AssertSnapshotEqual(expected.Snapshot(p), run.Snapshot(p));
        }

        // Growing again keeps Ready and recomputes only what was never computed.
        var grown = parameters with { Replicates = 3_000 };
        run.Retarget(grown, Seed.Default);
        run.Ready.ShouldBe(1_500);
        run.Fill(run.Max, int.MaxValue);
        run.ObservationsComputed.ShouldBe(computed + 300 * 5);
        var full = new Lab03Run(grown, Seed.Default);
        AssertSameValues(full, run);
        foreach (var p in new[] { 3_000, 2_999, 2_000, 1_500 })
        {
            AssertSnapshotEqual(full.Snapshot(p), run.Snapshot(p));
        }
    }

    [Theory]
    [MemberData(nameof(Distributions))]
    public void Retarget_ObservationsChangeAfterCheckpoints_SnapshotsEqualNewRun(Lab03Distribution distribution)
    {
        var parameters = Small with { Distribution = distribution, Replicates = 3_500 };
        var run = new Lab03Run(parameters, Seed.Default);
        foreach (var n in new[] { 3, 9, 1, 5 })
        {
            var changed = parameters with { Observations = n };
            run.Retarget(changed, Seed.Default);
            run.Ready.ShouldBe(0);
            run.Bins.ShouldBe(Lab03Bins.For(changed));
            run.Fill(2_100, int.MaxValue);
            run.Fill(run.Max, int.MaxValue);

            var expected = new Lab03Run(changed, Seed.Default);
            foreach (var p in new[] { 0, 1, 999, 1_000, 2_500, 3_499, 3_500 })
            {
                AssertSnapshotEqual(expected.Snapshot(p), run.Snapshot(p));
            }
        }
    }

    [Theory]
    [MemberData(nameof(Distributions))]
    public void Retarget_DuringPartialFill_SupersedesOldInputs(Lab03Distribution distribution)
    {
        var start = Small with { Distribution = Lab03Distribution.Exponential };
        var final = ModelChanged(Small with { Distribution = distribution, Observations = 7, Replicates = 2_000 });
        foreach (var seed in new[] { Seed.Default, OtherSeed })
        {
            var run = Lab03Run.Unfilled(start, Seed.Default);
            run.Fill(1_234, int.MaxValue);
            run.Retarget(final, seed);
            run.Fill(777, int.MaxValue);
            run.Fill(run.Max, int.MaxValue);
            var expected = new Lab03Run(final, seed);
            AssertSameValues(expected, run);
            AssertSnapshotEqual(expected.Snapshot(1_500), run.Snapshot(1_500));
            AssertSnapshotEqual(expected.Snapshot(run.Max), run.Snapshot(run.Max));
        }
    }

    [Theory]
    [MemberData(nameof(AffineDistributions))]
    public void Retarget_AffineModelChange_KeepsReadyAndEveryZ(Lab03Distribution distribution)
    {
        var start = Small with { Distribution = distribution };
        var changed = ModelChanged(start);
        var run = Lab03Run.Unfilled(start, Seed.Default);
        run.Fill(1_700, int.MaxValue);
        var before = Enumerable.Range(0, run.Ready).Select(run.Z).ToArray();
        var zBefore = run.Snapshot(1_700);
        var drawn = run.UniformsDrawn;
        var computed = run.ObservationsComputed;

        run.Retarget(changed, Seed.Default);
        run.Ready.ShouldBe(1_700);
        run.UniformsDrawn.ShouldBe(drawn);
        run.ObservationsComputed.ShouldBe(computed);
        Enumerable.Range(0, run.Ready).Select(run.Z).ToArray().ShouldBe(before);

        // The Z histogram and moments stay; the raw means and the theory follow the new model.
        var snapshot = run.Snapshot(1_700);
        snapshot.Histogram.Counts.ToArray().ShouldBe(zBefore.Histogram.Counts.ToArray());
        AssertEstimateEqual(zBefore.Z.Mean, snapshot.Z.Mean, "Z mean");
        AssertTheoryEqual(Lab03Theory.For(changed), snapshot.Theory);
        snapshot.Bins.ShouldBe(Lab03Bins.For(changed));

        run.Fill(run.Max, int.MaxValue);
        var expected = new Lab03Run(changed, Seed.Default);
        AssertSameValues(expected, run);
        foreach (var p in new[] { 0, 1_000, 1_700, run.Max })
        {
            AssertSnapshotEqual(expected.Snapshot(p), run.Snapshot(p));
        }
    }

    [Fact]
    public void Retarget_DiscreteModelChange_ResetsReadyToZero()
    {
        var binomial = Small with { Distribution = Lab03Distribution.Binomial };
        var poisson = Small with { Distribution = Lab03Distribution.Poisson };
        var changes = new (Lab03Parameters From, Lab03Parameters To)[]
        {
            (binomial, binomial with { Probability = 0.7 }),
            (binomial, binomial with { Trials = 50 }),
            (poisson, poisson with { PoissonRate = 12 }),
        };

        foreach (var (start, to) in changes)
        {
            var run = new Lab03Run(start, Seed.Default);
            var drawn = run.UniformsDrawn;
            run.Retarget(to, Seed.Default);
            run.Ready.ShouldBe(0);
            run.Bins.ShouldBe(Lab03Bins.For(to));
            run.Fill(run.Max, int.MaxValue);
            run.UniformsDrawn.ShouldBe(drawn);
            var expected = new Lab03Run(to, Seed.Default);
            AssertSameValues(expected, run);
            AssertSnapshotEqual(expected.Snapshot(run.Max), run.Snapshot(run.Max));

            // Retained replicates beyond R and entries beyond n are invalidated too.
            var shrunk = new Lab03Run(start, Seed.Default);
            shrunk.Retarget(start with { Replicates = 2, Observations = 3 }, Seed.Default);
            shrunk.Retarget(to with { Replicates = 2, Observations = 3 }, Seed.Default);
            shrunk.Ready.ShouldBe(0);
            shrunk.Update(to, Seed.Default);
            AssertSameValues(expected, shrunk);
        }
    }

    [Theory]
    [MemberData(nameof(Distributions))]
    public void Retarget_SeedOrDistributionChange_ResetsReadyToZero(Lab03Distribution distribution)
    {
        var start = Small with { Distribution = distribution };
        foreach (var (to, seed) in new[] { (start, OtherSeed), (start with { Distribution = Other(distribution) }, Seed.Default) })
        {
            var run = new Lab03Run(start, Seed.Default);
            run.Retarget(to, seed);
            run.Ready.ShouldBe(0);
            run.Bins.ShouldBe(Lab03Bins.For(to));
            run.Snapshot(0).Histogram.Total.ShouldBe(0);
            run.Fill(run.Max, int.MaxValue);
            var expected = new Lab03Run(to, seed);
            AssertSameValues(expected, run);
            AssertSnapshotEqual(expected.Snapshot(1_234), run.Snapshot(1_234));
        }
    }

    [Theory]
    [MemberData(nameof(Distributions))]
    public void Retarget_ObservationsChange_ResetsReadyAndComputesOnlyNewObservations(Lab03Distribution distribution)
    {
        var start = Small with { Distribution = distribution };
        var run = new Lab03Run(start, Seed.Default);
        var drawn = run.UniformsDrawn;
        var computed = run.ObservationsComputed;

        // A shrink computes no observation.
        run.Retarget(start with { Observations = 3 }, Seed.Default);
        run.Ready.ShouldBe(0);
        run.Fill(run.Max, int.MaxValue);
        run.UniformsDrawn.ShouldBe(drawn);
        run.ObservationsComputed.ShouldBe(computed);
        AssertSameValues(new Lab03Run(start with { Observations = 3 }, Seed.Default), run);

        // A grow appends only the observations beyond the valid prefix (5 here, not 3).
        run.Retarget(start with { Observations = 8 }, Seed.Default);
        run.Ready.ShouldBe(0);
        run.Fill(run.Max, int.MaxValue);
        run.UniformsDrawn.ShouldBe(drawn + 3L * start.Replicates);
        run.ObservationsComputed.ShouldBe(computed + 3L * start.Replicates);
        AssertSameValues(new Lab03Run(start with { Observations = 8 }, Seed.Default), run);
    }

    [Fact]
    public void Retarget_ReplicatesGrown_KeepsReady()
    {
        var run = new Lab03Run(Small, Seed.Default);
        var grown = Small with { Replicates = 3_100 };
        var computed = run.ObservationsComputed;
        run.Retarget(grown, Seed.Default);
        run.Ready.ShouldBe(Small.Replicates);
        run.Max.ShouldBe(3_100);
        run.IsComplete.ShouldBeFalse();
        run.ObservationsComputed.ShouldBe(computed);

        run.Fill(run.Max, int.MaxValue);
        run.ObservationsComputed.ShouldBe(computed + (3_100L - Small.Replicates) * Small.Observations);
        var expected = new Lab03Run(grown, Seed.Default);
        AssertSameValues(expected, run);
        AssertSnapshotEqual(expected.Snapshot(3_000), run.Snapshot(3_000));
    }

    [Fact]
    public void Retarget_ReplicatesShrunk_ReadyIsMinOfReadyAndR()
    {
        var run = Lab03Run.Unfilled(Small, Seed.Default);
        run.Fill(1_200, int.MaxValue);

        run.Retarget(Small with { Replicates = 2_000 }, Seed.Default);
        run.Ready.ShouldBe(1_200);
        run.Retarget(Small with { Replicates = 1_200 }, Seed.Default);
        run.Ready.ShouldBe(1_200);
        run.Retarget(Small with { Replicates = 1_001 }, Seed.Default);
        run.Ready.ShouldBe(1_001);
        run.Retarget(Small with { Replicates = 1 }, Seed.Default);
        run.Ready.ShouldBe(1);
        run.IsComplete.ShouldBeTrue();
        AssertSnapshotEqual(new Lab03Run(Small with { Replicates = 1 }, Seed.Default).Snapshot(1), run.Snapshot(1));
    }

    [Fact]
    public void Retarget_ViewChange_RebuildsNothingAndKeepsReady()
    {
        var run = Lab03Run.Unfilled(Small, Seed.Default);
        run.Fill(1_700, int.MaxValue);
        var expected = run.Snapshot(1_700);
        var drawn = run.UniformsDrawn;
        var items = run.ItemsComputed;
        var folded = run.ItemsFolded;

        run.Retarget(Small with { Show = Lab03Show.Mean }, Seed.Default);
        run.Ready.ShouldBe(1_700);
        run.UniformsDrawn.ShouldBe(drawn);
        run.ItemsComputed.ShouldBe(items);
        run.ItemsFolded.ShouldBe(folded);
        AssertSnapshotEqual(expected, run.Snapshot(1_700));
    }

    // ---- Update ----

    [Theory]
    [MemberData(nameof(Distributions))]
    public void Update_ObservationsChange_KeepsRAndTheFirstMinObservations(Lab03Distribution distribution)
    {
        var start = Small with { Distribution = distribution, Observations = 6, Replicates = 300 };
        var run = new Lab03Run(start, Seed.Default);
        var before = Observations(run);

        foreach (var n in new[] { 2, 11 })
        {
            run.Update(start with { Observations = n }, Seed.Default);
            run.Replicates.ShouldBe(start.Replicates);
            run.IsComplete.ShouldBeTrue();
            for (var r = 0; r < run.Replicates; r++)
            {
                for (var j = 0; j < Math.Min(n, start.Observations); j++)
                {
                    if (run.Observation(r, j) != before[r][j])
                    {
                        run.Observation(r, j).ShouldBe(before[r][j], $"n = {n}, X_({r},{j})");
                    }
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(Distributions))]
    public void Update_ObservationsGrownThenShrunk_RestoresIdenticalSnapshots(Lab03Distribution distribution)
    {
        var start = Small with { Distribution = distribution };
        var run = new Lab03Run(start, Seed.Default);
        var expected = run.Snapshot(run.Max);
        var expectedValues = Values(run);
        var drawn = run.UniformsDrawn;

        run.Update(start with { Observations = 40 }, Seed.Default);
        run.Update(start, Seed.Default);
        AssertSnapshotEqual(expected, run.Snapshot(run.Max));
        AssertUnchanged(expectedValues, run);
        run.UniformsDrawn.ShouldBe(drawn + 35L * start.Replicates);
    }

    [Theory]
    [MemberData(nameof(Distributions))]
    public void Update_ReplicatesGrownThenShrunk_RestoresIdenticalSnapshots(Lab03Distribution distribution)
    {
        var start = Small with { Distribution = distribution };
        var run = new Lab03Run(start, Seed.Default);
        var expected = run.Snapshot(run.Max);
        var expectedValues = Values(run);

        run.Update(start with { Replicates = 4_100 }, Seed.Default);
        run.Update(start, Seed.Default);
        AssertSnapshotEqual(expected, run.Snapshot(run.Max));
        AssertUnchanged(expectedValues, run);

        run.Update(start with { Replicates = 900 }, Seed.Default);
        run.Update(start, Seed.Default);
        AssertSnapshotEqual(expected, run.Snapshot(run.Max));
        AssertSnapshotEqual(new Lab03Run(start, Seed.Default).Snapshot(1_111), run.Snapshot(1_111));
    }

    [Theory]
    [MemberData(nameof(Distributions))]
    public void Update_ModelChange_KeepsTheSameUniforms(Lab03Distribution distribution)
    {
        var start = Small with { Distribution = distribution, Replicates = 50 };
        var changed = ModelChanged(start);
        var run = new Lab03Run(start, Seed.Default);
        var drawn = run.UniformsDrawn;

        run.Update(changed, Seed.Default);
        run.UniformsDrawn.ShouldBe(drawn);
        var reference = Reference(changed);
        for (var r = 0; r < run.Replicates; r++)
        {
            var u = BaseUniforms(Seed.Default, r, run.Observations);
            for (var j = 0; j < run.Observations; j++)
            {
                run.Observation(r, j).ShouldBe(reference(u[j]), $"X_({r},{j})");
            }
        }

        AssertSameValues(new Lab03Run(changed, Seed.Default), run);
    }

    [Fact]
    public void Update_DistributionSwitch_ReusesTheSameUniforms()
    {
        var run = new Lab03Run(Small with { Replicates = 50 }, Seed.Default);
        var drawn = run.UniformsDrawn;
        foreach (var distribution in new[]
        {
            Lab03Distribution.Normal, Lab03Distribution.Binomial, Lab03Distribution.Uniform,
            Lab03Distribution.Poisson, Lab03Distribution.Exponential,
        })
        {
            var parameters = Small with { Distribution = distribution, Replicates = 50 };
            run.Update(parameters, Seed.Default);
            run.UniformsDrawn.ShouldBe(drawn, $"{distribution}");
            var reference = Reference(parameters);
            for (var r = 0; r < run.Replicates; r++)
            {
                var u = BaseUniforms(Seed.Default, r, run.Observations);
                for (var j = 0; j < run.Observations; j++)
                {
                    run.Observation(r, j).ShouldBe(reference(u[j]), $"{distribution}: X_({r},{j})");
                }
            }

            AssertSameValues(new Lab03Run(parameters, Seed.Default), run);
        }
    }

    [Fact]
    public void Update_AnySequenceOfChanges_EqualsNewRunWithFinalInputs()
    {
        var steps = new (Lab03Parameters Parameters, Seed Seed, int Fill)[]
        {
            (Small, Seed.Default, int.MaxValue),
            (Small with { Observations = 9 }, Seed.Default, 1_300),
            (Small with { Observations = 9, Replicates = 1_100 }, Seed.Default, int.MaxValue),
            (Small with { Distribution = Lab03Distribution.Poisson, Observations = 9, Replicates = 1_100 }, Seed.Default, 700),
            (Small with { Distribution = Lab03Distribution.Poisson, PoissonRate = 7, Observations = 2, Replicates = 3_000 }, OtherSeed, 2_500),
            (Small with { Distribution = Lab03Distribution.Normal, Mu = 3, Observations = 2, Replicates = 3_000 }, OtherSeed, 2_200),
            (Small with { Distribution = Lab03Distribution.Normal, Mu = -4, Sigma = 2, Observations = 2, Replicates = 2_100 }, OtherSeed, 2_000),
            (Small with { Distribution = Lab03Distribution.Binomial, Observations = 12, Replicates = 2_100, Show = Lab03Show.Mean }, OtherSeed, 1_050),
            (Small with { Distribution = Lab03Distribution.Binomial, Observations = 4, Replicates = 2_600, Show = Lab03Show.Mean }, Seed.Default, 0),
        };

        var run = Lab03Run.Unfilled(Defaults, Seed.Default);
        foreach (var (parameters, seed, fill) in steps)
        {
            run.Retarget(parameters, seed);
            run.Fill(fill, int.MaxValue);
        }

        var (final, finalSeed, _) = steps[^1];
        run.Fill(run.Max, int.MaxValue);
        var expected = new Lab03Run(final, finalSeed);
        AssertSameValues(expected, run);
        foreach (var p in new[] { 0, 1, 999, 1_000, 2_000, 2_600 })
        {
            AssertSnapshotEqual(expected.Snapshot(p), run.Snapshot(p));
        }
    }

    [Theory]
    [MemberData(nameof(ParameterCorners))]
    public void Update_ParameterRangeCorners_DoNotThrowAndZIsFinite(Lab03Parameters corner)
    {
        var run = new Lab03Run(Defaults, Seed.Default);
        foreach (var (n, replicates) in new[] { (1, 1), (500, 4_000), (100, 20_000) })
        {
            var parameters = corner with { Observations = n, Replicates = replicates };
            Should.NotThrow(() => run.Update(parameters, Seed.Default));
            run.IsComplete.ShouldBeTrue();
            for (var r = 0; r < run.Replicates; r++)
            {
                var z = run.Z(r);
                if (!double.IsFinite(z))
                {
                    double.IsFinite(z).ShouldBeTrue($"n = {n}, R = {replicates}, Z_{r} = {z}");
                }
            }

            var snapshot = run.Snapshot(run.Max);
            snapshot.Histogram.Total.ShouldBe(replicates);
            double.IsFinite(snapshot.Z.Mean.Value).ShouldBeTrue();
            double.IsFinite(snapshot.RawMeans.Mean.Value).ShouldBeTrue();
        }

        Should.NotThrow(() => new Lab03Run(corner with { Observations = 1, Replicates = 1 }, Seed.Default));
    }

    // ---- Pinned v1 values and the LAB03-5 statistical test ----

    public static TheoryData<Lab03Distribution, int> GoldenRuns =>
    [
        (Lab03Distribution.Normal, 1),
        (Lab03Distribution.Normal, 5),
        (Lab03Distribution.Uniform, 1),
        (Lab03Distribution.Uniform, 5),
        (Lab03Distribution.Exponential, 1),
        (Lab03Distribution.Exponential, 5),
        (Lab03Distribution.Binomial, 1),
        (Lab03Distribution.Binomial, 5),
        (Lab03Distribution.Poisson, 1),
        (Lab03Distribution.Poisson, 5),
    ];

    [Theory]
    [MemberData(nameof(GoldenRuns))]
    public void Snapshot_EachSourceDefault_MatchesPinnedV1GoldenValues(Lab03Distribution distribution, int observations)
    {
        var parameters = Defaults with { Distribution = distribution, Observations = observations, Replicates = 4_000 };
        var run = new Lab03Run(parameters, Seed.Default);
        var golden = GoldenOf(distribution, observations);

        // Golden margin first: no base uniform at a CDF step, so every discrete observation, and
        // so every discrete Z, is the same on every platform.
        if (distribution is Lab03Distribution.Binomial or Lab03Distribution.Poisson)
        {
            AssertNoUniformAtCdfStep(run, distribution == Lab03Distribution.Binomial
                ? new BinomialDistribution(parameters.Trials, parameters.Probability)
                : new PoissonDistribution(parameters.PoissonRate));
        }

        // Golden margin first: no Z within 1e-9 (relative, absolute near zero) of a bin edge, so
        // every pinned count is exact.
        var edges = run.Snapshot(0).Histogram;
        for (var r = 0; r < run.Replicates; r++)
        {
            var z = run.Z(r);
            for (var i = 0; i <= run.Bins.Count; i++)
            {
                var edge = edges.Edge(i);
                var margin = 1e-9 * Math.Max(1, Math.Abs(edge));
                if (Math.Abs(z - edge) <= margin)
                {
                    Math.Abs(z - edge).ShouldBeGreaterThan(margin, $"Z_{r} = {z:R} is at bin edge {edge:R}");
                }
            }
        }

        // Z and its moments go through Math.Sqrt, and for Normal and Exponential through
        // Normal.InverseCdf or Math.Log: the Q-003 tolerance. Uniform, Binomial and Poisson
        // observations use no libm: bit-exact.
        run.Z(0).ShouldBe(golden.Z0, Relative(golden.Z0), "Z_0");
        run.Z(1).ShouldBe(golden.Z1, Relative(golden.Z1), "Z_1");
        run.Z(3_999).ShouldBe(golden.Z3999, Relative(golden.Z3999), "Z_3999");
        if (observations == 5)
        {
            var exact = distribution is Lab03Distribution.Uniform or Lab03Distribution.Binomial or Lab03Distribution.Poisson;
            AssertGolden(run.Observation(1, 1), golden.Observation11!.Value, exact, "X_(1,1)");
            AssertGolden(run.Observation(3_999, 4), golden.Observation39994!.Value, exact, "X_(3999,4)");
        }

        foreach (var at in golden.At)
        {
            var snapshot = run.Snapshot(at.P);
            snapshot.Progress.ShouldBe(at.P);
            snapshot.Prefix.ShouldBe(at.P);
            snapshot.Histogram.Counts.ToArray().ShouldBe(at.Counts, $"p = {at.P}, counts");
            snapshot.Histogram.Below.ShouldBe(at.Below, $"p = {at.P}, below");
            snapshot.Histogram.Above.ShouldBe(at.Above, $"p = {at.P}, above");
            snapshot.Histogram.Total.ShouldBe(at.P);
            AssertGoldenEstimate(snapshot.Z.Mean, at.Mean, $"p = {at.P}, mean");
            AssertGoldenEstimate(snapshot.Z.StandardDeviation, at.StandardDeviation, $"p = {at.P}, sd");
            AssertGoldenEstimate(snapshot.Z.Skewness, at.Skewness, $"p = {at.P}, skewness");
            AssertGoldenEstimate(snapshot.Z.ExcessKurtosis, at.ExcessKurtosis, $"p = {at.P}, excess kurtosis");
        }
    }

    [Fact]
    public void Snapshot_ExponentialNFiveTwentyThousandReplicates_MeanSdSkewnessOver50SeedsWithinFourStandardErrors()
    {
        const int seeds = 50;
        var parameters = Defaults with { Distribution = Lab03Distribution.Exponential, ExponentialRate = 1, Observations = 5, Replicates = 20_000 };
        var run = Lab03Run.Unfilled(parameters, new Seed(0));
        var means = new double[seeds];
        var deviations = new double[seeds];
        var skewnesses = new double[seeds];
        for (var s = 0; s < seeds; s++)
        {
            run.Update(parameters, new Seed((uint)s));
            var z = run.Snapshot(20_000).Z;
            means[s] = z.Mean.Value;
            deviations[s] = z.StandardDeviation.Value;
            skewnesses[s] = z.Skewness.Value;
        }

        AssertWithinFourStandardErrors(means, 0, "mean");
        AssertWithinFourStandardErrors(deviations, 1, "sd");
        AssertWithinFourStandardErrors(skewnesses, 2 / Math.Sqrt(5), "skewness");
    }

    // The mean of the values lies within 4 x (their sample SD / sqrt(count)) of expected.
    private static void AssertWithinFourStandardErrors(double[] values, double expected, string what)
    {
        var mean = values.Average();
        var sumOfSquares = values.Sum(v => (v - mean) * (v - mean));
        var standardError = Math.Sqrt(sumOfSquares / (values.Length - 1)) / Math.Sqrt(values.Length);
        Math.Abs(mean - expected).ShouldBeLessThanOrEqualTo(4 * standardError, $"{what}: {mean:R} against {expected:R}");
    }

    // The golden-margin precondition for Binomial and Poisson: no base uniform any replicate uses
    // lies within 1e-9 of a CDF step, so every observation is the same on every platform.
    private static void AssertNoUniformAtCdfStep(Lab03Run run, DiscreteDistribution distribution)
    {
        var steps = Enumerable.Range(0, distribution.DisplayRange.Upper + 50).Select(distribution.Cdf).ToArray();
        for (var r = 0; r < run.Replicates; r++)
        {
            var u = BaseUniforms(run.Seed, r, run.Observations);
            for (var j = 0; j < u.Length; j++)
            {
                foreach (var step in steps)
                {
                    if (Math.Abs(u[j] - step) <= 1e-9)
                    {
                        Math.Abs(u[j] - step).ShouldBeGreaterThan(1e-9, $"U_({r},{j}) = {u[j]:R} is at a CDF step {step:R}");
                    }
                }
            }
        }
    }

    private static void AssertGolden(double actual, double expected, bool exact, string what)
    {
        if (exact)
        {
            Bits(actual).ShouldBe(Bits(expected), $"{what}: {actual:R} against {expected:R}");
        }
        else
        {
            actual.ShouldBe(expected, Relative(expected), what);
        }
    }

    private static void AssertGoldenEstimate(Estimate actual, Estimate expected, string what)
    {
        actual.IsDefined.ShouldBe(expected.IsDefined, what);
        if (expected.IsDefined)
        {
            actual.Value.ShouldBe(expected.Value, Relative(expected.Value), what);
        }
        else
        {
            actual.Reason.ShouldBe(expected.Reason, what);
        }
    }

    private static Estimate D(double value) => Estimate.Of(value);

    private static Estimate Needs(int count) => Estimate.Undefined(new NeedsAtLeastObservations(count));

    // One golden run: Z at r = 0, 1 and 3 999, and at n = 5 the observations (1, 1) and (3 999, 4).
    private sealed record GoldenRun(double Z0, double Z1, double Z3999, double? Observation11, double? Observation39994, GoldenAt[] At);

    // The histogram's counts, below and above, and Z's moments, at progress P.
    private sealed record GoldenAt(int P, long[] Counts, long Below, long Above, Estimate Mean, Estimate StandardDeviation, Estimate Skewness, Estimate ExcessKurtosis);

    // Engine v1, seed 3f9a01c2, each source's defaults at R = 4 000: generated once by this
    // implementation and pinned (spec Q-013).
    private static GoldenRun GoldenOf(Lab03Distribution distribution, int observations) =>
        (distribution, observations) switch
        {
            (Lab03Distribution.Normal, 1) => new GoldenRun(
                0.14293740463191393, 0.508034528884083, 3.6860822712203714,
                null, null,
                [
                    new GoldenAt(1, [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0], 0, 0,
                        D(0.14293740463191393), Needs(2), Needs(3), Needs(4)),
                    new GoldenAt(2, [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0], 0, 0,
                        D(0.32548596675799846), D(0.25816265235041624), Needs(3), Needs(4)),
                    new GoldenAt(1_000, [0, 0, 0, 0, 0, 0, 1, 3, 5, 9, 22, 14, 24, 34, 46, 61, 54, 64, 71, 91, 84, 85, 68, 54, 62, 35, 31, 22, 22, 15, 13, 2, 5, 1, 0, 2, 0, 0, 0, 0], 0, 0,
                        D(0.0033206618925941444), D(0.9824126757687905), D(0.06663155080915788), D(-0.16712242452610074)),
                    new GoldenAt(4_000, [0, 1, 0, 2, 3, 3, 10, 11, 10, 46, 68, 77, 98, 121, 176, 212, 239, 274, 291, 340, 339, 310, 287, 247, 217, 181, 125, 90, 72, 57, 43, 19, 18, 6, 1, 4, 0, 0, 2, 0], 0, 0,
                        D(0.002402982104850605), D(0.9915020786918297), D(-0.013835015801711637), D(0.007855801758161493)),
                ]),
            (Lab03Distribution.Normal, 5) => new GoldenRun(
                0.11350001569632488, 0.35983646620435356, 2.63872156478173,
                1.3841095285930085, 2.170465426017736,
                [
                    new GoldenAt(1, [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0], 0, 0,
                        D(0.11350001569632488), Needs(2), Needs(3), Needs(4)),
                    new GoldenAt(2, [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0], 0, 0,
                        D(0.23666824095033923), D(0.17418617460765143), Needs(3), Needs(4)),
                    new GoldenAt(1_000, [0, 0, 0, 0, 1, 1, 1, 9, 5, 11, 11, 21, 24, 32, 51, 52, 74, 77, 65, 80, 96, 69, 54, 73, 44, 41, 36, 25, 11, 15, 8, 3, 4, 4, 2, 0, 0, 0, 0, 0], 0, 0,
                        D(-0.04481687879278453), D(0.9940629274730719), D(0.02980225272298505), D(-0.008138772136812336)),
                    new GoldenAt(4_000, [0, 0, 0, 2, 5, 7, 5, 19, 19, 29, 52, 80, 98, 148, 170, 204, 260, 283, 305, 323, 336, 293, 267, 272, 208, 164, 139, 97, 65, 69, 35, 15, 10, 12, 5, 2, 2, 0, 0, 0], 0, 0,
                        D(-0.005934815269619919), D(0.9913951708249334), D(-0.009805037466922), D(-0.0014229267643729151)),
                ]),
            (Lab03Distribution.Uniform, 1) => new GoldenRun(
                0.1968655577436233, 0.6730244919322177, 1.7316563628616328,
                null, null,
                [
                    new GoldenAt(1, [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0], 0, 0,
                        D(0.1968655577436233), Needs(2), Needs(3), Needs(4)),
                    new GoldenAt(2, [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0], 0, 0,
                        D(0.4349450248379205), D(0.3366952112873141), Needs(3), Needs(4)),
                    new GoldenAt(1_000, [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 40, 52, 59, 67, 50, 56, 57, 47, 71, 57, 66, 57, 62, 52, 61, 51, 54, 41, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0], 0, 0,
                        D(-0.0008935473431694968), D(0.9928494416745123), D(0.0009021119036512049), D(-1.1730849038359774)),
                    new GoldenAt(4_000, [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 160, 228, 218, 229, 216, 240, 226, 204, 261, 240, 240, 240, 234, 234, 230, 238, 202, 160, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0], 0, 0,
                        D(0.004374739119464367), D(0.9931131491186134), D(-0.01746097419193477), D(-1.1749757872347373)),
                ]),
            (Lab03Distribution.Uniform, 5) => new GoldenRun(
                0.2423330123573078, 0.32163523703854263, 1.6474929660118467,
                0.9168375401443304, 0.9850141974671046,
                [
                    new GoldenAt(1, [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0], 0, 0,
                        D(0.2423330123573078), Needs(2), Needs(3), Needs(4)),
                    new GoldenAt(2, [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0], 0, 0,
                        D(0.2819841246979252), D(0.05607514083528034), Needs(3), Needs(4)),
                    new GoldenAt(1_000, [0, 0, 0, 0, 0, 1, 2, 5, 11, 7, 13, 19, 25, 43, 44, 70, 64, 66, 81, 73, 87, 70, 53, 54, 62, 44, 33, 26, 16, 9, 9, 5, 7, 1, 0, 0, 0, 0, 0, 0], 0, 0,
                        D(-0.05603757318928618), D(0.9975488634057986), D(0.03196453845897478), D(-0.19901637458578933)),
                    new GoldenAt(4_000, [0, 0, 0, 0, 1, 5, 9, 15, 22, 28, 55, 81, 121, 150, 180, 227, 226, 266, 328, 298, 326, 295, 259, 246, 224, 177, 136, 114, 77, 50, 42, 22, 11, 5, 4, 0, 0, 0, 0, 0], 0, 0,
                        D(-0.011604815254677272), D(0.9926460610440929), D(-0.011087895505848457), D(-0.2548962719681831)),
                ]),
            (Lab03Distribution.Exponential, 1) => new GoldenRun(
                -0.18619773278868812, 0.18510340906821554, 8.080484911471283,
                null, null,
                [
                    new GoldenAt(1, [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0], 0, 0,
                        D(-0.18619773278868812), Needs(2), Needs(3), Needs(4)),
                    new GoldenAt(2, [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0], 0, 0,
                        D(-0.0005471618602362893), D(0.26254955526932483), Needs(3), Needs(4)),
                    new GoldenAt(1_000, [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 179, 150, 111, 110, 88, 68, 52, 44, 45, 23, 23, 16, 14, 10, 10, 10, 11, 6, 7, 5, 6, 3, 0, 1, 4], 0, 4,
                        D(-0.005274473835356882), D(0.9871604542185092), D(1.8900517030026733), D(4.72837263955902)),
                    new GoldenAt(4_000, [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 704, 601, 459, 424, 357, 262, 214, 183, 148, 120, 109, 72, 53, 49, 43, 33, 29, 23, 25, 22, 18, 9, 7, 5, 6], 0, 25,
                        D(-0.0034743782921061906), D(0.9868248578611891), D(1.9912053447544062), D(5.978272332069115)),
                ]),
            (Lab03Distribution.Exponential, 5) => new GoldenRun(
                0.17005762989012124, 0.043904886822037484, 5.364606772319839,
                2.4869592366357915, 4.200652023898794,
                [
                    new GoldenAt(1, [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0], 0, 0,
                        D(0.17005762989012124), Needs(2), Needs(3), Needs(4)),
                    new GoldenAt(2, [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0], 0, 0,
                        D(0.10698125835607936), D(0.08920346008872626), Needs(3), Needs(4)),
                    new GoldenAt(1_000, [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 4, 16, 22, 43, 63, 86, 79, 100, 85, 76, 82, 58, 54, 45, 42, 31, 26, 18, 25, 9, 7, 5, 5, 5, 7, 1, 2, 2, 0, 1], 0, 1,
                        D(-0.03670246307245602), D(0.9871641347838637), D(0.8609840403517446), D(0.8705933290167407)),
                    new GoldenAt(4_000, [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 18, 44, 94, 188, 234, 330, 311, 349, 342, 321, 308, 291, 217, 174, 173, 143, 100, 80, 82, 52, 28, 26, 23, 16, 19, 11, 11, 6, 1, 1], 0, 7,
                        D(-0.005154282459230774), D(0.993541094997827), D(0.8761121035404041), D(1.104265160922387)),
                ]),
            (Lab03Distribution.Binomial, 1) => new GoldenRun(
                0, 0.48795003647426666, 3.9036002917941333,
                null, null,
                [
                    new GoldenAt(1, [0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0], 0, 0,
                        D(0), Needs(2), Needs(3), Needs(4)),
                    new GoldenAt(2, [0, 0, 0, 0, 0, 0, 1, 1, 0, 0, 0, 0, 0, 0, 0], 0, 0,
                        D(0.24397501823713333), D(0.3450327796711772), Needs(3), Needs(4)),
                    new GoldenAt(1_000, [0, 4, 33, 61, 142, 163, 209, 162, 114, 56, 40, 13, 1, 2, 0], 0, 0,
                        D(0.01024695076595959), D(0.991954743074273), D(0.22144861887451003), D(-0.11147273145166565)),
                    new GoldenAt(4_000, [4, 25, 121, 269, 519, 685, 811, 658, 478, 233, 132, 48, 11, 4, 2], 0, 0,
                        D(0.0034156502553199324), D(0.9937288927938702), D(0.17214366892294825), D(-0.011576428950961016)),
                ]),
            (Lab03Distribution.Binomial, 5) => new GoldenRun(
                0, 0.2182178902359924, 2.836832573067901,
                9, 11,
                [
                    new GoldenAt(1, [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0], 0, 0,
                        D(0), Needs(2), Needs(3), Needs(4)),
                    new GoldenAt(2, [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0], 0, 0,
                        D(0.1091089451179962), D(0.1543033499620919), Needs(3), Needs(4)),
                    new GoldenAt(1_000, [0, 0, 0, 0, 1, 0, 5, 6, 9, 11, 22, 21, 41, 57, 64, 82, 75, 94, 82, 76, 78, 75, 52, 41, 47, 14, 15, 11, 8, 3, 7, 3, 0, 0, 0, 0, 0], 0, 0,
                        D(-0.04888080741286228), D(0.9934199838017136), D(0.0913655074701268), D(-0.016301638665279783)),
                    new GoldenAt(4_000, [0, 0, 0, 1, 3, 4, 16, 16, 21, 49, 77, 104, 170, 206, 233, 291, 308, 376, 335, 344, 281, 311, 219, 185, 143, 101, 79, 47, 37, 14, 14, 10, 0, 2, 2, 1, 0], 0, 0,
                        D(-0.008619606664321705), D(0.9926422838684382), D(0.08131913678682853), D(-0.011820769110943166)),
                ]),
            (Lab03Distribution.Poisson, 1) => new GoldenRun(
                0, 0.5, 4.5,
                null, null,
                [
                    new GoldenAt(1, [0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0], 0, 0,
                        D(0), Needs(2), Needs(3), Needs(4)),
                    new GoldenAt(2, [0, 0, 0, 0, 1, 1, 0, 0, 0, 0, 0, 0, 0], 0, 0,
                        D(0.25), D(0.3535533905932738), Needs(3), Needs(4)),
                    new GoldenAt(1_000, [13, 74, 153, 182, 215, 149, 107, 48, 38, 14, 4, 2, 1], 0, 0,
                        D(0.006500000000000017), D(0.9930729801701097), D(0.5319532105017049), D(0.22931852307753028)),
                    new GoldenAt(4_000, [70, 300, 569, 748, 840, 625, 429, 211, 125, 53, 22, 5, 1], 0, 2,
                        D(0.00099999999999997), D(0.9898201533531205), D(0.4786283587166528), D(0.24910554129924134)),
                ]),
            (Lab03Distribution.Poisson, 5) => new GoldenRun(
                0, 0.22360679774997896, 3.1304951684997055,
                7, 9,
                [
                    new GoldenAt(1, [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0], 0, 0,
                        D(0), Needs(2), Needs(3), Needs(4)),
                    new GoldenAt(2, [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0], 0, 0,
                        D(0.11180339887498948), D(0.15811388300841897), Needs(3), Needs(4)),
                    new GoldenAt(1_000, [0, 0, 0, 0, 1, 2, 5, 10, 6, 20, 21, 38, 59, 64, 90, 87, 93, 95, 69, 74, 78, 41, 41, 39, 20, 12, 15, 7, 5, 1, 4, 3, 0, 0, 0], 0, 0,
                        D(-0.047628247920745506), D(0.9944196400013527), D(0.23826876783375683), D(0.13684347217415385)),
                    new GoldenAt(4_000, [0, 0, 0, 0, 4, 7, 16, 23, 33, 74, 85, 178, 207, 257, 311, 331, 371, 358, 336, 290, 305, 196, 181, 142, 92, 69, 60, 27, 20, 7, 9, 6, 1, 3, 1], 0, 0,
                        D(-0.008944271909999107), D(0.9912192637894144), D(0.20348832262166114), D(0.05585766836813778)),
                ]),
            _ => throw new ArgumentOutOfRangeException(nameof(distribution)),
        };

    // ---- Helpers ----

    private static void AssertTheoryEqual(Lab03Theory expected, Lab03Theory actual)
    {
        Bits(actual.ZMean).ShouldBe(Bits(expected.ZMean), "Z mean");
        Bits(actual.ZStandardDeviation).ShouldBe(Bits(expected.ZStandardDeviation), "Z sd");
        Bits(actual.ZSkewness).ShouldBe(Bits(expected.ZSkewness), "Z skewness");
        Bits(actual.ZExcessKurtosis).ShouldBe(Bits(expected.ZExcessKurtosis), "Z kurtosis");
        Bits(actual.SourceMean).ShouldBe(Bits(expected.SourceMean), "source mean");
        Bits(actual.SourceStandardDeviation).ShouldBe(Bits(expected.SourceStandardDeviation), "source sd");
        Bits(actual.SourceSkewness).ShouldBe(Bits(expected.SourceSkewness), "source skewness");
        Bits(actual.SourceExcessKurtosis).ShouldBe(Bits(expected.SourceExcessKurtosis), "source kurtosis");
        Bits(actual.MeanStandardError).ShouldBe(Bits(expected.MeanStandardError), "standard error");
        actual.Continuous?.GetType().ShouldBe(expected.Continuous?.GetType());
        actual.Discrete?.GetType().ShouldBe(expected.Discrete?.GetType());
        (actual.Continuous is null).ShouldBe(expected.Continuous is null);
        (actual.Discrete is null).ShouldBe(expected.Discrete is null);
    }

    // Every value of two snapshots, bitwise, with their progress and prefix.
    private static void AssertSnapshotEqual(Lab03Snapshot expected, Lab03Snapshot actual)
    {
        actual.Progress.ShouldBe(expected.Progress);
        actual.Prefix.ShouldBe(expected.Prefix);
        actual.IsProvisional.ShouldBe(expected.IsProvisional);
        AssertValuesEqual(expected, actual);
    }

    // Every value of two snapshots, bitwise, whatever their progress.
    private static void AssertValuesEqual(Lab03Snapshot expected, Lab03Snapshot actual)
    {
        actual.Bins.ShouldBe(expected.Bins);
        var e = expected.Histogram;
        var a = actual.Histogram;
        a.Counts.ToArray().ShouldBe(e.Counts.ToArray(), "counts");
        for (var i = 0; i <= e.Counts.Length; i++)
        {
            Bits(a.Edge(i)).ShouldBe(Bits(e.Edge(i)), $"edge {i}");
        }

        a.Below.ShouldBe(e.Below, "below");
        a.Above.ShouldBe(e.Above, "above");
        a.Total.ShouldBe(e.Total, "total");
        AssertMomentsEqual(expected.Z, actual.Z, "Z");
        AssertMomentsEqual(expected.RawMeans, actual.RawMeans, "raw means");
        AssertTheoryEqual(expected.Theory, actual.Theory);
    }

    private static void AssertMomentsEqual(Lab03Moments expected, Lab03Moments actual, string what)
    {
        AssertEstimateEqual(expected.Mean, actual.Mean, $"{what}: mean");
        AssertEstimateEqual(expected.StandardDeviation, actual.StandardDeviation, $"{what}: sd");
        AssertEstimateEqual(expected.Skewness, actual.Skewness, $"{what}: skewness");
        AssertEstimateEqual(expected.ExcessKurtosis, actual.ExcessKurtosis, $"{what}: kurtosis");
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

    private static long Bits(Estimate estimate) => BitConverter.DoubleToInt64Bits(estimate.Value);

    private static long Bits(double value) => BitConverter.DoubleToInt64Bits(value);

    // The run's inputs, Ready and every Z it reports, bitwise.
    private static (Lab03Parameters Parameters, Seed Seed, int Ready, int Max, long[] Z) Values(Lab03Run run) =>
        (run.Parameters, run.Seed, run.Ready, run.Max, Enumerable.Range(0, run.Ready).Select(r => Bits(run.Z(r))).ToArray());

    private static void AssertUnchanged((Lab03Parameters Parameters, Seed Seed, int Ready, int Max, long[] Z) expected, Lab03Run run)
    {
        var actual = Values(run);
        actual.Parameters.ShouldBe(expected.Parameters);
        actual.Seed.ShouldBe(expected.Seed);
        actual.Ready.ShouldBe(expected.Ready);
        actual.Max.ShouldBe(expected.Max);
        actual.Z.ShouldBe(expected.Z);
        run.Bins.ShouldBe(Lab03Bins.For(expected.Parameters));
    }

    // The same inputs, Ready, every Z and every observation, bitwise.
    private static void AssertSameValues(Lab03Run expected, Lab03Run actual)
    {
        actual.Parameters.ShouldBe(expected.Parameters);
        actual.Seed.ShouldBe(expected.Seed);
        actual.Ready.ShouldBe(expected.Ready);
        actual.Bins.ShouldBe(expected.Bins);
        for (var r = 0; r < expected.Ready; r++)
        {
            if (Bits(actual.Z(r)) != Bits(expected.Z(r)))
            {
                actual.Z(r).ShouldBe(expected.Z(r), $"Z_{r}");
            }

            for (var j = 0; j < expected.Observations; j++)
            {
                if (actual.Observation(r, j) != expected.Observation(r, j))
                {
                    actual.Observation(r, j).ShouldBe(expected.Observation(r, j), $"X_({r},{j})");
                }
            }
        }
    }

    private static double[][] Observations(Lab03Run run) =>
        Enumerable.Range(0, run.Replicates)
            .Select(r => Enumerable.Range(0, run.Observations).Select(j => run.Observation(r, j)).ToArray())
            .ToArray();

    private static double[] BaseUniforms(Seed seed, int r, int count)
    {
        var generator = new Xoshiro256StarStar(StreamKey.Item(StreamKey.Base(seed, "lab03", "obs"), (ulong)r));
        var u = new double[count];
        for (var j = 0; j < count; j++)
        {
            u[j] = generator.NextUniform();
        }

        return u;
    }

    // The engine v1 transform of one base uniform, through the catalogue types.
    private static Func<double, double> Reference(Lab03Parameters p) =>
        p.Distribution switch
        {
            Lab03Distribution.Normal => new NormalDistribution(p.Mu, p.Sigma).FromUniform,
            Lab03Distribution.Uniform => new UniformDistribution(p.A, p.B).FromUniform,
            Lab03Distribution.Exponential => new ExponentialDistribution(p.ExponentialRate).FromUniform,
            Lab03Distribution.Binomial => u => new BinomialDistribution(p.Trials, p.Probability).FromUniform(u),
            _ => u => new PoissonDistribution(p.PoissonRate).FromUniform(u),
        };

    // Doc 04's catalogue formulas for mean, variance, skewness and excess kurtosis.
    private static (double Mean, double Variance, double Skewness, double ExcessKurtosis) CatalogueOf(Lab03Parameters p) =>
        p.Distribution switch
        {
            Lab03Distribution.Normal => (p.Mu, p.Sigma * p.Sigma, 0, 0),
            Lab03Distribution.Uniform => ((p.A + p.B) / 2, (p.B - p.A) * (p.B - p.A) / 12, 0, -6.0 / 5),
            Lab03Distribution.Exponential => (1 / p.ExponentialRate, 1 / (p.ExponentialRate * p.ExponentialRate), 2, 6),
            Lab03Distribution.Binomial => (
                p.Trials * p.Probability,
                p.Trials * p.Probability * (1 - p.Probability),
                (1 - 2 * p.Probability) / Math.Sqrt(p.Trials * p.Probability * (1 - p.Probability)),
                (1 - 6 * p.Probability * (1 - p.Probability)) / (p.Trials * p.Probability * (1 - p.Probability))),
            _ => (p.PoissonRate, p.PoissonRate, 1 / Math.Sqrt(p.PoissonRate), 1 / p.PoissonRate),
        };

    // Another distribution than the given one.
    private static Lab03Distribution Other(Lab03Distribution distribution) =>
        distribution == Lab03Distribution.Normal ? Lab03Distribution.Poisson : Lab03Distribution.Normal;

    // The same distribution with a different model.
    private static Lab03Parameters ModelChanged(Lab03Parameters p) =>
        p.Distribution switch
        {
            Lab03Distribution.Normal => p with { Mu = 2.5, Sigma = 0.3 },
            Lab03Distribution.Uniform => p with { A = -3, B = 7 },
            Lab03Distribution.Exponential => p with { ExponentialRate = 2.5 },
            Lab03Distribution.Binomial => p with { Trials = 40, Probability = 0.65 },
            _ => p with { PoissonRate = 9 },
        };

    // Neumaier's compensated sum, so the observation form loses nothing to the summation.
    private static double CompensatedSum(IEnumerable<double> values)
    {
        var sum = 0.0;
        var compensation = 0.0;
        foreach (var x in values)
        {
            var t = sum + x;
            compensation += Math.Abs(sum) >= Math.Abs(x) ? (sum - t) + x : (x - t) + sum;
            sum = t;
        }

        return sum + compensation;
    }

    private static long FloorDiv(long dividend, long divisor)
    {
        var quotient = dividend / divisor;
        if (dividend % divisor != 0 && (dividend < 0) != (divisor < 0))
        {
            quotient--;
        }

        return quotient;
    }

    // Relative 1e-12, or absolute 1e-12 near zero: whichever is the wider.
    private static double Relative(double expected) => Math.Max(1e-12 * Math.Abs(expected), 1e-12);
}
