using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

// Doubles are checked at relative 1e-12 (or absolute 1e-12 near zero) (spec Q-030 Acceptance).
public class Lab09TheoryTests
{
    private static readonly Lab09Parameters Defaults = Lab09Parameters.From(Lab09.Definition.Defaults());

    // The 99.9 % quantile of the standard normal, by the engine's own inverse CDF (ENG-52).
    private static readonly double Q = -Normal.InverseCdf(0.001);

    [Theory]
    [InlineData(0.045, 1.2, 0.05, 0.002916, 0.0025)]
    [InlineData(0.1, 3.0, 0.1, 0.09, 0.01)]
    [InlineData(0.01, -1.0, 0.0, 0.0001, 0.0)]
    [InlineData(0.05, 0.0, 0.02, 0.0, 0.0004)]
    public void Variances_AreBetaSquaredSigmaXSquaredAndSigmaEpsSquared(
        double marketVolatility, double beta, double idiosyncraticVolatility, double systematic, double idiosyncratic)
    {
        var theory = TheoryOf(marketVolatility: marketVolatility, beta: beta, idiosyncraticVolatility: idiosyncraticVolatility);

        Close(theory.SystematicVariance, systematic);
        Close(theory.IdiosyncraticVariance, idiosyncratic);
        Close(theory.TotalVariance, systematic + idiosyncratic);
        theory.TotalVariance.ShouldBe(theory.SystematicVariance + theory.IdiosyncraticVariance);
    }

    [Theory]
    [InlineData(0.045, 1.2, 0.05, 0.002916 / 0.005416)]
    [InlineData(0.045, 1.0, 0.1, 0.002025 / 0.012025)]
    [InlineData(0.045, 1.0, 0.0, 1.0)]
    [InlineData(0.045, 0.0, 0.05, 0.0)]
    [InlineData(0.1, -1.0, 0.1, 0.5)]
    public void RSquared_IsSystematicOverTotal(double marketVolatility, double beta, double idiosyncraticVolatility, double expected)
    {
        var theory = TheoryOf(marketVolatility: marketVolatility, beta: beta, idiosyncraticVolatility: idiosyncraticVolatility);

        theory.RSquared.IsDefined.ShouldBeTrue();
        Close(theory.RSquared.Value, expected);
        theory.RSquared.Value.ShouldBe(theory.SystematicVariance / theory.TotalVariance);
    }

    [Fact]
    public void RSquared_ZeroBetaAndZeroIdiosyncratic_IsUndefinedNoSpread()
    {
        var theory = TheoryOf(beta: 0, idiosyncraticVolatility: 0);

        theory.TotalVariance.ShouldBe(0);
        theory.RSquared.IsDefined.ShouldBeFalse();
        theory.RSquared.Reason.ShouldBe(new NoSpread());
    }

    [Theory]
    [InlineData(0.006, 1.2, 0.0, 0.0072)]
    [InlineData(0.006, 1.2, 0.005, 0.0122)]
    [InlineData(-0.02, 3.0, 0.02, -0.04)]
    [InlineData(0.03, -1.0, -0.02, -0.05)]
    [InlineData(0.01, 0.0, 0.003, 0.003)]
    public void AssetMean_IsAlphaPlusBetaMarketMean(double marketMean, double beta, double alpha, double expected)
    {
        var theory = TheoryOf(marketMean: marketMean, beta: beta, alpha: alpha);

        Close(theory.AssetMean, expected);
    }

    [Theory]
    [InlineData(0.0, 0.0025, 1.2, -0.0005)]
    [InlineData(0.005, 0.0025, 1.2, 0.0045)]
    [InlineData(0.0, 0.01, -1.0, 0.02)]
    [InlineData(0.01, 0.0, 3.0, 0.01)]
    [InlineData(-0.02, 0.01, 1.0, -0.02)]
    public void RawIntercept_IsAlphaPlusRiskFreeTimesOneMinusBeta(double alpha, double riskFree, double beta, double expected)
    {
        var theory = TheoryOf(alpha: alpha, riskFree: riskFree, beta: beta);

        Close(theory.RawIntercept, expected);
    }

    [Fact]
    public void SmlMeanAt_IsBetaTimesMarketMean()
    {
        var theory = TheoryOf(marketMean: 0.006);

        Close(theory.SmlMeanAt(0), 0);
        Close(theory.SmlMeanAt(0.5), 0.003);
        Close(theory.SmlMeanAt(1), 0.006);
        Close(theory.SmlMeanAt(2), 0.012);
        Close(theory.SmlMeanAt(-1), -0.006);
        foreach (var beta in Lab09.SmlBetas)
        {
            theory.SmlMeanAt(beta).ShouldBe(beta * 0.006);
        }

        Close(TheoryOf(marketMean: -0.02).SmlMeanAt(1.5), -0.03);
        Should.Throw<ArgumentOutOfRangeException>(() => theory.SmlMeanAt(double.NaN));
        Should.Throw<ArgumentOutOfRangeException>(() => theory.SmlMeanAt(double.PositiveInfinity));
    }

    [Theory]
    [InlineData(0.006, 0.045, 1.2, 0.0, 0.05)]
    [InlineData(-0.02, 0.01, -1.0, 0.02, 0.0)]
    [InlineData(0.03, 0.1, 3.0, -0.02, 0.1)]
    [InlineData(0.0, 0.05, 0.0, 0.0, 0.0)]
    public void Ranges_AreEng52QuantilesOfModelValues(
        double marketMean, double marketVolatility, double beta, double alpha, double idiosyncraticVolatility)
    {
        var theory = TheoryOf(
            marketMean: marketMean,
            marketVolatility: marketVolatility,
            beta: beta,
            alpha: alpha,
            idiosyncraticVolatility: idiosyncraticVolatility);
        var assetMean = alpha + beta * marketMean;
        var assetSpread = Math.Sqrt(beta * beta * marketVolatility * marketVolatility
            + idiosyncraticVolatility * idiosyncraticVolatility);

        Close(theory.MarketRange.Lower, marketMean - Q * marketVolatility);
        Close(theory.MarketRange.Upper, marketMean + Q * marketVolatility);
        Close(theory.AssetRange.Lower, assetMean - Q * assetSpread);
        Close(theory.AssetRange.Upper, assetMean + Q * assetSpread);

        // q is the 99.9 % quantile, about 3.09.
        Q.ShouldBe(3.090232306167813, 1e-12);

        // The ranges move with the model values only: neither n, R_f nor the view enters them.
        var other = Lab09Theory.For(Defaults with
        {
            MarketMean = marketMean,
            MarketVolatility = marketVolatility,
            Beta = beta,
            Alpha = alpha,
            IdiosyncraticVolatility = idiosyncraticVolatility,
            RiskFree = 0.01,
            Periods = 3,
            ShowRaw = true,
        });
        other.MarketRange.ShouldBe(theory.MarketRange);
        other.AssetRange.ShouldBe(theory.AssetRange);
    }

    [Fact]
    public void For_InvalidParameters_Throws()
    {
        Should.Throw<ArgumentNullException>(() => Lab09Theory.For(null!));
        Should.Throw<ArgumentException>(() => Lab09Theory.For(Defaults with { MarketMean = -0.021 }));
        Should.Throw<ArgumentException>(() => Lab09Theory.For(Defaults with { MarketMean = 0.031 }));
        Should.Throw<ArgumentException>(() => Lab09Theory.For(Defaults with { MarketVolatility = 0.009 }));
        Should.Throw<ArgumentException>(() => Lab09Theory.For(Defaults with { MarketVolatility = double.NaN }));
        Should.Throw<ArgumentException>(() => Lab09Theory.For(Defaults with { Beta = -1.1 }));
        Should.Throw<ArgumentException>(() => Lab09Theory.For(Defaults with { Beta = 3.1 }));
        Should.Throw<ArgumentException>(() => Lab09Theory.For(Defaults with { Alpha = 0.021 }));
        Should.Throw<ArgumentException>(() => Lab09Theory.For(Defaults with { IdiosyncraticVolatility = -0.001 }));
        Should.Throw<ArgumentException>(() => Lab09Theory.For(Defaults with { IdiosyncraticVolatility = 0.11 }));
        Should.Throw<ArgumentException>(() => Lab09Theory.For(Defaults with { RiskFree = -0.001 }));
        Should.Throw<ArgumentException>(() => Lab09Theory.For(Defaults with { RiskFree = double.PositiveInfinity }));
        Should.Throw<ArgumentException>(() => Lab09Theory.For(Defaults with { Periods = 2 }));
        Should.Throw<ArgumentException>(() => Lab09Theory.For(Defaults with { Periods = 2_001 }));
    }

    [Theory]
    [InlineData(0.006, 0.045, 1.2, 0.0, 0.05, 0.0025, 120)]
    [InlineData(-0.02, 0.01, -1.0, 0.02, 0.0, 0.0, 3)]
    [InlineData(0.03, 0.1, 3.0, -0.02, 0.1, 0.01, 2_000)]
    [InlineData(0.0, 0.05, 0.0, 0.0, 0.0, 0.005, 20)]
    [InlineData(0.006, 0.045, 1.0, 0.005, 1e-160, 0.0025, 57)]
    public void For_EqualsSnapshotTheory(
        double marketMean,
        double marketVolatility,
        double beta,
        double alpha,
        double idiosyncraticVolatility,
        double riskFree,
        int periods)
    {
        var parameters = Defaults with
        {
            MarketMean = marketMean,
            MarketVolatility = marketVolatility,
            Beta = beta,
            Alpha = alpha,
            IdiosyncraticVolatility = idiosyncraticVolatility,
            RiskFree = riskFree,
            Periods = periods,
        };
        var expected = Lab09Theory.For(parameters);

        // A snapshot at 0 of an unfilled run, and at n and below of a complete one.
        var complete = new Lab09Run(parameters, Seed.Default);
        var snapshots = new[]
        {
            Lab09Run.Unfilled(parameters, Seed.Default).Snapshot(0),
            complete.Snapshot(periods),
            complete.Snapshot(periods / 2),
            complete.Provisional(1),
        };

        foreach (var snapshot in snapshots)
        {
            var actual = snapshot.Theory;
            actual.ShouldNotBeSameAs(expected);
            Bits(actual.MarketMean).ShouldBe(Bits(expected.MarketMean), "m_x");
            Bits(actual.MarketVolatility).ShouldBe(Bits(expected.MarketVolatility), "s_x");
            Bits(actual.Beta).ShouldBe(Bits(expected.Beta), "beta");
            Bits(actual.Alpha).ShouldBe(Bits(expected.Alpha), "alpha");
            Bits(actual.IdiosyncraticVolatility).ShouldBe(Bits(expected.IdiosyncraticVolatility), "s_eps");
            Bits(actual.RiskFree).ShouldBe(Bits(expected.RiskFree), "R_f");
            Bits(actual.SystematicVariance).ShouldBe(Bits(expected.SystematicVariance), "systematic");
            Bits(actual.IdiosyncraticVariance).ShouldBe(Bits(expected.IdiosyncraticVariance), "idiosyncratic");
            Bits(actual.TotalVariance).ShouldBe(Bits(expected.TotalVariance), "total");
            actual.RSquared.IsDefined.ShouldBe(expected.RSquared.IsDefined, "R^2 defined");
            if (expected.RSquared.IsDefined)
            {
                Bits(actual.RSquared.Value).ShouldBe(Bits(expected.RSquared.Value), "R^2");
            }
            else
            {
                actual.RSquared.Reason.ShouldBe(expected.RSquared.Reason, "R^2 reason");
            }

            Bits(actual.AssetMean).ShouldBe(Bits(expected.AssetMean), "asset mean");
            Bits(actual.RawIntercept).ShouldBe(Bits(expected.RawIntercept), "raw intercept");
            Bits(actual.MarketRange.Lower).ShouldBe(Bits(expected.MarketRange.Lower), "market lower");
            Bits(actual.MarketRange.Upper).ShouldBe(Bits(expected.MarketRange.Upper), "market upper");
            Bits(actual.AssetRange.Lower).ShouldBe(Bits(expected.AssetRange.Lower), "asset lower");
            Bits(actual.AssetRange.Upper).ShouldBe(Bits(expected.AssetRange.Upper), "asset upper");
            foreach (var smlBeta in Lab09.SmlBetas)
            {
                Bits(actual.SmlMeanAt(smlBeta)).ShouldBe(Bits(expected.SmlMeanAt(smlBeta)), $"SML {smlBeta}");
            }
        }
    }

    private static long Bits(double x) => BitConverter.DoubleToInt64Bits(x);

    private static Lab09Theory TheoryOf(
        double marketMean = 0.006,
        double marketVolatility = 0.045,
        double beta = 1.2,
        double alpha = 0,
        double idiosyncraticVolatility = 0.05,
        double riskFree = 0.0025) =>
        Lab09Theory.For(Defaults with
        {
            MarketMean = marketMean,
            MarketVolatility = marketVolatility,
            Beta = beta,
            Alpha = alpha,
            IdiosyncraticVolatility = idiosyncraticVolatility,
            RiskFree = riskFree,
        });

    private static void Close(double actual, double expected, double relative = 1e-12)
    {
        var tolerance = Math.Abs(expected) < 1 ? relative : relative * Math.Abs(expected);
        actual.ShouldBe(expected, tolerance);
    }
}
