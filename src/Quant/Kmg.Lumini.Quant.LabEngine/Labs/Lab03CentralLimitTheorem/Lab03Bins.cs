using Kmg.Lumini.Quant.LabEngine.Distributions;

namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// The bins of LAB03's Z histogram (spec Q-013, Domain item 6, DEC-60): <see cref="Count"/>
/// equal bins over <c>[Lower, Upper]</c>, fit for <see cref="ContinuousHistogram"/>. A continuous
/// source gets <c>[-4, 4]</c> in 40 bins. A discrete source's Z lies on a lattice of spacing
/// <c>h = 1 / (sigma sqrt(n))</c>; its bins are <c>k</c> lattice points wide, the smallest such
/// width at least 0.2, and every edge lies on a half-integer sum, so every lattice point is
/// <c>h / 2</c> from the nearest edge. Raw means use the same bins with edges mapped by
/// <see cref="ToRawMean"/>.
/// </summary>
public sealed record Lab03Bins
{
    private readonly double _mean;
    private readonly double _standardError;

    private Lab03Bins(
        double lower,
        double upper,
        int count,
        double width,
        double latticeSpacing,
        int pointsPerBin,
        double mean,
        double standardError)
    {
        Lower = lower;
        Upper = upper;
        Count = count;
        Width = width;
        LatticeSpacing = latticeSpacing;
        PointsPerBin = pointsPerBin;
        _mean = mean;
        _standardError = standardError;
    }

    /// <summary>The lower edge of the first bin, in Z.</summary>
    public double Lower { get; }

    /// <summary>The upper edge of the last bin, in Z.</summary>
    public double Upper { get; }

    /// <summary>The number of bins: 40 for a continuous source, 1..42 for a discrete one.</summary>
    public int Count { get; }

    /// <summary>The bin width in Z: 0.2 for a continuous source, <c>k h</c> for a discrete one.</summary>
    public double Width { get; }

    /// <summary>Whether Z lies on a lattice, that is whether the source is discrete.</summary>
    public bool IsLattice => PointsPerBin > 0;

    /// <summary>The lattice spacing <c>h = 1 / (sigma sqrt(n))</c> in Z; 0 when not a lattice.</summary>
    public double LatticeSpacing { get; }

    /// <summary>The lattice points per bin <c>k</c>; 0 when not a lattice.</summary>
    public int PointsPerBin { get; }

    /// <summary>The raw mean whose Z is <paramref name="z"/>: <c>mu + sigma z / sqrt(n)</c>.</summary>
    public double ToRawMean(double z) => _mean + _standardError * z;

    /// <summary>The bins for <paramref name="parameters"/>' source and <c>n</c>.</summary>
    public static Lab03Bins For(Lab03Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var n = parameters.Observations;
        if (n < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(parameters), n, "The number of observations must be at least 1.");
        }

        var rootN = Math.Sqrt(n);
        switch (parameters.Distribution)
        {
            case Lab03Distribution.Binomial:
            {
                var source = new BinomialDistribution(parameters.Trials, parameters.Probability);
                return Lattice(source.Mean, Math.Sqrt(source.Variance), n, (long)n * parameters.Trials);
            }

            case Lab03Distribution.Poisson:
            {
                var source = new PoissonDistribution(parameters.PoissonRate);
                return Lattice(source.Mean, Math.Sqrt(source.Variance), n, long.MaxValue);
            }

            default:
            {
                var source = Continuous(parameters);
                var sigma = Math.Sqrt(source.Variance);
                return new Lab03Bins(
                    -Lab03.ZRange,
                    Lab03.ZRange,
                    Lab03.ContinuousBinCount,
                    2 * Lab03.ZRange / Lab03.ContinuousBinCount,
                    latticeSpacing: 0,
                    pointsPerBin: 0,
                    source.Mean,
                    sigma / rootN);
            }
        }
    }

    private static ContinuousDistribution Continuous(Lab03Parameters parameters) =>
        parameters.Distribution switch
        {
            Lab03Distribution.Normal => new NormalDistribution(parameters.Mu, parameters.Sigma),
            Lab03Distribution.Uniform => new UniformDistribution(parameters.A, parameters.B),
            Lab03Distribution.Exponential => new ExponentialDistribution(parameters.ExponentialRate),
            _ => throw new ArgumentOutOfRangeException(
                nameof(parameters), parameters.Distribution, "Unknown LAB03 distribution."),
        };

    /// <summary>
    /// Lattice-aligned bins for a discrete source with mean <paramref name="mu"/> and deviation
    /// <paramref name="sigma"/>, whose sum of <paramref name="n"/> observations lies in
    /// <c>0..supportMax</c>.
    /// </summary>
    private static Lab03Bins Lattice(double mu, double sigma, int n, long supportMax)
    {
        var rootN = Math.Sqrt(n);
        var h = 1.0 / (sigma * rootN);
        var k = Math.Max(1, (int)Math.Ceiling(Lab03.TargetBinWidth * sigma * rootN - 1e-9));
        var centre = n * mu;
        var reach = Lab03.ZRange / h;

        var anchor = (long)Math.Floor(centre + 0.5);
        var a = anchor - (k - 1) / 2;
        var lowSum = Math.Max(0L, (long)Math.Ceiling(centre - reach));
        var highSum = Math.Min(supportMax, (long)Math.Floor(centre + reach));
        var lowGroup = FloorDiv(lowSum - a, k);
        var highGroup = FloorDiv(highSum - a, k);

        var lower = (a + lowGroup * k - 0.5 - centre) * h;
        var upper = (a + (highGroup + 1) * k - 0.5 - centre) * h;
        return new Lab03Bins(
            lower,
            upper,
            (int)(highGroup - lowGroup + 1),
            k * h,
            h,
            k,
            mu,
            sigma / rootN);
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
}
