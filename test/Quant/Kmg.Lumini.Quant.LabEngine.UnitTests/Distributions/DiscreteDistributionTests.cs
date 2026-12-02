using Kmg.Lumini.Quant.LabEngine.Distributions;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests.Distributions;

// Reference values below are from mpmath 1.4.1 at 60 digits, with every parameter the exact
// double, printed to 25 significant digits:
//   pmf_binom(m, p, x) = binomial(m, x) * p^x * (1 - p)^(m - x)
//   pmf_pois(r, x)     = exp(-r) * r^x / factorial(x)
//   cdf(x)             = sum of the pmf over 0..x
//   display range      = (smallest x with cdf(x) >= 0.0005, smallest x with cdf(x) >= 0.9995)
//   below = cdf(lower - 1) (0 if lower = 0), above = 1 - cdf(upper)
public class DiscreteDistributionTests
{
    [Theory]
    [InlineData(20, 0.3, 0, 0.0007979226629761202631063178, 0.0007979226629761202631063178)]
    [InlineData(20, 0.3, 6, 0.1916389827534425796, 0.6080098122009240058724022)]
    [InlineData(20, 0.3, 13, 0.001017832597160752423326272, 0.9997389529929405327930021)]
    [InlineData(20, 0.3, 20, 3.486784400999997419261117e-11, 1.0)]
    [InlineData(200, 0.5, 60, 4.381316924085597446183454e-9, 7.535307786763059470490554e-9)]
    [InlineData(200, 0.5, 100, 0.05634847900925642224724526, 0.5281742395046282111236226)]
    [InlineData(200, 0.5, 140, 4.381316924085597446183454e-9, 0.999999996846009137322538)]
    public void Binomial_MassAndCdf_MatchReferenceValues(int trials, double probability, int x, double mass, double cdf)
    {
        var binomial = new BinomialDistribution(trials, probability);

        binomial.Mass(x).ShouldBe(mass, Tolerance(mass));
        binomial.Cdf(x).ShouldBe(cdf, Tolerance(cdf));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(21)]
    [InlineData(int.MinValue)]
    [InlineData(int.MaxValue)]
    public void Binomial_MassOutsideSupport_IsZero(int x)
    {
        new BinomialDistribution(20, 0.3).Mass(x).ShouldBe(0.0);
        new Binomial(20, 0.3).Mass(x).ShouldBe(0.0);
    }

    [Theory]
    [InlineData(0, 0.3, 0)]
    [InlineData(0, 0.0, 0)]
    [InlineData(0, 1.0, 0)]
    [InlineData(50, 0.0, 0)]
    [InlineData(50, 1.0, 50)]
    [InlineData(100_000, 1.0, 100_000)]
    public void Binomial_Degenerate_MassIsOneAtTheValue(int trials, double probability, int value)
    {
        var binomial = new BinomialDistribution(trials, probability);

        binomial.Mass(value).ShouldBe(1.0);
        binomial.Mass(value - 1).ShouldBe(0.0);
        binomial.Mass(value + 1).ShouldBe(0.0);
        binomial.Mass(int.MinValue).ShouldBe(0.0);
        binomial.Mass(int.MaxValue).ShouldBe(0.0);
    }

    [Theory]
    [InlineData(0, 0.3, 0)]
    [InlineData(50, 0.0, 0)]
    [InlineData(50, 1.0, 50)]
    [InlineData(100_000, 1.0, 100_000)]
    public void Binomial_DegenerateCdf_IsStepAtTheValue(int trials, double probability, int value)
    {
        var binomial = new BinomialDistribution(trials, probability);

        binomial.Cdf(int.MinValue).ShouldBe(0.0);
        binomial.Cdf(value - 1).ShouldBe(0.0);
        binomial.Cdf(value).ShouldBe(1.0);
        binomial.Cdf(value + 1).ShouldBe(1.0);
        binomial.Cdf(int.MaxValue).ShouldBe(1.0);
        binomial.DisplayRange.ShouldBe((value, value));
        binomial.BelowRangeProbability.ShouldBe(0.0);
        binomial.AboveRangeProbability.ShouldBe(0.0);
    }

    [Theory]
    [InlineData(4.0, 0, 0.01831563888873418029371802, 0.01831563888873418029371802)]
    [InlineData(4.0, 4, 0.1953668148131645897996589, 0.6288369351798735234176521)]
    [InlineData(4.0, 15, 0.00001503911676283217612148045, 0.9999951073892801221478446)]
    [InlineData(50.0, 20, 0.0000007560514918371915678966881, 0.000001235187221871001682384048)]
    [InlineData(50.0, 50, 0.05632500632519082541154874, 0.537516690853147543520643)]
    [InlineData(50.0, 90, 0.0000001048674010834501093044304, 0.9999998755491050279762143)]
    [InlineData(1.5, 0, 0.2231301601484298289332805, 0.2231301601484298289332805)]
    [InlineData(1.5, 3, 0.1255107150834917787749703, 0.934357545621549908658112)]
    public void Poisson_MassAndCdf_MatchReferenceValues(double rate, int x, double mass, double cdf)
    {
        var poisson = new PoissonDistribution(rate);

        poisson.Mass(x).ShouldBe(mass, Tolerance(mass));
        poisson.Cdf(x).ShouldBe(cdf, Tolerance(cdf));
        poisson.Mass(-1).ShouldBe(0.0);
        poisson.Mass(int.MinValue).ShouldBe(0.0);
    }

    [Fact]
    public void Cdf_OutsideTable_IsZeroOrOne()
    {
        var binomial = new Binomial(20, 0.3);
        binomial.Cdf(-1).ShouldBe(0.0);
        binomial.Cdf(int.MinValue).ShouldBe(0.0);
        binomial.Cdf(20).ShouldBe(1.0);
        binomial.Cdf(21).ShouldBe(1.0);
        binomial.Cdf(int.MaxValue).ShouldBe(1.0);

        var poisson = new Poisson(4.0);
        poisson.Cdf(-1).ShouldBe(0.0);
        poisson.Cdf(int.MinValue).ShouldBe(0.0);
        poisson.Cdf(poisson.TableMax).ShouldBe(1.0);
        poisson.Cdf(poisson.TableMax + 1).ShouldBe(1.0);
        poisson.Cdf(int.MaxValue).ShouldBe(1.0);
    }

    [Fact]
    public void Cdf_InsideTable_IsAtMostOne()
    {
        // Rounding in the ascending sum ends these tables slightly above 1 before their last
        // entry (Bin(50, 0.01) by about 1.6e-15), so the clamp is exercised.
        var binomials = new[] { (50, 0.01), (50, 0.08), (20, 0.3), (200, 0.5) };
        var poissons = new[] { new Poisson(1.2), new Poisson(3.0), new Poisson(4.0), new Poisson(50.0) };
        var tableAboveOne = 0;

        foreach (var (trials, probability) in binomials)
        {
            var binomial = new Binomial(trials, probability);
            tableAboveOne += AssertClampedTable(binomial.Cdf, binomial.TableCdf, trials);
        }

        foreach (var poisson in poissons)
        {
            tableAboveOne += AssertClampedTable(poisson.Cdf, poisson.TableCdf, poisson.TableMax);
        }

        tableAboveOne.ShouldBeGreaterThan(0);
    }

    [Fact]
    public void BinomialAndPoisson_MeanVariance_MatchClosedForms()
    {
        var binomial = new BinomialDistribution(20, 0.3);
        binomial.Mean.ShouldBe(20 * 0.3);
        binomial.Variance.ShouldBe(20 * 0.3 * (1.0 - 0.3));
        binomial.Mean.ShouldBe(6.0, 1e-14);
        binomial.Variance.ShouldBe(4.2, 1e-14);

        var degenerate = new BinomialDistribution(50, 1.0);
        degenerate.Mean.ShouldBe(50.0);
        degenerate.Variance.ShouldBe(0.0);

        var poisson = new PoissonDistribution(4.0);
        poisson.Mean.ShouldBe(4.0);
        poisson.Variance.ShouldBe(4.0);
    }

    [Theory]
    [InlineData("binom", 20, 0.3, 0, 13, 0.0, 0.0002610470070594672069978815)]
    [InlineData("binom", 200, 0.5, 77, 123, 0.0004225349723459633638238294, 0.0004225349723459633638238294)]
    [InlineData("pois", 0, 4.0, 0, 12, 0.0, 0.0002737168228555030003269107)]
    [InlineData("pois", 0, 50.0, 28, 75, 0.0002748447240776802954495019, 0.0003719691514945561020547089)]
    [InlineData("pois", 0, 1.5, 0, 7, 0.0, 0.0001695657288696701371769776)]
    public void RangeProbabilities_FollowTheCdfAndAreWithinZeroAndOne(
        string kind, int trials, double parameter, int lower, int upper, double below, double above)
    {
        DiscreteDistribution distribution = kind == "binom"
            ? new BinomialDistribution(trials, parameter)
            : new PoissonDistribution(parameter);

        distribution.DisplayRange.ShouldBe((lower, upper));
        distribution.BelowRangeProbability.ShouldBe(Math.Clamp(distribution.Cdf(lower - 1), 0.0, 1.0));
        distribution.AboveRangeProbability.ShouldBe(Math.Clamp(1.0 - distribution.Cdf(upper), 0.0, 1.0));
        distribution.BelowRangeProbability.ShouldBeInRange(0.0, 1.0);
        distribution.AboveRangeProbability.ShouldBeInRange(0.0, 1.0);

        // 1 - F cancels: absolute 1e-12 near zero.
        distribution.BelowRangeProbability.ShouldBe(below, 1e-12);
        distribution.AboveRangeProbability.ShouldBe(above, 1e-12);
    }

    [Fact]
    public void FromUniform_IsTheEngineInverseCdf()
    {
        var binomialDistribution = new BinomialDistribution(20, 0.3);
        var binomial = new Binomial(20, 0.3);
        var poissonDistribution = new PoissonDistribution(4.0);
        var poisson = new Poisson(4.0);
        var generator = new Xoshiro256StarStar(StreamKey.Item(StreamKey.Base(Seed.Default, "lab01", "obs"), 7));

        for (var i = 0; i < 10_000; i++)
        {
            var u = generator.NextUniform();
            binomialDistribution.FromUniform(u).ShouldBe(binomial.InverseCdf(u));
            poissonDistribution.FromUniform(u).ShouldBe(poisson.InverseCdf(u));
        }

        Should.Throw<ArgumentOutOfRangeException>(() => binomialDistribution.FromUniform(0.0)).ParamName.ShouldBe("u");
        Should.Throw<ArgumentOutOfRangeException>(() => poissonDistribution.FromUniform(1.0)).ParamName.ShouldBe("u");
    }

    // Asserts Cdf(x) = min(table F(x), 1) on 0..last-1 and Cdf(last) = 1; returns how many
    // table entries exceeded 1.
    private static int AssertClampedTable(Func<int, double> cdf, Func<int, double> tableCdf, int last)
    {
        var aboveOne = 0;
        var previous = 0.0;
        for (var x = 0; x < last; x++)
        {
            var table = tableCdf(x);
            if (table > 1.0)
            {
                aboveOne++;
            }

            var value = cdf(x);
            value.ShouldBe(Math.Min(table, 1.0), $"x = {x}");
            value.ShouldBeLessThanOrEqualTo(1.0);
            value.ShouldBeGreaterThanOrEqualTo(previous);
            previous = value;
        }

        cdf(last).ShouldBe(1.0);
        return aboveOne;
    }

    // Relative 1e-12 (Q-003 tolerances); every reference value here is far from zero.
    private static double Tolerance(double expected) => 1e-12 * Math.Abs(expected);
}
