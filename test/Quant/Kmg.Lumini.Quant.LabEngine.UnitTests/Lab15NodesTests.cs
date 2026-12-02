using System.Numerics;
using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

// LAB15's node sets (spec Q-067 Domain 2): breakpoints, widths, the tail check, the 512-panel cap
// and the truncation bound. The capped corner's references are Lab15HestonTests' (mpmath at mp.dps
// 60, P1/P2 over the original little-trap function, tanh-sinh).
public class Lab15NodesTests
{
    private static readonly Lab15Model Defaults = new(100.0, 0.03, 0.04, 0.04, 2.0, 0.3, -0.7);

    // v0 = theta = 0.0025, kappa 0.1, xi 1.5, rho -0.95, T 3: the slowest decay of |phi| in the
    // parameter ranges; every set of it stops at 512 panels.
    private static readonly Lab15Model Capped = new(100.0, 0.03, 0.0025, 0.0025, 0.1, 1.5, -0.95);

    public static TheoryData<double, double> CappedReferences => new()
    {
        { 70.0, Lab15HestonTests.CappedReference70 },
        { 100.0, Lab15HestonTests.CappedReference100 },
        { 140.0, Lab15HestonTests.CappedReference140 },
    };

    [Fact]
    public void For_Breakpoints_AreZeroHalfThenDoublingCappedAtWidth()
    {
        // Defaults at T 1: h = 4 / s = 20 binds (12 / k-hat = 31 on the grid). Defaults at T 0.1:
        // the grid's 12 / k-hat = 33.4 binds (4 / s = 63.2). v0 = theta = 0.25, T 0.0025: h = 160,
        // larger than the last breakpoint, so the set only doubles.
        var cases = new (Lab15Model Model, double Maturity, Lab15Nodes Nodes, double Span)[]
        {
            (Defaults, 1.0, Lab15Nodes.ForGrid(Defaults, 1.0), GridSpan(Defaults, 1.0)),
            (Defaults, 0.1, Lab15Nodes.ForGrid(Defaults, 0.1), GridSpan(Defaults, 0.1)),
            (Defaults, 1.0, Lab15Nodes.ForStrike(Defaults, 80.0, 1.0), StrikeSpan(Defaults, 80.0, 1.0)),
            (Defaults with { InitialVariance = 0.25, LongRunVariance = 0.25 }, 0.0025,
                Lab15Nodes.ForStrike(Defaults with { InitialVariance = 0.25, LongRunVariance = 0.25 }, 100.0, 0.0025),
                StrikeSpan(Defaults, 100.0, 0.0025)),
        };

        foreach (var (model, maturity, nodes, span) in cases)
        {
            var width = Math.Min(12 / span, 4 / Math.Sqrt(AverageVariance(model, maturity) * maturity));
            var breakpoints = Breakpoints(nodes);

            breakpoints.Length.ShouldBe(nodes.PanelCount + 1);
            breakpoints[0].ShouldBe(0.0);
            breakpoints[1].ShouldBe(0.5, 1e-15);
            for (var n = 1; n < nodes.PanelCount; n++)
            {
                breakpoints[n + 1].ShouldBe(breakpoints[n] + Math.Min(breakpoints[n], width), 1e-12 * breakpoints[n + 1]);
            }

            for (var p = 0; p < nodes.PanelCount; p++)
            {
                var panelWidth = breakpoints[p + 1] - breakpoints[p];
                for (var j = 0; j < Lab15Quadrature.PanelNodeCount; j++)
                {
                    var k = p * Lab15Quadrature.PanelNodeCount + j;
                    nodes.Abscissas[k].ShouldBe(breakpoints[p] + panelWidth * Lab15Quadrature.Nodes[j], 1e-12 * breakpoints[p + 1]);
                    nodes.Weights[k].ShouldBe(panelWidth * Lab15Quadrature.Weights[j], 1e-12 * panelWidth);
                    nodes.Values[k].ShouldBe(Lab15Heston.CharacteristicFunction(new Complex(nodes.Abscissas[k], -0.5), model, maturity));
                }
            }
        }

        // The width binds where stated: the last panels are h wide in the first two cases.
        PanelWidths(Lab15Nodes.ForGrid(Defaults, 1.0)).Max().ShouldBe(4 / Math.Sqrt(0.04), 1e-12);
        PanelWidths(Lab15Nodes.ForGrid(Defaults, 0.1)).Max().ShouldBe(12 / GridSpan(Defaults, 0.1), 1e-12);
    }

    [Fact]
    public void ForStrike_KhatZero_UsesDecayWidthOnly()
    {
        // r = 0 and K = S0: ln(F / K) = 0, so 12 / k-hat is +infinity and h = 4 / s.
        var model = Defaults with { Rate = 0.0 };
        foreach (var maturity in new[] { 0.1, 1.0, 3.0 })
        {
            var nodes = Lab15Nodes.ForStrike(model, 100.0, maturity);
            var decayWidth = 4 / Math.Sqrt(AverageVariance(model, maturity) * maturity);
            var widths = PanelWidths(nodes);

            nodes.TruncationBound.ShouldBe(0.0);
            widths.Max().ShouldBe(decayWidth, 1e-12 * decayWidth);
            widths[0].ShouldBe(0.5, 1e-15);
            widths[1].ShouldBe(0.5, 1e-15);
            for (var p = 2; p < widths.Length; p++)
            {
                widths[p].ShouldBe(Math.Min(2 * widths[p - 1], decayWidth), 1e-12 * decayWidth);
            }
        }
    }

    [Fact]
    public void For_Defaults_ConvergesWithZeroTruncationBound()
    {
        var unit = Defaults with { Spot = 1.0 };
        for (var j = 1; j <= 40; j++)
        {
            var maturity = 1.0 * (j / 40.0);
            foreach (var (model, nodes, highestStrike) in new[]
            {
                (unit, Lab15Nodes.ForGrid(unit, maturity), 1.4),
                (unit, Lab15Nodes.ForStrike(unit, 1.0, maturity), 1.0),
                (Defaults, Lab15Nodes.ForStrike(Defaults, 100.0, maturity), 100.0),
            })
            {
                nodes.TruncationBound.ShouldBe(0.0);
                nodes.PanelCount.ShouldBeLessThan(Lab15Quadrature.MaxPanels);
                nodes.CharacteristicFunctionCount.ShouldBe(nodes.PanelCount * (Lab15Quadrature.PanelNodeCount + 1));
                nodes.Abscissas.Length.ShouldBe(nodes.PanelCount * Lab15Quadrature.PanelNodeCount);

                // The set stops at the first breakpoint whose tail check is at most 1e-14 S0.
                var breakpoints = Breakpoints(nodes);
                var tolerance = 1e-14 * model.Spot;
                Tail(model, maturity, highestStrike, breakpoints[^1]).ShouldBeLessThanOrEqualTo(tolerance);
                for (var n = 1; n < breakpoints.Length - 1; n++)
                {
                    Tail(model, maturity, highestStrike, breakpoints[n]).ShouldBeGreaterThan(tolerance);
                }
            }
        }
    }

    [Fact]
    public void For_CappedCorner_StopsAtMaxPanelsWithPositiveBound()
    {
        foreach (var nodes in new[] { Lab15Nodes.ForStrike(Capped, 100.0, 3.0), Lab15Nodes.ForGrid(Capped, 3.0) })
        {
            nodes.PanelCount.ShouldBe(Lab15Quadrature.MaxPanels);
            nodes.CharacteristicFunctionCount.ShouldBe(8704);
            nodes.TruncationBound.ShouldBeGreaterThan(0.0);
            double.IsFinite(nodes.TruncationBound).ShouldBeTrue();
        }

        // E is the tail check at the last breakpoint.
        var single = Lab15Nodes.ForStrike(Capped, 100.0, 3.0);
        single.TruncationBound.ShouldBe(Tail(Capped, 3.0, 100.0, Breakpoints(single)[^1]), 1e-12 * single.TruncationBound);
    }

    [Theory]
    [MemberData(nameof(CappedReferences))]
    public void For_CappedCorner_BoundIsAtLeastTheReferenceError(double strike, double reference)
    {
        var (price, truncationBound) = Lab15Heston.CallPrice(Capped, strike, 3.0);

        truncationBound.ShouldBeGreaterThan(0.0);
        Math.Abs(price - reference).ShouldBeLessThanOrEqualTo(truncationBound);
    }

    [Fact]
    public void ForGrid_CoversSmileAndSurfaceStrikes()
    {
        // Every surface moneyness (28 + i) / 40 is the smile's (56 + 2i) / 80, and every smile
        // moneyness lies in the grid's window: its panels are no wider than 12 / |ln(F / K)| and its
        // tail check, at K_hi = 1.4, bounds the tail of every lower strike.
        for (var i = 0; i < Lab15.SurfaceStrikeCount; i++)
        {
            ((28 + i) / 40.0).ShouldBe((56 + 2 * i) / 80.0);
        }

        var models = new[]
        {
            Defaults with { Spot = 1.0 },
            Capped with { Spot = 1.0, Rate = 0.1 },
            Defaults with { Spot = 1.0, Rate = -0.02, VolOfVol = 1.5, Correlation = 0.95, MeanReversion = 0.1 },
        };
        foreach (var model in models)
        {
            foreach (var maturity in new[] { 0.0025, 0.1, 1.0, 3.0 })
            {
                var nodes = Lab15Nodes.ForGrid(model, maturity);
                var maxWidth = PanelWidths(nodes).Max();
                for (var i = 0; i < Lab15.SmileStrikeCount; i++)
                {
                    var moneyness = (56 + i) / 80.0;
                    moneyness.ShouldBeInRange(Lab15.MoneynessLow, Lab15.MoneynessHigh);
                    var span = Math.Abs(model.Rate * maturity - Math.Log(moneyness));
                    if (span > 0)
                    {
                        maxWidth.ShouldBeLessThanOrEqualTo(12 / span * (1 + 1e-12));
                    }
                }

                if (nodes.TruncationBound == 0)
                {
                    var last = Breakpoints(nodes)[^1];
                    for (var i = 0; i < Lab15.SmileStrikeCount; i++)
                    {
                        Tail(model, maturity, (56 + i) / 80.0, last).ShouldBeLessThanOrEqualTo(1e-14 * (1 + 1e-12));
                    }
                }
            }
        }
    }

    // Budget sequences, cycled through until the set is complete (spec Q-071 rule 3): below a unit,
    // one tail check, one panel, across the phase boundary, large, unbounded and mixed.
    public static TheoryData<int[]> BudgetSequences => new()
    {
        new[] { 0 },
        new[] { 1 },
        new[] { 16 },
        new[] { 17 },
        new[] { 1000 },
        new[] { int.MaxValue },
        new[] { 3, 50, 0, 200, 1 },
    };

    [Theory]
    [MemberData(nameof(BudgetSequences))]
    public void Builder_AnyBudget_SameAbscissasWeightsValuesAsReference(int[] budgets)
    {
        var unit = Defaults with { Spot = 1.0 };
        var cases = new (Lab15Nodes.Builder Builder, Lab15Nodes Whole, Lab15V1Reference.NodeSet Reference)[]
        {
            (Lab15Nodes.Builder.ForGrid(unit, 1.0), Lab15Nodes.ForGrid(unit, 1.0), Lab15V1Reference.ForGrid(unit, 1.0)),
            (Lab15Nodes.Builder.ForGrid(unit, 0.025), Lab15Nodes.ForGrid(unit, 0.025), Lab15V1Reference.ForGrid(unit, 0.025)),
            (Lab15Nodes.Builder.ForStrike(Defaults, 100.0, 1.0), Lab15Nodes.ForStrike(Defaults, 100.0, 1.0),
                Lab15V1Reference.ForStrike(Defaults, 100.0, 1.0)),
        };

        foreach (var (builder, whole, reference) in cases)
        {
            var built = Run(builder, budgets);

            ShouldBeBitIdentical(built, reference);
            ShouldBeBitIdentical(whole, reference);
        }
    }

    [Theory]
    [MemberData(nameof(BudgetSequences))]
    public void Builder_CappedCorner_SameTruncationBoundAndCount(int[] budgets)
    {
        var unit = Capped with { Spot = 1.0 };
        var reference = Lab15V1Reference.ForGrid(unit, 3.0);

        var built = Run(Lab15Nodes.Builder.ForGrid(unit, 3.0), budgets);

        built.PanelCount.ShouldBe(Lab15Quadrature.MaxPanels);
        built.CharacteristicFunctionCount.ShouldBe(8704);
        built.TruncationBound.ShouldBeGreaterThan(0.0);
        ShouldBeBitIdentical(built, reference);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Builder_BudgetBelowOneUnit_StillAdvances(int budget)
    {
        // A tail check is one unit of phase 1, a 16-phi panel one unit of phase 2: a budget of 0 is
        // below both, 1 below a panel. Every step still does exactly one unit.
        var builder = Lab15Nodes.Builder.ForGrid(Defaults with { Spot = 1.0 }, 1.0);
        var spent = new List<int>();
        while (!builder.IsComplete)
        {
            spent.Add(builder.Step(budget));
        }

        var nodes = builder.Build();
        var tailChecks = spent.TakeWhile(phi => phi == 1).Count();
        tailChecks.ShouldBe(nodes.PanelCount);
        spent.Skip(tailChecks).ShouldAllBe(phi => phi == Lab15Quadrature.PanelNodeCount);
        spent.Count.ShouldBe(2 * nodes.PanelCount);
        spent.Sum().ShouldBe(nodes.CharacteristicFunctionCount);
        builder.Step(budget).ShouldBe(0);
    }

    private static Lab15Nodes Run(Lab15Nodes.Builder builder, int[] budgets)
    {
        for (var n = 0; !builder.IsComplete; n++)
        {
            builder.Step(budgets[n % budgets.Length]).ShouldBeGreaterThan(0);
        }

        return builder.Build();
    }

    internal static void ShouldBeBitIdentical(Lab15Nodes nodes, Lab15V1Reference.NodeSet reference)
    {
        nodes.PanelCount.ShouldBe(reference.PanelCount);
        nodes.CharacteristicFunctionCount.ShouldBe(reference.CharacteristicFunctionCount);
        Bits(nodes.TruncationBound).ShouldBe(Bits(reference.TruncationBound));
        nodes.Abscissas.Select(Bits).ShouldBe(reference.Abscissas.Select(Bits));
        nodes.Weights.Select(Bits).ShouldBe(reference.Weights.Select(Bits));
        nodes.Values.Select(v => Bits(v.Real)).ShouldBe(reference.Values.Select(v => Bits(v.Real)));
        nodes.Values.Select(v => Bits(v.Imaginary)).ShouldBe(reference.Values.Select(v => Bits(v.Imaginary)));
    }

    private static long Bits(double value) => BitConverter.DoubleToInt64Bits(value);

    // The breakpoints b_0..b_n, rebuilt from the panels: a panel's width is the sum of its weights.
    private static double[] Breakpoints(Lab15Nodes nodes)
    {
        var widths = PanelWidths(nodes);
        var breakpoints = new double[widths.Length + 1];
        for (var p = 0; p < widths.Length; p++)
        {
            breakpoints[p + 1] = breakpoints[p] + widths[p];
        }

        return breakpoints;
    }

    private static double[] PanelWidths(Lab15Nodes nodes)
    {
        var widths = new double[nodes.PanelCount];
        for (var p = 0; p < widths.Length; p++)
        {
            widths[p] = nodes.Weights.AsSpan(p * Lab15Quadrature.PanelNodeCount, Lab15Quadrature.PanelNodeCount).ToArray().Sum();
        }

        return widths;
    }

    private static double Tail(in Lab15Model m, double maturity, double highestStrike, double b)
    {
        var forward = m.Spot * Math.Exp(m.Rate * maturity);
        return Math.Sqrt(forward * highestStrike) * Math.Exp(-m.Rate * maturity) / Math.PI
            * Complex.Abs(Lab15Heston.CharacteristicFunction(new Complex(b, -0.5), m, maturity)) / b;
    }

    private static double AverageVariance(in Lab15Model m, double maturity) =>
        m.LongRunVariance + (m.InitialVariance - m.LongRunVariance) * (1 - Math.Exp(-m.MeanReversion * maturity))
            / (m.MeanReversion * maturity);

    private static double GridSpan(in Lab15Model m, double maturity) =>
        Math.Max(Math.Abs(m.Rate * maturity - Math.Log(0.7)), Math.Abs(m.Rate * maturity - Math.Log(1.4)));

    private static double StrikeSpan(in Lab15Model m, double strike, double maturity) =>
        Math.Abs(Math.Log(m.Spot * Math.Exp(m.Rate * maturity) / strike));
}
