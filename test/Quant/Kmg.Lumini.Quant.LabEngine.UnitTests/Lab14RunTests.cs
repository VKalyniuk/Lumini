using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

// Values the run computes by the same IEEE operations as a test's reference are compared
// bitwise; values checked against an independent formula (a direct two-pass OLS over X and Y, plus
// the extra point) at relative 1e-12, or absolute 1e-12 near zero, at s >= 0.3; small and zero s
// by the exact identities (spec Q-065 Acceptance).
public class Lab14RunTests
{
    private static readonly Lab14Parameters Defaults = Lab14Parameters.From(Lab14.Definition.Defaults());

    private static readonly Seed OtherSeed = new(0x5eed_0001);

    // The size rule (spec Q-065, Acceptance): n <= 100 for the sequence, chunk and retarget tests.
    private static readonly Lab14Parameters Small = Defaults with { Points = 100 };

    // try-fan's values: h 2.
    private static readonly Lab14Parameters Fan = Defaults with { Heteroskedasticity = 2 };

    // Every model value away from its default, s >= 0.3 (the direct-OLS rule).
    private static readonly Lab14Parameters Mixed = Defaults with
    {
        Intercept = -2, Slope = -1.5, Noise = 0.3, Heteroskedasticity = 0.7, Points = 37, TrialIntercept = 3, TrialSlope = -2,
    };

    // try-leverage's values: the extra point on at (6, -10).
    private static readonly Lab14Parameters Leverage = Defaults with { HasExtra = true, ExtraX = 6, ExtraY = -10 };

    private static readonly Lab14Parameters[] OlsCases =
    [
        Defaults,
        Fan,
        Mixed,
        Leverage,
        Defaults with { HasExtra = true, ExtraX = 0, ExtraY = 10 },
        Mixed with { HasExtra = true, ExtraX = -6, ExtraY = 15 },
    ];

    // ---- Draws, x and y ----

    [Fact]
    public void Draws_AreTheLab14XAndNoiseStreamsInOrder()
    {
        foreach (var seed in new[] { Seed.Default, new Seed(0), new Seed(0xffffffff) })
        {
            var run = new Lab14Run(Small with { Points = 90 }, seed);
            var (uniforms, normals) = BaseDraws(seed, 90);
            for (var i = 0; i < 90; i++)
            {
                Bits(run.DesignUniform(i)).ShouldBe(Bits(uniforms[i]), $"seed {seed}, U i = {i}");
                Bits(run.Shock(i)).ShouldBe(Bits(normals[i]), $"seed {seed}, eps i = {i}");
            }

            // No parameter, not n and not the extra point enter the draws.
            var other = new Lab14Run(
                Small with
                {
                    Intercept = 5, Slope = -3, Noise = 0, Heteroskedasticity = 2, Points = 40, TrialIntercept = 10,
                    HasExtra = true, ExtraX = -6, ExtraY = 15, ShowSquares = true,
                },
                seed);
            for (var i = 0; i < 40; i++)
            {
                Bits(other.DesignUniform(i)).ShouldBe(Bits(uniforms[i]), $"seed {seed}, U i = {i}");
                Bits(other.Shock(i)).ShouldBe(Bits(normals[i]), $"seed {seed}, eps i = {i}");
            }
        }

        // The noise stream is not the x stream's item 1.
        var run0 = new Lab14Run(Small, Seed.Default);
        var item1 = new Xoshiro256StarStar(
            StreamKey.Item(StreamKey.Base(Seed.Default, Lab14.Id, Lab14.XStreamName), 1));
        run0.Shock(0).ShouldNotBe(item1.NextNormal());
    }

    [Fact]
    public void X_IsMinusThreePlusSixU()
    {
        var run = new Lab14Run(Small, Seed.Default);
        for (var i = 0; i < Small.Points; i++)
        {
            var x = -3 + 6 * run.DesignUniform(i);
            Bits(run.X(i)).ShouldBe(Bits(x), $"i = {i}");
            run.X(i).ShouldBeInRange(-3, 3);
        }
    }

    [Fact]
    public void Y_IsTheModelTransformOfTheDraws()
    {
        foreach (var parameters in new[] { Small, Mixed, Fan with { Points = 60 }, Small with { Noise = 0, Slope = 3, Intercept = -5 } })
        {
            var run = new Lab14Run(parameters, Seed.Default);
            for (var i = 0; i < parameters.Points; i++)
            {
                var x = run.X(i);
                var eps = run.Shock(i);
                var a = Math.Abs(x) * eps;
                var y = parameters.Intercept + parameters.Slope * x + parameters.Noise * (eps + parameters.Heteroskedasticity * a);
                Bits(run.Y(i)).ShouldBe(Bits(y), $"{parameters}, i = {i}");

                // Doc 04's form s (1 + h|x|) eps, up to rounding.
                var docY = parameters.Intercept + parameters.Slope * x + parameters.Noise * (1 + parameters.Heteroskedasticity * Math.Abs(x)) * eps;
                run.Y(i).ShouldBe(docY, 1e-12 * Math.Max(1, Math.Abs(docY)));
            }
        }
    }

    [Fact]
    public void Accessors_OutOfRangeOrBeyondReady_Throw()
    {
        var run = Lab14Run.Unfilled(Small, Seed.Default);
        var accessors = new Action<int>[]
        {
            i => run.DesignUniform(i),
            i => run.Shock(i),
            i => run.X(i),
            i => run.Y(i),
        };

        foreach (var access in accessors)
        {
            Should.Throw<ArgumentOutOfRangeException>(() => access(-1)).ParamName.ShouldBe("point");
            Should.Throw<ArgumentOutOfRangeException>(() => access(Small.Points)).ParamName.ShouldBe("point");
            Should.Throw<InvalidOperationException>(() => access(0));
        }

        run.Fill(10, int.MaxValue).ShouldBe(10);
        var complete = new Lab14Run(Small, Seed.Default);
        foreach (var access in accessors)
        {
            Should.NotThrow(() => access(9));
            Should.Throw<InvalidOperationException>(() => access(10));
            Should.Throw<InvalidOperationException>(() => access(Small.Points - 1));
        }

        Bits(run.Y(9)).ShouldBe(Bits(complete.Y(9)));

        // Beyond n stays ArgumentOutOfRangeException, also for points kept after a shrink.
        Should.Throw<ArgumentOutOfRangeException>(() => complete.Y(Small.Points)).ParamName.ShouldBe("point");
        complete.Retarget(Small with { Points = 40 }, Seed.Default);
        Should.Throw<ArgumentOutOfRangeException>(() => complete.X(40)).ParamName.ShouldBe("point");
        Should.NotThrow(() => complete.X(39));
    }

    [Fact]
    public void Accessors_DoNotAllocate()
    {
        var run = new Lab14Run(Small, Seed.Default);

        var sum = 0.0;
        Allocations.Minimum(() => sum += Read(run)).ShouldBe(0L);
        double.IsFinite(sum).ShouldBeTrue();

        static double Read(Lab14Run run)
        {
            var total = 0.0;
            for (var i = 0; i < run.Points; i++)
            {
                total += run.DesignUniform(i) + run.Shock(i) + run.X(i) + run.Y(i);
            }

            return total;
        }
    }

    // ---- Fit readouts ----

    [Fact]
    public void Snapshot_FitAndStandardErrors_EqualDirectOls()
    {
        foreach (var parameters in OlsCases)
        {
            var run = new Lab14Run(parameters, Seed.Default);
            foreach (var k in new[] { 3, 4, 10, parameters.Points / 2, parameters.Points })
            {
                var fit = run.Snapshot(k).Fit;
                var ols = DirectOls(ShownX(run, k), ShownY(run, k));
                var what = $"{parameters}, k {k}";

                fit.Count.ShouldBe(ols.Count, what);
                Close(fit.XMean.Value, ols.XMean, what: $"{what} x mean");
                Close(fit.YMean.Value, ols.YMean, what: $"{what} y mean");
                Close(fit.Slope.Value, ols.Slope, what: $"{what} slope");
                Close(fit.Intercept.Value, ols.Intercept, what: $"{what} intercept");
                Close(fit.Sse.Value, ols.Sse, what: $"{what} SSE");
                Close(fit.ResidualStandardError.Value, ols.S, what: $"{what} s");
                Close(fit.SlopeStandardError.Value, ols.SlopeSe, what: $"{what} slope SE");
                Close(fit.InterceptStandardError.Value, ols.InterceptSe, what: $"{what} intercept SE");
            }
        }
    }

    [Fact]
    public void Snapshot_Intervals_AreEstimatePlusMinusStudentTQuantileTimesSe()
    {
        foreach (var parameters in OlsCases)
        {
            var run = new Lab14Run(parameters, Seed.Default);
            foreach (var k in new[] { 2, 3, 4, 10, parameters.Points })
            {
                foreach (var fit in Fits(run.Snapshot(k)).Where(f => f.Count >= 3))
                {
                    var what = $"{parameters}, k {k}, m {fit.Count}";
                    var q = StudentT.InverseCdf((1 + Lab14.ConfidenceLevel) / 2, fit.Count - 2);
                    var slope = fit.Slope.Value;
                    var intercept = fit.Intercept.Value;
                    Bits(fit.SlopeLower.Value).ShouldBe(Bits(slope - q * fit.SlopeStandardError.Value), what);
                    Bits(fit.SlopeUpper.Value).ShouldBe(Bits(slope + q * fit.SlopeStandardError.Value), what);
                    Bits(fit.InterceptLower.Value).ShouldBe(Bits(intercept - q * fit.InterceptStandardError.Value), what);
                    Bits(fit.InterceptUpper.Value).ShouldBe(Bits(intercept + q * fit.InterceptStandardError.Value), what);

                    // The 97.5 % quantile: Cdf(q) is 0.975 up to rounding.
                    StudentT.Cdf(q, fit.Count - 2).ShouldBe(0.975, 1e-9, what);
                }
            }
        }
    }

    [Fact]
    public void Snapshot_SlopeTAndPValue_AreStudentTWithMMinusTwo()
    {
        foreach (var parameters in OlsCases)
        {
            var run = new Lab14Run(parameters, Seed.Default);
            foreach (var k in new[] { 3, 4, 10, parameters.Points / 2, parameters.Points })
            {
                foreach (var fit in Fits(run.Snapshot(k)))
                {
                    var what = $"{parameters}, k {k}, m {fit.Count}";
                    var df = fit.Count - 2;
                    var t = fit.Slope.Value / fit.SlopeStandardError.Value;
                    var p = 2 * StudentT.Cdf(-Math.Abs(t), df);

                    Bits(fit.SlopeT.Value).ShouldBe(Bits(t), what);
                    Bits(fit.SlopePValue.Value).ShouldBe(Bits(p), what);
                    fit.SlopePValue.Value.ShouldBeInRange(0, 1);
                    fit.SlopeSignificant.ShouldBe(p < Lab14.SignificanceLevel, what);

                    // Two-sided: the p-value is 2 (1 - Cdf(|t|)) up to rounding.
                    Close(p, 2 * (1 - StudentT.Cdf(Math.Abs(t), df)), 1e-9, what);
                }
            }
        }
    }

    [Fact]
    public void Snapshot_SlopePValue_SmallP_ComputedFromTheSmallSide()
    {
        // A steep line against a small s: t well over 100, far beyond 1 - Cdf's resolution.
        var parameters = Defaults with { Slope = 3, Noise = 0.3, Points = 100 };
        var fit = new Lab14Run(parameters, Seed.Default).Snapshot(100).Fit;

        var t = fit.SlopeT.Value;
        Math.Abs(t).ShouldBeGreaterThan(30);
        var p = fit.SlopePValue.Value;
        (1 - StudentT.Cdf(Math.Abs(t), 98)).ShouldBe(0);
        p.ShouldBeGreaterThan(0);
        p.ShouldBeLessThan(1e-100);
        Bits(p).ShouldBe(Bits(2 * StudentT.Cdf(-Math.Abs(t), 98)));
        fit.SlopeSignificant.ShouldBe(true);
    }

    [Fact]
    public void Snapshot_PValueAndIntervals_AtMaxPointsWithExtra_AreDefined()
    {
        // The largest n with the extra point on: df 999 for the fit, 998 without the extra point.
        var parameters = Leverage with { Points = 1_000 };
        var run = new Lab14Run(parameters, Seed.Default);

        foreach (var k in new[] { 999, 1_000 })
        {
            var snapshot = run.Snapshot(k);
            snapshot.Fit.Count.ShouldBe(k + 1);
            foreach (var fit in Fits(snapshot))
            {
                var what = $"k {k}, m {fit.Count}";
                fit.SlopePValue.IsDefined.ShouldBeTrue(what);
                fit.SlopePValue.Value.ShouldBeInRange(0, 1);
                Bits(fit.SlopePValue.Value).ShouldBe(Bits(2 * StudentT.Cdf(-Math.Abs(fit.SlopeT.Value), fit.Count - 2)), what);
                fit.SlopeSignificant.ShouldNotBeNull(what);
                fit.SlopeLower.Value.ShouldBeLessThan(fit.SlopeUpper.Value, what);
                fit.InterceptLower.Value.ShouldBeLessThan(fit.InterceptUpper.Value, what);
            }
        }
    }

    [Fact]
    public void Snapshot_RSquared_EqualsOneMinusSseOverSst()
    {
        foreach (var parameters in OlsCases)
        {
            var run = new Lab14Run(parameters, Seed.Default);
            foreach (var k in new[] { 3, 10, parameters.Points / 2, parameters.Points })
            {
                var ols = DirectOls(ShownX(run, k), ShownY(run, k));
                var fit = run.Snapshot(k).Fit;
                Close(fit.RSquared.Value, 1 - ols.Sse / ols.Syy, what: $"{parameters}, k {k}");
                Close(fit.Correlation.Value, ols.Sxy / Math.Sqrt(ols.Sxx * ols.Syy), what: $"{parameters}, k {k} r");
                fit.RSquared.Value.ShouldBeInRange(0, 1);
            }
        }
    }

    [Fact]
    public void Snapshot_SlopeProduct_EqualsCorrelationSquared()
    {
        // LAB14-3: the two regression lines' slopes multiply to r^2.
        foreach (var parameters in OlsCases.Append(Small with { Slope = 0 }).Append(Small with { Noise = 0.01 }))
        {
            var run = new Lab14Run(parameters, Seed.Default);
            foreach (var k in new[] { 2, 3, 10, parameters.Points })
            {
                var fit = run.Snapshot(k).Fit;
                var r = fit.Correlation.Value;
                Bits(fit.SlopeProduct.Value).ShouldBe(Bits(Math.Clamp(fit.Slope.Value * fit.ReverseSlope.Value, 0, 1)), $"{parameters}, k {k}");
                Close(fit.SlopeProduct.Value, r * r, what: $"{parameters}, k {k}");
                Close(fit.SlopeProduct.Value, fit.RSquared.Value, what: $"{parameters}, k {k} R^2");
            }
        }
    }

    [Fact]
    public void Snapshot_CorrelationAndSlopeProduct_AreWithinTheirBounds()
    {
        // m = 2 puts r at +-1 up to rounding; a tiny noise makes the sample near-collinear.
        foreach (var parameters in new[] { Small, Small with { Slope = -1 }, Small with { Noise = 0.01 }, Small with { Noise = 1e-9 } })
        {
            var run = new Lab14Run(parameters, Seed.Default);
            foreach (var k in new[] { 2, 3, 10, parameters.Points })
            {
                var fit = run.Snapshot(k).Fit;
                var what = $"{parameters}, k {k}";
                fit.Correlation.IsDefined.ShouldBeTrue(what);
                fit.SlopeProduct.IsDefined.ShouldBeTrue(what);
                fit.Correlation.Value.ShouldBeInRange(-1, 1, what);
                fit.SlopeProduct.Value.ShouldBeInRange(0, 1, what);
            }
        }
    }

    [Fact]
    public void Snapshot_ReverseSlope_EqualsDirectOlsOfXOnY()
    {
        foreach (var parameters in OlsCases)
        {
            var run = new Lab14Run(parameters, Seed.Default);
            foreach (var k in new[] { 3, 10, parameters.Points })
            {
                // The OLS of x on y: its slope is dx/dy.
                var reverse = DirectOls(ShownY(run, k), ShownX(run, k));
                Close(run.Snapshot(k).Fit.ReverseSlope.Value, reverse.Slope, what: $"{parameters}, k {k}");
            }
        }
    }

    // ---- Trial SSE ----

    [Fact]
    public void SseAt_AtTheFit_EqualsSse()
    {
        // LAB14-1, at absolute 1e-12 max(Syy, 1): at s = 0 the SSE is 0 plus rounding.
        foreach (var parameters in OlsCases.Append(Small with { Noise = 0 }).Append(Small with { Noise = 0, Slope = 0 }).Append(Leverage with { Noise = 0 }))
        {
            var run = new Lab14Run(parameters, Seed.Default);
            foreach (var k in new[] { 1, 2, 3, 10, parameters.Points })
            {
                foreach (var fit in Fits(run.Snapshot(k)).Where(f => f.Slope.IsDefined))
                {
                    var syy = DirectOls(ShownX(run, k).Take(fit.Count).ToArray(), ShownY(run, k).Take(fit.Count).ToArray()).Syy;
                    var atFit = fit.SseAt(fit.Intercept.Value, fit.Slope.Value);
                    atFit.ShouldBe(fit.Sse.Value, 1e-12 * Math.Max(syy, 1), $"{parameters}, k {k}, m {fit.Count}");
                }
            }
        }
    }

    [Fact]
    public void SseAt_AnyTrial_IsAtLeastSse()
    {
        var random = new Random(14);
        foreach (var parameters in new[] { Defaults, Mixed, Leverage, Small with { Noise = 0 } })
        {
            var run = new Lab14Run(parameters, Seed.Default);
            foreach (var fit in Fits(run.Snapshot(parameters.Points)))
            {
                var sse = fit.Sse.Value;
                fit.SseAt(fit.Intercept.Value, fit.Slope.Value).ShouldBeGreaterThanOrEqualTo(sse);
                for (var trial = 0; trial < 1_000; trial++)
                {
                    // Any finite line, not only the sliders' ranges.
                    var c0 = 100 * (random.NextDouble() - 0.5);
                    var c1 = 40 * (random.NextDouble() - 0.5);
                    fit.SseAt(c0, c1).ShouldBeGreaterThanOrEqualTo(sse, $"{parameters}, ({c0}, {c1})");
                }
            }
        }
    }

    [Fact]
    public void SseAt_EqualsDirectSumOfSquaredTrialResiduals()
    {
        var trials = new (double C0, double C1)[] { (0, 0), (1, 0.8), (-10, 5), (10, -5), (3.3, -0.25), (-40, 12) };
        foreach (var parameters in OlsCases)
        {
            var run = new Lab14Run(parameters, Seed.Default);
            foreach (var k in new[] { 1, 2, 3, 10, parameters.Points })
            {
                var x = ShownX(run, k);
                var y = ShownY(run, k);
                var fit = run.Snapshot(k).Fit;
                foreach (var (c0, c1) in trials)
                {
                    var direct = 0.0;
                    for (var i = 0; i < x.Length; i++)
                    {
                        var residual = y[i] - c0 - c1 * x[i];
                        direct += residual * residual;
                    }

                    Close(fit.SseAt(c0, c1), direct, what: $"{parameters}, k {k}, ({c0}, {c1})");
                }
            }
        }
    }

    [Fact]
    public void SseAt_NoSpreadInX_IsStillDefined()
    {
        // Every x equal (the Assemble seam): Sxx 0, so Sxe, Sxa and Sxy are 0 too.
        var sums = new Lab14Sums(5, 0.4, 0.1, 0.2, 0, 0, 0, 3, 0.5, 1.2);
        var fit = Lab14Run.Assemble(5, Defaults, in sums).Fit;
        fit.Sse.Reason.ShouldBe(new NoSpread());
        fit.Sxx.ShouldBe(0.0);

        var syy = Defaults.Noise * Defaults.Noise * sums.See;
        var yMean = Defaults.Intercept + Defaults.Slope * 0.4 + Defaults.Noise * (0.1 + Defaults.Heteroskedasticity * 0.2);
        foreach (var (c0, c1) in new[] { (0.0, 0.0), (1.0, 0.8), (-10.0, 5.0) })
        {
            var offset = yMean - c0 - c1 * 0.4;
            Bits(fit.SseAt(c0, c1)).ShouldBe(Bits(syy + 5 * offset * offset));
        }

        // One point: the trial SSE is that point's squared residual.
        var run = new Lab14Run(Small, Seed.Default);
        var one = run.Snapshot(1).Fit;
        one.Sxx.ShouldBe(0.0);
        var r = run.Y(0) - 2 - 0.5 * run.X(0);
        Close(one.SseAt(2, 0.5), r * r);

        // The extra point alone, at k = 0.
        var alone = new Lab14Run(Leverage, Seed.Default).Snapshot(0).Fit;
        var e = Leverage.ExtraY - 2 - 0.5 * Leverage.ExtraX;
        Close(alone.SseAt(2, 0.5), e * e);
    }

    [Fact]
    public void SseAt_NonFiniteArgument_Throws()
    {
        var fit = new Lab14Run(Small, Seed.Default).Snapshot(50).Fit;
        foreach (var bad in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity })
        {
            Should.Throw<ArgumentOutOfRangeException>(() => fit.SseAt(bad, 0)).ParamName.ShouldBe("intercept");
            Should.Throw<ArgumentOutOfRangeException>(() => fit.SseAt(0, bad)).ParamName.ShouldBe("slope");
        }

        // Far outside the sliders' ranges is still a finite line.
        double.IsFinite(fit.SseAt(1e6, -1e6)).ShouldBeTrue();
    }

    [Fact]
    public void SseAt_EmptySample_Throws()
    {
        var empty = new Lab14Run(Small, Seed.Default).Snapshot(0).Fit;
        empty.Count.ShouldBe(0);
        Should.Throw<InvalidOperationException>(() => empty.SseAt(0, 0));

        // Without the extra point at k = 0 the prefix fit is empty too.
        var withoutExtra = new Lab14Run(Leverage, Seed.Default).Snapshot(0).FitWithoutExtra!;
        Should.Throw<InvalidOperationException>(() => withoutExtra.SseAt(1, 1));
    }

    [Fact]
    public void SseAt_DoesNotAllocate()
    {
        var fit = new Lab14Run(Leverage, Seed.Default).Snapshot(50).Fit;

        var sum = 0.0;
        Allocations.Minimum(() => sum += Read(fit)).ShouldBe(0L);
        double.IsFinite(sum).ShouldBeTrue();

        static double Read(Lab14Fit fit)
        {
            var total = 0.0;
            for (var i = 0; i < 100; i++)
            {
                total += fit.SseAt(i * 0.1 - 5, 2.5 - i * 0.05);
            }

            return total;
        }
    }

    [Fact]
    public void Snapshot_TrialSseAtProgressZeroExtraOff_IsUndefined()
    {
        var snapshot = new Lab14Run(Small, Seed.Default).Snapshot(0);
        snapshot.TrialSse.Reason.ShouldBe(new NeedsAtLeastObservations(1));

        // From one point on, it is defined.
        new Lab14Run(Small, Seed.Default).Snapshot(1).TrialSse.IsDefined.ShouldBeTrue();
    }

    [Fact]
    public void TrialSse_IsSseAtTheTrialLine()
    {
        foreach (var parameters in OlsCases.Append(Small with { TrialIntercept = -10, TrialSlope = 5 }))
        {
            var run = new Lab14Run(parameters, Seed.Default);
            foreach (var k in new[] { 0, 1, 2, 3, parameters.Points })
            {
                var snapshot = run.Snapshot(k);
                if (snapshot.Fit.Count == 0)
                {
                    continue;
                }

                Bits(snapshot.TrialSse.Value).ShouldBe(
                    Bits(snapshot.Fit.SseAt(parameters.TrialIntercept, parameters.TrialSlope)), $"{parameters}, k {k}");
            }
        }
    }

    [Fact]
    public void Fit_Sxx_EqualsDirectCentredSumOfSquares()
    {
        foreach (var parameters in OlsCases)
        {
            var run = new Lab14Run(parameters, Seed.Default);
            foreach (var k in new[] { 2, 3, 10, parameters.Points })
            {
                var x = ShownX(run, k);
                var mean = x.Average();
                var direct = x.Sum(v => (v - mean) * (v - mean));
                Close(run.Snapshot(k).Fit.Sxx, direct, what: $"{parameters}, k {k}");
            }

            // At most one point: no spread.
            run.Snapshot(0).Fit.Sxx.ShouldBe(0.0);
            if (!parameters.HasExtra)
            {
                run.Snapshot(1).Fit.Sxx.ShouldBe(0.0);
            }
        }
    }

    // ---- The extra point ----

    [Fact]
    public void Snapshot_ExtraPoint_EqualsFitOverPointsPlusExtra()
    {
        foreach (var parameters in OlsCases.Where(p => p.HasExtra))
        {
            var run = new Lab14Run(parameters, Seed.Default);
            foreach (var k in new[] { 0, 1, 2, 3, parameters.Points })
            {
                var snapshot = run.Snapshot(k);
                var fit = snapshot.Fit;
                var x = ShownX(run, k);
                var y = ShownY(run, k);
                var what = $"{parameters}, k {k}";

                Close(fit.XMean.Value, x.Average(), what: $"{what} x mean");
                Close(fit.YMean.Value, y.Average(), what: $"{what} y mean");
                if (k == 0)
                {
                    continue;
                }

                var ols = DirectOls(x, y);
                Close(fit.Sxx, ols.Sxx, what: $"{what} Sxx");
                Close(fit.Slope.Value, ols.Slope, what: $"{what} slope");
                Close(fit.Intercept.Value, ols.Intercept, what: $"{what} intercept");
                if (k == 1)
                {
                    fit.Sse.Value.ShouldBe(0.0);
                    continue;
                }

                Close(fit.Sse.Value, ols.Sse, what: $"{what} SSE");
                Close(fit.ResidualStandardError.Value, ols.S, what: $"{what} s");
                Close(fit.SlopeStandardError.Value, ols.SlopeSe, what: $"{what} slope SE");
                Close(fit.InterceptStandardError.Value, ols.InterceptSe, what: $"{what} intercept SE");
                Close(fit.RSquared.Value, 1 - ols.Sse / ols.Syy, what: $"{what} R^2");
                Close(fit.Correlation.Value, ols.Sxy / Math.Sqrt(ols.Sxx * ols.Syy), what: $"{what} r");
                Close(fit.ReverseSlope.Value, ols.Sxy / ols.Syy, what: $"{what} reverse");
            }
        }
    }

    [Fact]
    public void Snapshot_ExtraPoint_CountIncludesIt()
    {
        // B3: the shown sample is the drawn prefix plus the extra point at every progress.
        var run = new Lab14Run(Leverage, Seed.Default);
        for (var k = 0; k <= Leverage.Points; k++)
        {
            var snapshot = run.Snapshot(k);
            snapshot.Fit.Count.ShouldBe(k + 1, $"k {k}");
            snapshot.FitWithoutExtra!.Count.ShouldBe(k, $"k {k}");
        }

        new Lab14Run(Defaults, Seed.Default).Snapshot(10).Fit.Count.ShouldBe(10);
    }

    [Fact]
    public void Snapshot_ExtraPointAtProgressZero_IsTheOnlyShownPoint()
    {
        var parameters = Leverage with { TrialIntercept = 2, TrialSlope = -1 };
        var snapshot = Lab14Run.Unfilled(parameters, Seed.Default).Snapshot(0);
        var fit = snapshot.Fit;
        var two = new NeedsAtLeastObservations(2);

        fit.Count.ShouldBe(1);
        fit.XMean.Value.ShouldBe(6.0);
        fit.YMean.Value.ShouldBe(-10.0);
        fit.Sxx.ShouldBe(0.0);
        foreach (var (estimate, name) in FitEstimates(fit, "fit").Skip(2))
        {
            estimate.Reason.ShouldBe(two, name);
        }

        fit.SlopeSignificant.ShouldBeNull();
        snapshot.ExtraLeverage!.Reason.ShouldBe(two);

        // The trial SSE is the extra point's squared residual.
        var e = -10.0 - 2 - (-1 * 6.0);
        snapshot.TrialSse.Value.ShouldBe(e * e);

        var without = snapshot.FitWithoutExtra!;
        without.Count.ShouldBe(0);
        without.XMean.Reason.ShouldBe(new NeedsAtLeastObservations(1));
        without.YMean.Reason.ShouldBe(new NeedsAtLeastObservations(1));
        without.Slope.Reason.ShouldBe(two);
    }

    [Fact]
    public void Snapshot_ExtraPointAtProgressOne_FitDefinedStandardErrorsUndefined()
    {
        var run = new Lab14Run(Leverage, Seed.Default);
        var snapshot = run.Snapshot(1);
        var fit = snapshot.Fit;
        var three = new NeedsAtLeastObservations(3);

        // The line through the first drawn point and the extra point.
        fit.Count.ShouldBe(2);
        var slope = (Leverage.ExtraY - run.Y(0)) / (Leverage.ExtraX - run.X(0));
        Close(fit.Slope.Value, slope);
        Close(fit.Intercept.Value, run.Y(0) - slope * run.X(0));
        fit.Sse.Value.ShouldBe(0.0);
        fit.RSquared.Value.ShouldBe(1.0);
        fit.InterceptStandardError.Reason.ShouldBe(three);
        fit.SlopeStandardError.Reason.ShouldBe(three);
        fit.InterceptLower.Reason.ShouldBe(three);
        fit.InterceptUpper.Reason.ShouldBe(three);
        fit.SlopeLower.Reason.ShouldBe(three);
        fit.SlopeUpper.Reason.ShouldBe(three);
        fit.SlopeT.Reason.ShouldBe(three);
        fit.SlopePValue.Reason.ShouldBe(three);
        fit.ResidualStandardError.Reason.ShouldBe(three);
        fit.SlopeSignificant.ShouldBeNull();
        snapshot.ExtraLeverage!.Value.ShouldBe(1.0, 1e-12);
    }

    [Fact]
    public void Snapshot_ExtraPointBelowTwoDrawnPoints_FitWithoutExtraUndefined()
    {
        var run = new Lab14Run(Leverage, Seed.Default);
        var two = new NeedsAtLeastObservations(2);

        foreach (var k in new[] { 0, 1 })
        {
            var without = run.Snapshot(k).FitWithoutExtra!;
            without.Slope.Reason.ShouldBe(two, $"k {k}");
            without.Intercept.Reason.ShouldBe(two, $"k {k}");
            without.Sse.Reason.ShouldBe(two, $"k {k}");
            without.SlopeStandardError.Reason.ShouldBe(two, $"k {k}");
        }

        run.Snapshot(1).FitWithoutExtra!.XMean.IsDefined.ShouldBeTrue();
        run.Snapshot(2).FitWithoutExtra!.Slope.IsDefined.ShouldBeTrue();
    }

    [Fact]
    public void Snapshot_ExtraPoint_FitWithoutExtraIsThePrefixFit()
    {
        foreach (var parameters in OlsCases.Where(p => p.HasExtra))
        {
            var run = new Lab14Run(parameters, Seed.Default);
            var off = new Lab14Run(parameters with { HasExtra = false }, Seed.Default);
            foreach (var k in new[] { 0, 1, 2, 3, 10, parameters.Points })
            {
                AssertFitEqual(off.Snapshot(k).Fit, run.Snapshot(k).FitWithoutExtra!, $"{parameters}, k {k}");
            }
        }
    }

    [Fact]
    public void Snapshot_ExtraLeverage_IsOneOverMPlusSquaredDistanceOverSxx()
    {
        // LAB14-4: over the shown sample, m counting the extra point.
        foreach (var parameters in OlsCases.Where(p => p.HasExtra))
        {
            var run = new Lab14Run(parameters, Seed.Default);
            foreach (var k in new[] { 1, 2, 3, 10, parameters.Points })
            {
                var x = ShownX(run, k);
                var mean = x.Average();
                var sxx = x.Sum(v => (v - mean) * (v - mean));
                var distance = parameters.ExtraX - mean;
                var expected = 1.0 / x.Length + distance * distance / sxx;
                var leverage = run.Snapshot(k).ExtraLeverage!.Value;
                Close(leverage, expected, what: $"{parameters}, k {k}");
                leverage.ShouldBeInRange(1.0 / x.Length, 1 + 1e-12);
            }
        }

        // Far out, the extra point's leverage is high; at the mean of x it is about 1/m.
        var far = new Lab14Run(Leverage, Seed.Default).Snapshot(50).ExtraLeverage!.Value;
        var central = new Lab14Run(Leverage with { ExtraX = 0 }, Seed.Default).Snapshot(50).ExtraLeverage!.Value;
        far.ShouldBeGreaterThan(5 * central);
    }

    [Fact]
    public void Snapshot_ExtraOff_FitWithoutExtraAndExtraLeverageAreNull()
    {
        var run = new Lab14Run(Small with { ExtraX = -6, ExtraY = 15 }, Seed.Default);
        foreach (var k in new[] { 0, 1, 2, 50, 100 })
        {
            var snapshot = run.Snapshot(k);
            snapshot.FitWithoutExtra.ShouldBeNull();
            snapshot.ExtraLeverage.ShouldBeNull();
            snapshot.Fit.Count.ShouldBe(k);
        }
    }

    // ---- Undefined and degenerate values ----

    [Fact]
    public void Snapshot_ZeroNoise_SseIsZeroAndSlopeTIsNoSpread()
    {
        foreach (var parameters in new[] { Small with { Noise = 0 }, Mixed with { Noise = 0 }, Fan with { Noise = 0, Slope = -3 } })
        {
            var run = new Lab14Run(parameters, Seed.Default);
            foreach (var k in new[] { 2, 3, 10, parameters.Points })
            {
                var fit = run.Snapshot(k).Fit;
                var what = $"{parameters}, k {k}";
                fit.Sse.Value.ShouldBe(0.0, what);
                Close(fit.Slope.Value, parameters.Slope, what: what);
                Close(fit.Intercept.Value, parameters.Intercept, what: what);
                fit.RSquared.Value.ShouldBe(1.0, what);
                if (k < 3)
                {
                    continue;
                }

                fit.ResidualStandardError.Value.ShouldBe(0.0, what);
                fit.SlopeStandardError.Value.ShouldBe(0.0, what);
                fit.InterceptStandardError.Value.ShouldBe(0.0, what);
                fit.SlopeT.Reason.ShouldBe(new NoSpread(), what);
                fit.SlopePValue.Reason.ShouldBe(new NoSpread(), what);
                fit.SlopeSignificant.ShouldBeNull(what);

                // The intervals stay defined, of zero width.
                Bits(fit.SlopeLower.Value).ShouldBe(Bits(fit.Slope.Value), what);
                Bits(fit.SlopeUpper.Value).ShouldBe(Bits(fit.Slope.Value), what);
                Bits(fit.InterceptLower.Value).ShouldBe(Bits(fit.Intercept.Value), what);
                Bits(fit.InterceptUpper.Value).ShouldBe(Bits(fit.Intercept.Value), what);
            }
        }
    }

    [Fact]
    public void Snapshot_ZeroNoiseAndZeroSlope_RSquaredCorrelationAndReverseAreNoSpread()
    {
        var parameters = Small with { Noise = 0, Slope = 0, Intercept = 2 };
        var run = new Lab14Run(parameters, Seed.Default);
        var noSpread = new NoSpread();

        foreach (var k in new[] { 2, 3, 50, 100 })
        {
            var fit = run.Snapshot(k).Fit;
            var what = $"k {k}";
            fit.Slope.Value.ShouldBe(0.0, what);
            fit.Intercept.Value.ShouldBe(2.0, what);
            fit.Sse.Value.ShouldBe(0.0, what);
            fit.RSquared.Reason.ShouldBe(noSpread, what);
            fit.Correlation.Reason.ShouldBe(noSpread, what);
            fit.ReverseSlope.Reason.ShouldBe(noSpread, what);
            fit.SlopeProduct.Reason.ShouldBe(noSpread, what);
        }

        run.Snapshot(100).Theory.RSquared.Reason.ShouldBe(noSpread);
    }

    [Fact]
    public void Snapshot_UnderMinimumCounts_UndefinedWithTheStatedReasons()
    {
        var run = new Lab14Run(Small, Seed.Default);
        var one = new NeedsAtLeastObservations(1);
        var two = new NeedsAtLeastObservations(2);
        var three = new NeedsAtLeastObservations(3);

        // m = 0: the means need one point, every other value two.
        var zero = run.Snapshot(0).Fit;
        zero.XMean.Reason.ShouldBe(one);
        zero.YMean.Reason.ShouldBe(one);
        foreach (var (estimate, name) in FitEstimates(zero, "m 0").Skip(2))
        {
            estimate.Reason.ShouldBe(two, name);
        }

        zero.SlopeSignificant.ShouldBeNull();

        // m = 1: the means are that point's.
        var first = run.Snapshot(1).Fit;
        Bits(first.XMean.Value).ShouldBe(Bits(run.X(0)));
        Close(first.YMean.Value, run.Y(0));
        foreach (var (estimate, name) in FitEstimates(first, "m 1").Skip(2))
        {
            estimate.Reason.ShouldBe(two, name);
        }

        first.SlopeSignificant.ShouldBeNull();

        // m = 2: the line is defined and exact; the standard errors need three points.
        var second = run.Snapshot(2).Fit;
        second.Slope.IsDefined.ShouldBeTrue();
        second.Intercept.IsDefined.ShouldBeTrue();
        second.Sse.Value.ShouldBe(0.0);
        second.RSquared.Value.ShouldBe(1.0);
        second.Correlation.IsDefined.ShouldBeTrue();
        second.ReverseSlope.IsDefined.ShouldBeTrue();
        second.SlopeProduct.IsDefined.ShouldBeTrue();
        second.InterceptStandardError.Reason.ShouldBe(three);
        second.SlopeStandardError.Reason.ShouldBe(three);
        second.InterceptLower.Reason.ShouldBe(three);
        second.InterceptUpper.Reason.ShouldBe(three);
        second.SlopeLower.Reason.ShouldBe(three);
        second.SlopeUpper.Reason.ShouldBe(three);
        second.SlopeT.Reason.ShouldBe(three);
        second.SlopePValue.Reason.ShouldBe(three);
        second.ResidualStandardError.Reason.ShouldBe(three);
        second.SlopeSignificant.ShouldBeNull();

        foreach (var (estimate, name) in FitEstimates(run.Snapshot(3).Fit, "m 3"))
        {
            estimate.IsDefined.ShouldBeTrue(name);
        }
    }

    [Fact]
    public void Snapshot_NoSpreadInX_BlocksTheFitWithNoSpread()
    {
        var noSpread = new NoSpread();
        foreach (var k in new[] { 3, 5, 50 })
        {
            // Every x equal: Sxx 0 and so Sxe and Sxa 0.
            var sums = new Lab14Sums(k, 0.4, 0.1, 0.2, 0, 0, 0, 3, 0.5, 1.2);
            var snapshot = Lab14Run.Assemble(k, Defaults, in sums);
            var fit = snapshot.Fit;
            var what = $"k {k}";

            fit.Count.ShouldBe(k);
            fit.XMean.Value.ShouldBe(0.4, what);
            fit.YMean.IsDefined.ShouldBeTrue(what);
            foreach (var (estimate, name) in FitEstimates(fit, what).Skip(2))
            {
                estimate.Reason.ShouldBe(noSpread, name);
            }

            fit.SlopeSignificant.ShouldBeNull(what);
            snapshot.TrialSse.IsDefined.ShouldBeTrue(what);
            Should.NotThrow(() => fit.SseAt(1, 1));
            snapshot.Prefix.ShouldBe(k);
        }

        // At m = 2 the standard errors still need three points: that rule comes first.
        var pair = Lab14Run.Assemble(2, Defaults, new Lab14Sums(2, 0.4, 0.1, 0.2, 0, 0, 0, 3, 0.5, 1.2)).Fit;
        var three = new NeedsAtLeastObservations(3);
        pair.Slope.Reason.ShouldBe(noSpread);
        pair.Intercept.Reason.ShouldBe(noSpread);
        pair.Sse.Reason.ShouldBe(noSpread);
        pair.SlopeStandardError.Reason.ShouldBe(three);
        pair.InterceptStandardError.Reason.ShouldBe(three);
        pair.ResidualStandardError.Reason.ShouldBe(three);
        pair.SlopeT.Reason.ShouldBe(three);
        pair.SlopePValue.Reason.ShouldBe(three);
        pair.SlopeLower.Reason.ShouldBe(three);
        pair.RSquared.Reason.ShouldBe(noSpread);
        pair.Correlation.Reason.ShouldBe(noSpread);

        // With the extra point at the same x, the leverage has no spread either.
        var extra = Lab14Run.Assemble(5, Leverage with { ExtraX = 0.4 }, new Lab14Sums(5, 0.4, 0.1, 0.2, 0, 0, 0, 3, 0.5, 1.2));
        extra.Fit.Count.ShouldBe(6);
        extra.Fit.Slope.Reason.ShouldBe(noSpread);
        extra.ExtraLeverage!.Reason.ShouldBe(noSpread);
        extra.TrialSse.IsDefined.ShouldBeTrue();
    }

    [Fact]
    public void Assemble_NegativeRoundedSse_IsFlooredAtZero()
    {
        // See - Sxe^2 / Sxx = See - 1 is one ulp below 0 at h 0, as rounding can leave it at s 0+.
        var sums = new Lab14Sums(10, 0.1, 0.2, 0.3, 1, 1, 0, Math.BitDecrement(1.0), 0, 0);
        (sums.See - sums.Sxe * sums.Sxe / sums.Sxx).ShouldBeLessThan(0);

        var fit = Lab14Run.Assemble(10, Defaults, in sums).Fit;

        fit.Sse.Value.ShouldBe(0.0);
        fit.ResidualStandardError.Value.ShouldBe(0.0);
        fit.SlopeStandardError.Value.ShouldBe(0.0);
        fit.InterceptStandardError.Value.ShouldBe(0.0);
        fit.SlopeT.Reason.ShouldBe(new NoSpread());
        fit.SlopePValue.Reason.ShouldBe(new NoSpread());
        fit.RSquared.Value.ShouldBe(1.0);
        fit.SseAt(fit.Intercept.Value, fit.Slope.Value).ShouldBeGreaterThanOrEqualTo(0.0);
    }

    [Theory]
    [InlineData(5e-324, false)]
    [InlineData(5e-324, true)]
    [InlineData(1e-160, false)]
    [InlineData(1e-160, true)]
    public void Snapshot_SubnormalNoise_IsFiniteOrUndefined(double noise, bool hasExtra)
    {
        var parameters = Small with { Noise = noise, HasExtra = hasExtra, Heteroskedasticity = 1 };
        var run = new Lab14Run(parameters, Seed.Default);

        foreach (var k in new[] { 0, 1, 2, 3, 50, 100 })
        {
            var snapshot = Should.NotThrow(() => run.Snapshot(k));
            AssertAllFiniteOrUndefined(snapshot, $"s {noise}, extra {hasExtra}, k {k}");
        }
    }

    [Fact]
    public void Snapshot_ZeroAndTinySlopeAndNoise_AreFiniteOrUndefined()
    {
        foreach (var slope in new[] { 0, 1e-200 })
        {
            foreach (var noise in new[] { 0, 5e-324, 1e-160 })
            {
                foreach (var (c0, c1) in new[] { (-10.0, -5.0), (-10.0, 5.0), (10.0, -5.0), (10.0, 5.0) })
                {
                    foreach (var hasExtra in new[] { false, true })
                    {
                        var parameters = Small with
                        {
                            Slope = slope, Noise = noise, TrialIntercept = c0, TrialSlope = c1, HasExtra = hasExtra,
                        };
                        var run = new Lab14Run(parameters, Seed.Default);
                        foreach (var k in new[] { 0, 1, 2, 3, 50, 100 })
                        {
                            var snapshot = Should.NotThrow(() => run.Snapshot(k));
                            var what = $"b1 {slope}, s {noise}, c ({c0}, {c1}), extra {hasExtra}, k {k}";
                            AssertAllFiniteOrUndefined(snapshot, what);
                            if (snapshot.Fit.Count > 0)
                            {
                                snapshot.TrialSse.Value.ShouldBeGreaterThan(0, what);
                            }
                        }
                    }
                }
            }
        }
    }

    // ---- Snapshot and Provisional ----

    [Fact]
    public void Snapshot_ProgressOutOfRange_Throws()
    {
        var run = new Lab14Run(Small, Seed.Default);

        Should.Throw<ArgumentOutOfRangeException>(() => run.Snapshot(-1)).ParamName.ShouldBe("progress");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Snapshot(Small.Points + 1)).ParamName.ShouldBe("progress");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Snapshot(int.MaxValue)).ParamName.ShouldBe("progress");
        Should.NotThrow(() => run.Snapshot(0));
        Should.NotThrow(() => run.Snapshot(Small.Points));
    }

    [Fact]
    public void Snapshot_BeyondReady_Throws()
    {
        var run = Lab14Run.Unfilled(Small, Seed.Default);
        Should.Throw<InvalidOperationException>(() => run.Snapshot(1));
        Should.NotThrow(() => run.Snapshot(0));

        run.Fill(60, int.MaxValue);
        Should.NotThrow(() => run.Snapshot(60));
        Should.Throw<InvalidOperationException>(() => run.Snapshot(61));
        Should.Throw<InvalidOperationException>(() => run.Snapshot(Small.Points));

        // Beyond n stays ArgumentOutOfRangeException.
        Should.Throw<ArgumentOutOfRangeException>(() => run.Snapshot(Small.Points + 1)).ParamName.ShouldBe("progress");
    }

    [Fact]
    public void Snapshot_EachCall_ReturnsFreshObjects()
    {
        var parameters = Leverage with { Points = 100 };
        var run = new Lab14Run(parameters, Seed.Default);

        var first = run.Snapshot(60);
        var second = run.Snapshot(60);

        first.ShouldNotBeSameAs(second);
        first.Fit.ShouldNotBeSameAs(second.Fit);
        first.FitWithoutExtra.ShouldNotBeSameAs(second.FitWithoutExtra);
        first.Theory.ShouldNotBeSameAs(second.Theory);
        first.Fit.Slope.ShouldNotBeSameAs(second.Fit.Slope);
        AssertSnapshotEqual(first, second);

        // A later change of the run leaves an earlier snapshot as it was.
        run.Update(parameters with { Slope = -1, HasExtra = false, Points = 70 }, OtherSeed);
        second.Points.ShouldBe(parameters.Points);
        AssertSnapshotEqual(new Lab14Run(parameters, Seed.Default).Snapshot(60), second);
    }

    [Fact]
    public void Snapshot_ProgressVisitedInAnyOrder_EqualsDirectSnapshot()
    {
        foreach (var parameters in new[] { Small, Mixed with { Points = 50, HasExtra = true } })
        {
            var run = new Lab14Run(parameters, Seed.Default);

            foreach (var k in new[] { parameters.Points, 10, 40, 0, parameters.Points - 1, 1, 40, 2, 31 })
            {
                AssertSnapshotEqual(new Lab14Run(parameters, Seed.Default).Snapshot(k), run.Snapshot(k));
                AssertSnapshotEqual(new Lab14Run(parameters, Seed.Default).Snapshot(k), run.Provisional(k));
            }
        }
    }

    [Fact]
    public void Provisional_AtOrBelowReady_EqualsSnapshot()
    {
        var run = Lab14Run.Unfilled(Small, Seed.Default);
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
        var run = Lab14Run.Unfilled(Small, Seed.Default);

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
        AssertSnapshotEqual(new Lab14Run(Small, Seed.Default).Snapshot(100), run.Provisional(100));
    }

    [Fact]
    public void Provisional_OutsideZeroToMax_Throws()
    {
        var run = Lab14Run.Unfilled(Small, Seed.Default);
        run.Fill(50, int.MaxValue);

        Should.Throw<ArgumentOutOfRangeException>(() => run.Provisional(-1)).ParamName.ShouldBe("progress");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Provisional(Small.Points + 1)).ParamName.ShouldBe("progress");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Provisional(int.MaxValue)).ParamName.ShouldBe("progress");
        Should.NotThrow(() => run.Provisional(0));
        Should.NotThrow(() => run.Provisional(Small.Points));
    }

    // ---- Fill ----

    [Fact]
    public void Fill_StopsAtTargetAndMaxItems_ReturnsReady()
    {
        var run = Lab14Run.Unfilled(Small, Seed.Default);
        run.Ready.ShouldBe(0);
        run.Max.ShouldBe(100);
        run.IsComplete.ShouldBeFalse();

        run.Fill(40, int.MaxValue).ShouldBe(40);
        run.ItemsComputed.ShouldBe(40);
        run.Fill(20, int.MaxValue).ShouldBe(40);
        run.Fill(100, 0).ShouldBe(40);

        // A point costs 1 item: a cap of 2 completes two points.
        run.Fill(100, 2).ShouldBe(42);
        run.ItemsComputed.ShouldBe(42);
        run.Fill(77, int.MaxValue).ShouldBe(77);
        run.IsComplete.ShouldBeFalse();

        // The target is capped at Max, and maxItems near int.MaxValue does not overflow.
        run.Fill(int.MaxValue, int.MaxValue).ShouldBe(100);
        run.IsComplete.ShouldBeTrue();
        run.Fill(int.MaxValue, int.MaxValue).ShouldBe(100);
        run.ItemsComputed.ShouldBe(100);
        AssertSameValues(new Lab14Run(Small, Seed.Default), run);
    }

    [Fact]
    public void Fill_InChunksOfAnySize_EqualsUpdate()
    {
        var parameters = Mixed with { Points = 97, HasExtra = true };
        var updated = new Lab14Run(parameters, Seed.Default);

        foreach (var chunk in new[] { 1, 6, 7, 33, 96, 97, 1_000, int.MaxValue })
        {
            var run = Lab14Run.Unfilled(parameters, Seed.Default);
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
        var run = Lab14Run.Unfilled(Small, Seed.Default);
        Should.Throw<ArgumentOutOfRangeException>(() => run.Fill(-1, 10)).ParamName.ShouldBe("target");
        Should.Throw<ArgumentOutOfRangeException>(() => run.Fill(10, -1)).ParamName.ShouldBe("maxItems");
        run.Ready.ShouldBe(0);
        run.ItemsComputed.ShouldBe(0);
    }

    [Fact]
    public void Fill_MaxItemsBelowOnePointCost_ComputesNothing()
    {
        var run = Lab14Run.Unfilled(Small, Seed.Default);

        run.Fill(run.Max, 0).ShouldBe(0);
        run.ItemsComputed.ShouldBe(0);
        Should.Throw<InvalidOperationException>(() => run.X(0));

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
        var run = new Lab14Run(Small, Seed.Default);
        run.Max.ShouldBe(Small.Points);
        run.Points.ShouldBe(Small.Points);
        run.Ready.ShouldBe(run.Max);
        run.IsComplete.ShouldBeTrue();
        run.ItemsComputed.ShouldBe(Small.Points);
        run.Parameters.ShouldBe(Small);
        run.Seed.ShouldBe(Seed.Default);
        run.Snapshot(run.Max).Prefix.ShouldBe(Small.Points);
    }

    [Fact]
    public void Unfilled_ReadyIsZeroAndComputesNothing()
    {
        foreach (var parameters in new[] { Small, Defaults, Defaults with { Points = 1_000 } })
        {
            var run = Lab14Run.Unfilled(parameters, Seed.Default);

            run.Parameters.ShouldBe(parameters);
            run.Seed.ShouldBe(Seed.Default);
            run.Points.ShouldBe(parameters.Points);
            run.Max.ShouldBe(parameters.Points);
            run.Ready.ShouldBe(0);
            run.IsComplete.ShouldBeFalse();
            run.ItemsComputed.ShouldBe(0);
            Should.Throw<InvalidOperationException>(() => run.X(0));
            run.Snapshot(0).Points.ShouldBe(parameters.Points);
        }

        Should.Throw<ArgumentNullException>(() => Lab14Run.Unfilled(null!, Seed.Default));
        Should.Throw<ArgumentException>(() => Lab14Run.Unfilled(Small with { Points = 2 }, Seed.Default));
        Should.Throw<ArgumentException>(() => Lab14Run.Unfilled(Small with { Points = 1_001 }, Seed.Default));
    }

    [Fact]
    public void Unfilled_ThenFill_EqualsUpdate()
    {
        var parameters = Mixed with { Points = 97 };
        var updated = new Lab14Run(parameters, Seed.Default);

        var run = Lab14Run.Unfilled(parameters, Seed.Default);
        run.Fill(40, int.MaxValue).ShouldBe(40);
        run.Fill(run.Max, int.MaxValue).ShouldBe(run.Max);

        AssertSameValues(updated, run);
        run.ItemsComputed.ShouldBe(updated.ItemsComputed);
    }

    // ---- Retarget ----

    [Fact]
    public void Retarget_InvalidParameters_ThrowsAndLeavesRunUnchanged()
    {
        var run = Lab14Run.Unfilled(Small, Seed.Default);
        run.Fill(70, int.MaxValue);
        var items = run.ItemsComputed;
        var expected = run.Snapshot(70);

        Should.Throw<ArgumentNullException>(() => run.Retarget(null!, OtherSeed));
        Should.Throw<ArgumentNullException>(() => run.Update(null!, OtherSeed));
        var invalid = new[]
        {
            Small with { Intercept = -5.1 },
            Small with { Intercept = double.NaN },
            Small with { Slope = 3.1 },
            Small with { Noise = -0.001 },
            Small with { Noise = double.PositiveInfinity },
            Small with { Heteroskedasticity = 2.1 },
            Small with { Points = 2 },
            Small with { Points = 1_001 },
            Small with { TrialIntercept = 10.1 },
            Small with { TrialSlope = -5.1 },
            Small with { HasExtra = true, ExtraX = 6.1 },
            Small with { HasExtra = true, ExtraY = -15.1 },
            Small with { ExtraX = double.NaN },
            Small with { ExtraY = double.NegativeInfinity },
        };

        foreach (var parameters in invalid)
        {
            Should.Throw<ArgumentException>(() => run.Retarget(parameters, OtherSeed));
            Should.Throw<ArgumentException>(() => run.Update(parameters, OtherSeed));
            AssertUnchanged(run, expected, items);
        }

        run.Fill(run.Max, int.MaxValue);
        AssertSameValues(new Lab14Run(Small, Seed.Default), run);
    }

    [Fact]
    public void Retarget_ModelOrViewChange_ComputesNothingAndKeepsReady()
    {
        var changes = new[]
        {
            Small with { Intercept = -5 },
            Small with { Slope = -3 },
            Small with { Noise = 0 },
            Small with { Heteroskedasticity = 2 },
            Small with { TrialIntercept = 10, TrialSlope = -5 },
            Small with { HasExtra = true },
            Small with { ExtraX = -6, ExtraY = 15 },
            Small with { ShowSquares = true, ShowReverse = true },
            Small with
            {
                Intercept = 5, Slope = 3, Noise = 3, Heteroskedasticity = 2, TrialIntercept = -10, TrialSlope = 5,
                HasExtra = true, ExtraX = -6, ExtraY = 15, ShowSquares = true, ShowReverse = true,
            },
        };

        foreach (var changed in changes)
        {
            var run = Lab14Run.Unfilled(Small, Seed.Default);
            run.Fill(60, int.MaxValue);
            var items = run.ItemsComputed;

            run.Retarget(changed, Seed.Default);
            run.Ready.ShouldBe(60);
            run.ItemsComputed.ShouldBe(items);
            run.Parameters.ShouldBe(changed);

            // Every value is the new run's at once: the same draws under the new transform.
            var fresh = new Lab14Run(changed, Seed.Default);
            for (var i = 0; i < 60; i++)
            {
                Bits(run.X(i)).ShouldBe(Bits(fresh.X(i)), $"{changed}, i = {i}");
                Bits(run.Y(i)).ShouldBe(Bits(fresh.Y(i)), $"{changed}, i = {i}");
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
    public void Snapshot_ModelOrViewChange_ComputesNothing()
    {
        var run = new Lab14Run(Small, Seed.Default);
        var items = run.ItemsComputed;

        foreach (var changed in new[]
        {
            Small with { Slope = -2, Noise = 2.5 },
            Small with { Heteroskedasticity = 1.5, HasExtra = true, ExtraX = 6, ExtraY = -10 },
            Small with { TrialIntercept = 4, TrialSlope = 1, ShowSquares = true },
            Small with { HasExtra = true, ExtraX = 0, ExtraY = 10, ShowReverse = true },
            Small,
        })
        {
            run.Update(changed, Seed.Default);
            run.ItemsComputed.ShouldBe(items, $"{changed}");
            run.IsComplete.ShouldBeTrue();
            foreach (var k in new[] { 0, 1, 50, 100 })
            {
                AssertSnapshotEqual(new Lab14Run(changed, Seed.Default).Snapshot(k), run.Snapshot(k));
            }

            run.ItemsComputed.ShouldBe(items, $"{changed}");
        }
    }

    [Fact]
    public void Retarget_SeedChange_ResetsReadyToZero()
    {
        var run = new Lab14Run(Small, Seed.Default);
        run.Retarget(Small, OtherSeed);
        run.Ready.ShouldBe(0);
        run.Seed.ShouldBe(OtherSeed);
        run.Fill(run.Max, int.MaxValue);
        AssertSameValues(new Lab14Run(Small, OtherSeed), run);

        // With n shrunk at the same time, the seed still wins.
        var shrunk = new Lab14Run(Small, Seed.Default);
        shrunk.Retarget(Small with { Points = 60 }, OtherSeed);
        shrunk.Ready.ShouldBe(0);
        shrunk.Fill(shrunk.Max, int.MaxValue);
        AssertSameValues(new Lab14Run(Small with { Points = 60 }, OtherSeed), shrunk);

        // And back: the first seed's points were dropped, not kept.
        shrunk.Update(Small, Seed.Default);
        shrunk.ItemsComputed.ShouldBe(100 + 60 + 100);
        AssertSameValues(new Lab14Run(Small, Seed.Default), shrunk);
    }

    [Fact]
    public void Retarget_PointsGrown_KeepsReadyAndAggregates()
    {
        var shorter = Small with { Points = 60 };
        var complete = new Lab14Run(shorter, Seed.Default);
        var items = complete.ItemsComputed;
        complete.Retarget(Small, Seed.Default);
        complete.Ready.ShouldBe(60);
        complete.IsComplete.ShouldBeFalse();
        complete.ItemsComputed.ShouldBe(items);

        // The kept aggregates are the new run's.
        var fresh = new Lab14Run(Small, Seed.Default);
        foreach (var k in new[] { 0, 1, 2, 3, 30, 60 })
        {
            AssertValuesEqual(fresh.Snapshot(k), complete.Snapshot(k));
        }

        var partial = Lab14Run.Unfilled(shorter, Seed.Default);
        partial.Fill(35, int.MaxValue);
        partial.Retarget(Small, Seed.Default);
        partial.Ready.ShouldBe(35);
        partial.Fill(partial.Max, int.MaxValue);
        AssertSameValues(fresh, partial);
    }

    [Fact]
    public void Retarget_PointsShrunk_ReadyIsMinOfReadyAndN()
    {
        var run = Lab14Run.Unfilled(Small, Seed.Default);
        run.Fill(60, int.MaxValue);

        run.Retarget(Small with { Points = 80 }, Seed.Default);
        run.Ready.ShouldBe(60);
        run.Retarget(Small with { Points = 40 }, Seed.Default);
        run.Ready.ShouldBe(40);
        run.IsComplete.ShouldBeTrue();
        AssertSameValues(new Lab14Run(Small with { Points = 40 }, Seed.Default), run);

        // The points kept beyond n count again on a regrow: Ready rises back to them.
        run.Retarget(Small, Seed.Default);
        run.Ready.ShouldBe(60);

        var complete = new Lab14Run(Small, Seed.Default);
        complete.Retarget(Small with { Points = 70 }, Seed.Default);
        complete.Ready.ShouldBe(70);
        complete.IsComplete.ShouldBeTrue();
    }

    [Fact]
    public void Retarget_DuringPartialFill_SupersedesOldInputs()
    {
        var final = Mixed with { Points = 90 };
        var fresh = new Lab14Run(final, Seed.Default);

        var starts = new (Lab14Parameters Parameters, Seed Seed)[]
        {
            (final, OtherSeed),
            (final with { Slope = 2, Noise = 0, HasExtra = true }, Seed.Default),
            (final with { Points = 30 }, Seed.Default),
            (final with { Points = 100 }, Seed.Default),
        };

        foreach (var (parameters, seed) in starts)
        {
            var run = Lab14Run.Unfilled(parameters, seed);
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
    public void Update_PointsGrown_KeepsStoredDrawsAndDrawsOnlyNewPoints()
    {
        var run = new Lab14Run(Small with { Points = 60 }, Seed.Default);
        var items = run.ItemsComputed;

        run.Update(Small, Seed.Default);
        (run.ItemsComputed - items).ShouldBe(40);

        // Every value equals a new run at the new n (ENG-13): the same streams, continued.
        var (uniforms, normals) = BaseDraws(Seed.Default, Small.Points);
        for (var i = 0; i < Small.Points; i++)
        {
            Bits(run.DesignUniform(i)).ShouldBe(Bits(uniforms[i]), $"i = {i}");
            Bits(run.Shock(i)).ShouldBe(Bits(normals[i]), $"i = {i}");
        }

        AssertSameValues(new Lab14Run(Small, Seed.Default), run);
    }

    [Fact]
    public void Update_PointsShrunkThenGrown_DrawsOnlyNewPoints()
    {
        var run = new Lab14Run(Small with { Points = 60 }, Seed.Default);
        var items = run.ItemsComputed;

        run.Update(Small with { Points = 30 }, Seed.Default);
        run.ItemsComputed.ShouldBe(items);
        run.Update(Small with { Points = 60 }, Seed.Default);
        run.ItemsComputed.ShouldBe(items);
        run.Update(Small, Seed.Default);
        (run.ItemsComputed - items).ShouldBe(40);

        AssertSameValues(new Lab14Run(Small, Seed.Default), run);
    }

    [Fact]
    public void Update_PointsGrownThenShrunk_DrawsOnlyNewPointsAndRestoresSnapshots()
    {
        var shorter = Small with { Points = 50 };
        var original = new Lab14Run(shorter, Seed.Default);
        var run = new Lab14Run(shorter, Seed.Default);
        var items = run.ItemsComputed;

        run.Update(Small, Seed.Default);
        (run.ItemsComputed - items).ShouldBe(50);
        run.Update(shorter, Seed.Default);
        run.Update(Small with { Points = 3 }, Seed.Default);
        run.Update(Small, Seed.Default);
        run.Update(shorter, Seed.Default);
        (run.ItemsComputed - items).ShouldBe(50);

        AssertSameValues(original, run);
    }

    [Fact]
    public void Update_AnySequenceOfChanges_EqualsNewRunWithFinalInputs()
    {
        var changes = new (Func<Lab14Parameters, Lab14Parameters> Change, Seed Seed)[]
        {
            (p => p with { Slope = -0.5, Intercept = 2 }, Seed.Default),
            (p => p with { Points = 90 }, Seed.Default),
            (p => p with { Points = 47 }, new Seed(7)),
            (p => p with { Heteroskedasticity = 1, Points = 40 }, new Seed(7)),
            (p => p with { Points = 3, HasExtra = true }, new Seed(7)),
            (p => p with { Noise = 0, Points = 100 }, new Seed(7)),
            (p => p with { Points = 80, ShowSquares = true, ExtraX = -6 }, Seed.Default),
            (p => p with { Slope = 0, Points = 10 }, new Seed(0xdeadbeef)),
            (p => p with { Intercept = -5, Points = 71, HasExtra = false }, new Seed(0xdeadbeef)),
            (p => p with { TrialIntercept = 10, Points = 99 }, new Seed(0xdeadbeef)),
            (p => p with { Noise = 3, ShowSquares = false }, new Seed(1)),
            (p => p, Seed.Default),
        };

        var run = new Lab14Run(Small, Seed.Default);
        foreach (var (change, seed) in changes)
        {
            var parameters = change(run.Parameters);
            run.Update(parameters, seed);
            AssertSameValues(new Lab14Run(parameters, seed), run);
        }
    }

    [Fact]
    public void Update_ParameterRangeCorners_DoNotThrowAndValuesAreFiniteOrUndefined()
    {
        var corners = (
            from b0 in new[] { -5.0, 5 }
            from b1 in new[] { -3.0, 3 }
            from s in new[] { 0.0, 3 }
            from h in new[] { 0.0, 2 }
            from extra in new[] { false, true }
            from xo in new[] { -6.0, 6 }
            from yo in new[] { -15.0, 15 }
            select (b0, b1, s, h, extra, xo, yo)).ToArray();
        corners.Length.ShouldBe(128);

        foreach (var n in new[] { 3, 1_000 })
        {
            var run = Lab14Run.Unfilled(Defaults with { Points = n }, Seed.Default);
            foreach (var (b0, b1, s, h, extra, xo, yo) in corners)
            {
                var parameters = Defaults with
                {
                    Intercept = b0, Slope = b1, Noise = s, Heteroskedasticity = h, HasExtra = extra, ExtraX = xo, ExtraY = yo, Points = n,
                };
                var what = $"(n {n}, b0 {b0}, b1 {b1}, s {s}, h {h}, extra {extra}, xo {xo}, yo {yo})";
                Should.NotThrow(() => run.Update(parameters, Seed.Default));
                run.IsComplete.ShouldBeTrue();

                foreach (var k in new[] { 0, 1, 2, n / 2, n })
                {
                    AssertAllFiniteOrUndefined(run.Snapshot(k), $"{what} k {k}");
                }

                foreach (var i in new[] { 0, n - 1 })
                {
                    double.IsFinite(run.X(i)).ShouldBeTrue(what);
                    double.IsFinite(run.Y(i)).ShouldBeTrue(what);
                }
            }
        }
    }

    // ---- Helpers ----

    // The result of a direct two-pass OLS of y on x: the slope and intercept, the centred sums,
    // the residual sum of squares, the standard errors and the means.
    private sealed record Ols(
        int Count,
        double Slope,
        double Intercept,
        double Sxx,
        double Sxy,
        double Syy,
        double Sse,
        double S,
        double SlopeSe,
        double InterceptSe,
        double XMean,
        double YMean);

    private static Ols DirectOls(double[] x, double[] y)
    {
        var n = x.Length;
        var xMean = x.Average();
        var yMean = y.Average();
        var sxx = 0.0;
        var sxy = 0.0;
        var syy = 0.0;
        for (var i = 0; i < n; i++)
        {
            sxx += (x[i] - xMean) * (x[i] - xMean);
            sxy += (x[i] - xMean) * (y[i] - yMean);
            syy += (y[i] - yMean) * (y[i] - yMean);
        }

        var slope = sxy / sxx;
        var intercept = yMean - slope * xMean;
        var sse = 0.0;
        for (var i = 0; i < n; i++)
        {
            var residual = y[i] - intercept - slope * x[i];
            sse += residual * residual;
        }

        var s = Math.Sqrt(sse / (n - 2));
        return new Ols(
            n,
            slope,
            intercept,
            sxx,
            sxy,
            syy,
            sse,
            s,
            s / Math.Sqrt(sxx),
            s * Math.Sqrt(1.0 / n + xMean * xMean / sxx),
            xMean,
            yMean);
    }

    // The shown points' x and y at progress k: the drawn prefix, then the extra point when it is on.
    private static double[] ShownX(Lab14Run run, int k)
    {
        var x = Enumerable.Range(0, k).Select(run.X);
        return (run.Parameters.HasExtra ? x.Append(run.Parameters.ExtraX) : x).ToArray();
    }

    private static double[] ShownY(Lab14Run run, int k)
    {
        var y = Enumerable.Range(0, k).Select(run.Y);
        return (run.Parameters.HasExtra ? y.Append(run.Parameters.ExtraY) : y).ToArray();
    }

    // The snapshot's fit and, with the extra point on and at least three drawn points, the fit
    // without it: the fits with every value defined.
    private static IEnumerable<Lab14Fit> Fits(Lab14Snapshot snapshot)
    {
        if (snapshot.Fit.Count >= 3)
        {
            yield return snapshot.Fit;
        }

        if (snapshot.FitWithoutExtra is { Count: >= 3 } without)
        {
            yield return without;
        }
    }

    // Every estimate of a fit with its name, in the order of the golden values.
    private static IEnumerable<(Estimate Estimate, string Name)> FitEstimates(Lab14Fit fit, string prefix)
    {
        yield return (fit.XMean, $"{prefix} x mean");
        yield return (fit.YMean, $"{prefix} y mean");
        yield return (fit.Intercept, $"{prefix} intercept");
        yield return (fit.Slope, $"{prefix} slope");
        yield return (fit.InterceptStandardError, $"{prefix} intercept SE");
        yield return (fit.SlopeStandardError, $"{prefix} slope SE");
        yield return (fit.InterceptLower, $"{prefix} intercept lower");
        yield return (fit.InterceptUpper, $"{prefix} intercept upper");
        yield return (fit.SlopeLower, $"{prefix} slope lower");
        yield return (fit.SlopeUpper, $"{prefix} slope upper");
        yield return (fit.SlopeT, $"{prefix} slope t");
        yield return (fit.SlopePValue, $"{prefix} slope p");
        yield return (fit.ResidualStandardError, $"{prefix} residual SE");
        yield return (fit.Sse, $"{prefix} SSE");
        yield return (fit.RSquared, $"{prefix} R^2");
        yield return (fit.Correlation, $"{prefix} r");
        yield return (fit.ReverseSlope, $"{prefix} reverse slope");
        yield return (fit.SlopeProduct, $"{prefix} slope product");
    }

    // Every estimate of a snapshot with its name: the fit, the fit without the extra point and the
    // leverage when it is on, and the trial SSE.
    private static IEnumerable<(Estimate Estimate, string Name)> Estimates(Lab14Snapshot snapshot)
    {
        foreach (var item in FitEstimates(snapshot.Fit, "fit"))
        {
            yield return item;
        }

        if (snapshot.FitWithoutExtra is { } without)
        {
            foreach (var item in FitEstimates(without, "without extra"))
            {
                yield return item;
            }
        }

        if (snapshot.ExtraLeverage is { } leverage)
        {
            yield return (leverage, "leverage");
        }

        yield return (snapshot.TrialSse, "trial SSE");
    }

    private static void AssertAllFiniteOrUndefined(Lab14Snapshot snapshot, string what)
    {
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

        foreach (var fit in new[] { snapshot.Fit, snapshot.FitWithoutExtra })
        {
            if (fit is null)
            {
                continue;
            }

            double.IsFinite(fit.Sxx).ShouldBeTrue(what);
            if (fit.RSquared.IsDefined)
            {
                fit.RSquared.Value.ShouldBeInRange(0, 1, what);
            }

            if (fit.Sse.IsDefined)
            {
                fit.Sse.Value.ShouldBeGreaterThanOrEqualTo(0, what);
            }

            fit.SlopeSignificant.HasValue.ShouldBe(fit.SlopePValue.IsDefined, what);
        }

        snapshot.TrialSse.IsDefined.ShouldBe(snapshot.Fit.Count > 0, what);
        (snapshot.FitWithoutExtra is null).ShouldBe(snapshot.ExtraLeverage is null, what);
    }

    // A failed Retarget left the inputs, the ready prefix and every value as they were.
    private static void AssertUnchanged(Lab14Run run, Lab14Snapshot expected, long items)
    {
        run.Parameters.ShouldBe(Small);
        run.Seed.ShouldBe(Seed.Default);
        run.Points.ShouldBe(Small.Points);
        run.Ready.ShouldBe(expected.Prefix);
        run.ItemsComputed.ShouldBe(items);
        AssertSnapshotEqual(expected, run.Snapshot(expected.Prefix));
    }

    // The same inputs, ready prefix and every ready draw, x, y and snapshot, bitwise.
    private static void AssertSameValues(Lab14Run expected, Lab14Run actual)
    {
        actual.Parameters.ShouldBe(expected.Parameters);
        actual.Seed.ShouldBe(expected.Seed);
        actual.Points.ShouldBe(expected.Points);
        actual.Ready.ShouldBe(expected.Ready);
        for (var i = 0; i < expected.Ready; i++)
        {
            Bits(actual.DesignUniform(i)).ShouldBe(Bits(expected.DesignUniform(i)), $"U {i}");
            Bits(actual.Shock(i)).ShouldBe(Bits(expected.Shock(i)), $"eps {i}");
            Bits(actual.X(i)).ShouldBe(Bits(expected.X(i)), $"x {i}");
            Bits(actual.Y(i)).ShouldBe(Bits(expected.Y(i)), $"y {i}");
        }

        for (var k = 0; k <= expected.Ready; k++)
        {
            AssertSnapshotEqual(expected.Snapshot(k), actual.Snapshot(k));
        }
    }

    // Every value of two snapshots, bitwise, with their progress and prefix.
    private static void AssertSnapshotEqual(Lab14Snapshot expected, Lab14Snapshot actual)
    {
        actual.Progress.ShouldBe(expected.Progress);
        actual.Prefix.ShouldBe(expected.Prefix);
        actual.IsProvisional.ShouldBe(expected.IsProvisional);
        AssertValuesEqual(expected, actual);
    }

    // Every value of two snapshots, bitwise, whatever their progress.
    private static void AssertValuesEqual(Lab14Snapshot expected, Lab14Snapshot actual)
    {
        actual.Points.ShouldBe(expected.Points);
        AssertFitEqual(expected.Fit, actual.Fit, "fit");
        (actual.FitWithoutExtra is null).ShouldBe(expected.FitWithoutExtra is null, "without extra");
        if (expected.FitWithoutExtra is not null)
        {
            AssertFitEqual(expected.FitWithoutExtra, actual.FitWithoutExtra!, "without extra");
        }

        (actual.ExtraLeverage is null).ShouldBe(expected.ExtraLeverage is null, "leverage");
        if (expected.ExtraLeverage is not null)
        {
            AssertEstimateEqual(expected.ExtraLeverage, actual.ExtraLeverage!, "leverage");
        }

        AssertEstimateEqual(expected.TrialSse, actual.TrialSse, "trial SSE");
        AssertTheoryEqual(expected.Theory, actual.Theory);
    }

    private static void AssertFitEqual(Lab14Fit expected, Lab14Fit actual, string what)
    {
        actual.Count.ShouldBe(expected.Count, $"{what} count");
        Bits(actual.Sxx).ShouldBe(Bits(expected.Sxx), $"{what} Sxx");
        var expectedEstimates = FitEstimates(expected, what).ToArray();
        var actualEstimates = FitEstimates(actual, what).ToArray();
        for (var i = 0; i < expectedEstimates.Length; i++)
        {
            AssertEstimateEqual(expectedEstimates[i].Estimate, actualEstimates[i].Estimate, expectedEstimates[i].Name);
        }

        actual.SlopeSignificant.ShouldBe(expected.SlopeSignificant, $"{what} significant");
    }

    // Member by member: Estimate has no value equality (Lab02's precedent).
    private static void AssertTheoryEqual(Lab14Theory expected, Lab14Theory actual)
    {
        Bits(actual.Intercept).ShouldBe(Bits(expected.Intercept), "theory b0");
        Bits(actual.Slope).ShouldBe(Bits(expected.Slope), "theory b1");
        Bits(actual.Noise).ShouldBe(Bits(expected.Noise), "theory s");
        Bits(actual.Heteroskedasticity).ShouldBe(Bits(expected.Heteroskedasticity), "theory h");
        Bits(actual.NoiseVariance).ShouldBe(Bits(expected.NoiseVariance), "theory noise variance");
        AssertEstimateEqual(expected.RSquared, actual.RSquared, "theory R^2");
        AssertEstimateEqual(expected.Correlation, actual.Correlation, "theory r");
        actual.YRange.ShouldBe(expected.YRange, "theory y range");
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

    // The first count uniforms of the LAB14 x stream and normals of its noise stream, item 0 each.
    private static (double[] Uniforms, double[] Normals) BaseDraws(Seed seed, int count)
    {
        var x = new Xoshiro256StarStar(StreamKey.Item(StreamKey.Base(seed, "lab14", "x"), 0));
        var noise = new Xoshiro256StarStar(StreamKey.Item(StreamKey.Base(seed, "lab14", "eps"), 0));
        var uniforms = new double[count];
        var normals = new double[count];
        for (var i = 0; i < count; i++)
        {
            uniforms[i] = x.NextUniform();
            normals[i] = noise.NextNormal();
        }

        return (uniforms, normals);
    }

    // ---- Pinned v1 values ----

    // The pinned run: seed 3f9a01c2 (spec Q-065, Acceptance).
    private static readonly Seed GoldenSeed = new(0x3f9a01c2);

    private sealed record GoldenPoint(int Point, double DesignUniform, double Shock, double X, double Y);

    // Estimates in the order of Estimates(), then Fit.Sxx; NaN is an undefined estimate. The
    // significance flags are the fit's and, with the extra point on, the fit without it.
    private sealed record GoldenAt(int P, double[] Values, bool? Significant, bool? SignificantWithoutExtra);

    private static void AssertMatchesGolden(Lab14Parameters parameters, GoldenPoint[] points, GoldenAt[] at)
    {
        var run = new Lab14Run(parameters, GoldenSeed);

        points.Select(g => g.Point).ShouldBe([0, 1, parameters.Points / 2, parameters.Points - 1]);
        foreach (var golden in points)
        {
            var what = $"point {golden.Point}";
            Close(run.DesignUniform(golden.Point), golden.DesignUniform, what: $"{what}, U");
            Close(run.Shock(golden.Point), golden.Shock, what: $"{what}, eps");
            Close(run.X(golden.Point), golden.X, what: $"{what}, x");
            Close(run.Y(golden.Point), golden.Y, what: $"{what}, y");
        }

        at.Select(g => g.P).ShouldBe([0, 1, 2, 3, parameters.Points / 2, parameters.Points]);
        foreach (var golden in at)
        {
            var snapshot = run.Snapshot(golden.P);
            var what = $"k = {golden.P}";
            var values = GoldenValues(snapshot);
            values.Length.ShouldBe(golden.Values.Length, what);
            for (var i = 0; i < values.Length; i++)
            {
                var (estimate, name) = values[i];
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

            // Golden margin: no p-value is within 1e-9 of the 5 % edge.
            foreach (var fit in new[] { snapshot.Fit, snapshot.FitWithoutExtra })
            {
                if (fit is { SlopePValue.IsDefined: true })
                {
                    Math.Abs(fit.SlopePValue.Value - Lab14.SignificanceLevel).ShouldBeGreaterThan(1e-9, $"{what}, p near the edge");
                }
            }

            snapshot.Fit.SlopeSignificant.ShouldBe(golden.Significant, $"{what}, significant");
            snapshot.FitWithoutExtra?.SlopeSignificant.ShouldBe(golden.SignificantWithoutExtra, $"{what}, significant without extra");
        }
    }

    // The pinned values of a snapshot: every estimate, then the fit's Sxx.
    private static (Estimate Estimate, string Name)[] GoldenValues(Lab14Snapshot snapshot) =>
        [.. Estimates(snapshot), (Estimate.Of(snapshot.Fit.Sxx), "fit Sxx")];

    [Fact]
    public void Snapshot_Defaults_MatchesPinnedV1GoldenValues() =>
        AssertMatchesGolden(Defaults, DefaultsGoldenPoints, DefaultsGoldenAt);

    [Fact]
    public void Snapshot_TryLeverage_MatchesPinnedV1GoldenValues() =>
        AssertMatchesGolden(Leverage, LeverageGoldenPoints, LeverageGoldenAt);

    private static readonly GoldenPoint[] DefaultsGoldenPoints =
    [
        new(0, 0.053072297106847244, -0.8155128587608166, -2.6815662173589168, -1.96076583264795),
        new(1, 0.3836401894730358, -2.085872835746258, -0.698158863161785, -1.6443999262756863),
        new(25, 0.752005628965361, -0.3864373318047105, 1.512033773792166, 1.8231896872290225),
        new(49, 0.5858474273673006, 0.5342951626962217, 0.5150845642038036, 1.9463628140592646),
    ];

    private static readonly GoldenAt[] DefaultsGoldenAt =
    [
        new(0,
            [double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, 0],
            null,
            null),
        new(1,
            [-2.6815662173589168, -1.96076583264795, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, 3.844602650479609, 0],
            null,
            null),
        new(2,
            [-1.6898625402603509, -1.802582879461818, -1.5330392110556827, 0.15950626869603707, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, 0, 1, 1, 6.269346077586762, 1.0000000000000002, 6.54865376801509, 1.9669523663416333],
            null,
            null),
        new(3,
            [-1.8907694663946282, -1.5124934701727437, -1.5432579905029948, -0.016270899692977236, 1.0401533274959254, 0.5009436216614717, -14.75965912667959, 11.673143145673599, -6.381363117804473, 6.348821318418518, -0.032480500777735836, 0.9793295379395263, 0.7445602962309442, 0.5543700347235114, 0.0010538711147353164, -0.03246338113529178, -0.06477030370914798, 0.0010538711147352181, 7.417864377593042, 2.209133924153977],
            false,
            null),
        new(25,
            [-0.14209265733127274, 0.7166053768719692, 0.8305745144692661, 0.8020761926606164, 0.16375575233711262, 0.08907938149502156, 0.4918199311472014, 1.1693290977913309, 0.6178014521995183, 0.9863509331217144, 9.004061087979629, 5.324244603133256E-09, 0.816329183881911, 15.32704673851806, 0.779001524436062, 0.8826106301399627, 0.9712313263556521, 0.779001524436062, 82.19171271148556, 83.98007532932672],
            true,
            null),
        new(50,
            [0.030201080693757255, 0.9914638111916071, 0.966020920421813, 0.842449680121987, 0.10687776788805384, 0.0634838323884127, 0.7511287654887966, 1.1809130753548294, 0.7148068801746532, 0.9700924800693207, 13.270302822419934, 1.1173847479075306E-17, 0.7556183330495791, 27.406035131549984, 0.7858108018518781, 0.8864597012001607, 0.9327688292766548, 0.7858108018518781, 177.1024859534703, 141.67026297276237],
            true,
            null),
    ];

    private static readonly GoldenPoint[] LeverageGoldenPoints =
    [
        new(0, 0.053072297106847244, -0.8155128587608166, -2.6815662173589168, -1.96076583264795),
        new(1, 0.3836401894730358, -2.085872835746258, -0.698158863161785, -1.6443999262756863),
        new(25, 0.752005628965361, -0.3864373318047105, 1.512033773792166, 1.8231896872290225),
        new(49, 0.5858474273673006, 0.5342951626962217, 0.5150845642038036, 1.9463628140592646),
    ];

    private static readonly GoldenAt[] LeverageGoldenAt =
    [
        new(0,
            [6, -10, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, 100, 0],
            null,
            null),
        new(1,
            [1.6592168913205416, -5.980382916323975, -4.443928227182681, -0.9260119621362198, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, 0, 1, -1.0000000000000002, -1.0798996566881243, 1.0000000000000002, -2.6815662173589168, -1.96076583264795, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, 1, 103.8446026504796, 37.6847959931938],
            null,
            null),
        new(2,
            [0.8734249731597661, -4.535055252974545, -3.6548495547120474, -1.007763374429519, 0.9948715678734349, 0.2607324978899465, -16.29589138231103, 8.986192272886935, -4.320683873993416, 2.305157125134378, -3.8651237670222804, 0.16117456529393076, 1.6774161902381843, 2.8137250752731844, 0.9372615221619711, -0.9681226792932657, -0.9300412635977588, 0.9372615221619711, -1.6898625402603509, -1.802582879461818, -1.5330392110556827, 0.15950626869603707, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, 0, 1, 1, 6.269346077586762, 1.0000000000000002, 0.9683180974781005, 106.54865376801507, 41.38960962507455],
            false,
            null),
        new(3,
            [0.08192290020402893, -3.634370102629558, -3.550171884459755, -1.0277738942360133, 0.6044778772266785, 0.1728241109802901, -6.1510302729822826, -0.9493134959372269, -1.7713760271118826, -0.2841717613601441, -5.946935808934824, 0.027130291021902356, 1.20862409035323, 2.9215443835643455, 0.9464754706471284, -0.9728697089780977, -0.9208985322113895, 0.9464754706471286, -1.8907694663946282, -1.5124934701727437, -1.5432579905029948, -0.016270899692977236, 1.0401533274959254, 0.5009436216614717, -14.75965912667959, 11.673143145673599, -6.381363117804473, 6.348821318418518, -0.032480500777735836, 0.9793295379395263, 0.7445602962309442, 0.5543700347235114, 0.0010538711147353164, -0.03246338113529178, -0.06477030370914798, 0.0010538711147352181, 0.9661226462925491, 107.41786437759305, 48.9073160029933],
            true,
            false),
        new(25,
            [0.09414167564300699, 0.3044282469922781, 0.30124385723369285, 0.03382550540804817, 0.5370693900287304, 0.24948870222479913, -0.8072128843410453, 1.409700598808431, -0.48109386825615774, 0.5487448790722541, 0.1355793072247819, 0.8932846214748512, 2.735907309561406, 179.64453135627676, 0.0007653200261363846, 0.027664418051648453, 0.02262553114592277, 0.000765320026136373, -0.14209265733127274, 0.7166053768719692, 0.8305745144692661, 0.8020761926606164, 0.16375575233711262, 0.08907938149502156, 0.4918199311472014, 1.1693290977913309, 0.6178014521995183, 0.9863509331217144, 9.004061087979629, 5.324244603133256E-09, 0.816329183881911, 15.32704673851806, 0.779001524436062, 0.8826106301399627, 0.9712313263556521, 0.779001524436062, 0.3285063208344672, 182.19171271148556, 120.25440437859858],
            false,
            true),
        new(50,
            [0.1472559614644679, 0.7759449129329481, 0.730069812931392, 0.3115330581208798, 0.3038310317544668, 0.16276241032717684, 0.11949849524618872, 1.340641130616595, -0.015550251208082733, 0.6386163674498423, 1.9140356639758016, 0.061465452310667835, 2.163025894386948, 229.25536996963433, 0.06956488384772319, 0.2637515570526989, 0.2232985618519202, 0.06956488384772312, 0.030201080693757255, 0.9914638111916071, 0.966020920421813, 0.842449680121987, 0.10687776788805384, 0.0634838323884127, 0.7511287654887966, 1.1809130753548294, 0.7148068801746532, 0.9700924800693207, 13.270302822419934, 1.1173847479075306E-17, 0.7556183330495791, 27.406035131549984, 0.7858108018518781, 0.8864597012001607, 0.9327688292766548, 0.7858108018518781, 0.2135641252587146, 277.10248595347036, 176.60996800898783],
            false,
            true),
    ];

    // ---- Statistical tests (3.8) ----

    private const int PooledSeeds = 400;

    private const int CoverageSeeds = 2_000;

    private static readonly Lazy<PooledRun> Pool = new(() => RunPooled(Defaults, PooledSeeds));

    private sealed record PooledRun(double[] Intercept, double[] Slope, double[] SlopeStandardError, int InterceptCovered, int SlopeCovered);

    // The snapshot at n over seeds 0..seeds-1: one Unfilled run Updated per seed.
    private static PooledRun RunPooled(Lab14Parameters parameters, int seeds)
    {
        var run = Lab14Run.Unfilled(parameters, new Seed(0));
        var intercept = new double[seeds];
        var slope = new double[seeds];
        var slopeStandardError = new double[seeds];
        var interceptCovered = 0;
        var slopeCovered = 0;

        for (var s = 0; s < seeds; s++)
        {
            run.Update(parameters, new Seed((uint)s));
            var fit = run.Snapshot(parameters.Points).Fit;
            intercept[s] = fit.Intercept.Value;
            slope[s] = fit.Slope.Value;
            slopeStandardError[s] = fit.SlopeStandardError.Value;
            if (fit.InterceptLower.Value <= parameters.Intercept && parameters.Intercept <= fit.InterceptUpper.Value)
            {
                interceptCovered++;
            }

            if (fit.SlopeLower.Value <= parameters.Slope && parameters.Slope <= fit.SlopeUpper.Value)
            {
                slopeCovered++;
            }
        }

        return new PooledRun(intercept, slope, slopeStandardError, interceptCovered, slopeCovered);
    }

    // The sample mean of values lies within 4 standard errors (sample sd / sqrt(count)) of expected.
    private static void AssertMeanWithinFourStandardErrors(double[] values, double expected, string what)
    {
        var (mean, variance) = TwoPass(values);
        var standardError = Math.Sqrt(variance / values.Length);
        Math.Abs(mean - expected).ShouldBeLessThanOrEqualTo(4 * standardError, $"{what}: {mean:R} against {expected:R}, SE {standardError:R}");
    }

    [Fact]
    public void Snapshot_PooledInterceptAndSlopeWithinFourStandardErrors()
    {
        // LAB14-2: the estimators are unbiased.
        AssertMeanWithinFourStandardErrors(Pool.Value.Intercept, Defaults.Intercept, "intercept");
        AssertMeanWithinFourStandardErrors(Pool.Value.Slope, Defaults.Slope, "slope");
    }

    [Fact]
    public void Snapshot_ReportedSlopeStandardErrorMatchesSpreadOverSeeds()
    {
        // LAB14-2: the reported standard error is the spread of the slope over samples.
        var spread = Math.Sqrt(TwoPass(Pool.Value.Slope).Variance);
        var reported = Pool.Value.SlopeStandardError.Average();
        reported.ShouldBe(spread, 0.15 * spread, $"reported {reported:R} against spread {spread:R}");
    }

    [Fact]
    public void Snapshot_IntervalsCoverTrueValuesInNinetyFivePercentOfSeeds()
    {
        // LAB14-2, the control: with h 0 the classical intervals are exact.
        var pool = RunPooled(Defaults, CoverageSeeds);
        var interceptShare = (double)pool.InterceptCovered / CoverageSeeds;
        var slopeShare = (double)pool.SlopeCovered / CoverageSeeds;
        interceptShare.ShouldBe(Lab14.ConfidenceLevel, 0.03, $"intercept coverage {interceptShare:R}");
        slopeShare.ShouldBe(Lab14.ConfidenceLevel, 0.03, $"slope coverage {slopeShare:R}");
    }

    [Fact]
    public void Fit_Heteroskedastic_ClassicalIntervalsUndercover()
    {
        // try-fan's values (h 2, n 50). With x uniform on [-3, 3], Var x = 3 and the noise variance
        // s^2 (1 + 2|x|)^2 has E sigma^2 = s^2 (1 + 4 E|x| + 4 E x^2) = 19 s^2 and
        // E x^2 sigma^2 = s^2 (E x^2 + 4 E|x|^3 + 4 E x^4) = s^2 (3 + 27 + 64.8) = 94.8 s^2. The
        // sandwich variance of the slope, E x^2 sigma^2 / (n (Var x)^2) = 94.8 s^2 / (9n), is 1.66
        // times the classical one's expectation, E sigma^2 / (n Var x) = 57 s^2 / (9n), so the
        // classical 95 % t-interval (q 2.01 at df 48) covers b1 about P(|Z| < 2.01 / sqrt(1.66))
        // = 88 % of the time. Over 2 000 seeds that share's SE is about 0.7 %, so 92 % is about
        // 5 SE away.
        var pool = RunPooled(Fan, CoverageSeeds);
        var share = (double)pool.SlopeCovered / CoverageSeeds;
        share.ShouldBeLessThan(0.92, $"slope coverage {share:R}");
    }
}
