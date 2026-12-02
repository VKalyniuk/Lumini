using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

// Reference values: mpmath 1.4.1 at 60 digits, printed to 25 significant digits. The power at
// Delta 2.5 is ncdf(-c + 2.5) + ncdf(-c - 2.5) with c = -sqrt(2) erfinv(2 (alpha / 2) - 1) of the
// exact double alpha.
public class Lab05TheoryTests
{
    private static readonly Lab05Parameters Defaults = Lab05Parameters.From(Lab05.Definition.Defaults());

    [Theory]
    [InlineData(0.001)]
    [InlineData(0.01)]
    [InlineData(0.05)]
    [InlineData(0.5)]
    public void For_CriticalValue_IsMinusInverseCdfOfHalfAlpha(double alpha)
    {
        var theory = Lab05Theory.For(Defaults with { Alpha = alpha });

        theory.Alpha.ShouldBe(alpha);
        Bits(theory.CriticalValue).ShouldBe(Bits(-Normal.InverseCdf(alpha / 2)));
    }

    [Theory]
    [InlineData(1, 0.0, 0.0, 1.0)]
    [InlineData(25, 0.0, 0.5, 1.0)]
    [InlineData(7, -1.2, 3.7, 2.3)]
    [InlineData(500, 5.0, -5.0, 0.1)]
    public void For_Delta_IsRootNMuMinusMu0OverSigma(int n, double mu0, double mu, double sigma)
    {
        var theory = Lab05Theory.For(Defaults with { Observations = n, Mu0 = mu0, Mu = mu, Sigma = sigma });

        Bits(theory.Delta).ShouldBe(Bits(Math.Sqrt(n) * (mu - mu0) / sigma));
    }

    [Theory]
    [InlineData(0.001, 0.0, 1.0, 1)]
    [InlineData(0.05, 0.0, 1.0, 25)]
    [InlineData(0.5, -3.3, 4.2, 500)]
    [InlineData(0.01, 5.0, 0.1, 7)]
    public void For_Power_AtMuEqualsMu0_IsAlpha(double alpha, double mu, double sigma, int n)
    {
        var theory = Lab05Theory.For(Defaults with { Alpha = alpha, Mu0 = mu, Mu = mu, Sigma = sigma, Observations = n });

        theory.Delta.ShouldBe(0.0);
        theory.Power.ShouldBe(alpha, 1e-12 * alpha);
    }

    [Theory]
    [InlineData(0.05, 0.7054180011138002209242152)]
    [InlineData(0.01, 0.4697776440926832904693628)]
    public void For_Power_ReferenceValues(double alpha, double expected)
    {
        // n 25, mu 0.5, mu0 0, sigma 1: Delta = 5 * 0.5 = 2.5 exactly.
        var theory = Lab05Theory.For(Defaults with { Alpha = alpha, Mu = 0.5 });

        theory.Delta.ShouldBe(2.5);
        theory.Power.ShouldBe(expected, 1e-12 * expected);
        Lab05Theory.For(Defaults with { Alpha = alpha, Mu = -0.5 }).Power.ShouldBe(expected, 1e-12 * expected);
    }

    [Fact]
    public void For_ExpectedRates_FollowIsNullTrue()
    {
        var nullTrue = Lab05Theory.For(Defaults with { Mu0 = 1.5, Mu = 1.5 });
        nullTrue.IsNullTrue.ShouldBeTrue();
        Bits(nullTrue.ExpectedRejectionRate).ShouldBe(Bits(nullTrue.Alpha));

        var nullFalse = Lab05Theory.For(Defaults with { Mu0 = 1.5, Mu = 1.7 });
        nullFalse.IsNullTrue.ShouldBeFalse();
        Bits(nullFalse.ExpectedRejectionRate).ShouldBe(Bits(nullFalse.Power));
        nullFalse.ExpectedRejectionRate.ShouldBeGreaterThan(nullFalse.Alpha);
    }

    [Theory]
    [InlineData(0.0, 1)]
    [InlineData(0.0, 20)]
    [InlineData(0.5, 7)]
    [InlineData(-2.0, 100)]
    public void For_ExpectedFamilyRate_IsOneMinusOneMinusRateToTheM(double mu, int m)
    {
        var theory = Lab05Theory.For(Defaults with { Mu = mu, FamilySize = m });

        Bits(theory.ExpectedFamilyRate).ShouldBe(Bits(1 - Math.Pow(1 - theory.ExpectedRejectionRate, m)));
        if (mu == 0 && m == 20)
        {
            // 1 - 0.95^20.
            theory.ExpectedFamilyRate.ShouldBe(0.6415140775914581, 1e-12);
        }
    }

    [Theory]
    [InlineData(0.0, 0.0, 1.0, 25, 0.05)]
    [InlineData(-1.2, 3.7, 2.3, 7, 0.01)]
    [InlineData(5.0, -5.0, 0.1, 500, 0.001)]
    [InlineData(0.0, 0.2, 1.0, 25, 0.5)]
    public void PowerAt_EqualsPowerAtTheParametersMu(double mu0, double mu, double sigma, int n, double alpha)
    {
        var parameters = Defaults with { Mu0 = mu0, Mu = mu, Sigma = sigma, Observations = n, Alpha = alpha };
        var theory = Lab05Theory.For(parameters);

        Bits(theory.PowerAt(parameters.Mu)).ShouldBe(Bits(theory.Power));
        Bits(theory.PowerAt(0.3)).ShouldBe(Bits(Lab05Theory.For(parameters with { Mu = 0.3 }).Power));
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void PowerAt_NonFiniteMu_Throws(double mu)
    {
        var theory = Lab05Theory.For(Defaults);

        Should.Throw<ArgumentOutOfRangeException>(() => theory.PowerAt(mu)).ParamName.ShouldBe("mu");
    }

    [Fact]
    public void For_InvalidParameters_Throws()
    {
        Should.Throw<ArgumentNullException>(() => Lab05Theory.For(null!));
        Should.Throw<ArgumentException>(() => Lab05Theory.For(Defaults with { Mu0 = 5.5 }));
        Should.Throw<ArgumentException>(() => Lab05Theory.For(Defaults with { Mu = double.NaN }));
        Should.Throw<ArgumentException>(() => Lab05Theory.For(Defaults with { Sigma = 0 }));
        Should.Throw<ArgumentException>(() => Lab05Theory.For(Defaults with { Observations = 0 }));
        Should.Throw<ArgumentException>(() => Lab05Theory.For(Defaults with { Alpha = 0 }));
        Should.Throw<ArgumentException>(() => Lab05Theory.For(Defaults with { Alpha = 0.6 }));
        Should.Throw<ArgumentException>(() => Lab05Theory.For(Defaults with { Replicates = 10_001 }));
        Should.Throw<ArgumentException>(() => Lab05Theory.For(Defaults with { FamilySize = 101 }));
        Should.Throw<ArgumentException>(() => Lab05Theory.For(Defaults with { Observations = 500, Replicates = 4_001 }));
    }

    [Fact]
    public void For_EqualsSnapshotTheory()
    {
        var small = Defaults with { Observations = 7, Replicates = 60 };
        foreach (var parameters in new[] { small, small with { Mu0 = -1.2, Mu = 3.7, Sigma = 2.3, Alpha = 0.01, FamilySize = 7 } })
        {
            var theory = Lab05Theory.For(parameters);
            var run = new Lab05Run(parameters, Seed.Default);
            var unfilled = Lab05Run.Unfilled(parameters, Seed.Default);
            foreach (var actual in new[] { run.Snapshot(0).Theory, run.Snapshot(run.Max).Theory, unfilled.Snapshot(0).Theory, unfilled.Provisional(unfilled.Max).Theory })
            {
                actual.ShouldBe(theory);
                Bits(actual.Power).ShouldBe(Bits(theory.Power));
                Bits(actual.Delta).ShouldBe(Bits(theory.Delta));
                Bits(actual.CriticalValue).ShouldBe(Bits(theory.CriticalValue));
            }

            // A retargeted run's theory is the new parameters' theory.
            var retargeted = new Lab05Run(small with { Mu = 0.5 }, Seed.Default);
            retargeted.Retarget(parameters, Seed.Default);
            retargeted.Snapshot(retargeted.Ready).Theory.ShouldBe(theory);
        }
    }

    private static long Bits(double value) => BitConverter.DoubleToInt64Bits(value);
}
