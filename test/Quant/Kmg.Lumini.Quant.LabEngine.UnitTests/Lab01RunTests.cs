using Kmg.Lumini.Quant.LabEngine.Distributions;
using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

public class Lab01RunTests
{
    // The indexes whose observations the golden tests pin.
    private static readonly int[] PinnedIndexes = [0, 1, 2499, 4999];

    private static readonly Lab01Parameters Defaults = Lab01Parameters.From(Lab01.Definition.Defaults());

    public static TheoryData<Lab01Distribution> Distributions =>
    [
        Lab01Distribution.Normal,
        Lab01Distribution.Uniform,
        Lab01Distribution.Exponential,
        Lab01Distribution.Binomial,
        Lab01Distribution.Poisson,
    ];

    [Fact]
    public void Observation_UsesTheLab01ObsStreamFirstUniform()
    {
        foreach (var seed in new[] { Seed.Default, new Seed(0), new Seed(0xffffffff) })
        {
            var normal = new Lab01Run(Defaults, seed);
            var uniform = new Lab01Run(Defaults with { Distribution = Lab01Distribution.Uniform }, seed);

            foreach (var i in new[] { 0, 1, 17, 2_500, 4_999 })
            {
                var u = BaseUniform(seed, i);

                // mu 0, sigma 1 gives z exactly; a 0, b 1 gives u exactly.
                normal.Observation(i).ShouldBe(Normal.InverseCdf(u), $"seed {seed}, i = {i}");
                uniform.Observation(i).ShouldBe(u, $"seed {seed}, i = {i}");
            }
        }

        var run = new Lab01Run(Defaults, Seed.Default);
        Should.Throw<ArgumentOutOfRangeException>(() => run.Observation(-1)).ParamName.ShouldBe("i");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Observation(run.SampleSize)).ParamName.ShouldBe("i");
    }

    [Theory]
    [MemberData(nameof(Distributions))]
    public void Snapshot_EachDistributionDefault_MatchesPinnedV1GoldenValues(Lab01Distribution distribution)
    {
        var run = new Lab01Run(Defaults with { Distribution = distribution }, Seed.Default);
        var snapshot = run.Snapshot(run.SampleSize);
        AssertGoldenMargin(run, snapshot);

        var golden = GoldenOf(distribution);

        for (var j = 0; j < PinnedIndexes.Length; j++)
        {
            var expected = golden.Observations[j];
            var actual = run.Observation(PinnedIndexes[j]);
            if (snapshot.IsDiscrete)
            {
                actual.ShouldBe(expected, $"X_{PinnedIndexes[j]}");
            }
            else
            {
                actual.ShouldBe(expected, Relative(expected), $"X_{PinnedIndexes[j]}");
            }
        }

        if (snapshot.Continuous is { } histogram)
        {
            histogram.Edge(0).ShouldBe(golden.Lower, Relative(golden.Lower));
            histogram.Edge(histogram.Counts.Length).ShouldBe(golden.Upper, Relative(golden.Upper));
            histogram.Counts.ToArray().ShouldBe(golden.Counts);
            histogram.Below.ShouldBe(golden.Below);
            histogram.Above.ShouldBe(golden.Above);
        }
        else
        {
            var discrete = snapshot.Discrete.ShouldNotBeNull();
            snapshot.Theory.Discrete.ShouldNotBeNull().DisplayRange.ShouldBe(((int)golden.Lower, (int)golden.Upper));
            discrete.Counts.ToArray().ShouldBe(golden.Counts);
            discrete.Below.ShouldBe(golden.Below);
            discrete.Above.ShouldBe(golden.Above);
        }

        snapshot.Statistics.Count.ShouldBe(5_000);
        snapshot.Statistics.Mean.Value.ShouldBe(golden.Mean, Relative(golden.Mean));
        snapshot.Statistics.Variance.Value.ShouldBe(golden.Variance, Relative(golden.Variance));
    }

    [Fact]
    public void Snapshot_NormalAndExponentialDefaults_MatchTheSpike()
    {
        // The spike's Lab01 (branch spike/quant-lab-engine, spikes/quant-lab-engine/src/LabEngine/
        // Lab01.cs), Generate(0x3f9a01c2, 5000) then RecomputeCached(dist, mu 0, sigma 1,
        // lambda 1, 40 bins); its naive path gives the same values. Its bins are
        // floor((x - lo) / width) with the end at lo + 40 * width; the margin precondition makes
        // that agree with the engine's stored edges.
        var normal = new Lab01Run(Defaults, Seed.Default);
        var normalSnapshot = normal.Snapshot(5_000);
        AssertGoldenMargin(normal, normalSnapshot);
        AssertSpike(
            normal,
            normalSnapshot,
            lower: -3.090232306167813,
            width: 0.15451161530839067,
            below: 8,
            above: 6,
            mean: 0.005125129623314355,
            variance: 1.0018979066367208,
            counts:
            [
                4, 6, 6, 11, 18, 31, 36, 35, 68, 88, 107, 120, 148, 204, 189, 237, 274, 272, 305, 320,
                316, 284, 268, 283, 254, 227, 178, 144, 148, 109, 93, 69, 43, 29, 13, 15, 15, 12, 3, 4,
            ],
            observations: [-0.7201506700365061, -1.2208290872152807, 0.3295891991903921, 0.8871375035152022]);

        var exponential = new Lab01Run(Defaults with { Distribution = Lab01Distribution.Exponential }, Seed.Default);
        var exponentialSnapshot = exponential.Snapshot(5_000);
        AssertGoldenMargin(exponential, exponentialSnapshot);
        AssertSpike(
            exponential,
            exponentialSnapshot,
            lower: 0,
            width: 0.17269388197455343,
            below: 0,
            above: 6,
            mean: 1.0037334359600436,
            variance: 0.9916487599450481,
            counts:
            [
                807, 625, 560, 485, 410, 309, 289, 243, 204, 185, 139, 104, 92, 102, 76, 56, 57, 48, 34, 37,
                19, 22, 16, 7, 9, 8, 2, 7, 8, 6, 6, 6, 5, 3, 1, 0, 3, 1, 2, 1,
            ],
            observations: [0.2688159833544221, 0.11774282670942132, 0.9919436095517918, 1.6739634342962055]);
    }

    [Theory]
    [MemberData(nameof(Distributions))]
    public void Snapshot_ProgressZero_HasNoObservationsAndUndefinedStatistics(Lab01Distribution distribution)
    {
        var run = new Lab01Run(Defaults with { Distribution = distribution }, Seed.Default);

        var snapshot = run.Snapshot(0);

        snapshot.Progress.ShouldBe(0);
        snapshot.Statistics.Count.ShouldBe(0);
        snapshot.Statistics.Mean.IsDefined.ShouldBeFalse();
        snapshot.Statistics.Variance.IsDefined.ShouldBeFalse();
        snapshot.Recent.ShouldBeEmpty();
        if (snapshot.Continuous is { } histogram)
        {
            histogram.Total.ShouldBe(0);
            histogram.Counts.ToArray().ShouldAllBe(c => c == 0);
        }
        else
        {
            snapshot.Discrete.ShouldNotBeNull().Total.ShouldBe(0);
        }
    }

    [Fact]
    public void Snapshot_ProgressOutOfRange_Throws()
    {
        var run = new Lab01Run(Defaults with { SampleSize = 100 }, Seed.Default);

        Should.Throw<ArgumentOutOfRangeException>(() => run.Snapshot(-1)).ParamName.ShouldBe("progress");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Snapshot(101)).ParamName.ShouldBe("progress");
        Should.NotThrow(() => run.Snapshot(100));
    }

    [Fact]
    public void Snapshot_EachCall_ReturnsFreshObjects()
    {
        foreach (var distribution in new[] { Lab01Distribution.Normal, Lab01Distribution.Poisson })
        {
            var run = new Lab01Run(Defaults with { Distribution = distribution, SampleSize = 1_000 }, Seed.Default);

            var first = run.Snapshot(500);
            var second = run.Snapshot(500);

            first.ShouldNotBeSameAs(second);
            first.Statistics.ShouldNotBeSameAs(second.Statistics);
            first.Recent.ShouldNotBeSameAs(second.Recent);
            if (distribution == Lab01Distribution.Normal)
            {
                first.Continuous.ShouldNotBeSameAs(second.Continuous);
            }
            else
            {
                first.Discrete.ShouldNotBeSameAs(second.Discrete);
            }

            SnapshotAssert.Equal(first, second);

            // Changing what one snapshot holds leaves the other, and the run, untouched.
            first.Statistics.Add(1_000);
            first.Continuous?.Add(0);
            first.Discrete?.Add(0);
            second.Statistics.Count.ShouldBe(500);
            SnapshotAssert.Equal(second, run.Snapshot(500));
        }
    }

    [Theory]
    [MemberData(nameof(Distributions))]
    public void Snapshot_Counts_PlusBelowAndAbove_EqualProgress(Lab01Distribution distribution)
    {
        // Extreme parameters too, where the tails or the one-ulp overshoot of the Uniform count.
        var cases = new[]
        {
            Defaults with { Distribution = distribution },
            Defaults with { Distribution = distribution, Mu = -10, Sigma = 5, A = 9.99, B = 10, ExponentialRate = 5, Trials = 200, Probability = 0.99, PoissonRate = 50, Bins = 100 },
        };

        foreach (var parameters in cases)
        {
            var run = new Lab01Run(parameters, Seed.Default);
            foreach (var k in new[] { 0, 1, 7, 2_500, 5_000 })
            {
                var snapshot = run.Snapshot(k);
                long sum;
                if (snapshot.Continuous is { } histogram)
                {
                    sum = histogram.Counts.ToArray().Sum() + histogram.Below + histogram.Above;
                }
                else
                {
                    var discrete = snapshot.Discrete.ShouldNotBeNull();
                    sum = discrete.Counts.ToArray().Sum() + discrete.Below + discrete.Above;
                }

                sum.ShouldBe(k);
            }
        }
    }

    [Theory]
    [MemberData(nameof(Distributions))]
    public void Snapshot_FrequenciesAndShares_SumToOne(Lab01Distribution distribution)
    {
        var run = new Lab01Run(Defaults with { Distribution = distribution }, Seed.Default);

        foreach (var k in new[] { 1, 13, 5_000 })
        {
            var snapshot = run.Snapshot(k);
            double sum;
            if (snapshot.Continuous is { } histogram)
            {
                sum = histogram.BelowShare.Value + histogram.AboveShare.Value;
                for (var bin = 0; bin < histogram.Counts.Length; bin++)
                {
                    sum += histogram.Frequency(bin).Value;
                }
            }
            else
            {
                var discrete = snapshot.Discrete.ShouldNotBeNull();
                var (lower, upper) = snapshot.Theory.Discrete.ShouldNotBeNull().DisplayRange;
                sum = discrete.BelowShare.Value + discrete.AboveShare.Value;
                for (var x = lower; x <= upper; x++)
                {
                    sum += discrete.Mass(x).Value;
                }
            }

            sum.ShouldBe(1.0, 1e-12, $"k = {k}");
        }
    }

    [Theory]
    [InlineData(Lab01Distribution.Normal)]
    [InlineData(Lab01Distribution.Uniform)]
    [InlineData(Lab01Distribution.Exponential)]
    public void Snapshot_DensityTimesWidthsPlusShares_SumToOne(Lab01Distribution distribution)
    {
        var run = new Lab01Run(Defaults with { Distribution = distribution, Mu = 3, Sigma = 0.3, A = -2, B = 7, ExponentialRate = 2.5 }, Seed.Default);

        foreach (var k in new[] { 1, 13, 5_000 })
        {
            var histogram = run.Snapshot(k).Continuous.ShouldNotBeNull();
            var sum = histogram.BelowShare.Value + histogram.AboveShare.Value;
            for (var bin = 0; bin < histogram.Counts.Length; bin++)
            {
                sum += histogram.Density(bin).Value * (histogram.Edge(bin + 1) - histogram.Edge(bin));
            }

            sum.ShouldBe(1.0, 1e-12, $"k = {k}");
        }
    }

    [Theory]
    [InlineData(Lab01Distribution.Binomial)]
    [InlineData(Lab01Distribution.Poisson)]
    public void Snapshot_Discrete_HasDiscreteHistogramOverDisplayRange(Lab01Distribution distribution)
    {
        var run = new Lab01Run(Defaults with { Distribution = distribution, Trials = 50, Probability = 0.7, PoissonRate = 12.5 }, Seed.Default);

        var snapshot = run.Snapshot(run.SampleSize);

        snapshot.IsDiscrete.ShouldBeTrue();
        snapshot.Continuous.ShouldBeNull();
        var histogram = snapshot.Discrete.ShouldNotBeNull();
        DiscreteDistribution expected = distribution == Lab01Distribution.Binomial
            ? new BinomialDistribution(50, 0.7)
            : new PoissonDistribution(12.5);
        var (lower, upper) = expected.DisplayRange;
        histogram.Counts.Length.ShouldBe(upper - lower + 1);
        Should.NotThrow(() => histogram.Mass(lower));
        Should.NotThrow(() => histogram.Mass(upper));
        Should.Throw<ArgumentOutOfRangeException>(() => histogram.Mass(lower - 1));
        Should.Throw<ArgumentOutOfRangeException>(() => histogram.Mass(upper + 1));

        // Every observation is a whole number counted at its own bar, or below or above.
        var bars = new long[upper - lower + 1];
        long below = 0, above = 0;
        for (var i = 0; i < run.SampleSize; i++)
        {
            var x = run.Observation(i);
            x.ShouldBe(Math.Floor(x));
            if (x < lower)
            {
                below++;
            }
            else if (x > upper)
            {
                above++;
            }
            else
            {
                bars[(int)x - lower]++;
            }
        }

        histogram.Counts.ToArray().ShouldBe(bars);
        histogram.Below.ShouldBe(below);
        histogram.Above.ShouldBe(above);
    }

    [Fact]
    public void Update_MuChange_MovesEveryObservationByDeltaUpToRounding()
    {
        var before = Defaults with { Mu = -3, Sigma = 2.5, SampleSize = 100_000 };
        var run = new Lab01Run(before, Seed.Default);
        var x = Observations(run);

        run.Update(before with { Mu = 4.25 }, Seed.Default);

        const double delta = 4.25 - -3;
        for (var i = 0; i < x.Length; i++)
        {
            var moved = run.Observation(i);
            Math.Abs(moved - x[i] - delta).ShouldBeLessThanOrEqualTo(4 * Ulp(Math.Max(Math.Abs(x[i]), Math.Abs(moved))), $"i = {i}");
        }
    }

    [Fact]
    public void Update_SigmaChange_ScalesEveryDistanceFromMuUpToRounding()
    {
        const double mu = 1.5;
        var before = Defaults with { Mu = mu, Sigma = 1, SampleSize = 100_000 };
        var run = new Lab01Run(before, Seed.Default);
        var x = Observations(run);

        run.Update(before with { Sigma = 2.5 }, Seed.Default);

        const double ratio = 2.5 / 1;
        for (var i = 0; i < x.Length; i++)
        {
            var scaled = run.Observation(i);
            Math.Abs((scaled - mu) - (x[i] - mu) * ratio)
                .ShouldBeLessThanOrEqualTo(4 * Ulp(Math.Max(Math.Abs(x[i]), Math.Abs(scaled))), $"i = {i}");
        }
    }

    [Fact]
    public void Snapshot_DegenerateBinomial_IsExactWithZeroVariance()
    {
        foreach (var (probability, value) in new[] { (0.0, 0), (1.0, 20) })
        {
            var run = new Lab01Run(Defaults with { Distribution = Lab01Distribution.Binomial, Trials = 20, Probability = probability }, Seed.Default);

            var snapshot = run.Snapshot(run.SampleSize);

            for (var i = 0; i < run.SampleSize; i++)
            {
                run.Observation(i).ShouldBe(value);
            }

            snapshot.Statistics.Mean.Value.ShouldBe(value);
            snapshot.Statistics.Variance.Value.ShouldBe(0.0);
            var histogram = snapshot.Discrete.ShouldNotBeNull();
            histogram.Counts.ToArray().ShouldBe([5_000L]);
            histogram.Below.ShouldBe(0);
            histogram.Above.ShouldBe(0);
            snapshot.Theory.Mean.ShouldBe(value);
            snapshot.Theory.Variance.ShouldBe(0.0);
            snapshot.Theory.BelowRangeProbability.ShouldBe(0.0);
            snapshot.Theory.AboveRangeProbability.ShouldBe(0.0);
        }
    }

    [Theory]
    [MemberData(nameof(Distributions))]
    public void Snapshot_EachCatalogueDefault_MeanOfEstimatesOver200SeedsWithinFourStandardErrors(Lab01Distribution distribution)
    {
        const int seeds = 200;
        var parameters = Defaults with { Distribution = distribution, SampleSize = 1_000 };
        var run = new Lab01Run(parameters, new Seed(0));
        var means = new double[seeds];
        var variances = new double[seeds];
        for (var s = 0; s < seeds; s++)
        {
            run.Update(parameters, new Seed((uint)s));
            var statistics = run.Snapshot(1_000).Statistics;
            means[s] = statistics.Mean.Value;
            variances[s] = statistics.Variance.Value;
        }

        var theory = run.Snapshot(0).Theory;
        AssertWithinFourStandardErrors(means, theory.Mean, "sample mean");
        AssertWithinFourStandardErrors(variances, theory.Variance, "sample variance");
    }

    [Theory]
    [InlineData(0.1, 0.11)]
    [InlineData(9.99, 10.0)]
    [InlineData(-10.0, -9.99)]
    public void Snapshot_UniformAtMinGapWith100Bins_DoesNotThrow(double a, double b)
    {
        var parameters = Defaults with { Distribution = Lab01Distribution.Uniform, A = a, B = b, Bins = 100 };

        var run = new Lab01Run(parameters, Seed.Default);
        var snapshot = run.Snapshot(run.SampleSize);

        var histogram = snapshot.Continuous.ShouldNotBeNull();
        histogram.Counts.Length.ShouldBe(100);
        histogram.Total.ShouldBe(5_000);
    }

    [Fact]
    public void Snapshot_Recent_IsTheLastSixtyObservationsOldestFirst()
    {
        var run = new Lab01Run(Defaults with { SampleSize = 200 }, Seed.Default);

        foreach (var k in new[] { 1, 30, 59, 60, 61, 137, 200 })
        {
            var expected = Enumerable.Range(k - Math.Min(60, k), Math.Min(60, k)).Select(run.Observation).ToArray();

            run.Snapshot(k).Recent.ToArray().ShouldBe(expected, $"k = {k}");
        }
    }

    [Fact]
    public void Snapshot_Theory_MatchesTheCatalogue()
    {
        var normal = Theory(Defaults with { Mu = 2, Sigma = 3 });
        normal.Mean.ShouldBe(2);
        normal.Variance.ShouldBe(9);
        normal.BelowRangeProbability.ShouldBe(0.001);
        normal.AboveRangeProbability.ShouldBe(0.001);
        normal.Continuous.ShouldBeOfType<NormalDistribution>().BinRange.ShouldBe(new NormalDistribution(2, 3).BinRange);
        normal.Discrete.ShouldBeNull();

        var uniform = Theory(Defaults with { Distribution = Lab01Distribution.Uniform, A = -2, B = 6 });
        uniform.Mean.ShouldBe(2);
        uniform.Variance.ShouldBe(64.0 / 12.0, 1e-12);
        uniform.BelowRangeProbability.ShouldBe(0);
        uniform.AboveRangeProbability.ShouldBe(0);
        uniform.Continuous.ShouldBeOfType<UniformDistribution>().BinRange.ShouldBe((-2.0, 6.0));

        var exponential = Theory(Defaults with { Distribution = Lab01Distribution.Exponential, ExponentialRate = 2 });
        exponential.Mean.ShouldBe(0.5);
        exponential.Variance.ShouldBe(0.25);
        exponential.BelowRangeProbability.ShouldBe(0);
        exponential.AboveRangeProbability.ShouldBe(0.001);
        exponential.Continuous.ShouldBeOfType<ExponentialDistribution>().BinRange.ShouldBe((0.0, -Math.Log(0.001) / 2));

        var binomial = Theory(Defaults with { Distribution = Lab01Distribution.Binomial, Trials = 10, Probability = 0.4 });
        var binomialReference = new BinomialDistribution(10, 0.4);
        binomial.Mean.ShouldBe(4, 1e-12);
        binomial.Variance.ShouldBe(2.4, 1e-12);
        binomial.BelowRangeProbability.ShouldBe(binomialReference.BelowRangeProbability);
        binomial.AboveRangeProbability.ShouldBe(binomialReference.AboveRangeProbability);
        binomial.Discrete.ShouldBeOfType<BinomialDistribution>().DisplayRange.ShouldBe(binomialReference.DisplayRange);
        binomial.Continuous.ShouldBeNull();

        var poisson = Theory(Defaults with { Distribution = Lab01Distribution.Poisson, PoissonRate = 3.5 });
        var poissonReference = new PoissonDistribution(3.5);
        poisson.Mean.ShouldBe(3.5);
        poisson.Variance.ShouldBe(3.5);
        poisson.BelowRangeProbability.ShouldBe(poissonReference.BelowRangeProbability);
        poisson.AboveRangeProbability.ShouldBe(poissonReference.AboveRangeProbability);
        poisson.Discrete.ShouldBeOfType<PoissonDistribution>().DisplayRange.ShouldBe(poissonReference.DisplayRange);
    }

    [Fact]
    public void Update_ModelChange_KeepsTheSameUniforms()
    {
        var run = new Lab01Run(Defaults with { SampleSize = 2_000 }, Seed.Default);

        run.Update(run.Parameters with { Mu = 1, Sigma = 2 }, Seed.Default);
        for (var i = 0; i < run.SampleSize; i++)
        {
            run.Observation(i).ShouldBe(1 + 2 * Normal.InverseCdf(BaseUniform(Seed.Default, i)));
        }

        run.Update(run.Parameters with { Distribution = Lab01Distribution.Exponential, ExponentialRate = 0.5 }, Seed.Default);
        run.Update(run.Parameters with { ExponentialRate = 3.25 }, Seed.Default);
        for (var i = 0; i < run.SampleSize; i++)
        {
            run.Observation(i).ShouldBe(-Math.Log(1 - BaseUniform(Seed.Default, i)) / 3.25);
        }

        run.Update(run.Parameters with { Distribution = Lab01Distribution.Binomial, Trials = 20, Probability = 0.3 }, Seed.Default);
        run.Update(run.Parameters with { Trials = 150, Probability = 0.85 }, Seed.Default);
        var binomial = new Binomial(150, 0.85);
        for (var i = 0; i < run.SampleSize; i++)
        {
            run.Observation(i).ShouldBe(binomial.InverseCdf(BaseUniform(Seed.Default, i)));
        }

        // A view change draws nothing new and moves no observation.
        var before = Observations(run);
        run.Update(run.Parameters with { Bins = 77, YAxis = Lab01YAxis.Frequency }, Seed.Default);
        Observations(run).ShouldBe(before);
    }

    [Theory]
    [MemberData(nameof(Distributions))]
    public void Update_SizeGrownThenShrunk_RestoresIdenticalSnapshots(Lab01Distribution distribution)
    {
        var parameters = Defaults with { Distribution = distribution, SampleSize = 1_000 };
        var run = new Lab01Run(parameters, Seed.Default);
        var original = run.Snapshot(1_000);
        var originalObservations = Observations(run);

        run.Update(parameters with { SampleSize = 3_000 }, Seed.Default);
        run.Update(parameters with { SampleSize = 1_000 }, Seed.Default);

        SnapshotAssert.Equal(original, run.Snapshot(1_000));
        Observations(run).ShouldBe(originalObservations);
    }

    [Theory]
    [MemberData(nameof(Distributions))]
    public void Update_SizeChange_LeavesRemainingItemsUnchanged(Lab01Distribution distribution)
    {
        var parameters = Defaults with { Distribution = distribution };
        var run = new Lab01Run(parameters, Seed.Default);
        var original = Observations(run);

        run.Update(parameters with { SampleSize = 2_000 }, Seed.Default);
        Observations(run).ShouldBe(original[..2_000]);

        run.Update(parameters with { SampleSize = 8_000 }, Seed.Default);
        var grown = Observations(run);
        grown[..5_000].ShouldBe(original);
        grown.ShouldBe(Observations(new Lab01Run(parameters with { SampleSize = 8_000 }, Seed.Default)));
    }

    [Fact]
    public void Update_DistributionSwitch_ReusesTheSameUniforms()
    {
        var run = new Lab01Run(Defaults with { SampleSize = 2_000 }, Seed.Default);
        var order = new[]
        {
            Lab01Distribution.Exponential,
            Lab01Distribution.Binomial,
            Lab01Distribution.Poisson,
            Lab01Distribution.Uniform,
            Lab01Distribution.Normal,
            Lab01Distribution.Poisson,
            Lab01Distribution.Exponential,
        };

        foreach (var distribution in order)
        {
            run.Update(run.Parameters with { Distribution = distribution }, Seed.Default);
            var reference = Reference(run.Parameters);

            for (var i = 0; i < run.SampleSize; i++)
            {
                run.Observation(i).ShouldBe(reference(BaseUniform(Seed.Default, i)), $"{distribution}, i = {i}");
            }
        }
    }

    [Fact]
    public void Update_AnySequenceOfChanges_EqualsNewRunWithFinalInputs()
    {
        var steps = new (Func<Lab01Parameters, Lab01Parameters> Change, Seed Seed)[]
        {
            (p => p with { Mu = 2.5 }, Seed.Default),
            (p => p with { SampleSize = 12_000 }, Seed.Default),
            (p => p with { Distribution = Lab01Distribution.Exponential }, new Seed(7)),
            (p => p with { SampleSize = 300, ExponentialRate = 4.5 }, new Seed(7)),
            (p => p with { Distribution = Lab01Distribution.Poisson, PoissonRate = 22 }, new Seed(7)),
            (p => p with { SampleSize = 9_000 }, Seed.Default),
            (p => p with { Distribution = Lab01Distribution.Normal, Sigma = 0.4, Bins = 13 }, Seed.Default),
            (p => p with { Distribution = Lab01Distribution.Uniform, A = -4, B = -3.5 }, new Seed(0xdeadbeef)),
            (p => p with { SampleSize = 1 }, new Seed(0xdeadbeef)),
            (p => p with { Distribution = Lab01Distribution.Binomial, Trials = 200, Probability = 0.02, SampleSize = 4_321 }, new Seed(0xdeadbeef)),
            (p => p with { Distribution = Lab01Distribution.Normal }, new Seed(1)),
            (p => p with { Distribution = Lab01Distribution.Exponential, SampleSize = 100_000 }, Seed.Default),
        };

        var run = new Lab01Run(Defaults, Seed.Default);
        foreach (var (change, seed) in steps)
        {
            var parameters = change(run.Parameters);
            run.Update(parameters, seed);

            var fresh = new Lab01Run(parameters, seed);
            run.SampleSize.ShouldBe(fresh.SampleSize);
            Observations(run).ShouldBe(Observations(fresh));
            foreach (var k in new[] { 0, 1, parameters.SampleSize / 2, parameters.SampleSize })
            {
                SnapshotAssert.Equal(fresh.Snapshot(k), run.Snapshot(k));
            }
        }
    }

    [Fact]
    public void Snapshot_ProgressVisitedInAnyOrder_EqualsDirectSnapshot()
    {
        foreach (var distribution in new[] { Lab01Distribution.Normal, Lab01Distribution.Binomial })
        {
            var parameters = Defaults with { Distribution = distribution };
            var run = new Lab01Run(parameters, Seed.Default);

            foreach (var k in new[] { 5_000, 10, 2_500, 0, 4_999, 1, 2_500, 61 })
            {
                SnapshotAssert.Equal(new Lab01Run(parameters, Seed.Default).Snapshot(k), run.Snapshot(k));
            }
        }
    }

    // ---- Spec Q-009: Fill, Retarget and checkpoint-based snapshots ----

    // The checkpoint interval of Lab01Run (a private constant there).
    private const int C = 1_000;

    private static readonly Seed OtherSeed = new(0x5eed_0001);

    [Theory]
    [MemberData(nameof(Distributions))]
    public void Fill_InChunksOfAnySize_EqualsUpdate(Lab01Distribution distribution)
    {
        var parameters = Defaults with { Distribution = distribution, SampleSize = 3_517 };
        var updated = new Lab01Run(parameters, Seed.Default);

        foreach (var chunk in new[] { 1, 7, 999, 1_000, 1_001, 2_500, int.MaxValue })
        {
            var run = Empty(parameters, Seed.Default);
            var calls = 0;
            while (!run.IsComplete)
            {
                var before = run.Ready;
                var ready = run.Fill(run.Max, chunk);
                ready.ShouldBe(run.Ready);
                (ready - before).ShouldBe((int)Math.Min(chunk, (long)run.Max - before), $"chunk {chunk}");
                calls++;
            }

            calls.ShouldBe((int)((parameters.SampleSize + (long)chunk - 1) / chunk), $"chunk {chunk}");
            Observations(run).ShouldBe(Observations(updated));
            foreach (var k in new[] { 0, 1, C - 1, C, C + 1, 2_000, 3_516, 3_517 })
            {
                SnapshotAssert.BitIdentical(updated.Snapshot(k), run.Snapshot(k));
            }
        }
    }

    [Fact]
    public void Fill_StopsAtTargetAndMaxItems_ReturnsReady()
    {
        var run = Empty(Defaults, Seed.Default);
        run.Ready.ShouldBe(0);
        run.Max.ShouldBe(5_000);
        run.IsComplete.ShouldBeFalse();

        run.Fill(500, 10_000).ShouldBe(500);
        run.Fill(400, 10_000).ShouldBe(500);
        run.Fill(5_000, 0).ShouldBe(500);
        run.Fill(5_000, 300).ShouldBe(800);
        run.Fill(2_000, 5_000).ShouldBe(2_000);
        run.Ready.ShouldBe(2_000);
        run.IsComplete.ShouldBeFalse();

        // The target is capped at Max, and maxItems near int.MaxValue does not overflow.
        run.Fill(int.MaxValue, int.MaxValue).ShouldBe(5_000);
        run.IsComplete.ShouldBeTrue();
        run.Fill(int.MaxValue, int.MaxValue).ShouldBe(5_000);
    }

    [Fact]
    public void Fill_NegativeArguments_Throw()
    {
        var run = Empty(Defaults, Seed.Default);
        run.Fill(1_200, 1_200);

        Should.Throw<ArgumentOutOfRangeException>(() => run.Fill(-1, 10)).ParamName.ShouldBe("target");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Fill(10, -1)).ParamName.ShouldBe("maxItems");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Fill(int.MinValue, int.MinValue));
        run.Ready.ShouldBe(1_200);
    }

    [Theory]
    [MemberData(nameof(Distributions))]
    public void Fill_FoldsAsItFills_SnapshotAtReadyNeedsNoRefold(Lab01Distribution distribution)
    {
        var parameters = Defaults with { Distribution = distribution };
        var fresh = new Lab01Run(parameters, Seed.Default);
        var run = Empty(parameters, Seed.Default);

        var folded = run.ItemsFolded;
        run.Fill(2_500, 2_500);
        (run.ItemsFolded - folded).ShouldBe(2_500);

        // At Ready: the accumulator itself, nothing added.
        folded = run.ItemsFolded;
        SnapshotAssert.BitIdentical(Naive(fresh, 2_500), run.Snapshot(2_500));
        run.ItemsFolded.ShouldBe(folded);

        // On a checkpoint: nothing added; just below Ready: from checkpoint 2 000.
        SnapshotAssert.BitIdentical(Naive(fresh, 2_000), run.Snapshot(2_000));
        run.ItemsFolded.ShouldBe(folded);
        SnapshotAssert.BitIdentical(Naive(fresh, 2_499), run.Snapshot(2_499));
        (run.ItemsFolded - folded).ShouldBe(499);

        folded = run.ItemsFolded;
        run.Fill(run.Max, int.MaxValue);
        (run.ItemsFolded - folded).ShouldBe(2_500);
        folded = run.ItemsFolded;
        SnapshotAssert.BitIdentical(Naive(fresh, 5_000), run.Snapshot(5_000));
        run.ItemsFolded.ShouldBe(folded);
    }

    [Fact]
    public void Ready_AfterShrink_IsAtMostSampleSize()
    {
        var run = new Lab01Run(Defaults, Seed.Default);
        run.Retarget(Defaults with { SampleSize = 2_345 }, Seed.Default);
        run.Ready.ShouldBe(2_345);
        run.IsComplete.ShouldBeTrue();
        SnapshotAssert.BitIdentical(Naive(new Lab01Run(Defaults with { SampleSize = 2_345 }, Seed.Default), 2_345), run.Snapshot(2_345));

        // A shrink below a partial prefix keeps the prefix below the new size only.
        run = Empty(Defaults, Seed.Default);
        run.Fill(3_000, 3_000);
        run.Retarget(Defaults with { SampleSize = 1_200 }, Seed.Default);
        run.Ready.ShouldBe(1_200);
        run.Retarget(Defaults with { SampleSize = 4_000 }, Seed.Default);
        run.Ready.ShouldBe(1_200);
        run.Fill(run.Max, int.MaxValue).ShouldBe(4_000);
        var fresh = new Lab01Run(Defaults with { SampleSize = 4_000 }, Seed.Default);
        foreach (var k in new[] { 1_200, 2_999, 4_000 })
        {
            SnapshotAssert.BitIdentical(Naive(fresh, k), run.Snapshot(k));
        }
    }

    [Fact]
    public void Retarget_DoesNotFill_ReadyIsKeptPrefix()
    {
        var run = new Lab01Run(Defaults, Seed.Default);
        var folded = run.ItemsFolded;

        run.Retarget(Defaults with { SampleSize = 8_000 }, Seed.Default);
        run.Ready.ShouldBe(5_000);
        run.Max.ShouldBe(8_000);
        run.IsComplete.ShouldBeFalse();
        run.ItemsFolded.ShouldBe(folded);
        SnapshotAssert.BitIdentical(Naive(new Lab01Run(Defaults with { SampleSize = 8_000 }, Seed.Default), 5_000), run.Snapshot(5_000));

        // A view change keeps everything; so does a bin count change of a discrete distribution.
        run.Retarget(run.Parameters with { YAxis = Lab01YAxis.Frequency }, Seed.Default);
        run.Ready.ShouldBe(5_000);
        var poisson = new Lab01Run(Defaults with { Distribution = Lab01Distribution.Poisson }, Seed.Default);
        poisson.Retarget(poisson.Parameters with { Bins = 77, SampleSize = 6_000 }, Seed.Default);
        poisson.Ready.ShouldBe(5_000);
    }

    [Fact]
    public void Retarget_ModelChange_ResetsReadyToZero()
    {
        var changes = new (Func<Lab01Parameters, Lab01Parameters> Change, Seed Seed)[]
        {
            (p => p, OtherSeed),
            (p => p with { Mu = 1.5 }, Seed.Default),
            (p => p with { Distribution = Lab01Distribution.Exponential }, Seed.Default),
            (p => p with { Bins = 77 }, Seed.Default),
        };

        foreach (var (change, seed) in changes)
        {
            var run = new Lab01Run(Defaults, Seed.Default);
            var parameters = change(Defaults);
            run.Retarget(parameters, seed);

            run.Ready.ShouldBe(0);
            run.IsComplete.ShouldBeFalse();
            Should.Throw<InvalidOperationException>(() => run.Snapshot(1));
            var fresh = new Lab01Run(parameters, seed);
            SnapshotAssert.BitIdentical(Naive(fresh, 0), run.Snapshot(0));
            run.Fill(run.Max, int.MaxValue);
            SnapshotAssert.BitIdentical(Naive(fresh, 5_000), run.Snapshot(5_000));
        }
    }

    [Theory]
    [MemberData(nameof(Distributions))]
    public void Retarget_DuringPartialFill_SupersedesOldInputs(Lab01Distribution distribution)
    {
        var start = Defaults with { Distribution = distribution };
        var changes = new (Lab01Parameters Parameters, Seed Seed)[]
        {
            (start, OtherSeed),
            (start with { Distribution = distribution == Lab01Distribution.Normal ? Lab01Distribution.Uniform : Lab01Distribution.Normal }, Seed.Default),
            (start with { Mu = 2, Sigma = 3, A = -1, B = 4, ExponentialRate = 2.5, Trials = 40, Probability = 0.7, PoissonRate = 9 }, Seed.Default),
            (start with { SampleSize = 1_500 }, Seed.Default),
            (start with { SampleSize = 9_000 }, Seed.Default),
        };

        foreach (var (parameters, seed) in changes)
        {
            var run = Empty(start, Seed.Default);
            run.Fill(2_500, 2_500);
            run.Retarget(parameters, seed);
            run.Ready.ShouldBeLessThanOrEqualTo(Math.Min(2_500, parameters.SampleSize));

            // Any snapshot, at any step of the remaining fill, shows the new inputs only.
            var fresh = new Lab01Run(parameters, seed);
            SnapshotAssert.BitIdentical(Naive(fresh, run.Ready), run.Snapshot(run.Ready));
            while (!run.IsComplete)
            {
                run.Fill(run.Max, 1_234);
                SnapshotAssert.BitIdentical(Naive(fresh, run.Ready), run.Snapshot(run.Ready));
            }

            Observations(run).ShouldBe(Observations(fresh));
            SnapshotAssert.BitIdentical(Naive(fresh, run.Max / 2), run.Snapshot(run.Max / 2));
        }
    }

    [Fact]
    public void Retarget_InvalidParameters_ThrowsAndLeavesRunUnchanged()
    {
        var run = Empty(Defaults, Seed.Default);
        run.Fill(2_500, 2_500);
        var before = run.Snapshot(2_500);
        var observations = Observations(run);

        Should.Throw<ArgumentException>(() => run.Retarget(Defaults with { Sigma = -1 }, OtherSeed));
        Should.Throw<ArgumentException>(() => run.Retarget(Defaults with { SampleSize = 0, Mu = 3 }, Seed.Default));
        Should.Throw<ArgumentNullException>(() => run.Retarget(null!, Seed.Default));

        run.Parameters.ShouldBe(Defaults);
        run.Seed.ShouldBe(Seed.Default);
        run.SampleSize.ShouldBe(5_000);
        run.Ready.ShouldBe(2_500);
        Observations(run)[..2_500].ShouldBe(observations[..2_500]);
        SnapshotAssert.BitIdentical(before, run.Snapshot(2_500));

        run.Fill(run.Max, int.MaxValue);
        SnapshotAssert.BitIdentical(Naive(new Lab01Run(Defaults, Seed.Default), 5_000), run.Snapshot(5_000));
    }

    [Fact]
    public void Snapshot_BeyondReady_ThrowsInvalidOperation()
    {
        var run = Empty(Defaults, Seed.Default);
        Should.Throw<InvalidOperationException>(() => run.Snapshot(1));

        run.Fill(1_500, 1_500);
        Should.Throw<InvalidOperationException>(() => run.Snapshot(1_501));
        Should.Throw<InvalidOperationException>(() => run.Snapshot(5_000));
        Should.NotThrow(() => run.Snapshot(1_500));
    }

    [Fact]
    public void Snapshot_BeyondSampleSize_StillThrowsArgumentOutOfRange()
    {
        var run = Empty(Defaults, Seed.Default);
        run.Fill(1_500, 1_500);

        Should.Throw<ArgumentOutOfRangeException>(() => run.Snapshot(5_001)).ParamName.ShouldBe("progress");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Snapshot(-1)).ParamName.ShouldBe("progress");
    }

    [Theory]
    [MemberData(nameof(Distributions))]
    public void Snapshot_AnySequenceOfProgressMoves_EqualsFreshRun(Lab01Distribution distribution)
    {
        var parameters = Defaults with { Distribution = distribution, SampleSize = 12_345 };
        var fresh = new Lab01Run(parameters, Seed.Default);
        var run = new Lab01Run(parameters, Seed.Default);

        foreach (var k in new[] { 0, 12_345, 1, 999, 1_000, 1_001, 5_000, 4_999, 12_344, 7_777, 12_345, 3, 0, 11_000, 61 })
        {
            var folded = run.ItemsFolded;
            SnapshotAssert.BitIdentical(Naive(fresh, k), run.Snapshot(k));
            (run.ItemsFolded - folded).ShouldBeLessThanOrEqualTo(C - 1, $"k = {k}");
        }
    }

    [Fact]
    public void Snapshot_RestartThenRunToEnd_StartsFromCheckpoint()
    {
        var parameters = Defaults with { SampleSize = 100_000 };
        var fresh = new Lab01Run(parameters, Seed.Default);
        var run = new Lab01Run(parameters, Seed.Default);
        SnapshotAssert.BitIdentical(Naive(fresh, 43_210), run.Snapshot(43_210));

        var folded = run.ItemsFolded;
        SnapshotAssert.BitIdentical(Naive(fresh, 0), run.Snapshot(0));
        SnapshotAssert.BitIdentical(Naive(fresh, 100_000), run.Snapshot(100_000));
        run.ItemsFolded.ShouldBe(folded);

        // Run to end on a size that is not a multiple of the interval, from a partial fill.
        var partial = Empty(parameters with { SampleSize = 54_321 }, Seed.Default);
        partial.Fill(50_500, int.MaxValue);
        partial.Snapshot(0);
        folded = partial.ItemsFolded;
        SnapshotAssert.BitIdentical(Naive(new Lab01Run(parameters with { SampleSize = 54_321 }, Seed.Default), 50_500), partial.Snapshot(50_500));
        partial.ItemsFolded.ShouldBe(folded);
    }

    [Fact]
    public void Snapshot_ForwardJump_StartsFromCheckpoint()
    {
        var parameters = Defaults with { Distribution = Lab01Distribution.Binomial, SampleSize = 20_000 };
        var fresh = new Lab01Run(parameters, Seed.Default);
        var run = new Lab01Run(parameters, Seed.Default);

        run.Snapshot(10);
        var folded = run.ItemsFolded;
        SnapshotAssert.BitIdentical(Naive(fresh, 18_765), run.Snapshot(18_765));
        (run.ItemsFolded - folded).ShouldBe(765);
    }

    [Theory]
    [MemberData(nameof(Distributions))]
    public void Snapshot_AcrossCheckpointBoundary_EqualsFreshRun(Lab01Distribution distribution)
    {
        var parameters = Defaults with { Distribution = distribution, SampleSize = 2_718 };
        var fresh = new Lab01Run(parameters, Seed.Default);
        var run = new Lab01Run(parameters, Seed.Default);

        foreach (var (k, added) in new[] { (C - 1, C - 1), (C, 0), (C + 1, 1), (2_718, 0) })
        {
            var folded = run.ItemsFolded;
            SnapshotAssert.BitIdentical(Naive(fresh, k), run.Snapshot(k));
            (run.ItemsFolded - folded).ShouldBe(added, $"k = {k}");
        }
    }

    [Theory]
    [MemberData(nameof(Distributions))]
    public void Snapshot_AfterSizeChange_KeepsCheckpointsAndEqualsFreshRun(Lab01Distribution distribution)
    {
        var parameters = Defaults with { Distribution = distribution };
        var run = new Lab01Run(parameters, Seed.Default);

        // Shrinking steps back from checkpoint 2 000, not from 0.
        var folded = run.ItemsFolded;
        run.Retarget(parameters with { SampleSize = 2_500 }, Seed.Default);
        (run.ItemsFolded - folded).ShouldBe(500);
        SnapshotAssert.BitIdentical(Naive(new Lab01Run(parameters with { SampleSize = 2_500 }, Seed.Default), 2_500), run.Snapshot(2_500));

        // Growing folds only the new items; the kept checkpoints serve any k below.
        folded = run.ItemsFolded;
        run.Update(parameters with { SampleSize = 7_000 }, Seed.Default);
        (run.ItemsFolded - folded).ShouldBe(4_500);
        var fresh = new Lab01Run(parameters with { SampleSize = 7_000 }, Seed.Default);
        foreach (var k in new[] { 0, 1_999, 2_500, 3_001, 6_999, 7_000 })
        {
            SnapshotAssert.BitIdentical(Naive(fresh, k), run.Snapshot(k));
        }

        folded = run.ItemsFolded;
        run.Retarget(parameters with { SampleSize = 3_500 }, Seed.Default);
        run.Snapshot(1_500);
        (run.ItemsFolded - folded).ShouldBe(1_000);
    }

    [Theory]
    [MemberData(nameof(Distributions))]
    public void Snapshot_Final_PrefixesEqualProgressAndIsNotProvisional(Lab01Distribution distribution)
    {
        var run = Empty(Defaults with { Distribution = distribution }, Seed.Default);
        run.Fill(3_210, int.MaxValue);

        foreach (var k in new[] { 0, 1, 999, 3_210 })
        {
            var snapshot = run.Snapshot(k);
            snapshot.Prefix.ShouldBe(k);
            snapshot.StatisticsPrefix.ShouldBe(k);
            snapshot.IsProvisional.ShouldBeFalse();
        }
    }

    [Fact]
    public void Update_AnySequenceOfChangesWithFillsAndSnapshots_EqualsNewRunWithFinalInputs()
    {
        var steps = new (Func<Lab01Parameters, Lab01Parameters> Change, Seed Seed, int Fill, int Chunk)[]
        {
            (p => p with { Mu = 2.5 }, Seed.Default, 1_700, 600),
            (p => p with { SampleSize = 12_000 }, Seed.Default, 12_000, 4_000),
            (p => p with { Bins = 13 }, Seed.Default, 2_001, 2_001),
            (p => p with { Distribution = Lab01Distribution.Exponential }, new Seed(7), 999, 1_000),
            (p => p with { SampleSize = 300, ExponentialRate = 4.5 }, new Seed(7), 300, 7),
            (p => p with { SampleSize = 9_000 }, new Seed(7), 4_000, 1_500),
            (p => p with { Distribution = Lab01Distribution.Poisson, PoissonRate = 22 }, new Seed(7), 3_333, 3_333),
            (p => p with { SampleSize = 2_000, Bins = 99 }, new Seed(7), 0, 0),
            (p => p with { SampleSize = 9_000 }, Seed.Default, 8_999, 5_000),
            (p => p with { Distribution = Lab01Distribution.Normal, Sigma = 0.4 }, Seed.Default, 1_000, 1_000),
            (p => p with { Distribution = Lab01Distribution.Uniform, A = -4, B = -3.5, SampleSize = 1 }, new Seed(0xdeadbeef), 1, 1),
            (p => p with { Distribution = Lab01Distribution.Binomial, Trials = 200, Probability = 0.02, SampleSize = 4_321 }, new Seed(0xdeadbeef), 4_000, 1_111),
            (p => p with { Distribution = Lab01Distribution.Exponential, SampleSize = 100_000 }, Seed.Default, 55_555, 20_000),
        };

        var run = new Lab01Run(Defaults, Seed.Default);
        foreach (var (change, seed, fill, chunk) in steps)
        {
            var parameters = change(run.Parameters);
            run.Retarget(parameters, seed);
            while (run.Ready < Math.Min(fill, run.Max) && chunk > 0)
            {
                run.Fill(fill, chunk);
                run.Snapshot(run.Ready / 2);
            }

            var fresh = new Lab01Run(parameters, seed);
            run.Ready.ShouldBeLessThanOrEqualTo(run.SampleSize);
            SnapshotAssert.BitIdentical(Naive(fresh, run.Ready), run.Snapshot(run.Ready));
            SnapshotAssert.BitIdentical(Naive(fresh, run.Ready / 3), run.Snapshot(run.Ready / 3));
        }

        run.Update(run.Parameters, run.Seed);
        var final = new Lab01Run(run.Parameters, run.Seed);
        run.IsComplete.ShouldBeTrue();
        Observations(run).ShouldBe(Observations(final));
        foreach (var k in new[] { 0, 1, C - 1, C, C + 1, 50_000, 99_999, 100_000 })
        {
            SnapshotAssert.BitIdentical(final.Snapshot(k), run.Snapshot(k));
            SnapshotAssert.BitIdentical(Naive(final, k), run.Snapshot(k));
        }
    }

    public static TheoryData<Lab01Distribution> ContinuousDistributions =>
    [
        Lab01Distribution.Normal,
        Lab01Distribution.Uniform,
        Lab01Distribution.Exponential,
    ];

    [Theory]
    [MemberData(nameof(ContinuousDistributions))]
    public void Retarget_BinsChange_KeepsStatisticsReadyAndRefoldsBins(Lab01Distribution distribution)
    {
        var parameters = Defaults with { Distribution = distribution };
        var rebinned = parameters with { Bins = 77 };
        var run = new Lab01Run(parameters, Seed.Default);
        var observations = Observations(run);
        var folded = run.ItemsFolded;

        run.Retarget(rebinned, Seed.Default);
        run.Ready.ShouldBe(0);
        run.StatisticsReady.ShouldBe(5_000);
        run.IsComplete.ShouldBeFalse();
        run.ItemsFolded.ShouldBe(folded);

        // The refold folds the kept observations into the bins only, under the cap.
        run.Fill(run.Max, 1_234).ShouldBe(1_234);
        run.StatisticsReady.ShouldBe(5_000);
        (run.ItemsFolded - folded).ShouldBe(1_234);
        Observations(run).ShouldBe(observations);

        run.Fill(run.Max, int.MaxValue).ShouldBe(5_000);
        run.StatisticsReady.ShouldBe(5_000);
        (run.ItemsFolded - folded).ShouldBe(5_000);
        Observations(run).ShouldBe(observations);
        var fresh = new Lab01Run(rebinned, Seed.Default);
        foreach (var k in new[] { 0, 1_234, 2_500, 5_000 })
        {
            SnapshotAssert.BitIdentical(Naive(fresh, k), run.Snapshot(k));
        }
    }

    [Fact]
    public void Retarget_InvalidBinEdges_ThrowsAndLeavesRunUnchanged()
    {
        // Valid LAB01 parameters always give valid edges, so a rejected bin count is the way a
        // bin change throws; it must leave a run in the middle of a refold as it was.
        var run = new Lab01Run(Defaults, Seed.Default);
        run.Retarget(Defaults with { Bins = 77 }, Seed.Default);
        run.Fill(run.Max, 1_500);
        var before = run.Provisional(4_000);
        var observations = Observations(run);

        foreach (var bins in new[] { 0, 9, 101, 20_000 })
        {
            Should.Throw<ArgumentException>(() => run.Retarget(Defaults with { Bins = bins }, Seed.Default));
        }

        run.Parameters.ShouldBe(Defaults with { Bins = 77 });
        run.Ready.ShouldBe(1_500);
        run.StatisticsReady.ShouldBe(5_000);
        Observations(run).ShouldBe(observations);
        SnapshotAssert.BitIdentical(before, run.Provisional(4_000));

        run.Fill(run.Max, int.MaxValue);
        SnapshotAssert.BitIdentical(Naive(new Lab01Run(Defaults with { Bins = 77 }, Seed.Default), 5_000), run.Snapshot(5_000));
    }

    [Theory]
    [MemberData(nameof(ContinuousDistributions))]
    public void Fill_BinsChangeDuringPartialFill_RefoldsThenExtendsBoth(Lab01Distribution distribution)
    {
        var parameters = Defaults with { Distribution = distribution };
        var rebinned = parameters with { Bins = 13 };
        var fresh = new Lab01Run(rebinned, Seed.Default);
        var run = Empty(parameters, Seed.Default);
        run.Fill(3_000, int.MaxValue);
        run.Retarget(rebinned, Seed.Default);
        run.Ready.ShouldBe(0);
        run.StatisticsReady.ShouldBe(3_000);

        // A target below StatisticsReady stops the refold there.
        run.Fill(1_200, int.MaxValue).ShouldBe(1_200);
        run.StatisticsReady.ShouldBe(3_000);

        var folded = run.ItemsFolded;
        run.Fill(run.Max, 800).ShouldBe(2_000);
        run.StatisticsReady.ShouldBe(3_000);
        (run.ItemsFolded - folded).ShouldBe(800);

        // 1 000 refolded and 500 new items, both counted against the cap.
        folded = run.ItemsFolded;
        run.Fill(run.Max, 1_500).ShouldBe(3_500);
        run.StatisticsReady.ShouldBe(3_500);
        (run.ItemsFolded - folded).ShouldBe(1_500);
        foreach (var k in new[] { 0, 999, 2_000, 2_999, 3_000, 3_001, 3_500 })
        {
            SnapshotAssert.BitIdentical(Naive(fresh, k), run.Snapshot(k));
        }

        run.Fill(run.Max, int.MaxValue).ShouldBe(5_000);
        run.StatisticsReady.ShouldBe(5_000);
        Observations(run).ShouldBe(Observations(fresh));
        foreach (var k in new[] { 0, 3_499, 4_000, 5_000 })
        {
            SnapshotAssert.BitIdentical(fresh.Snapshot(k), run.Snapshot(k));
        }
    }

    [Theory]
    [MemberData(nameof(ContinuousDistributions))]
    public void Snapshot_AfterBinsChange_EqualsFreshRun(Lab01Distribution distribution)
    {
        var parameters = Defaults with { Distribution = distribution, SampleSize = 6_543 };
        var run = new Lab01Run(parameters, Seed.Default);
        foreach (var bins in new[] { 100, 10, 41 })
        {
            var rebinned = parameters with { Bins = bins };
            var fresh = new Lab01Run(rebinned, Seed.Default);
            run.Retarget(rebinned, Seed.Default);
            while (!run.IsComplete)
            {
                run.Fill(run.Max, 777);
                SnapshotAssert.BitIdentical(Naive(fresh, run.Ready), run.Snapshot(run.Ready));
                SnapshotAssert.BitIdentical(Naive(fresh, run.Ready / 2), run.Snapshot(run.Ready / 2));
            }

            foreach (var k in new[] { 0, 1, C - 1, C, C + 1, 6_542, 6_543 })
            {
                SnapshotAssert.BitIdentical(fresh.Snapshot(k), run.Snapshot(k));
            }
        }
    }

    [Theory]
    [MemberData(nameof(Distributions))]
    public void Provisional_AtOrBelowReady_EqualsSnapshot(Lab01Distribution distribution)
    {
        var run = Empty(Defaults with { Distribution = distribution }, Seed.Default);
        run.Fill(2_345, int.MaxValue);

        foreach (var k in new[] { 0, 1, 59, 60, 61, 999, C, 2_000, 2_345 })
        {
            SnapshotAssert.BitIdentical(run.Snapshot(k), run.Provisional(k));
            run.Provisional(k).IsProvisional.ShouldBeFalse();
        }
    }

    [Fact]
    public void Provisional_PrefixIsReadyProgressIsK()
    {
        var run = Empty(Defaults, Seed.Default);
        run.Fill(1_234, int.MaxValue);

        var provisional = run.Provisional(4_000);
        provisional.Progress.ShouldBe(4_000);
        provisional.Prefix.ShouldBe(1_234);
        provisional.StatisticsPrefix.ShouldBe(1_234);
        provisional.IsProvisional.ShouldBeTrue();

        var atReady = run.Provisional(1_000);
        atReady.Prefix.ShouldBe(1_000);
        atReady.StatisticsPrefix.ShouldBe(1_000);
        atReady.IsProvisional.ShouldBeFalse();

        // A bins change while the statistics are themselves incomplete: each prefix is its own.
        run.Fill(3_000, int.MaxValue);
        run.Retarget(Defaults with { Bins = 64 }, Seed.Default);
        run.Fill(run.Max, 1_000);
        var both = run.Provisional(4_000);
        both.Progress.ShouldBe(4_000);
        both.Prefix.ShouldBe(1_000);
        both.StatisticsPrefix.ShouldBe(3_000);
        both.IsProvisional.ShouldBeTrue();
        var middle = run.Provisional(2_000);
        middle.Prefix.ShouldBe(1_000);
        middle.StatisticsPrefix.ShouldBe(2_000);
    }

    [Fact]
    public void Provisional_OutsideZeroToMax_Throws()
    {
        var run = Empty(Defaults, Seed.Default);
        run.Fill(1_000, int.MaxValue);

        Should.Throw<ArgumentOutOfRangeException>(() => run.Provisional(-1)).ParamName.ShouldBe("progress");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Provisional(5_001)).ParamName.ShouldBe("progress");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Provisional(int.MaxValue));
        Should.NotThrow(() => run.Provisional(0));
        Should.NotThrow(() => run.Provisional(5_000));
    }

    [Theory]
    [MemberData(nameof(Distributions))]
    public void Provisional_HistogramAndStatisticsEqualSnapshotAtReady(Lab01Distribution distribution)
    {
        var parameters = Defaults with { Distribution = distribution };
        var fresh = new Lab01Run(parameters, Seed.Default);
        var run = Empty(parameters, Seed.Default);
        run.Fill(2_345, int.MaxValue);

        foreach (var k in new[] { 2_346, 2_404, 2_405, 4_321, 5_000 })
        {
            var atReady = run.Snapshot(2_345);
            SnapshotAssert.BitIdentical(Mixed(atReady, atReady, k, fresh.Snapshot(k).Recent), run.Provisional(k));
        }
    }

    [Theory]
    [MemberData(nameof(ContinuousDistributions))]
    public void Provisional_DuringBinsRefold_StatisticsExactAtProgress(Lab01Distribution distribution)
    {
        var parameters = Defaults with { Distribution = distribution };
        var rebinned = parameters with { Bins = 77 };
        var fresh = new Lab01Run(rebinned, Seed.Default);
        var run = new Lab01Run(parameters, Seed.Default);
        run.Retarget(rebinned, Seed.Default);
        run.Fill(run.Max, 1_234);

        foreach (var k in new[] { 1_235, 2_000, 4_321, 5_000 })
        {
            var provisional = run.Provisional(k);
            provisional.StatisticsPrefix.ShouldBe(k);
            provisional.Prefix.ShouldBe(1_234);
            SnapshotAssert.BitIdentical(Mixed(fresh.Snapshot(1_234), fresh.Snapshot(k), k, fresh.Snapshot(k).Recent), provisional);
        }
    }

    [Theory]
    [MemberData(nameof(ContinuousDistributions))]
    public void Provisional_BinsRefold_HistogramTotalEqualsPrefix(Lab01Distribution distribution)
    {
        var parameters = Defaults with { Distribution = distribution };
        var run = new Lab01Run(parameters, Seed.Default);
        run.Retarget(parameters with { Bins = 23 }, Seed.Default);
        run.Fill(run.Max, 1_777);

        var histogram = run.Provisional(4_500).Continuous.ShouldNotBeNull();
        histogram.Total.ShouldBe(1_777);
        (histogram.Counts.ToArray().Sum() + histogram.Below + histogram.Above).ShouldBe(1_777);
        var shares = histogram.BelowShare.Value + histogram.AboveShare.Value;
        for (var i = 0; i < histogram.Counts.Length; i++)
        {
            shares += histogram.Frequency(i).Value;
        }

        shares.ShouldBe(1.0, 1e-12);
    }

    [Theory]
    [MemberData(nameof(ContinuousDistributions))]
    public void Provisional_BinsRefold_RangeCountsExactAtK(Lab01Distribution distribution)
    {
        var parameters = Defaults with { Distribution = distribution };
        var fresh = new Lab01Run(parameters, Seed.Default);
        var run = new Lab01Run(parameters, Seed.Default);
        run.Retarget(parameters with { Bins = 99 }, Seed.Default);
        run.Fill(run.Max, 600);

        foreach (var k in new[] { 601, 3_210, 5_000 })
        {
            var expected = fresh.Snapshot(k).Continuous!;
            var counts = run.Provisional(k).RangeCounts;
            counts.Below.ShouldBe(expected.Below);
            counts.Above.ShouldBe(expected.Above);
            counts.Total.ShouldBe(k);
            BitConverter.DoubleToInt64Bits(counts.BelowShare.Value).ShouldBe(BitConverter.DoubleToInt64Bits(expected.BelowShare.Value));
            BitConverter.DoubleToInt64Bits(counts.AboveShare.Value).ShouldBe(BitConverter.DoubleToInt64Bits(expected.AboveShare.Value));
        }
    }

    [Theory]
    [MemberData(nameof(ContinuousDistributions))]
    public void Provisional_BinsRefold_StatisticsFromOwnCheckpointEqualsFreshRun(Lab01Distribution distribution)
    {
        var parameters = Defaults with { Distribution = distribution, SampleSize = 12_345 };
        var rebinned = parameters with { Bins = 31 };
        var fresh = new Lab01Run(rebinned, Seed.Default);
        var run = new Lab01Run(parameters, Seed.Default);
        run.Retarget(rebinned, Seed.Default);
        run.Fill(run.Max, 1_234);

        // The statistics start from their own checkpoints, kept across the bins change; the bins
        // from their accumulator at Ready.
        foreach (var (k, added) in new[] { (2_500, 500), (3_000, 0), (C + 1, 1), (12_344, 344), (12_345, 0) })
        {
            var folded = run.ItemsFolded;
            var provisional = run.Provisional(k);
            (run.ItemsFolded - folded).ShouldBe(added, $"k = {k}");
            SnapshotAssert.BitIdentical(Mixed(fresh.Snapshot(Math.Min(k, 1_234)), fresh.Snapshot(k), k, fresh.Snapshot(k).Recent), provisional);
        }
    }

    [Theory]
    [MemberData(nameof(Distributions))]
    public void Provisional_RecentEqualsCompleteSnapshotRecent(Lab01Distribution distribution)
    {
        var parameters = Defaults with { Distribution = distribution };
        var other = distribution switch
        {
            Lab01Distribution.Normal => Lab01Distribution.Exponential,
            Lab01Distribution.Exponential => Lab01Distribution.Normal,
            Lab01Distribution.Binomial => Lab01Distribution.Poisson,
            _ => Lab01Distribution.Binomial,
        };

        // Nothing cached (a seed change); uniforms and standard variates cached (a model change);
        // uniforms only (a distribution switch).
        var runs = new List<Lab01Run> { Empty(parameters, Seed.Default) };
        var modelChange = new Lab01Run(parameters with { Mu = 3, A = -2, ExponentialRate = 3, Trials = 50, PoissonRate = 7 }, Seed.Default);
        modelChange.Retarget(parameters, Seed.Default);
        runs.Add(modelChange);
        var switched = new Lab01Run(parameters with { Distribution = other }, Seed.Default);
        switched.Retarget(parameters, Seed.Default);
        runs.Add(switched);

        var fresh = new Lab01Run(parameters, Seed.Default);
        foreach (var run in runs)
        {
            run.Ready.ShouldBe(0);
            run.Fill(1_234, int.MaxValue);
            foreach (var k in new[] { 0, 1, 30, 60, 1_234, 1_250, 1_293, 1_294, 1_295, 4_000, 5_000 })
            {
                var expected = fresh.Snapshot(k).Recent.Select(BitConverter.DoubleToInt64Bits).ToArray();
                run.Provisional(k).Recent.Select(BitConverter.DoubleToInt64Bits).ToArray().ShouldBe(expected, $"k = {k}");
            }
        }
    }

    [Fact]
    public void Provisional_RecentIsAFreshArray()
    {
        var run = Empty(Defaults, Seed.Default);
        run.Fill(1_000, int.MaxValue);

        var first = run.Provisional(4_000);
        var kept = first.Recent.ToArray();
        var second = run.Provisional(4_000);
        ReferenceEquals(first.Recent, second.Recent).ShouldBeFalse();
        second.Recent.ToArray().ShouldBe(kept);

        // The scratch buffer is reused; a later call does not change an earlier strip.
        run.Provisional(4_500);
        run.Provisional(100);
        first.Recent.ToArray().ShouldBe(kept);
    }

    [Theory]
    [MemberData(nameof(Distributions))]
    public void Provisional_DoesNotChangeReadyOrLaterSnapshots(Lab01Distribution distribution)
    {
        var parameters = Defaults with { Distribution = distribution };
        var fresh = new Lab01Run(parameters, Seed.Default);
        var run = Empty(parameters, Seed.Default);
        run.Fill(1_234, int.MaxValue);
        var beyond = Enumerable.Range(1_234, 3_766).Select(run.Observation).ToArray();

        run.Provisional(4_000);
        run.Provisional(5_000);
        run.Provisional(1_300);

        run.Ready.ShouldBe(1_234);
        run.StatisticsReady.ShouldBe(1_234);
        Enumerable.Range(1_234, 3_766).Select(run.Observation).ToArray().ShouldBe(beyond);
        SnapshotAssert.BitIdentical(Naive(fresh, 1_234), run.Snapshot(1_234));

        var folded = run.ItemsFolded;
        run.Fill(run.Max, int.MaxValue).ShouldBe(5_000);
        (run.ItemsFolded - folded).ShouldBe(3_766);
        Observations(run).ShouldBe(Observations(fresh));
        foreach (var k in new[] { 0, 1_234, 1_300, 4_000, 5_000 })
        {
            SnapshotAssert.BitIdentical(fresh.Snapshot(k), run.Snapshot(k));
        }
    }

    // A provisional-shaped snapshot at progress: the histogram and prefix of bins, the statistics,
    // range counts and statistics prefix of statistics (two final snapshots), and recent.
    private static Lab01Snapshot Mixed(Lab01Snapshot bins, Lab01Snapshot statistics, int progress, IReadOnlyList<double> recent) =>
        new(
            progress,
            bins.Prefix,
            statistics.StatisticsPrefix,
            bins.Continuous,
            bins.Discrete,
            statistics.Statistics,
            statistics.RangeCounts,
            statistics.Theory,
            recent);

    // A run at parameters and seed with Ready 0: built on another seed, then retargeted.
    private static Lab01Run Empty(Lab01Parameters parameters, Seed seed)
    {
        var run = new Lab01Run(parameters with { SampleSize = 1 }, seed == OtherSeed ? Seed.Default : OtherSeed);
        run.Retarget(parameters, seed);
        run.Ready.ShouldBe(0);
        return run;
    }

    // The engine v1 snapshot at k, folded from 0 in index order over a completely filled run's
    // observations, as Snapshot did before checkpoints.
    private static Lab01Snapshot Naive(Lab01Run fresh, int k)
    {
        var theory = fresh.Snapshot(0).Theory;
        var statistics = new RunningStatistics();
        ContinuousHistogram? continuous = null;
        DiscreteHistogram? discrete = null;
        if (theory.Continuous is { } distribution)
        {
            var (lower, upper) = distribution.BinRange;
            continuous = new ContinuousHistogram(lower, upper, fresh.Parameters.Bins);
        }
        else
        {
            var (lower, upper) = theory.Discrete!.DisplayRange;
            discrete = new DiscreteHistogram(lower, upper);
        }

        for (var i = 0; i < k; i++)
        {
            var x = fresh.Observation(i);
            continuous?.Add(x);
            discrete?.Add((int)x);
            statistics.Add(x);
        }

        var recent = Enumerable.Range(Math.Max(0, k - Lab01.RecentCount), Math.Min(Lab01.RecentCount, k))
            .Select(fresh.Observation)
            .ToArray();
        return new Lab01Snapshot(k, k, k, continuous, discrete, statistics, theory, Array.AsReadOnly(recent));
    }

    private static double BaseUniform(Seed seed, int i) =>
        new Xoshiro256StarStar(StreamKey.Item(StreamKey.Base(seed, "lab01", "obs"), (ulong)i)).NextUniform();

    private static double[] Observations(Lab01Run run) =>
        Enumerable.Range(0, run.SampleSize).Select(run.Observation).ToArray();

    private static Lab01Theory Theory(Lab01Parameters parameters) => new Lab01Run(parameters, Seed.Default).Snapshot(0).Theory;

    // The engine v1 transform of one base uniform, through the catalogue types.
    private static Func<double, double> Reference(Lab01Parameters p) =>
        p.Distribution switch
        {
            Lab01Distribution.Normal => new NormalDistribution(p.Mu, p.Sigma).FromUniform,
            Lab01Distribution.Uniform => new UniformDistribution(p.A, p.B).FromUniform,
            Lab01Distribution.Exponential => new ExponentialDistribution(p.ExponentialRate).FromUniform,
            Lab01Distribution.Binomial => u => new BinomialDistribution(p.Trials, p.Probability).FromUniform(u),
            _ => u => new PoissonDistribution(p.PoissonRate).FromUniform(u),
        };

    // The golden-margin precondition: no observation within 1e-9 relative (absolute near zero)
    // of a bin edge, and no base uniform within 1e-9 of a CDF step, so the pinned counts are the
    // same on every platform within the Q-003 tolerances.
    private static void AssertGoldenMargin(Lab01Run run, Lab01Snapshot snapshot)
    {
        if (snapshot.Continuous is { } histogram)
        {
            var edges = Enumerable.Range(0, histogram.Counts.Length + 1).Select(histogram.Edge).ToArray();
            for (var i = 0; i < run.SampleSize; i++)
            {
                var x = run.Observation(i);
                foreach (var edge in edges)
                {
                    Math.Abs(x - edge).ShouldBeGreaterThan(1e-9 * Math.Max(Math.Abs(edge), 1.0), $"X_{i} = {x:R} is at edge {edge:R}");
                }
            }
        }
        else
        {
            var distribution = snapshot.Theory.Discrete.ShouldNotBeNull();
            var steps = Enumerable.Range(0, distribution.DisplayRange.Upper + 50).Select(distribution.Cdf).ToArray();
            for (var i = 0; i < run.SampleSize; i++)
            {
                var u = BaseUniform(run.Seed, i);
                foreach (var step in steps)
                {
                    Math.Abs(u - step).ShouldBeGreaterThan(1e-9, $"U_{i} = {u:R} is at a CDF step {step:R}");
                }
            }
        }
    }

    private static void AssertSpike(
        Lab01Run run,
        Lab01Snapshot snapshot,
        double lower,
        double width,
        long below,
        long above,
        double mean,
        double variance,
        long[] counts,
        double[] observations)
    {
        var histogram = snapshot.Continuous.ShouldNotBeNull();
        histogram.Edge(0).ShouldBe(lower, Relative(lower));
        histogram.Edge(40).ShouldBe(lower + 40 * width, Relative(lower + 40 * width));
        histogram.Counts.ToArray().ShouldBe(counts);
        histogram.Below.ShouldBe(below);
        histogram.Above.ShouldBe(above);
        snapshot.Statistics.Mean.Value.ShouldBe(mean, Relative(mean));
        snapshot.Statistics.Variance.Value.ShouldBe(variance, Relative(variance));
        for (var j = 0; j < PinnedIndexes.Length; j++)
        {
            run.Observation(PinnedIndexes[j]).ShouldBe(observations[j], Relative(observations[j]));
        }
    }

    // The mean of the estimates lies within 4 x (their sample SD / sqrt(count)) of the theory.
    private static void AssertWithinFourStandardErrors(double[] estimates, double expected, string what)
    {
        var mean = estimates.Average();
        var sumOfSquares = estimates.Sum(e => (e - mean) * (e - mean));
        var standardError = Math.Sqrt(sumOfSquares / (estimates.Length - 1)) / Math.Sqrt(estimates.Length);

        Math.Abs(mean - expected).ShouldBeLessThanOrEqualTo(4 * standardError, $"{what}: {mean:R} against {expected:R}");
    }

    private static double Ulp(double x) => Math.BitIncrement(x) - x;

    // Relative 1e-12, absolute 1e-12 near zero (Q-003 tolerances).
    private static double Relative(double expected) => Math.Abs(expected) >= 1e-3 ? 1e-12 * Math.Abs(expected) : 1e-12;

    private static Golden GoldenOf(Lab01Distribution distribution) =>
        distribution switch
        {
            Lab01Distribution.Normal => new Golden(
                [-0.7201506700365061, -1.2208290872152807, 0.3295891991903921, 0.8871375035152022],
                Mean: 0.005125129623314355,
                Variance: 1.0018979066367208,
                Lower: -3.090232306167813,
                Upper: 3.090232306167813,
                Below: 8,
                Above: 6,
                [
                    4, 6, 6, 11, 18, 31, 36, 35, 68, 88, 107, 120, 148, 204, 189, 237, 274, 272, 305, 320,
                    316, 284, 268, 283, 254, 227, 178, 144, 148, 109, 93, 69, 43, 29, 13, 15, 15, 12, 3, 4,
                ]),
            Lab01Distribution.Uniform => new Golden(
                [0.23571611633460454, 0.11107536910635318, 0.6291448076009115, 0.812497562620008],
                Mean: 0.5024316776740667,
                Variance: 0.08323654783492035,
                Lower: 0,
                Upper: 1,
                Below: 0,
                Above: 0,
                [
                    131, 124, 130, 113, 129, 113, 142, 101, 121, 127, 124, 117, 141, 108, 132, 117, 128, 131, 131, 127,
                    117, 128, 140, 112, 118, 118, 122, 136, 129, 125, 136, 138, 126, 122, 111, 122, 143, 136, 126, 108,
                ]),
            Lab01Distribution.Exponential => new Golden(
                [0.2688159833544221, 0.11774282670942132, 0.9919436095517918, 1.6739634342962055],
                Mean: 1.0037334359600436,
                Variance: 0.9916487599450481,
                Lower: 0,
                Upper: 6.907755278982137,
                Below: 0,
                Above: 6,
                [
                    807, 625, 560, 485, 410, 309, 289, 243, 204, 185, 139, 104, 92, 102, 76, 56, 57, 48, 34, 37,
                    19, 22, 16, 7, 9, 8, 2, 7, 8, 6, 6, 6, 5, 3, 1, 0, 3, 1, 2, 1,
                ]),
            Lab01Distribution.Binomial => new Golden(
                [4, 4, 7, 8],
                Mean: 6.016999999999993,
                Variance: 4.171145229045808,
                Lower: 0,
                Upper: 13,
                Below: 0,
                Above: 1,
                [8, 29, 132, 359, 641, 881, 974, 831, 561, 359, 149, 46, 21, 8]),
            Lab01Distribution.Poisson => new Golden(
                [2, 2, 5, 6],
                Mean: 4.0129999999999955,
                Variance: 3.969624924984992,
                Lower: 0,
                Upper: 12,
                Below: 0,
                Above: 1,
                [96, 355, 721, 968, 985, 791, 518, 328, 145, 45, 34, 9, 4]),
            _ => throw new ArgumentOutOfRangeException(nameof(distribution)),
        };

    // Engine v1 golden values for one default, seed 3f9a01c2, n = 5 000; observations at
    // PinnedIndexes. Lower/Upper are the bin range, or the display range for a discrete one.
    private sealed record Golden(
        double[] Observations,
        double Mean,
        double Variance,
        double Lower,
        double Upper,
        long Below,
        long Above,
        long[] Counts);
}
