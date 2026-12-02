using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

// The forward Dupire solve (spec Q-037 Domain item 3): the Thomas solve against a dense
// elimination, the payoff row and the boundaries, and LAB11-3's solver part on the fine grid.
public class Lab11DupireSolverTests
{
    private static readonly Lab11Parameters Defaults = Lab11Parameters.From(Lab11.Definition.Defaults());

    // LAB11-3's absolute slack in price units (Domain item 9).
    private const double Slack = 1e-10;

    [Theory]
    [InlineData(5)]
    [InlineData(50)]
    public void SolveTridiagonal_MatchesDenseSolve(int n)
    {
        // A strictly diagonally dominant system with uneven, deterministic coefficients.
        var lower = new double[n];
        var diagonal = new double[n];
        var upper = new double[n];
        var rhs = new double[n];
        for (var k = 0; k < n; k++)
        {
            lower[k] = k == 0 ? 0 : -0.3 - 0.2 * Math.Sin(k);
            upper[k] = k == n - 1 ? 0 : -0.4 + 0.1 * Math.Cos(3 * k);
            diagonal[k] = 1.5 + Math.Abs(lower[k]) + Math.Abs(upper[k]) + 0.25 * Math.Sin(7 * k);
            rhs[k] = 10 * Math.Cos(k) - k;
        }

        var dense = new double[n, n];
        for (var k = 0; k < n; k++)
        {
            dense[k, k] = diagonal[k];
            if (k > 0)
            {
                dense[k, k - 1] = lower[k];
            }

            if (k < n - 1)
            {
                dense[k, k + 1] = upper[k];
            }
        }

        var expected = DenseSolve(dense, (double[])rhs.Clone());
        var values = (double[])rhs.Clone();
        Lab11DupireSolver.SolveTridiagonal(lower, diagonal, upper, values, new double[n]);

        for (var k = 0; k < n; k++)
        {
            values[k].ShouldBe(expected[k], 1e-12 * Math.Max(1, Math.Abs(expected[k])), $"x[{k}]");
        }

        // The residual of the original system is at rounding level.
        for (var k = 0; k < n; k++)
        {
            var row = diagonal[k] * values[k]
                + (k > 0 ? lower[k] * values[k - 1] : 0)
                + (k < n - 1 ? upper[k] * values[k + 1] : 0);
            row.ShouldBe(rhs[k], 1e-11, $"row {k}");
        }
    }

    // The O-07 bound by fine maturity band (tech-lead, DEC-341): the kink of the payoff at K = 100
    // lies between fine nodes, so the short maturities carry the step error.
    [Fact]
    public void Forward_ConstantVolatility_MatchesBlackScholesAtInteriorNodes()
    {
        var run = new Lab11Run(Defaults with { BaseVolatility = 0.2, Skew = 0, Curvature = 0, TermSlope = 0 }, Seed.Default);

        // T >= 0.1 is j >= 5; the bands [0.1, 0.5), [0.5, 1) and [1, 2] are j < 25, j < 50 and the rest.
        for (var j = 5; j <= Lab11Grid.MaturityStepCount; j++)
        {
            var maturity = Lab11Grid.Maturity(j);
            var bound = j < 25 ? 2e-2 : j < 50 ? 2e-3 : 1e-3;
            var worst = 0.0;
            var worstStrike = 0.0;
            for (var i = 0; i < Lab11Grid.StrikeCount; i++)
            {
                var strike = Lab11Grid.Strike(i);
                if (strike < 60 || strike > 160)
                {
                    continue;
                }

                var difference = Math.Abs(run.ForwardPrice(j, i) - BlackScholes.Price(OptionType.Call, 100, strike, maturity, 0, 0.2));
                difference.ShouldBeLessThanOrEqualTo(bound, $"|C - BS| at T {maturity}, K {strike}");
                if (difference > worst)
                {
                    (worst, worstStrike) = (difference, strike);
                }
            }

            TestContext.Current.TestOutputHelper?.WriteLine($"T {maturity:F2}: worst |C - BS| {worst:E3} at K {worstStrike}");
        }
    }

    [Fact]
    public void Forward_InitialRow_IsPayoffAndBoundariesHold()
    {
        var run = new Lab11Run(Defaults with { Noise = 0.01, Smoothing = 2 }, Seed.Default);

        for (var i = 0; i < Lab11Grid.StrikeCount; i++)
        {
            var payoff = Math.Max(100 - Lab11Grid.Strike(i), 0);
            run.ForwardPrice(0, i).ShouldBe(payoff, $"forward payoff at i {i}");
            run.RepricedFinePrice(0, i).ShouldBe(payoff, $"repriced payoff at i {i}");
        }

        for (var j = 0; j <= Lab11Grid.MaturityStepCount; j++)
        {
            run.ForwardPrice(j, 0).ShouldBe(75, $"forward C(T_{j}, 25)");
            run.ForwardPrice(j, Lab11Grid.StrikeCount - 1).ShouldBe(0, $"forward C(T_{j}, 250)");
            run.RepricedFinePrice(j, 0).ShouldBe(75, $"repriced C(T_{j}, 25)");
            run.RepricedFinePrice(j, Lab11Grid.StrikeCount - 1).ShouldBe(0, $"repriced C(T_{j}, 250)");
        }
    }

    [Fact]
    public void Forward_ZeroNoise_ConvexAndNonDecreasingInMaturity()
    {
        var states = Lab11.Definition.Presets
            .Select(p => Lab11Parameters.From(p.ApplyTo(Lab11.Definition.Defaults())))
            .Prepend(Defaults);

        foreach (var parameters in states)
        {
            var run = new Lab11Run(parameters, Seed.Default);
            for (var j = 1; j <= Lab11Grid.MaturityStepCount; j++)
            {
                for (var i = 0; i < Lab11Grid.StrikeCount; i++)
                {
                    var c = run.ForwardPrice(j, i);
                    (c - run.ForwardPrice(j - 1, i)).ShouldBeGreaterThanOrEqualTo(-Slack, $"calendar at j {j}, i {i}");
                    if (i > 0 && i < Lab11Grid.StrikeCount - 1)
                    {
                        (run.ForwardPrice(j, i - 1) - 2 * c + run.ForwardPrice(j, i + 1))
                            .ShouldBeGreaterThanOrEqualTo(-Slack, $"convexity at j {j}, i {i}");
                    }
                }
            }
        }
    }

    // Gaussian elimination with partial pivoting.
    private static double[] DenseSolve(double[,] a, double[] b)
    {
        var n = b.Length;
        for (var col = 0; col < n; col++)
        {
            var pivot = col;
            for (var r = col + 1; r < n; r++)
            {
                if (Math.Abs(a[r, col]) > Math.Abs(a[pivot, col]))
                {
                    pivot = r;
                }
            }

            if (pivot != col)
            {
                for (var c = 0; c < n; c++)
                {
                    (a[col, c], a[pivot, c]) = (a[pivot, c], a[col, c]);
                }

                (b[col], b[pivot]) = (b[pivot], b[col]);
            }

            for (var r = col + 1; r < n; r++)
            {
                var f = a[r, col] / a[col, col];
                for (var c = col; c < n; c++)
                {
                    a[r, c] -= f * a[col, c];
                }

                b[r] -= f * b[col];
            }
        }

        var x = new double[n];
        for (var r = n - 1; r >= 0; r--)
        {
            var sum = b[r];
            for (var c = r + 1; c < n; c++)
            {
                sum -= a[r, c] * x[c];
            }

            x[r] = sum / a[r, r];
        }

        return x;
    }
}
