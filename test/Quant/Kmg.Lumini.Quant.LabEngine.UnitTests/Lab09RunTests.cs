using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

// Values the run computes by the same IEEE operations as a test's reference are compared
// bitwise; values checked against an independent formula (a direct two-pass OLS or sample
// variance) at relative 1e-12, or absolute 1e-12 near zero (spec Q-030 Acceptance).
public class Lab09RunTests
{
    private static readonly Lab09Parameters Defaults = Lab09Parameters.From(Lab09.Definition.Defaults());

    private static readonly Seed OtherSeed = new(0x5eed_0001);

    // The size rule (spec Q-030, Acceptance): n <= 100 for the sequence, chunk and retarget tests.
    private static readonly Lab09Parameters Small = Defaults with { Periods = 100 };

    // try-true-alpha's values: a real alpha, a smaller s_eps, n 240.
    private static readonly Lab09Parameters TrueAlpha = Defaults with { Alpha = 0.005, IdiosyncraticVolatility = 0.02, Periods = 240 };

    // Every model value away from its default, se >= 0.01 (the direct-OLS rule).
    private static readonly Lab09Parameters Mixed = Defaults with
    {
        MarketMean = -0.01, MarketVolatility = 0.08, Beta = -0.5, Alpha = 0.01, IdiosyncraticVolatility = 0.03, RiskFree = 0.008, Periods = 37,
    };

    private static readonly Lab09Parameters[] OlsCases = [Defaults, TrueAlpha, Mixed];

    // ---- Shocks and excess returns ----

    [Fact]
    public void Shocks_AreTheLab09MarketAndAssetStreamsInOrder()
    {
        foreach (var seed in new[] { Seed.Default, new Seed(0), new Seed(0xffffffff) })
        {
            var run = new Lab09Run(Small with { Periods = 90 }, seed);
            var market = BaseNormals(seed, Lab09.MarketStreamName, 0, 90);
            var asset = BaseNormals(seed, Lab09.AssetStreamName, 0, 90);
            for (var t = 0; t < 90; t++)
            {
                Bits(run.MarketShock(t)).ShouldBe(Bits(market[t]), $"seed {seed}, market t = {t}");
                Bits(run.AssetShock(t)).ShouldBe(Bits(asset[t]), $"seed {seed}, asset t = {t}");
            }

            // No model parameter and not n enter the draws: the same shocks under another model.
            var other = new Lab09Run(
                Small with { MarketMean = 0.03, MarketVolatility = 0.01, Beta = -1, Alpha = 0.02, IdiosyncraticVolatility = 0, Periods = 40 },
                seed);
            for (var t = 0; t < 40; t++)
            {
                Bits(other.MarketShock(t)).ShouldBe(Bits(market[t]), $"seed {seed}, market t = {t}");
                Bits(other.AssetShock(t)).ShouldBe(Bits(asset[t]), $"seed {seed}, asset t = {t}");
            }
        }

        // The two streams differ from each other, and the market is not asset item 1.
        var run0 = new Lab09Run(Small, Seed.Default);
        run0.MarketShock(0).ShouldNotBe(run0.AssetShock(0));
        run0.MarketShock(0).ShouldNotBe(BaseNormals(Seed.Default, Lab09.AssetStreamName, 1, 1)[0]);
    }

    [Fact]
    public void Excess_IsTheModelTransformOfTheShocks()
    {
        foreach (var parameters in new[] { Small, Mixed, Small with { IdiosyncraticVolatility = 0, Beta = 3, MarketMean = 0.03 } })
        {
            var run = new Lab09Run(parameters, Seed.Default);
            for (var t = 0; t < parameters.Periods; t++)
            {
                var x = parameters.MarketMean + parameters.MarketVolatility * run.MarketShock(t);
                var y = parameters.Alpha + parameters.Beta * x + parameters.IdiosyncraticVolatility * run.AssetShock(t);
                Bits(run.MarketExcess(t)).ShouldBe(Bits(x), $"{parameters}, x t = {t}");
                Bits(run.AssetExcess(t)).ShouldBe(Bits(y), $"{parameters}, y t = {t}");
            }
        }
    }

    [Fact]
    public void Accessors_OutOfRangeOrBeyondReady_Throw()
    {
        var run = Lab09Run.Unfilled(Small, Seed.Default);
        var accessors = new Action<int>[]
        {
            t => run.MarketShock(t),
            t => run.AssetShock(t),
            t => run.MarketExcess(t),
            t => run.AssetExcess(t),
        };

        foreach (var access in accessors)
        {
            Should.Throw<ArgumentOutOfRangeException>(() => access(-1)).ParamName.ShouldBe("period");
            Should.Throw<ArgumentOutOfRangeException>(() => access(Small.Periods)).ParamName.ShouldBe("period");
            Should.Throw<InvalidOperationException>(() => access(0));
        }

        run.Fill(10, int.MaxValue).ShouldBe(10);
        var complete = new Lab09Run(Small, Seed.Default);
        foreach (var access in accessors)
        {
            Should.NotThrow(() => access(9));
            Should.Throw<InvalidOperationException>(() => access(10));
            Should.Throw<InvalidOperationException>(() => access(Small.Periods - 1));
        }

        Bits(run.MarketExcess(9)).ShouldBe(Bits(complete.MarketExcess(9)));

        // Beyond n stays ArgumentOutOfRangeException, also for periods kept after a shrink.
        Should.Throw<ArgumentOutOfRangeException>(() => complete.AssetExcess(Small.Periods)).ParamName.ShouldBe("period");
        complete.Retarget(Small with { Periods = 40 }, Seed.Default);
        Should.Throw<ArgumentOutOfRangeException>(() => complete.MarketShock(40)).ParamName.ShouldBe("period");
        Should.NotThrow(() => complete.MarketShock(39));
    }

    [Fact]
    public void Accessors_DoNotAllocate()
    {
        var run = new Lab09Run(Small, Seed.Default);

        var sum = 0.0;
        Allocations.Minimum(() => sum += Read(run)).ShouldBe(0L);
        double.IsFinite(sum).ShouldBeTrue();

        static double Read(Lab09Run run)
        {
            var total = 0.0;
            for (var t = 0; t < run.Periods; t++)
            {
                total += run.MarketShock(t) + run.AssetShock(t) + run.MarketExcess(t) + run.AssetExcess(t);
            }

            return total;
        }
    }

    // ---- Regression readouts ----

    [Fact]
    public void Snapshot_BetaAlphaAndStandardErrors_EqualDirectOls()
    {
        foreach (var parameters in OlsCases)
        {
            var run = new Lab09Run(parameters, Seed.Default);
            foreach (var k in new[] { 3, 4, 10, parameters.Periods / 2, parameters.Periods })
            {
                var snapshot = run.Snapshot(k);
                var ols = DirectOls(MarketExcesses(run, k), AssetExcesses(run, k));
                var what = $"{parameters}, k {k}";

                Close(snapshot.MarketMean.Value, ols.XMean, what: $"{what} market mean");
                Close(snapshot.MarketVariance.Value, ols.XVariance, what: $"{what} market variance");
                Close(snapshot.AssetMean.Value, ols.YMean, what: $"{what} asset mean");
                Close(snapshot.Beta.Value, ols.Beta, what: $"{what} beta");
                Close(snapshot.Alpha.Value, ols.Alpha, what: $"{what} alpha");
                Close(snapshot.ResidualStandardError.Value, ols.S, what: $"{what} s");
                Close(snapshot.BetaStandardError.Value, ols.BetaSe, what: $"{what} beta SE");
                Close(snapshot.AlphaStandardError.Value, ols.AlphaSe, what: $"{what} alpha SE");
                Close(snapshot.IdiosyncraticVariance.Value, ols.Ssr / (k - 1), what: $"{what} idiosyncratic");
            }
        }
    }

    [Fact]
    public void Snapshot_AlphaTAndPValue_AreStudentTWithNMinusTwo()
    {
        foreach (var parameters in OlsCases)
        {
            var run = new Lab09Run(parameters, Seed.Default);
            foreach (var k in new[] { 3, 4, 10, parameters.Periods / 2, parameters.Periods })
            {
                var snapshot = run.Snapshot(k);
                var t = snapshot.Alpha.Value / snapshot.AlphaStandardError.Value;
                var p = 2 * StudentT.Cdf(-Math.Abs(t), k - 2);

                Bits(snapshot.AlphaT.Value).ShouldBe(Bits(t), $"{parameters}, k {k} t");
                Bits(snapshot.AlphaPValue.Value).ShouldBe(Bits(p), $"{parameters}, k {k} p");
                snapshot.AlphaPValue.Value.ShouldBeInRange(0, 1);
                snapshot.AlphaSignificant.ShouldBe(p < Lab09.SignificanceLevel, $"{parameters}, k {k} significant");

                // Two-sided: the p-value is 2 (1 - Cdf(|t|)) up to rounding.
                Close(p, 2 * (1 - StudentT.Cdf(Math.Abs(t), k - 2)), 1e-9, $"{parameters}, k {k} two-sided");
            }
        }
    }

    [Fact]
    public void Snapshot_AlphaPValue_SmallP_ComputedFromTheSmallSide()
    {
        // A large alpha against a small s_eps: t about 60, far beyond 1 - Cdf's resolution.
        var parameters = Defaults with { Alpha = 0.02, IdiosyncraticVolatility = 0.005, Periods = 240 };
        var snapshot = new Lab09Run(parameters, Seed.Default).Snapshot(240);

        var t = snapshot.AlphaT.Value;
        Math.Abs(t).ShouldBeGreaterThan(30);
        var p = snapshot.AlphaPValue.Value;
        (1 - StudentT.Cdf(Math.Abs(t), 238)).ShouldBe(0);
        p.ShouldBeGreaterThan(0);
        p.ShouldBeLessThan(1e-100);
        Bits(p).ShouldBe(Bits(2 * StudentT.Cdf(-Math.Abs(t), 238)));
        snapshot.AlphaSignificant.ShouldBe(true);
    }

    [Fact]
    public void Snapshot_AlphaPValue_AtTwoThousandPeriods_IsDefined()
    {
        // try-sml's size: df 1 998, within StudentT's cap.
        var parameters = Defaults with { Periods = 2_000 };
        var run = new Lab09Run(parameters, Seed.Default);

        foreach (var k in new[] { 1_999, 2_000 })
        {
            var snapshot = run.Snapshot(k);
            snapshot.AlphaPValue.IsDefined.ShouldBeTrue($"k {k}");
            snapshot.AlphaPValue.Value.ShouldBeInRange(0, 1);
            Bits(snapshot.AlphaPValue.Value).ShouldBe(Bits(2 * StudentT.Cdf(-Math.Abs(snapshot.AlphaT.Value), k - 2)));
            snapshot.AlphaSignificant.ShouldNotBeNull();
        }
    }

    [Fact]
    public void Snapshot_Decomposition_SumsToAssetVariance()
    {
        foreach (var parameters in OlsCases.Append(Small with { IdiosyncraticVolatility = 0 }).Append(Small with { Beta = 0 }))
        {
            var run = new Lab09Run(parameters, Seed.Default);
            foreach (var k in new[] { 2, 3, 10, parameters.Periods })
            {
                var snapshot = run.Snapshot(k);
                var systematic = snapshot.SystematicVariance.Value;
                var idiosyncratic = snapshot.IdiosyncraticVariance.Value;

                Bits(snapshot.AssetVariance.Value).ShouldBe(Bits(systematic + idiosyncratic), $"{parameters}, k {k}");
                Bits(systematic).ShouldBe(
                    Bits(snapshot.Beta.Value * snapshot.Beta.Value * snapshot.MarketVariance.Value), $"{parameters}, k {k}");

                // The systematic share and R^2 are one value.
                Bits(snapshot.RSquared.Value).ShouldBe(Bits(systematic / snapshot.AssetVariance.Value), $"{parameters}, k {k}");
                snapshot.RSquared.Value.ShouldBeInRange(0, 1);
            }
        }
    }

    [Fact]
    public void Snapshot_AssetVariance_EqualsTwoPassSampleVarianceOfY()
    {
        foreach (var parameters in OlsCases)
        {
            var run = new Lab09Run(parameters, Seed.Default);
            foreach (var k in new[] { 2, 3, 10, parameters.Periods / 2, parameters.Periods })
            {
                var (_, variance) = TwoPass(AssetExcesses(run, k));
                Close(run.Snapshot(k).AssetVariance.Value, variance, what: $"{parameters}, k {k}");
            }
        }
    }

    [Fact]
    public void Snapshot_RSquared_EqualsOneMinusSsrOverSst()
    {
        foreach (var parameters in OlsCases)
        {
            var run = new Lab09Run(parameters, Seed.Default);
            foreach (var k in new[] { 3, 10, parameters.Periods / 2, parameters.Periods })
            {
                var ols = DirectOls(MarketExcesses(run, k), AssetExcesses(run, k));
                Close(run.Snapshot(k).RSquared.Value, 1 - ols.Ssr / ols.Sst, what: $"{parameters}, k {k}");
            }
        }
    }

    [Fact]
    public void Snapshot_ZeroIdiosyncratic_RSquaredIsExactlyOne()
    {
        // The index-fund preset's values: beta 1, alpha 0, s_eps 0.
        foreach (var parameters in new[] { Defaults with { Beta = 1, Alpha = 0, IdiosyncraticVolatility = 0 }, Mixed with { IdiosyncraticVolatility = 0 } })
        {
            var run = new Lab09Run(parameters, Seed.Default);
            foreach (var k in new[] { 2, 3, 10, parameters.Periods })
            {
                var snapshot = run.Snapshot(k);
                snapshot.RSquared.Value.ShouldBe(1.0, $"{parameters}, k {k}");
                snapshot.IdiosyncraticVariance.Value.ShouldBe(0.0);
                Bits(snapshot.AssetVariance.Value).ShouldBe(Bits(snapshot.SystematicVariance.Value));
            }
        }
    }

    [Fact]
    public void Snapshot_ZeroIdiosyncratic_AlphaIsTrueAlphaAndTIsNoSpread()
    {
        foreach (var alpha in new[] { 0.0, 0.01, -0.02 })
        {
            var parameters = Small with { Alpha = alpha, IdiosyncraticVolatility = 0, Periods = 50 };
            var run = new Lab09Run(parameters, Seed.Default);
            foreach (var k in new[] { 3, 10, 50 })
            {
                var snapshot = run.Snapshot(k);
                snapshot.Alpha.Value.ShouldBe(alpha, $"alpha {alpha}, k {k}");
                snapshot.Beta.Value.ShouldBe(parameters.Beta);
                snapshot.AlphaStandardError.Value.ShouldBe(0.0);
                snapshot.BetaStandardError.Value.ShouldBe(0.0);
                snapshot.ResidualStandardError.Value.ShouldBe(0.0);
                snapshot.AlphaT.Reason.ShouldBe(new NoSpread());
                snapshot.AlphaPValue.Reason.ShouldBe(new NoSpread());
                snapshot.AlphaSignificant.ShouldBeNull();
            }
        }
    }

    [Theory]
    [InlineData(5e-324, 0.0)]
    [InlineData(5e-324, 0.02)]
    [InlineData(1e-160, 0.0)]
    [InlineData(1e-160, 0.02)]
    public void Snapshot_SubnormalIdiosyncratic_IsFiniteOrUndefined(double idiosyncraticVolatility, double alpha)
    {
        var parameters = Small with { IdiosyncraticVolatility = idiosyncraticVolatility, Alpha = alpha };
        var run = new Lab09Run(parameters, Seed.Default);

        foreach (var k in new[] { 0, 1, 2, 3, 50, 100 })
        {
            var snapshot = Should.NotThrow(() => run.Snapshot(k));
            AssertAllFiniteOrUndefined(snapshot, $"se {idiosyncraticVolatility}, alpha {alpha}, k {k}");
            if (snapshot.AlphaPValue.IsDefined)
            {
                snapshot.AlphaPValue.Value.ShouldBeInRange(0, 1);
                snapshot.AlphaSignificant.ShouldNotBeNull();
            }
            else
            {
                snapshot.AlphaSignificant.ShouldBeNull();
            }
        }
    }

    [Fact]
    public void Snapshot_SmlAssets_EqualDirectOlsOfEachAsset()
    {
        foreach (var parameters in OlsCases)
        {
            var run = new Lab09Run(parameters, Seed.Default);
            var n = parameters.Periods;
            var x = MarketExcesses(run, n);
            for (var i = 0; i < Lab09.SmlBetas.Count; i++)
            {
                var smlBeta = Lab09.SmlBetas[i];
                var z = BaseNormals(Seed.Default, Lab09.AssetStreamName, i + 1, n);
                var y = new double[n];
                for (var t = 0; t < n; t++)
                {
                    y[t] = smlBeta * x[t] + parameters.IdiosyncraticVolatility * z[t];
                }

                foreach (var k in new[] { 2, 3, 10, n })
                {
                    var snapshot = run.Snapshot(k);
                    var ols = DirectOls(x[..k], y[..k]);
                    Close(snapshot.SmlBeta[i].Value, ols.Beta, what: $"{parameters}, asset {i + 1}, k {k} beta");
                    Close(snapshot.SmlMean[i].Value, ols.YMean, what: $"{parameters}, asset {i + 1}, k {k} mean");
                }

                // At one period the mean is that period's return.
                Close(run.Snapshot(1).SmlMean[i].Value, y[0], what: $"{parameters}, asset {i + 1}, k 1");
            }
        }
    }

    // ---- Undefined values ----

    [Fact]
    public void Snapshot_AtZeroOneAndTwo_UndefinedWithTheStatedReasons()
    {
        var run = new Lab09Run(Small, Seed.Default);
        var one = new NeedsAtLeastObservations(1);
        var two = new NeedsAtLeastObservations(2);
        var three = new NeedsAtLeastObservations(3);

        var zero = run.Snapshot(0);
        foreach (var (estimate, name) in Estimates(zero))
        {
            estimate.Reason.ShouldBe(one, $"k 0 {name}");
        }

        zero.AlphaSignificant.ShouldBeNull();

        var first = run.Snapshot(1);
        first.MarketMean.IsDefined.ShouldBeTrue();
        first.AssetMean.IsDefined.ShouldBeTrue();
        first.SmlMean.ShouldAllBe(e => e.IsDefined);
        first.MarketVariance.Reason.ShouldBe(two);
        first.AssetVariance.Reason.ShouldBe(two);
        first.Beta.Reason.ShouldBe(two);
        first.Alpha.Reason.ShouldBe(two);
        first.RSquared.Reason.ShouldBe(two);
        first.SystematicVariance.Reason.ShouldBe(two);
        first.IdiosyncraticVariance.Reason.ShouldBe(two);
        first.SmlBeta.ShouldAllBe(e => e.Reason == two);
        first.BetaStandardError.Reason.ShouldBe(three);
        first.AlphaStandardError.Reason.ShouldBe(three);
        first.ResidualStandardError.Reason.ShouldBe(three);
        first.AlphaT.Reason.ShouldBe(three);
        first.AlphaPValue.Reason.ShouldBe(three);
        first.AlphaSignificant.ShouldBeNull();

        var second = run.Snapshot(2);
        second.MarketVariance.IsDefined.ShouldBeTrue();
        second.AssetVariance.IsDefined.ShouldBeTrue();
        second.Beta.IsDefined.ShouldBeTrue();
        second.Alpha.IsDefined.ShouldBeTrue();
        second.RSquared.IsDefined.ShouldBeTrue();
        second.SystematicVariance.IsDefined.ShouldBeTrue();
        second.IdiosyncraticVariance.IsDefined.ShouldBeTrue();
        second.SmlBeta.ShouldAllBe(e => e.IsDefined);
        second.BetaStandardError.Reason.ShouldBe(three);
        second.AlphaStandardError.Reason.ShouldBe(three);
        second.ResidualStandardError.Reason.ShouldBe(three);
        second.AlphaT.Reason.ShouldBe(three);
        second.AlphaPValue.Reason.ShouldBe(three);
        second.AlphaSignificant.ShouldBeNull();

        // Two points fit a line exactly: the residual variance is 0 up to rounding.
        second.IdiosyncraticVariance.Value.ShouldBe(0, 1e-12);

        foreach (var (estimate, name) in Estimates(run.Snapshot(3)))
        {
            estimate.IsDefined.ShouldBeTrue($"k 3 {name}");
        }
    }

    [Fact]
    public void Snapshot_ZeroMarketSpread_BlocksEstimationWithNoSpread()
    {
        var noSpread = new NoSpread();
        foreach (var k in new[] { 3, 5, 120 })
        {
            // Every market shock equal: Sxx 0 and so every Sx_a 0.
            var sums = new Lab09Sums(k, 0.3, 0, -0.2, 0.1, 0.2, -0.1, 0.4, 0.5, 0, 0, 0, 0, 0, 0, 2.5);
            var snapshot = Lab09Run.Assemble(k, Defaults, in sums);
            var what = $"k {k}";

            snapshot.Beta.Reason.ShouldBe(noSpread, what);
            snapshot.Alpha.Reason.ShouldBe(noSpread, what);
            snapshot.BetaStandardError.Reason.ShouldBe(noSpread, what);
            snapshot.AlphaStandardError.Reason.ShouldBe(noSpread, what);
            snapshot.ResidualStandardError.Reason.ShouldBe(noSpread, what);
            snapshot.AlphaT.Reason.ShouldBe(noSpread, what);
            snapshot.AlphaPValue.Reason.ShouldBe(noSpread, what);
            snapshot.AlphaSignificant.ShouldBeNull(what);
            snapshot.SystematicVariance.Reason.ShouldBe(noSpread, what);
            snapshot.IdiosyncraticVariance.Reason.ShouldBe(noSpread, what);
            snapshot.RSquared.Reason.ShouldBe(noSpread, what);
            snapshot.SmlBeta.Count.ShouldBe(5);
            snapshot.SmlBeta.ShouldAllBe(e => e.Reason == noSpread, what);

            // The market's variance stays defined at 0, and the asset's as s_eps^2 S00 / (k - 1).
            snapshot.MarketVariance.Value.ShouldBe(0.0, what);
            Bits(snapshot.AssetVariance.Value).ShouldBe(Bits(0.05 * 0.05 * 2.5 / (k - 1)), what);
            Bits(snapshot.MarketMean.Value).ShouldBe(Bits(0.006 + 0.045 * 0.3), what);
            snapshot.AssetMean.IsDefined.ShouldBeTrue(what);
            snapshot.SmlMean.ShouldAllBe(e => e.IsDefined, what);
            snapshot.Prefix.ShouldBe(k);
        }

        // At k = 2 the standard errors still need three periods: that rule comes first.
        var two = Lab09Run.Assemble(2, Defaults, new Lab09Sums(2, 0.3, 0, -0.2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 2.5));
        var three = new NeedsAtLeastObservations(3);
        two.Beta.Reason.ShouldBe(noSpread);
        two.BetaStandardError.Reason.ShouldBe(three);
        two.AlphaStandardError.Reason.ShouldBe(three);
        two.ResidualStandardError.Reason.ShouldBe(three);
        two.AlphaT.Reason.ShouldBe(three);
        two.AlphaPValue.Reason.ShouldBe(three);
        two.MarketVariance.Value.ShouldBe(0.0);
        two.AssetVariance.IsDefined.ShouldBeTrue();
    }

    [Fact]
    public void Snapshot_ZeroMarketSpreadAndZeroIdiosyncratic_AssetVarianceIsNoSpread()
    {
        var parameters = Defaults with { IdiosyncraticVolatility = 0 };
        foreach (var k in new[] { 2, 3, 50 })
        {
            var sums = new Lab09Sums(k, 0.3, 0, -0.2, 0.1, 0.2, -0.1, 0.4, 0.5, 0, 0, 0, 0, 0, 0, 2.5);
            var snapshot = Lab09Run.Assemble(k, parameters, in sums);

            snapshot.AssetVariance.Reason.ShouldBe(new NoSpread(), $"k {k}");
            snapshot.RSquared.Reason.ShouldBe(new NoSpread(), $"k {k}");
            snapshot.MarketVariance.Value.ShouldBe(0.0);
        }
    }

    [Fact]
    public void Snapshot_ZeroBetaAndZeroIdiosyncratic_RSquaredAndAssetVarianceAreNoSpread()
    {
        var parameters = Small with { Beta = 0, IdiosyncraticVolatility = 0, Alpha = 0.01 };
        var run = new Lab09Run(parameters, Seed.Default);

        foreach (var k in new[] { 2, 3, 50, 100 })
        {
            var snapshot = run.Snapshot(k);

            // The market moves, but the asset is constant: its variance is a computed 0.
            snapshot.MarketVariance.Value.ShouldBeGreaterThan(0);
            snapshot.Beta.Value.ShouldBe(0.0);
            snapshot.SystematicVariance.Value.ShouldBe(0.0);
            snapshot.IdiosyncraticVariance.Value.ShouldBe(0.0);
            snapshot.AssetVariance.Reason.ShouldBe(new NoSpread(), $"k {k}");
            snapshot.RSquared.Reason.ShouldBe(new NoSpread(), $"k {k}");
        }

        run.Snapshot(100).Theory.RSquared.Reason.ShouldBe(new NoSpread());
    }

    [Fact]
    public void Assemble_NegativeRoundedSsr_IsFlooredAtZero()
    {
        // S00 - c_0 Sx_0 = S00 - 1 is one ulp below 0, as rounding can leave it at s_eps 0+.
        var sums = new Lab09Sums(10, 0.1, 1, 0.2, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, Math.BitDecrement(1.0));
        (sums.S00 - sums.Sx0 / sums.Sxx * sums.Sx0).ShouldBeLessThan(0);

        var snapshot = Lab09Run.Assemble(10, Defaults, in sums);

        snapshot.IdiosyncraticVariance.Value.ShouldBe(0.0);
        snapshot.ResidualStandardError.Value.ShouldBe(0.0);
        snapshot.BetaStandardError.Value.ShouldBe(0.0);
        snapshot.AlphaStandardError.Value.ShouldBe(0.0);
        snapshot.AlphaT.Reason.ShouldBe(new NoSpread());
        snapshot.AlphaPValue.Reason.ShouldBe(new NoSpread());
        Bits(snapshot.AssetVariance.Value).ShouldBe(Bits(snapshot.SystematicVariance.Value));
        snapshot.RSquared.Value.ShouldBe(1.0);
    }

    // ---- Snapshot and Provisional ----

    [Fact]
    public void Snapshot_ProgressOutOfRange_Throws()
    {
        var run = new Lab09Run(Small, Seed.Default);

        Should.Throw<ArgumentOutOfRangeException>(() => run.Snapshot(-1)).ParamName.ShouldBe("progress");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Snapshot(Small.Periods + 1)).ParamName.ShouldBe("progress");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Snapshot(int.MaxValue)).ParamName.ShouldBe("progress");
        Should.NotThrow(() => run.Snapshot(0));
        Should.NotThrow(() => run.Snapshot(Small.Periods));
    }

    [Fact]
    public void Snapshot_BeyondReady_Throws()
    {
        var run = Lab09Run.Unfilled(Small, Seed.Default);
        Should.Throw<InvalidOperationException>(() => run.Snapshot(1));
        Should.NotThrow(() => run.Snapshot(0));

        run.Fill(60, int.MaxValue);
        Should.NotThrow(() => run.Snapshot(60));
        Should.Throw<InvalidOperationException>(() => run.Snapshot(61));
        Should.Throw<InvalidOperationException>(() => run.Snapshot(Small.Periods));

        // Beyond n stays ArgumentOutOfRangeException.
        Should.Throw<ArgumentOutOfRangeException>(() => run.Snapshot(Small.Periods + 1)).ParamName.ShouldBe("progress");
    }

    [Fact]
    public void Snapshot_EachCall_ReturnsFreshObjects()
    {
        var run = new Lab09Run(Small, Seed.Default);

        var first = run.Snapshot(60);
        var second = run.Snapshot(60);

        first.ShouldNotBeSameAs(second);
        first.SmlBeta.ShouldNotBeSameAs(second.SmlBeta);
        first.SmlMean.ShouldNotBeSameAs(second.SmlMean);
        first.Theory.ShouldNotBeSameAs(second.Theory);
        first.Beta.ShouldNotBeSameAs(second.Beta);
        AssertSnapshotEqual(first, second);

        // The lists are read-only views: the caller cannot write into the run through them.
        ((ICollection<Estimate>)first.SmlBeta).IsReadOnly.ShouldBeTrue();
        ((ICollection<Estimate>)first.SmlMean).IsReadOnly.ShouldBeTrue();

        // A later change of the run leaves an earlier snapshot as it was.
        run.Update(Small with { Beta = -1, Periods = 70 }, OtherSeed);
        second.Periods.ShouldBe(Small.Periods);
        AssertSnapshotEqual(new Lab09Run(Small, Seed.Default).Snapshot(60), second);
    }

    [Fact]
    public void Snapshot_ProgressVisitedInAnyOrder_EqualsDirectSnapshot()
    {
        foreach (var parameters in new[] { Small, Mixed with { Periods = 50 } })
        {
            var run = new Lab09Run(parameters, Seed.Default);

            foreach (var k in new[] { parameters.Periods, 10, 40, 0, parameters.Periods - 1, 1, 40, 2, 31 })
            {
                AssertSnapshotEqual(new Lab09Run(parameters, Seed.Default).Snapshot(k), run.Snapshot(k));
                AssertSnapshotEqual(new Lab09Run(parameters, Seed.Default).Snapshot(k), run.Provisional(k));
            }
        }
    }

    [Fact]
    public void Provisional_AtOrBelowReady_EqualsSnapshot()
    {
        var run = Lab09Run.Unfilled(Small, Seed.Default);
        run.Fill(63, int.MaxValue);

        foreach (var k in new[] { 0, 1, 2, 3, 40, 62, 63 })
        {
            var provisional = run.Provisional(k);
            AssertSnapshotEqual(run.Snapshot(k), provisional);
            provisional.IsProvisional.ShouldBeFalse();
        }
    }

    [Fact]
    public void Provisional_AboveReady_TakesValuesAtReady()
    {
        var run = Lab09Run.Unfilled(Small, Seed.Default);

        // Nothing ready: every provisional value is the one at 0.
        var none = run.Provisional(80);
        none.Progress.ShouldBe(80);
        none.Prefix.ShouldBe(0);
        none.IsProvisional.ShouldBeTrue();
        AssertValuesEqual(run.Snapshot(0), none);

        run.Fill(63, int.MaxValue);
        var atReady = run.Snapshot(63);
        foreach (var k in new[] { 64, 90, 100 })
        {
            var provisional = run.Provisional(k);
            provisional.Progress.ShouldBe(k);
            provisional.Prefix.ShouldBe(63);
            provisional.IsProvisional.ShouldBeTrue();
            AssertValuesEqual(atReady, provisional);
        }

        // Provisional writes nothing: the run still fills to the fresh run's values.
        run.Ready.ShouldBe(63);
        run.Fill(run.Max, int.MaxValue);
        AssertSnapshotEqual(new Lab09Run(Small, Seed.Default).Snapshot(100), run.Provisional(100));
    }

    [Fact]
    public void Provisional_OutsideZeroToMax_Throws()
    {
        var run = Lab09Run.Unfilled(Small, Seed.Default);
        run.Fill(50, int.MaxValue);

        Should.Throw<ArgumentOutOfRangeException>(() => run.Provisional(-1)).ParamName.ShouldBe("progress");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Provisional(Small.Periods + 1)).ParamName.ShouldBe("progress");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Provisional(int.MaxValue)).ParamName.ShouldBe("progress");
        Should.NotThrow(() => run.Provisional(0));
        Should.NotThrow(() => run.Provisional(Small.Periods));
    }

    // ---- Fill ----

    [Fact]
    public void Fill_StopsAtTargetAndMaxItems_ReturnsReady()
    {
        var run = Lab09Run.Unfilled(Small, Seed.Default);
        run.Ready.ShouldBe(0);
        run.Max.ShouldBe(100);
        run.IsComplete.ShouldBeFalse();

        run.Fill(40, int.MaxValue).ShouldBe(40);
        run.ItemsComputed.ShouldBe(40);
        run.Fill(20, int.MaxValue).ShouldBe(40);
        run.Fill(100, 0).ShouldBe(40);

        // A period costs 1 item: a cap of 2 completes two periods.
        run.Fill(100, 2).ShouldBe(42);
        run.ItemsComputed.ShouldBe(42);
        run.Fill(77, int.MaxValue).ShouldBe(77);
        run.IsComplete.ShouldBeFalse();

        // The target is capped at Max, and maxItems near int.MaxValue does not overflow.
        run.Fill(int.MaxValue, int.MaxValue).ShouldBe(100);
        run.IsComplete.ShouldBeTrue();
        run.Fill(int.MaxValue, int.MaxValue).ShouldBe(100);
        run.ItemsComputed.ShouldBe(100);
        AssertSameValues(new Lab09Run(Small, Seed.Default), run);
    }

    [Fact]
    public void Fill_InChunksOfAnySize_EqualsUpdate()
    {
        var parameters = Mixed with { Periods = 97 };
        var updated = new Lab09Run(parameters, Seed.Default);

        foreach (var chunk in new[] { 1, 6, 7, 33, 96, 97, 1_000, int.MaxValue })
        {
            var run = Lab09Run.Unfilled(parameters, Seed.Default);
            while (!run.IsComplete)
            {
                var before = run.Ready;
                var ready = run.Fill(run.Max, chunk);
                ready.ShouldBe(run.Ready);
                (ready - before).ShouldBe((int)Math.Min(chunk, (long)run.Max - before), $"chunk {chunk}");
            }

            AssertSameValues(updated, run);
            run.ItemsComputed.ShouldBe(updated.ItemsComputed);
        }
    }

    [Fact]
    public void Fill_NegativeArguments_Throw()
    {
        var run = Lab09Run.Unfilled(Small, Seed.Default);
        Should.Throw<ArgumentOutOfRangeException>(() => run.Fill(-1, 10)).ParamName.ShouldBe("target");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Fill(10, -1)).ParamName.ShouldBe("maxItems");
        run.Ready.ShouldBe(0);
        run.ItemsComputed.ShouldBe(0);
    }

    [Fact]
    public void Fill_MaxItemsBelowOnePeriodCost_ComputesNothing()
    {
        var run = Lab09Run.Unfilled(Small, Seed.Default);

        run.Fill(run.Max, 0).ShouldBe(0);
        run.ItemsComputed.ShouldBe(0);
        Should.Throw<InvalidOperationException>(() => run.MarketShock(0));

        // After a seed change the same holds from the reset prefix.
        run.Fill(30, int.MaxValue);
        run.Retarget(Small, OtherSeed);
        run.Fill(run.Max, 0).ShouldBe(0);
        run.ItemsComputed.ShouldBe(30);
        run.Fill(run.Max, 1).ShouldBe(1);
        run.ItemsComputed.ShouldBe(31);
    }

    // ---- Construction ----

    [Fact]
    public void Constructor_LeavesRunComplete()
    {
        var run = new Lab09Run(Small, Seed.Default);
        run.Max.ShouldBe(Small.Periods);
        run.Periods.ShouldBe(Small.Periods);
        run.Ready.ShouldBe(run.Max);
        run.IsComplete.ShouldBeTrue();
        run.ItemsComputed.ShouldBe(Small.Periods);
        run.Parameters.ShouldBe(Small);
        run.Seed.ShouldBe(Seed.Default);
        run.Snapshot(run.Max).Prefix.ShouldBe(Small.Periods);
    }

    [Fact]
    public void Unfilled_ReadyIsZeroAndComputesNothing()
    {
        foreach (var parameters in new[] { Small, Defaults, Defaults with { Periods = 2_000 } })
        {
            var run = Lab09Run.Unfilled(parameters, Seed.Default);

            run.Parameters.ShouldBe(parameters);
            run.Seed.ShouldBe(Seed.Default);
            run.Periods.ShouldBe(parameters.Periods);
            run.Max.ShouldBe(parameters.Periods);
            run.Ready.ShouldBe(0);
            run.IsComplete.ShouldBeFalse();
            run.ItemsComputed.ShouldBe(0);
            Should.Throw<InvalidOperationException>(() => run.MarketShock(0));
            run.Snapshot(0).Periods.ShouldBe(parameters.Periods);
        }

        Should.Throw<ArgumentNullException>(() => Lab09Run.Unfilled(null!, Seed.Default));
        Should.Throw<ArgumentException>(() => Lab09Run.Unfilled(Small with { Periods = 2 }, Seed.Default));
        Should.Throw<ArgumentException>(() => Lab09Run.Unfilled(Small with { Periods = 2_001 }, Seed.Default));
    }

    [Fact]
    public void Unfilled_ThenFill_EqualsUpdate()
    {
        var parameters = Mixed with { Periods = 97 };
        var updated = new Lab09Run(parameters, Seed.Default);

        var run = Lab09Run.Unfilled(parameters, Seed.Default);
        run.Fill(40, int.MaxValue).ShouldBe(40);
        run.Fill(run.Max, int.MaxValue).ShouldBe(run.Max);

        AssertSameValues(updated, run);
        run.ItemsComputed.ShouldBe(updated.ItemsComputed);
    }

    // ---- Retarget ----

    [Fact]
    public void Retarget_InvalidParameters_ThrowsAndLeavesRunUnchanged()
    {
        var run = Lab09Run.Unfilled(Small, Seed.Default);
        run.Fill(70, int.MaxValue);
        var items = run.ItemsComputed;
        var expected = run.Snapshot(70);

        Should.Throw<ArgumentNullException>(() => run.Retarget(null!, OtherSeed));
        Should.Throw<ArgumentNullException>(() => run.Update(null!, OtherSeed));
        var invalid = new[]
        {
            Small with { MarketMean = -0.021 },
            Small with { MarketMean = 0.031 },
            Small with { MarketMean = double.NaN },
            Small with { MarketVolatility = 0.009 },
            Small with { MarketVolatility = 0.11 },
            Small with { MarketVolatility = double.PositiveInfinity },
            Small with { Beta = -1.1 },
            Small with { Beta = 3.1 },
            Small with { Alpha = -0.021 },
            Small with { Alpha = 0.021 },
            Small with { IdiosyncraticVolatility = -0.001 },
            Small with { IdiosyncraticVolatility = 0.11 },
            Small with { RiskFree = -0.001 },
            Small with { RiskFree = 0.011 },
            Small with { Periods = 2 },
            Small with { Periods = 2_001 },
        };

        foreach (var parameters in invalid)
        {
            Should.Throw<ArgumentException>(() => run.Retarget(parameters, OtherSeed));
            Should.Throw<ArgumentException>(() => run.Update(parameters, OtherSeed));
            AssertUnchanged(run, expected, items);
        }

        run.Fill(run.Max, int.MaxValue);
        AssertSameValues(new Lab09Run(Small, Seed.Default), run);
    }

    [Fact]
    public void Retarget_ModelOrViewChange_ComputesNothingAndKeepsReady()
    {
        var changes = new[]
        {
            Small with { MarketMean = -0.02 },
            Small with { MarketVolatility = 0.1 },
            Small with { Beta = -1 },
            Small with { Alpha = 0.02 },
            Small with { IdiosyncraticVolatility = 0 },
            Small with { RiskFree = 0.01 },
            Small with { ShowRaw = true },
            Small with { MarketMean = 0.03, MarketVolatility = 0.01, Beta = 3, Alpha = -0.02, IdiosyncraticVolatility = 0.1, RiskFree = 0, ShowRaw = true },
        };

        foreach (var changed in changes)
        {
            var run = Lab09Run.Unfilled(Small, Seed.Default);
            run.Fill(60, int.MaxValue);
            var items = run.ItemsComputed;

            run.Retarget(changed, Seed.Default);
            run.Ready.ShouldBe(60);
            run.ItemsComputed.ShouldBe(items);
            run.Parameters.ShouldBe(changed);

            // Every value is the new run's at once: the same shocks under the new transform.
            var fresh = new Lab09Run(changed, Seed.Default);
            for (var t = 0; t < 60; t++)
            {
                Bits(run.MarketExcess(t)).ShouldBe(Bits(fresh.MarketExcess(t)), $"{changed}, t = {t}");
                Bits(run.AssetExcess(t)).ShouldBe(Bits(fresh.AssetExcess(t)), $"{changed}, t = {t}");
            }

            foreach (var k in new[] { 0, 1, 2, 3, 30, 60 })
            {
                AssertSnapshotEqual(fresh.Snapshot(k), run.Snapshot(k));
            }

            run.Fill(run.Max, int.MaxValue);
            (run.ItemsComputed - items).ShouldBe(40);
            AssertSameValues(fresh, run);
        }
    }

    [Fact]
    public void Retarget_SeedChange_ResetsReadyToZero()
    {
        var run = new Lab09Run(Small, Seed.Default);
        run.Retarget(Small, OtherSeed);
        run.Ready.ShouldBe(0);
        run.Seed.ShouldBe(OtherSeed);
        run.Fill(run.Max, int.MaxValue);
        AssertSameValues(new Lab09Run(Small, OtherSeed), run);

        // With n shrunk at the same time, the seed still wins.
        var shrunk = new Lab09Run(Small, Seed.Default);
        shrunk.Retarget(Small with { Periods = 60 }, OtherSeed);
        shrunk.Ready.ShouldBe(0);
        shrunk.Fill(shrunk.Max, int.MaxValue);
        AssertSameValues(new Lab09Run(Small with { Periods = 60 }, OtherSeed), shrunk);

        // And back: the first seed's periods were dropped, not kept.
        shrunk.Update(Small, Seed.Default);
        shrunk.ItemsComputed.ShouldBe(100 + 60 + 100);
        AssertSameValues(new Lab09Run(Small, Seed.Default), shrunk);
    }

    [Fact]
    public void Retarget_PeriodsGrown_KeepsReadyAndAggregates()
    {
        var shorter = Small with { Periods = 60 };
        var complete = new Lab09Run(shorter, Seed.Default);
        var items = complete.ItemsComputed;
        complete.Retarget(Small, Seed.Default);
        complete.Ready.ShouldBe(60);
        complete.IsComplete.ShouldBeFalse();
        complete.ItemsComputed.ShouldBe(items);

        // The kept aggregates are the new run's.
        var fresh = new Lab09Run(Small, Seed.Default);
        foreach (var k in new[] { 0, 1, 2, 3, 30, 60 })
        {
            AssertValuesEqual(fresh.Snapshot(k), complete.Snapshot(k));
        }

        var partial = Lab09Run.Unfilled(shorter, Seed.Default);
        partial.Fill(35, int.MaxValue);
        partial.Retarget(Small, Seed.Default);
        partial.Ready.ShouldBe(35);
        partial.Fill(partial.Max, int.MaxValue);
        AssertSameValues(fresh, partial);
    }

    [Fact]
    public void Retarget_PeriodsShrunk_ReadyIsMinOfReadyAndN()
    {
        var run = Lab09Run.Unfilled(Small, Seed.Default);
        run.Fill(60, int.MaxValue);

        run.Retarget(Small with { Periods = 80 }, Seed.Default);
        run.Ready.ShouldBe(60);
        run.Retarget(Small with { Periods = 40 }, Seed.Default);
        run.Ready.ShouldBe(40);
        run.IsComplete.ShouldBeTrue();
        AssertSameValues(new Lab09Run(Small with { Periods = 40 }, Seed.Default), run);

        // The periods kept beyond n count again on a regrow: Ready rises back to them.
        run.Retarget(Small, Seed.Default);
        run.Ready.ShouldBe(60);

        var complete = new Lab09Run(Small, Seed.Default);
        complete.Retarget(Small with { Periods = 70 }, Seed.Default);
        complete.Ready.ShouldBe(70);
        complete.IsComplete.ShouldBeTrue();
    }

    [Fact]
    public void Retarget_DuringPartialFill_SupersedesOldInputs()
    {
        var final = Mixed with { Periods = 90 };
        var fresh = new Lab09Run(final, Seed.Default);

        var starts = new (Lab09Parameters Parameters, Seed Seed)[]
        {
            (final, OtherSeed),
            (final with { Beta = 2, IdiosyncraticVolatility = 0 }, Seed.Default),
            (final with { Periods = 30 }, Seed.Default),
            (final with { Periods = 100 }, Seed.Default),
        };

        foreach (var (parameters, seed) in starts)
        {
            var run = Lab09Run.Unfilled(parameters, seed);
            run.Fill(run.Max, 20);
            run.Ready.ShouldBe(20);

            run.Retarget(final, Seed.Default);
            run.Fill(run.Max, 11);
            run.Update(final, Seed.Default);
            AssertSameValues(fresh, run);
        }
    }

    // ---- Update ----

    [Fact]
    public void Update_PeriodsGrown_KeepsStoredShocksAndDrawsOnlyNewPeriods()
    {
        var run = new Lab09Run(Small with { Periods = 60 }, Seed.Default);
        var items = run.ItemsComputed;

        run.Update(Small, Seed.Default);
        (run.ItemsComputed - items).ShouldBe(40);

        // Every value equals a new run at the new n (ENG-15): the same streams, continued.
        var market = BaseNormals(Seed.Default, Lab09.MarketStreamName, 0, Small.Periods);
        var asset = BaseNormals(Seed.Default, Lab09.AssetStreamName, 0, Small.Periods);
        for (var t = 0; t < Small.Periods; t++)
        {
            Bits(run.MarketShock(t)).ShouldBe(Bits(market[t]), $"t = {t}");
            Bits(run.AssetShock(t)).ShouldBe(Bits(asset[t]), $"t = {t}");
        }

        AssertSameValues(new Lab09Run(Small, Seed.Default), run);
    }

    [Fact]
    public void Update_PeriodsShrunkThenGrown_DrawsOnlyNewPeriods()
    {
        var run = new Lab09Run(Small with { Periods = 60 }, Seed.Default);
        var items = run.ItemsComputed;

        run.Update(Small with { Periods = 30 }, Seed.Default);
        run.ItemsComputed.ShouldBe(items);
        run.Update(Small with { Periods = 60 }, Seed.Default);
        run.ItemsComputed.ShouldBe(items);
        run.Update(Small, Seed.Default);
        (run.ItemsComputed - items).ShouldBe(40);

        AssertSameValues(new Lab09Run(Small, Seed.Default), run);
    }

    [Fact]
    public void Update_PeriodsGrownThenShrunk_DrawsOnlyNewPeriodsAndRestoresSnapshots()
    {
        var shorter = Small with { Periods = 50 };
        var original = new Lab09Run(shorter, Seed.Default);
        var run = new Lab09Run(shorter, Seed.Default);
        var items = run.ItemsComputed;

        run.Update(Small, Seed.Default);
        (run.ItemsComputed - items).ShouldBe(50);
        run.Update(shorter, Seed.Default);
        run.Update(Small with { Periods = 3 }, Seed.Default);
        run.Update(Small, Seed.Default);
        run.Update(shorter, Seed.Default);
        (run.ItemsComputed - items).ShouldBe(50);

        AssertSameValues(original, run);
    }

    [Fact]
    public void Update_AnySequenceOfChanges_EqualsNewRunWithFinalInputs()
    {
        var changes = new (Func<Lab09Parameters, Lab09Parameters> Change, Seed Seed)[]
        {
            (p => p with { Beta = -0.5, Alpha = 0.01 }, Seed.Default),
            (p => p with { Periods = 90 }, Seed.Default),
            (p => p with { Periods = 47 }, new Seed(7)),
            (p => p with { MarketVolatility = 0.1, Periods = 40 }, new Seed(7)),
            (p => p with { Periods = 3 }, new Seed(7)),
            (p => p with { IdiosyncraticVolatility = 0, Periods = 100 }, new Seed(7)),
            (p => p with { Periods = 80, ShowRaw = true }, Seed.Default),
            (p => p with { Beta = 0, Periods = 10 }, new Seed(0xdeadbeef)),
            (p => p with { MarketMean = 0.03, Periods = 71 }, new Seed(0xdeadbeef)),
            (p => p with { RiskFree = 0.01, Periods = 99 }, new Seed(0xdeadbeef)),
            (p => p with { IdiosyncraticVolatility = 0.1, ShowRaw = false }, new Seed(1)),
            (p => p, Seed.Default),
        };

        var run = new Lab09Run(Small, Seed.Default);
        foreach (var (change, seed) in changes)
        {
            var parameters = change(run.Parameters);
            run.Update(parameters, seed);
            AssertSameValues(new Lab09Run(parameters, seed), run);
        }
    }

    [Fact]
    public void Update_ParameterRangeCorners_DoNotThrowAndValuesAreFiniteOrUndefined()
    {
        var corners = (
            from mx in new[] { -0.02, 0.03 }
            from sx in new[] { 0.01, 0.1 }
            from beta in new[] { -1.0, 3 }
            from alpha in new[] { -0.02, 0.02 }
            from se in new[] { 0.0, 0.1 }
            from rf in new[] { 0.0, 0.01 }
            select (mx, sx, beta, alpha, se, rf)).ToArray();
        corners.Length.ShouldBe(64);

        foreach (var n in new[] { 3, 2_000 })
        {
            var run = Lab09Run.Unfilled(Defaults with { Periods = n }, Seed.Default);
            foreach (var (mx, sx, beta, alpha, se, rf) in corners)
            {
                var parameters = Defaults with
                {
                    MarketMean = mx, MarketVolatility = sx, Beta = beta, Alpha = alpha, IdiosyncraticVolatility = se, RiskFree = rf, Periods = n,
                };
                var what = $"(n {n}, mx {mx}, sx {sx}, beta {beta}, alpha {alpha}, se {se}, rf {rf})";
                Should.NotThrow(() => run.Update(parameters, Seed.Default));
                run.IsComplete.ShouldBeTrue();

                foreach (var k in new[] { 0, 1, 2, n / 2, n })
                {
                    AssertAllFiniteOrUndefined(run.Snapshot(k), $"{what} k {k}");
                }

                foreach (var t in new[] { 0, n - 1 })
                {
                    double.IsFinite(run.MarketExcess(t)).ShouldBeTrue(what);
                    double.IsFinite(run.AssetExcess(t)).ShouldBeTrue(what);
                }
            }
        }
    }

    // ---- Helpers ----

    // The result of a direct two-pass OLS of y on x: the slope and intercept, the sums of squared
    // residuals and of squared deviations of y, the standard errors and the sample moments.
    private sealed record Ols(
        double Beta,
        double Alpha,
        double Ssr,
        double Sst,
        double S,
        double BetaSe,
        double AlphaSe,
        double XMean,
        double XVariance,
        double YMean);

    private static Ols DirectOls(double[] x, double[] y)
    {
        var n = x.Length;
        var (xMean, xVariance) = TwoPass(x);
        var yMean = y.Average();
        var sxx = 0.0;
        var sxy = 0.0;
        var sst = 0.0;
        for (var t = 0; t < n; t++)
        {
            sxx += (x[t] - xMean) * (x[t] - xMean);
            sxy += (x[t] - xMean) * (y[t] - yMean);
            sst += (y[t] - yMean) * (y[t] - yMean);
        }

        var beta = sxy / sxx;
        var alpha = yMean - beta * xMean;
        var ssr = 0.0;
        for (var t = 0; t < n; t++)
        {
            var residual = y[t] - alpha - beta * x[t];
            ssr += residual * residual;
        }

        var s = Math.Sqrt(ssr / (n - 2));
        return new Ols(
            beta,
            alpha,
            ssr,
            sst,
            s,
            s / Math.Sqrt(sxx),
            s * Math.Sqrt(1.0 / n + xMean * xMean / sxx),
            xMean,
            xVariance,
            yMean);
    }

    private static double[] MarketExcesses(Lab09Run run, int k) =>
        Enumerable.Range(0, k).Select(run.MarketExcess).ToArray();

    private static double[] AssetExcesses(Lab09Run run, int k) =>
        Enumerable.Range(0, k).Select(run.AssetExcess).ToArray();

    // Every estimate of a snapshot with its name, the SML lists included.
    private static IEnumerable<(Estimate Estimate, string Name)> Estimates(Lab09Snapshot snapshot)
    {
        yield return (snapshot.MarketMean, "market mean");
        yield return (snapshot.MarketVariance, "market variance");
        yield return (snapshot.AssetMean, "asset mean");
        yield return (snapshot.AssetVariance, "asset variance");
        yield return (snapshot.Beta, "beta");
        yield return (snapshot.BetaStandardError, "beta SE");
        yield return (snapshot.Alpha, "alpha");
        yield return (snapshot.AlphaStandardError, "alpha SE");
        yield return (snapshot.AlphaT, "alpha t");
        yield return (snapshot.AlphaPValue, "alpha p");
        yield return (snapshot.ResidualStandardError, "residual SE");
        yield return (snapshot.RSquared, "R^2");
        yield return (snapshot.SystematicVariance, "systematic");
        yield return (snapshot.IdiosyncraticVariance, "idiosyncratic");
        for (var i = 0; i < snapshot.SmlBeta.Count; i++)
        {
            yield return (snapshot.SmlBeta[i], $"SML beta {i}");
            yield return (snapshot.SmlMean[i], $"SML mean {i}");
        }
    }

    private static void AssertAllFiniteOrUndefined(Lab09Snapshot snapshot, string what)
    {
        snapshot.SmlBeta.Count.ShouldBe(5, what);
        snapshot.SmlMean.Count.ShouldBe(5, what);
        foreach (var (estimate, name) in Estimates(snapshot))
        {
            if (estimate.IsDefined)
            {
                double.IsFinite(estimate.Value).ShouldBeTrue($"{what} {name}");
            }
            else
            {
                estimate.Reason.ShouldNotBeNull($"{what} {name}");
            }
        }

        if (snapshot.RSquared.IsDefined)
        {
            snapshot.RSquared.Value.ShouldBeInRange(0, 1, what);
        }

        snapshot.AlphaSignificant.HasValue.ShouldBe(snapshot.AlphaPValue.IsDefined, what);
    }

    // A failed Retarget left the inputs, the ready prefix and every value as they were.
    private static void AssertUnchanged(Lab09Run run, Lab09Snapshot expected, long items)
    {
        run.Parameters.ShouldBe(Small);
        run.Seed.ShouldBe(Seed.Default);
        run.Periods.ShouldBe(Small.Periods);
        run.Ready.ShouldBe(expected.Prefix);
        run.ItemsComputed.ShouldBe(items);
        AssertSnapshotEqual(expected, run.Snapshot(expected.Prefix));
    }

    // The same inputs, ready prefix and every ready shock, excess return and snapshot, bitwise.
    private static void AssertSameValues(Lab09Run expected, Lab09Run actual)
    {
        actual.Parameters.ShouldBe(expected.Parameters);
        actual.Seed.ShouldBe(expected.Seed);
        actual.Periods.ShouldBe(expected.Periods);
        actual.Ready.ShouldBe(expected.Ready);
        for (var t = 0; t < expected.Ready; t++)
        {
            Bits(actual.MarketShock(t)).ShouldBe(Bits(expected.MarketShock(t)), $"market shock {t}");
            Bits(actual.AssetShock(t)).ShouldBe(Bits(expected.AssetShock(t)), $"asset shock {t}");
            Bits(actual.MarketExcess(t)).ShouldBe(Bits(expected.MarketExcess(t)), $"market excess {t}");
            Bits(actual.AssetExcess(t)).ShouldBe(Bits(expected.AssetExcess(t)), $"asset excess {t}");
        }

        for (var k = 0; k <= expected.Ready; k++)
        {
            AssertSnapshotEqual(expected.Snapshot(k), actual.Snapshot(k));
        }
    }

    // Every value of two snapshots, bitwise, with their progress and prefix.
    private static void AssertSnapshotEqual(Lab09Snapshot expected, Lab09Snapshot actual)
    {
        actual.Progress.ShouldBe(expected.Progress);
        actual.Prefix.ShouldBe(expected.Prefix);
        actual.IsProvisional.ShouldBe(expected.IsProvisional);
        AssertValuesEqual(expected, actual);
    }

    // Every value of two snapshots, bitwise, whatever their progress.
    private static void AssertValuesEqual(Lab09Snapshot expected, Lab09Snapshot actual)
    {
        actual.Periods.ShouldBe(expected.Periods);
        var expectedEstimates = Estimates(expected).ToArray();
        var actualEstimates = Estimates(actual).ToArray();
        actualEstimates.Length.ShouldBe(expectedEstimates.Length);
        for (var i = 0; i < expectedEstimates.Length; i++)
        {
            AssertEstimateEqual(expectedEstimates[i].Estimate, actualEstimates[i].Estimate, expectedEstimates[i].Name);
        }

        actual.AlphaSignificant.ShouldBe(expected.AlphaSignificant, "alpha significant");
        AssertTheoryEqual(expected.Theory, actual.Theory);
    }

    // Member by member: Estimate has no value equality (Lab02's precedent).
    private static void AssertTheoryEqual(Lab09Theory expected, Lab09Theory actual)
    {
        Bits(actual.MarketMean).ShouldBe(Bits(expected.MarketMean), "theory m_x");
        Bits(actual.MarketVolatility).ShouldBe(Bits(expected.MarketVolatility), "theory s_x");
        Bits(actual.Beta).ShouldBe(Bits(expected.Beta), "theory beta");
        Bits(actual.Alpha).ShouldBe(Bits(expected.Alpha), "theory alpha");
        Bits(actual.IdiosyncraticVolatility).ShouldBe(Bits(expected.IdiosyncraticVolatility), "theory s_eps");
        Bits(actual.RiskFree).ShouldBe(Bits(expected.RiskFree), "theory R_f");
        Bits(actual.TotalVariance).ShouldBe(Bits(expected.TotalVariance), "theory total");
        AssertEstimateEqual(expected.RSquared, actual.RSquared, "theory R^2");
        actual.MarketRange.ShouldBe(expected.MarketRange, "theory market range");
        actual.AssetRange.ShouldBe(expected.AssetRange, "theory asset range");
    }

    private static void AssertEstimateEqual(Estimate expected, Estimate actual, string what)
    {
        actual.IsDefined.ShouldBe(expected.IsDefined, what);
        if (expected.IsDefined)
        {
            Bits(actual.Value).ShouldBe(Bits(expected.Value), what);
        }
        else
        {
            actual.Reason.ShouldBe(expected.Reason, what);
        }
    }

    private static long Bits(double x) => BitConverter.DoubleToInt64Bits(x);

    private static void Close(double actual, double expected, double relative = 1e-12, string? what = null)
    {
        var tolerance = Math.Abs(expected) < 1 ? relative : relative * Math.Abs(expected);
        actual.ShouldBe(expected, tolerance, what);
    }

    // The two-pass mean and sample variance (divisor n - 1).
    private static (double Mean, double Variance) TwoPass(double[] values)
    {
        var mean = values.Average();
        var squares = values.Sum(x => (x - mean) * (x - mean));
        return (mean, squares / (values.Length - 1));
    }

    // The first count normals of item `item` of the LAB09 stream `stream`.
    private static double[] BaseNormals(Seed seed, string stream, int item, int count)
    {
        var generator = new Xoshiro256StarStar(StreamKey.Item(StreamKey.Base(seed, "lab09", stream), (ulong)item));
        var z = new double[count];
        for (var i = 0; i < count; i++)
        {
            z[i] = generator.NextNormal();
        }

        return z;
    }

    // ---- Pinned v1 values ----

    // The pinned run: seed 3f9a01c2 (spec Q-030, Acceptance).
    private static readonly Seed GoldenSeed = new(0x3f9a01c2);

    // (beta -0.5, alpha 0.01, s_eps 0, n 20), the other values the defaults.
    private static readonly Lab09Parameters ZeroIdiosyncratic =
        Defaults with { Beta = -0.5, Alpha = 0.01, IdiosyncraticVolatility = 0, Periods = 20 };

    private sealed record GoldenPeriod(int Period, double MarketShock, double AssetShock, double MarketExcess, double AssetExcess);

    // Estimates in the order of Estimates(); NaN is an undefined estimate.
    private sealed record GoldenAt(int P, double[] Values, bool? Significant);

    private static void AssertMatchesGolden(Lab09Parameters parameters, GoldenPeriod[] periods, GoldenAt[] at)
    {
        var run = new Lab09Run(parameters, GoldenSeed);

        periods.Select(g => g.Period).ShouldBe([0, 1, parameters.Periods / 2, parameters.Periods - 1]);
        foreach (var golden in periods)
        {
            var what = $"period {golden.Period}";
            Close(run.MarketShock(golden.Period), golden.MarketShock, what: $"{what}, market shock");
            Close(run.AssetShock(golden.Period), golden.AssetShock, what: $"{what}, asset shock");
            Close(run.MarketExcess(golden.Period), golden.MarketExcess, what: $"{what}, market excess");
            Close(run.AssetExcess(golden.Period), golden.AssetExcess, what: $"{what}, asset excess");
        }

        at.Select(g => g.P).ShouldBe([1, 2, 3, parameters.Periods / 2, parameters.Periods]);
        foreach (var golden in at)
        {
            var snapshot = run.Snapshot(golden.P);
            var what = $"k = {golden.P}";
            var estimates = Estimates(snapshot).ToArray();
            estimates.Length.ShouldBe(golden.Values.Length, what);
            for (var i = 0; i < estimates.Length; i++)
            {
                var (estimate, name) = estimates[i];
                if (double.IsNaN(golden.Values[i]))
                {
                    estimate.IsDefined.ShouldBeFalse($"{what}, {name}");
                }
                else
                {
                    estimate.IsDefined.ShouldBeTrue($"{what}, {name}");
                    Close(estimate.Value, golden.Values[i], what: $"{what}, {name}");
                }
            }

            // Golden margin: the p-value is not within 1e-9 of the 5 % edge.
            if (snapshot.AlphaPValue.IsDefined)
            {
                Math.Abs(snapshot.AlphaPValue.Value - Lab09.SignificanceLevel).ShouldBeGreaterThan(1e-9, $"{what}, alpha p near the edge");
            }

            snapshot.AlphaSignificant.ShouldBe(golden.Significant, $"{what}, significant");
        }
    }

    private const int PooledSeeds = 400;

    private static readonly Lazy<PooledRun> Pool = new(() => RunPooled(Defaults, PooledSeeds));

    private sealed record PooledRun(double[] Beta, double[] BetaStandardError, double[] Alpha, double[][] SmlMean, int Significant);

    // The snapshot at n of the defaults over seeds 0..seeds-1: one Unfilled run Updated per seed.
    private static PooledRun RunPooled(Lab09Parameters parameters, int seeds)
    {
        var run = Lab09Run.Unfilled(parameters, new Seed(0));
        var beta = new double[seeds];
        var betaStandardError = new double[seeds];
        var alpha = new double[seeds];
        var smlMean = Enumerable.Range(0, Lab09.SmlBetas.Count).Select(_ => new double[seeds]).ToArray();
        var significant = 0;

        for (var s = 0; s < seeds; s++)
        {
            run.Update(parameters, new Seed((uint)s));
            var snapshot = run.Snapshot(parameters.Periods);
            beta[s] = snapshot.Beta.Value;
            betaStandardError[s] = snapshot.BetaStandardError.Value;
            alpha[s] = snapshot.Alpha.Value;
            for (var i = 0; i < smlMean.Length; i++)
            {
                smlMean[i][s] = snapshot.SmlMean[i].Value;
            }

            if (snapshot.AlphaSignificant == true)
            {
                significant++;
            }
        }

        return new PooledRun(beta, betaStandardError, alpha, smlMean, significant);
    }

    // The sample mean of values lies within 4 standard errors (sample sd / sqrt(count)) of expected.
    private static void AssertMeanWithinFourStandardErrors(double[] values, double expected, string what)
    {
        var (mean, variance) = TwoPass(values);
        var standardError = Math.Sqrt(variance / values.Length);
        Math.Abs(mean - expected).ShouldBeLessThanOrEqualTo(4 * standardError, $"{what}: {mean:R} against {expected:R}, SE {standardError:R}");
    }

    [Fact]
    public void Snapshot_PooledBetaAndAlphaWithinFourStandardErrors()
    {
        // LAB09-4: the estimators are unbiased.
        AssertMeanWithinFourStandardErrors(Pool.Value.Beta, Defaults.Beta, "beta");
        AssertMeanWithinFourStandardErrors(Pool.Value.Alpha, Defaults.Alpha, "alpha");
    }

    [Fact]
    public void Snapshot_ReportedBetaStandardErrorMatchesSpreadOverSeeds()
    {
        var spread = Math.Sqrt(TwoPass(Pool.Value.Beta).Variance);
        var reported = Pool.Value.BetaStandardError.Average();
        reported.ShouldBe(spread, 0.15 * spread, $"reported {reported:R} against spread {spread:R}");
    }

    [Fact]
    public void Snapshot_PooledSmlMeansWithinFourStandardErrors()
    {
        for (var i = 0; i < Lab09.SmlBetas.Count; i++)
        {
            AssertMeanWithinFourStandardErrors(Pool.Value.SmlMean[i], Lab09.SmlBetas[i] * Defaults.MarketMean, $"SML asset {i}");
        }
    }

    [Fact]
    public void Snapshot_AlphaSignificantShareWithinFourBinomialStandardErrors()
    {
        var share = (double)Pool.Value.Significant / PooledSeeds;
        var level = Lab09.SignificanceLevel;
        Math.Abs(share - level).ShouldBeLessThanOrEqualTo(
            4 * Math.Sqrt(level * (1 - level) / PooledSeeds), $"share {share:R}");
    }

    [Fact]
    public void Snapshot_Defaults_MatchesPinnedV1GoldenValues() =>
        AssertMatchesGolden(Defaults, DefaultsGoldenPeriods, DefaultsGoldenAt);

    [Fact]
    public void Snapshot_ZeroIdiosyncraticRun_MatchesPinnedV1GoldenValues() =>
        AssertMatchesGolden(ZeroIdiosyncratic, ZeroGoldenPeriods, ZeroGoldenAt);

    private static readonly GoldenPeriod[] DefaultsGoldenPeriods =
    [
        new(0, 0.88312573667466088, -0.52144094977987343, 0.045740658150359735, 0.028816742291438005),
        new(1, -0.45757297542841929, -0.035451614442882001, -0.014590783894278868, -0.01928152139527874),
        new(60, -2.0070503612625124, -2.8683934065518737, -0.084317266256813045, -0.24460038983576937),
        new(119, 0.29874226594661962, 0.53869702144834741, 0.019443401967597883, 0.050266933433534833),
    ];

    private static readonly GoldenAt[] DefaultsGoldenAt =
    [
        new(1,
            [0.045740658150359735, double.NaN, 0.028816742291438005, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, -0.034018665575618445, double.NaN, 0.10652869422328184, double.NaN, 0.063893594896385519, double.NaN, 0.049168929222903543, double.NaN, 0.14784515147344923],
            null),
        new(2,
            [0.015574937128040435, 0.0018199414495927936, 0.0047676104480796327, 0.0011567214848384681, 0.79723378153516289, double.NaN, -0.0076492555756804519, double.NaN, double.NaN, double.NaN, double.NaN, 1, 0.0011567214848384681, 0, -0.19726903152985298, -0.028067903004145786, 2.0230894085418685, 0.045500743521998885, 1.5867367883941799, 0.01602853560183579, 0.89512937971115969, 0.022166706075654984, 3.8936265289864225, 0.030391099834943383],
            null),
        new(3,
            [0.032024402854623581, 0.0017217254928664977, 0.038253166126368414, 0.0039422080596705697, 1.3811248734277277, 0.61820588596170534, -0.0059765332128221332, 0.028820459863971633, -0.2073711953601885, 0.86982838373813032, 0.036276893370254464, 0.83308681674366203, 0.0032842015633721632, 0.00065800649629840617, 0.57430684753283789, -0.0043932174926656006, 1.5890428523686322, 0.063635951632240395, 1.6961358539389213, 0.045946352553775639, 1.5770846285941265, 0.060683970822727321, 2.4269410136712173, 0.043267709706145005],
            false),
        new(60,
            [0.0089741439771992889, 0.0019372508616974503, 0.012185752964204721, 0.005112080684892684, 1.1689728342267891, 0.14811080954705538, 0.0016952224444187983, 0.0065996598009933436, 0.25686512570900139, 0.79819191719494365, 0.050073239940605065, 0.51784167693826111, 0.0026472484345085217, 0.0024648322503841623, 0.58888059144216598, -0.00060246699529345037, 1.1146285397857827, 0.012055703142374806, 0.95238462437015181, 0.0005614420069991119, 1.4513444889802343, 0.019440108065749463, 2.1405810193246717, 0.011051048919425169],
            false),
        new(120,
            [0.0033404192099812666, 0.0019328996717875868, 0.0052193254400605439, 0.0056558159480110826, 1.1876487030849006, 0.11333051042648645, 0.0012520808975664049, 0.0049761652355554756, 0.2516156193166762, 0.80177586873572848, 0.054353182945589815, 0.48204772970669507, 0.0027263732373776616, 0.0029294427106334214, 0.49417709785649233, -0.0025617315831616646, 0.88668429413284511, 0.0050715850317670378, 0.95769161393258773, -0.0012759611741425207, 1.4604362488648452, 0.008869257060137704, 2.0104625759041914, 0.0043134198403591058],
            false),
    ];

    private static readonly GoldenPeriod[] ZeroGoldenPeriods =
    [
        new(0, 0.88312573667466088, -0.52144094977987343, 0.045740658150359735, -0.012870329075179867),
        new(1, -0.45757297542841929, -0.035451614442882001, -0.014590783894278868, 0.017295391947139433),
        new(10, -1.6064707337176909, -0.82164076620288562, -0.066291183017296085, 0.043145591508648044),
        new(19, -0.42095197790986916, -0.37855247880207266, -0.012942839005944113, 0.016471419502972057),
    ];

    private static readonly GoldenAt[] ZeroGoldenAt =
    [
        new(1,
            [0.045740658150359735, double.NaN, -0.012870329075179867, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, 0.022870329075179868, double.NaN, 0.036592526520287792, double.NaN, 0.045740658150359735, double.NaN, 0.068610987225539599, double.NaN, 0.09148131630071947],
            null),
        new(2,
            [0.015574937128040435, 0.0018199414495927936, 0.0022125314359797829, 0.0004549853623981984, -0.5, double.NaN, 0.01, double.NaN, double.NaN, double.NaN, double.NaN, 1, 0.0004549853623981984, 0, 0.5, 0.0077874685640202173, 0.80000000000000004, 0.012459949702432348, 1, 0.015574937128040435, 1.5, 0.023362405692060651, 2, 0.031149874256080869],
            null),
        new(3,
            [0.032024402854623581, 0.0017217254928664977, -0.0060122014273117901, 0.00043043137321662443, -0.5, 0, 0.01, 0, double.NaN, double.NaN, 0, 1, 0.00043043137321662443, 0, 0.5, 0.01601220142731179, 0.80000000000000004, 0.025619522283698865, 1, 0.032024402854623581, 1.5, 0.048036604281935374, 2, 0.064048805709247161],
            null),
        new(10,
            [0.020171518655843754, 0.0037438271749157268, -8.5759327921876641E-05, 0.0009359567937289317, -0.5, 0, 0.01, 0, double.NaN, double.NaN, 0, 1, 0.0009359567937289317, 0, 0.5, 0.010085759327921877, 0.80000000000000004, 0.016137214924675004, 1, 0.020171518655843754, 1.5, 0.030257277983765631, 2, 0.040343037311687507],
            null),
        new(20,
            [0.0099019540744000635, 0.0025175810436800007, 0.0050490229627999685, 0.00062939526092000017, -0.5, 0, 0.01, 0, double.NaN, double.NaN, 0, 1, 0.00062939526092000017, 0, 0.5, 0.0049509770372000318, 0.80000000000000004, 0.0079215632595200508, 1, 0.0099019540744000635, 1.5, 0.014852931111600095, 2, 0.019803908148800127],
            null),
    ];
}
