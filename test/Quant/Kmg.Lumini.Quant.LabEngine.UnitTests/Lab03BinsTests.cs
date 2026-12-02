using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

public class Lab03BinsTests
{
    private static readonly int[] SampleSizes = [1, 2, 5, 30, 500];

    private static readonly Lab03Parameters Defaults = Lab03Parameters.From(Lab03.Definition.Defaults());

    [Fact]
    public void For_ContinuousSource_IsMinusFourToFourInFortyBins()
    {
        var sources = new[]
        {
            Defaults with { Distribution = Lab03Distribution.Normal, Mu = -10, Sigma = 0.05 },
            Defaults with { Distribution = Lab03Distribution.Uniform, A = -10, B = 10 },
            Defaults with { Distribution = Lab03Distribution.Exponential, ExponentialRate = 5 },
        };

        foreach (var source in sources)
        {
            foreach (var n in SampleSizes)
            {
                var bins = Lab03Bins.For(source with { Observations = n });

                bins.Lower.ShouldBe(-4.0);
                bins.Upper.ShouldBe(4.0);
                bins.Count.ShouldBe(40);
                bins.Width.ShouldBe(0.2, 1e-15);
                bins.IsLattice.ShouldBeFalse();
                bins.LatticeSpacing.ShouldBe(0.0);
                bins.PointsPerBin.ShouldBe(0);
                Should.NotThrow(() => new ContinuousHistogram(bins.Lower, bins.Upper, bins.Count));
            }
        }
    }

    [Fact]
    public void For_DiscreteSource_WidthIsSmallestLatticeMultipleAtLeastPointTwo()
    {
        foreach (var (parameters, _, sigma) in DiscreteSources())
        {
            var bins = Lab03Bins.For(parameters);
            var h = 1 / (sigma * Math.Sqrt(parameters.Observations));

            bins.IsLattice.ShouldBeTrue();
            bins.LatticeSpacing.ShouldBe(h, h * 1e-12);
            var k = bins.PointsPerBin;
            k.ShouldBeGreaterThanOrEqualTo(1);
            bins.Width.ShouldBe(k * h, h * 1e-12);
            (k * h).ShouldBeGreaterThanOrEqualTo(0.2 - 1e-9);
            if (k > 1)
            {
                ((k - 1) * h).ShouldBeLessThan(0.2);
            }
        }
    }

    [Fact]
    public void For_DiscreteSource_EveryEdgeIsHalfASpacingFromTheLattice()
    {
        foreach (var (parameters, mu, sigma) in DiscreteSources())
        {
            var bins = Lab03Bins.For(parameters);
            var n = parameters.Observations;
            var h = bins.LatticeSpacing;
            var histogram = new ContinuousHistogram(bins.Lower, bins.Upper, bins.Count);

            for (var i = 0; i <= bins.Count; i++)
            {
                // The edge as a sum: a half-integer.
                var sum = histogram.Edge(i) / h + n * mu;
                (sum - Math.Floor(sum)).ShouldBe(0.5, 1e-6);
            }

            // Every lattice point inside lands in a bin, and each bin collects exactly k of them.
            var first = (long)Math.Ceiling(n * mu + bins.Lower / h);
            var last = (long)Math.Floor(n * mu + bins.Upper / h);
            for (var s = first - 1; s <= last + 1; s++)
            {
                histogram.Add((s - n * mu) / (sigma * Math.Sqrt(n)));
            }

            histogram.Below.ShouldBe(1);
            histogram.Above.ShouldBe(1);
            foreach (var count in histogram.Counts.ToArray())
            {
                count.ShouldBe(bins.PointsPerBin);
            }
        }
    }

    [Fact]
    public void For_DiscreteSourceOddK_ABinIsCentredOnTheLatticePointNearestZero()
    {
        var seen = new HashSet<int>();
        foreach (var (parameters, mu, _) in DiscreteSources())
        {
            var bins = Lab03Bins.For(parameters);
            if (bins.PointsPerBin % 2 == 0)
            {
                continue;
            }

            seen.Add(bins.PointsPerBin);
            var nearest = Math.Round(parameters.Observations * mu, MidpointRounding.AwayFromZero);
            var z = (nearest - parameters.Observations * mu) * bins.LatticeSpacing;
            var bin = (int)Math.Floor((z - bins.Lower) / bins.Width);

            bin.ShouldBeInRange(0, bins.Count - 1);
            (bins.Lower + (bin + 0.5) * bins.Width).ShouldBe(z, bins.LatticeSpacing * 1e-6);
        }

        seen.ShouldContain(1);
        seen.ShouldContain(k => k > 1);
    }

    [Fact]
    public void For_DiscreteSourceEvenK_EdgesStayOnHalfIntegerSums()
    {
        var seen = 0;
        foreach (var (parameters, mu, _) in DiscreteSources())
        {
            var bins = Lab03Bins.For(parameters);
            var k = bins.PointsPerBin;
            if (k % 2 != 0)
            {
                continue;
            }

            seen++;
            var n = parameters.Observations;
            var h = bins.LatticeSpacing;
            for (var i = 0; i <= bins.Count; i++)
            {
                var sum = (bins.Lower + i * bins.Width) / h + n * mu;
                (sum - Math.Floor(sum)).ShouldBe(0.5, 1e-6);
            }

            // The bin holding the lattice point nearest zero has it as its (k/2)-th point, so its
            // centre is the half-integer sum just above that point.
            var nearest = Math.Floor(n * mu + 0.5);
            var z = (nearest - n * mu) * h;
            var bin = (int)Math.Floor((z - bins.Lower) / bins.Width);
            (bins.Lower + (bin + 0.5) * bins.Width).ShouldBe((nearest + 0.5 - n * mu) * h, h * 1e-6);
        }

        seen.ShouldBeGreaterThan(0);
    }

    [Fact]
    public void For_BinomialOneTrialPOneHundredthNOne_IsOneWideBin()
    {
        var bins = Lab03Bins.For(Binomial(trials: 1, probability: 0.01, n: 1));

        var h = 1 / Math.Sqrt(0.01 * 0.99);
        bins.LatticeSpacing.ShouldBe(h, 1e-12);
        bins.LatticeSpacing.ShouldBe(10.05, 0.005);
        bins.PointsPerBin.ShouldBe(1);
        bins.Count.ShouldBe(1);
        bins.Lower.ShouldBe(-0.51 * h, 1e-12);
        bins.Upper.ShouldBe(0.49 * h, 1e-12);
        bins.Lower.ShouldBe(-5.13, 0.005);
        bins.Upper.ShouldBe(4.92, 0.005);
        Should.NotThrow(() => new ContinuousHistogram(bins.Lower, bins.Upper, bins.Count));
    }

    [Fact]
    public void For_DiscreteSource_CountIsBetweenOneAndFortyTwo()
    {
        var checkedSources = 0;
        foreach (var (parameters, _, _) in DiscreteSources())
        {
            var bins = Lab03Bins.For(parameters);

            bins.Count.ShouldBeInRange(1, 42);
            bins.Lower.ShouldBeGreaterThan(-4 - bins.Width);
            bins.Upper.ShouldBeLessThan(4 + bins.Width);
            Should.NotThrow(() => new ContinuousHistogram(bins.Lower, bins.Upper, bins.Count));
            checkedSources++;
        }

        checkedSources.ShouldBeGreaterThan(100);
    }

    [Fact]
    public void For_DiscreteSourceAtSupportEdge_GroupsClampToSupport()
    {
        // Pois(0.1), n = 1: the window reaches to the sum -1; the first bin starts at the sum -0.5.
        var poisson = Lab03Bins.For(Defaults with
        {
            Distribution = Lab03Distribution.Poisson,
            PoissonRate = 0.1,
            Observations = 1,
        });
        var poissonH = 1 / Math.Sqrt(0.1);
        poisson.PointsPerBin.ShouldBe(1);
        poisson.Lower.ShouldBe((-0.5 - 0.1) * poissonH, 1e-12);

        // Bin(1, 0.99), n = 30: the window reaches to the sum 31; the last bin ends at 30.5.
        var binomial = Lab03Bins.For(Binomial(trials: 1, probability: 0.99, n: 30));
        var binomialH = 1 / (Math.Sqrt(0.99 * 0.01) * Math.Sqrt(30));
        binomial.PointsPerBin.ShouldBe(1);
        binomial.Upper.ShouldBe((30.5 - 30 * 0.99) * binomialH, 1e-12);

        // Bin(1, 0.99), n = 1: the only supported sum in the window is 1.
        var single = Lab03Bins.For(Binomial(trials: 1, probability: 0.99, n: 1));
        var singleH = 1 / Math.Sqrt(0.99 * 0.01);
        single.Count.ShouldBe(1);
        single.Lower.ShouldBe((0.5 - 0.99) * singleH, 1e-12);
        single.Upper.ShouldBe((1.5 - 0.99) * singleH, 1e-12);
    }

    [Fact]
    public void ToRawMean_IsMuPlusSigmaZOverRootN()
    {
        var cases = new (Lab03Parameters Parameters, double Mu, double Sigma)[]
        {
            (Defaults with { Distribution = Lab03Distribution.Normal, Mu = 2, Sigma = 3, Observations = 4 }, 2, 3),
            (Defaults with { Distribution = Lab03Distribution.Uniform, A = 0, B = 1, Observations = 1 }, 0.5, Math.Sqrt(1.0 / 12)),
            (Defaults with { Distribution = Lab03Distribution.Exponential, ExponentialRate = 2, Observations = 9 }, 0.5, 0.5),
            (Binomial(trials: 20, probability: 0.3, n: 5), 6, Math.Sqrt(4.2)),
            (Defaults with { Distribution = Lab03Distribution.Poisson, PoissonRate = 4, Observations = 30 }, 4, 2),
        };

        foreach (var (parameters, mu, sigma) in cases)
        {
            var bins = Lab03Bins.For(parameters);
            foreach (var z in new[] { -4.0, -1.5, 0.0, 0.2, 4.0 })
            {
                bins.ToRawMean(z).ShouldBe(mu + sigma * z / Math.Sqrt(parameters.Observations), 1e-12);
            }
        }

        Lab03Bins.For(cases[0].Parameters).ToRawMean(1.5).ShouldBe(4.25, 1e-12);
    }

    private static Lab03Parameters Binomial(int trials, double probability, int n) =>
        Defaults with
        {
            Distribution = Lab03Distribution.Binomial,
            Trials = trials,
            Probability = probability,
            Observations = n,
        };

    /// <summary>Discrete sources over their range corners and inner values, each with its mu and sigma.</summary>
    private static IEnumerable<(Lab03Parameters Parameters, double Mu, double Sigma)> DiscreteSources()
    {
        foreach (var n in SampleSizes)
        {
            foreach (var m in new[] { 1, 2, 5, 20, 50, 200 })
            {
                foreach (var p in new[] { 0.01, 0.05, 0.3, 0.5, 0.7, 0.99 })
                {
                    yield return (Binomial(m, p, n), m * p, Math.Sqrt(m * p * (1 - p)));
                }
            }

            foreach (var rate in new[] { 0.1, 0.5, 1, 1.5, 4, 10, 25, 50 })
            {
                yield return (
                    Defaults with { Distribution = Lab03Distribution.Poisson, PoissonRate = rate, Observations = n },
                    rate,
                    Math.Sqrt(rate));
            }
        }
    }
}
