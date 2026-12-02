using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

// Reference values: mpmath 1.4.1 at 60 digits, printed to 25 significant digits.
// c4(n) = sqrt(2 / (n - 1)) gamma(n / 2) / gamma((n - 1) / 2); c4(2) = sqrt(2 / pi).
// The naive z coverage 2 F_{t,df}(z) - 1 at z = sqrt(2) erfinv(conf) (R's qnorm((1 + conf) / 2)),
// with F_{t,df}(z) = 1 - betainc(df/2, 1/2, 0, df/(df + z^2), regularized) / 2 and conf the exact
// double; R's 2*pt(qnorm(0.975), 9) - 1 is the first row.
public class Lab04TheoryTests
{
    private static readonly Lab04Parameters Defaults = Lab04Parameters.From(Lab04.Definition.Defaults());

    [Theory]
    [InlineData(2, 0.7978845608028653558798921)]
    [InlineData(3, 0.8862269254527580136490837)]
    [InlineData(10, 0.9726592741215882433583447)]
    [InlineData(30, 0.9914180532926729188386463)]
    [InlineData(200, 0.9987445126645505869809628)]
    public void C4_ReferenceValues_WithinRelativeOneEMinusTwelve(int n, double expected)
    {
        Lab04Theory.C4Of(n).ShouldBe(expected, 1e-12 * expected);
        Lab04Theory.For(Defaults with { Observations = n }).C4.ShouldBe(Lab04Theory.C4Of(n));
    }

    [Theory]
    [InlineData(0.95, 10)]
    [InlineData(0.90, 2)]
    [InlineData(0.999, 200)]
    public void For_StudentT_QuantileIsTAndCoverageIsConfidence(double confidence, int n)
    {
        var theory = Lab04Theory.For(Defaults with { Confidence = confidence, Observations = n, Method = Lab04Method.StudentT });

        theory.Quantile.ShouldBe(StudentT.InverseCdf(1 - (1 - confidence) / 2, n - 1));
        theory.Coverage.ShouldBe(confidence);
    }

    [Theory]
    [InlineData(0.95, 10, 0.9183508682693182612422178)]
    [InlineData(0.95, 3, 0.8109375885315385199582338)]
    [InlineData(0.99, 100, 0.988522507378164274393764)]
    [InlineData(0.90, 2, 0.6522467167476297315220941)]
    public void For_NaiveZ_QuantileIsZAndCoverageIsTwoFtMinusOne(double confidence, int n, double expected)
    {
        var theory = Lab04Theory.For(Defaults with { Confidence = confidence, Observations = n, Method = Lab04Method.NaiveZ });

        theory.Quantile.ShouldBe(Normal.InverseCdf(1 - (1 - confidence) / 2));
        theory.Coverage.ShouldBe(expected, 1e-10 * expected);
    }

    [Theory]
    [InlineData(Lab04Method.StudentT, 2, 0.1)]
    [InlineData(Lab04Method.StudentT, 10, 1)]
    [InlineData(Lab04Method.NaiveZ, 200, 5)]
    public void For_ExpectedWidth_IsTwoQSigmaC4OverRootN(Lab04Method method, int n, double sigma)
    {
        var theory = Lab04Theory.For(Defaults with { Method = method, Observations = n, Sigma = sigma });

        var expected = 2 * theory.Quantile * sigma * Lab04Theory.C4Of(n) / Math.Sqrt(n);
        theory.ExpectedWidth.ShouldBe(expected, 1e-15 * expected);
    }

    [Theory]
    [InlineData(2, 0.1)]
    [InlineData(10, 2)]
    [InlineData(200, 5)]
    public void For_Variances_AreSigmaSquaredAndBiasedExpectation(int n, double sigma)
    {
        var theory = Lab04Theory.For(Defaults with { Observations = n, Sigma = sigma });

        theory.Variance.ShouldBe(sigma * sigma, 1e-15 * sigma * sigma);
        theory.ExpectedBiasedVariance.ShouldBe((n - 1) * sigma * sigma / n, 1e-15 * sigma * sigma);
    }

    [Theory]
    [InlineData(Lab04Method.StudentT, 10, 0.95, 0.0, 1.0)]
    [InlineData(Lab04Method.NaiveZ, 3, 0.99, 3.7, 2.3)]
    [InlineData(Lab04Method.StudentT, 2, 0.5, -10.0, 0.1)]
    [InlineData(Lab04Method.NaiveZ, 20, 0.999, 10.0, 5.0)]
    public void For_EqualsSnapshotTheory(Lab04Method method, int n, double confidence, double mu, double sigma)
    {
        var parameters = Defaults with
        {
            Method = method, Observations = n, Confidence = confidence, Mu = mu, Sigma = sigma, Replicates = 20,
        };
        var run = new Lab04Run(parameters, Seed.Default);
        var theory = Lab04Theory.For(parameters);

        foreach (var snapshot in new[] { run.Snapshot(0), run.Snapshot(run.Max), run.Provisional(run.Max) })
        {
            Bits(snapshot.Theory.Quantile).ShouldBe(Bits(theory.Quantile));
            Bits(snapshot.Theory.Coverage).ShouldBe(Bits(theory.Coverage));
            Bits(snapshot.Theory.ExpectedWidth).ShouldBe(Bits(theory.ExpectedWidth));
            Bits(snapshot.Theory.C4).ShouldBe(Bits(theory.C4));
            Bits(snapshot.Theory.Variance).ShouldBe(Bits(theory.Variance));
            Bits(snapshot.Theory.ExpectedBiasedVariance).ShouldBe(Bits(theory.ExpectedBiasedVariance));
            snapshot.Theory.ShouldBe(theory);
        }

        // A run retargeted to the parameters from others has the same theory.
        var retargeted = new Lab04Run(Defaults with { Replicates = 20 }, Seed.Default);
        retargeted.Retarget(parameters, Seed.Default);
        retargeted.Snapshot(0).Theory.ShouldBe(theory);
    }

    [Fact]
    public void For_InvalidParameters_Throws()
    {
        Should.Throw<ArgumentNullException>(() => Lab04Theory.For(null!));
        Should.Throw<ArgumentException>(() => Lab04Theory.For(Defaults with { Observations = 1 }));
        Should.Throw<ArgumentException>(() => Lab04Theory.For(Defaults with { Sigma = 0 }));
        Should.Throw<ArgumentException>(() => Lab04Theory.For(Defaults with { Confidence = 0.9999 }));
        Should.Throw<ArgumentException>(() => Lab04Theory.For(Defaults with { Method = (Lab04Method)2 }));
        Should.Throw<ArgumentException>(() => Lab04Theory.For(Defaults with { Replicates = 2_001 }));
    }

    private static long Bits(double value) => BitConverter.DoubleToInt64Bits(value);
}
