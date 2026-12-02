using Kmg.Lumini.Quant.LabEngine.Distributions;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests.Distributions;

// Expected values are doc 04's catalogue formulas evaluated in Python double arithmetic:
//   Normal 0, 0; Uniform 0, -6/5; Exponential 2, 6;
//   Bin(m, p): (1 - 2p) / sqrt(m p (1 - p)), (1 - 6 p (1 - p)) / (m p (1 - p));
//   Pois(r): 1 / sqrt(r), 1 / r.
public class DistributionMomentsTests
{
    private const double Tolerance = 1e-12;

    public static TheoryData<string, double, double> CatalogueCases() => new()
    {
        { "Normal(0, 1)", 0.0, 0.0 },
        { "Normal(-3, 2.5)", 0.0, 0.0 },
        { "Uniform(0, 1)", 0.0, -1.2 },
        { "Uniform(-10, 10)", 0.0, -1.2 },
        { "Exponential(1)", 2.0, 6.0 },
        { "Exponential(0.1)", 2.0, 6.0 },
        // m p (1 - p) = 4.2: (0.4 / sqrt(4.2), (1 - 1.26) / 4.2).
        { "Binomial(20, 0.3)", 0.19518001458970669, -0.061904761904761865 },
        // Symmetric: 0, (1 - 1.5) / 25.
        { "Binomial(100, 0.5)", 0.0, -0.02 },
        // m p (1 - p) = 0.0099: (0.98 / sqrt(0.0099), (1 - 0.0594) / 0.0099).
        { "Binomial(1, 0.01)", 9.849370589540278, 95.01010101010101 },
        // Mirror of Bin(1, 0.01): skewness negates, kurtosis is the same.
        { "Binomial(1, 0.99)", -9.849370589540278, 95.01010101010101 },
        { "Poisson(4)", 0.5, 0.25 },
        { "Poisson(0.1)", 3.1622776601683795, 10.0 },
        { "Poisson(50)", 0.1414213562373095, 0.02 },
    };

    [Theory]
    [MemberData(nameof(CatalogueCases))]
    public void SkewnessAndExcessKurtosis_EachCatalogueDistribution_MatchTheCatalogueFormulas(
        string distribution, double skewness, double excessKurtosis)
    {
        var (actualSkewness, actualExcessKurtosis) = Moments(distribution);

        actualSkewness.ShouldBe(skewness, Tolerance * Math.Max(1.0, Math.Abs(skewness)));
        actualExcessKurtosis.ShouldBe(excessKurtosis, Tolerance * Math.Max(1.0, Math.Abs(excessKurtosis)));
    }

    [Theory]
    [InlineData(20, 0.0)]
    [InlineData(20, 1.0)]
    [InlineData(1, 0.0)]
    [InlineData(200, 1.0)]
    [InlineData(0, 0.3)]
    public void SkewnessAndExcessKurtosis_DegenerateBinomial_Throw(int trials, double probability)
    {
        var binomial = new BinomialDistribution(trials, probability);

        Should.Throw<InvalidOperationException>(() => binomial.Skewness)
            .Message.ShouldContain("undefined for a degenerate distribution");
        Should.Throw<InvalidOperationException>(() => binomial.ExcessKurtosis)
            .Message.ShouldContain("undefined for a degenerate distribution");
    }

    private static (double Skewness, double ExcessKurtosis) Moments(string distribution) => distribution switch
    {
        "Normal(0, 1)" => Of(new NormalDistribution(0.0, 1.0)),
        "Normal(-3, 2.5)" => Of(new NormalDistribution(-3.0, 2.5)),
        "Uniform(0, 1)" => Of(new UniformDistribution(0.0, 1.0)),
        "Uniform(-10, 10)" => Of(new UniformDistribution(-10.0, 10.0)),
        "Exponential(1)" => Of(new ExponentialDistribution(1.0)),
        "Exponential(0.1)" => Of(new ExponentialDistribution(0.1)),
        "Binomial(20, 0.3)" => Of(new BinomialDistribution(20, 0.3)),
        "Binomial(100, 0.5)" => Of(new BinomialDistribution(100, 0.5)),
        "Binomial(1, 0.01)" => Of(new BinomialDistribution(1, 0.01)),
        "Binomial(1, 0.99)" => Of(new BinomialDistribution(1, 0.99)),
        "Poisson(4)" => Of(new PoissonDistribution(4.0)),
        "Poisson(0.1)" => Of(new PoissonDistribution(0.1)),
        "Poisson(50)" => Of(new PoissonDistribution(50.0)),
        _ => throw new ArgumentOutOfRangeException(nameof(distribution), distribution, "Unknown case."),
    };

    private static (double, double) Of(ContinuousDistribution d) => (d.Skewness, d.ExcessKurtosis);

    private static (double, double) Of(DiscreteDistribution d) => (d.Skewness, d.ExcessKurtosis);
}
