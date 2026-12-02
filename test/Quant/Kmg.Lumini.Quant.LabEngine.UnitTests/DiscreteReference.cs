namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

/// <summary>
/// Reference CDFs for the discrete inverse-CDF tests, computed independently of the engine's
/// method: the pmf by its ratio recurrence from <c>pmf(0)</c> (no log-factorials), summed with
/// Kahan compensation.
/// </summary>
internal static class DiscreteReference
{
    // A uniform this close to a reference step is too close to decide across methods.
    private const double StepMargin = 1e-9;

    /// <summary>F(x) for x = 0..trials; needs (1 - p)^trials above the double underflow.</summary>
    public static double[] BinomialCdf(int trials, double probability)
    {
        var q = 1.0 - probability;
        var pmf = new double[trials + 1];
        pmf[0] = Math.Pow(q, trials);
        for (var x = 0; x < trials; x++)
        {
            pmf[x + 1] = pmf[x] * (trials - x) / (x + 1) * probability / q;
        }

        return KahanAccumulate(pmf);
    }

    /// <summary>F(x) for x = 0..last.</summary>
    public static double[] PoissonCdf(double rate, int last)
    {
        var pmf = new double[last + 1];
        pmf[0] = Math.Exp(-rate);
        for (var x = 0; x < last; x++)
        {
            pmf[x + 1] = pmf[x] * rate / (x + 1);
        }

        return KahanAccumulate(pmf);
    }

    /// <summary>
    /// Checks <paramref name="inverseCdf"/> against the smallest x with reference F(x) &gt;= u, on a
    /// grid of u and at the midpoints between steps, skipping any u within 1e-9 of a step.
    /// Returns the number of u values checked.
    /// </summary>
    public static int AssertSmallestValueWithCdfAtLeastU(Func<double, int> inverseCdf, double[] referenceCdf)
    {
        var us = new List<double>();
        const int gridSize = 20_000;
        for (var k = 0; k < gridSize; k++)
        {
            us.Add((k + 0.5) / gridSize);
        }

        for (var x = 0; x + 1 < referenceCdf.Length; x++)
        {
            var mid = 0.5 * (referenceCdf[x] + referenceCdf[x + 1]);
            if (mid > 0.0 && mid < 1.0)
            {
                us.Add(mid);
            }
        }

        var checkedCount = 0;
        foreach (var u in us)
        {
            var expected = SmallestAtLeast(referenceCdf, u);
            if (expected < 0
                || Math.Abs(u - referenceCdf[expected]) < StepMargin
                || (expected > 0 && Math.Abs(u - referenceCdf[expected - 1]) < StepMargin))
            {
                continue;
            }

            inverseCdf(u).ShouldBe(expected, $"u = {u:R}");
            checkedCount++;
        }

        return checkedCount;
    }

    /// <summary>
    /// At every step of the engine's own table (<paramref name="cdf"/> over 0..<paramref name="last"/>)
    /// that lies inside (0, 1): u = F(x) gives x, the next double below F(x) still gives x when it
    /// is above F(x - 1), and the next double above gives a larger value (the last x itself at the
    /// table's end, where no entry reaches u). Returns the number of
    /// steps checked.
    /// </summary>
    public static int AssertStepProperty(Func<double, int> inverseCdf, Func<int, double> cdf, int last)
    {
        var checkedCount = 0;
        for (var x = 0; x <= last; x++)
        {
            var step = cdf(x);
            var previous = x == 0 ? 0.0 : cdf(x - 1);
            if (!(step > previous) || !(Math.BitIncrement(step) < 1.0))
            {
                continue; // no step at x inside (0, 1) within doubles
            }

            inverseCdf(step).ShouldBe(x, $"u = F({x}) = {step:R}");
            if (x < last)
            {
                inverseCdf(Math.BitIncrement(step)).ShouldBeGreaterThan(x, $"u just above F({x})");
            }
            else
            {
                // No entry reaches u: the last x of the table.
                inverseCdf(Math.BitIncrement(step)).ShouldBe(last, $"u just above F({x}), the last entry");
            }
            var below = Math.BitDecrement(step);
            if (below > previous)
            {
                inverseCdf(below).ShouldBe(x, $"u just below F({x})");
            }

            checkedCount++;
        }

        return checkedCount;
    }

    /// <summary>The reference mass outside [lower, upper]: (below, above).</summary>
    public static (double Below, double Above) Tails(double[] referenceCdf, int lower, int upper) =>
        (lower == 0 ? 0.0 : referenceCdf[lower - 1], 1.0 - referenceCdf[upper]);

    /// <summary>Mean and unbiased variance by two passes.</summary>
    public static (double Mean, double Variance) MeanAndVariance(int[] values)
    {
        var sum = 0.0;
        foreach (var v in values)
        {
            sum += v;
        }

        var mean = sum / values.Length;
        var sumOfSquares = 0.0;
        foreach (var v in values)
        {
            sumOfSquares += (v - mean) * (v - mean);
        }

        return (mean, sumOfSquares / (values.Length - 1));
    }

    /// <summary>
    /// Draws <paramref name="count"/> values through <paramref name="inverseCdf"/> from engine
    /// uniforms of one item stream, and asserts mean and variance within four standard errors.
    /// </summary>
    public static void AssertMeanAndVarianceWithinFourStandardErrors(
        Func<double, int> inverseCdf, ulong itemKey, int count, double mean, double variance, double fourthCentralMoment)
    {
        var generator = new Xoshiro256StarStar(itemKey);
        var draws = new int[count];
        for (var i = 0; i < count; i++)
        {
            draws[i] = inverseCdf(generator.NextUniform());
        }

        var (sampleMean, sampleVariance) = MeanAndVariance(draws);

        Math.Abs(sampleMean - mean).ShouldBeLessThan(4 * Math.Sqrt(variance / count));
        Math.Abs(sampleVariance - variance)
            .ShouldBeLessThan(4 * Math.Sqrt((fourthCentralMoment - variance * variance) / count));
    }

    private static int SmallestAtLeast(double[] cdf, double u)
    {
        for (var x = 0; x < cdf.Length; x++)
        {
            if (cdf[x] >= u)
            {
                return x;
            }
        }

        return -1;
    }

    private static double[] KahanAccumulate(double[] pmf)
    {
        var cdf = new double[pmf.Length];
        var sum = 0.0;
        var compensation = 0.0;
        for (var x = 0; x < pmf.Length; x++)
        {
            var y = pmf[x] - compensation;
            var t = sum + y;
            compensation = (t - sum) - y;
            sum = t;
            cdf[x] = sum;
        }

        return cdf;
    }
}
