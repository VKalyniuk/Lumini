using System.Numerics;
using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

// A frozen copy of LAB15's engine-v1 node-set build and characteristic function (spec Q-071 rule
// 18), as they stood before the node set was built in steps. Every split or shared path of the
// engine must equal it bit for bit (BitConverter.DoubleToInt64Bits), in process, so the proof
// holds on every libm. Do not change it with the engine: a difference is the defect it exists to
// catch. Only the quadrature tables and the model's constants are read from the engine.
internal static class Lab15V1Reference
{
    public sealed record NodeSet(
        double[] Abscissas,
        double[] Weights,
        Complex[] Values,
        int PanelCount,
        double TruncationBound,
        int CharacteristicFunctionCount);

    public static NodeSet ForGrid(in Lab15Model m, double maturity)
    {
        var rt = m.Rate * maturity;
        var span = Math.Max(Math.Abs(rt - Math.Log(0.7)), Math.Abs(rt - Math.Log(1.4)));
        return Build(m, maturity, span, 1.4 * m.Spot);
    }

    public static NodeSet ForStrike(in Lab15Model m, double strike, double maturity)
    {
        var forward = m.Spot * Math.Exp(m.Rate * maturity);
        return Build(m, maturity, Math.Abs(Math.Log(forward / strike)), strike);
    }

    public static Complex CharacteristicFunction(Complex u, in Lab15Model m, double maturity)
    {
        var kappa = m.MeanReversion;
        var xi = m.VolOfVol;
        var xi2 = xi * xi;
        var kappaTheta = kappa * m.LongRunVariance;

        var iu = Complex.ImaginaryOne * u;
        var a = iu + u * u;
        var b = kappa - m.Correlation * xi * iu;
        var d = Complex.Sqrt(b * b + xi2 * a);
        var p = b + d;
        var g = -xi2 * a / (p * p);
        var e = Complex.Exp(-d * maturity);
        var q = g * (1 - e) / (1 - g);

        var c = -kappaTheta * maturity * a / p - 2 * kappaTheta / xi2 * Log1p(q);
        var dCoefficient = -a * (1 - e) / (p * (1 - g * e));
        return Complex.Exp(c + dCoefficient * m.InitialVariance);
    }

    // Lewis's integral J on a reference set: the strike sum of the smile and the surface.
    public static double Integral(in Lab15Model m, double maturity, NodeSet nodes, double strike)
    {
        var forward = m.Spot * Math.Exp(m.Rate * maturity);
        var logMoneyness = Math.Log(forward / strike);
        var sum = 0.0;
        for (var j = 0; j < nodes.Abscissas.Length; j++)
        {
            var u = nodes.Abscissas[j];
            var (sin, cos) = Math.SinCos(u * logMoneyness);
            sum += nodes.Weights[j] * (cos * nodes.Values[j].Real - sin * nodes.Values[j].Imaginary) / (u * u + 0.25);
        }

        return Math.Sqrt(forward * strike) * Math.Exp(-m.Rate * maturity) / Math.PI * sum;
    }

    // The implied volatility at a strike priced on a reference set: the out-of-the-money price from
    // J, floored at max(1e-9 S0, 1000 E), inverted by BlackScholes (a shared engine routine, not
    // LAB15's). Returns NaN where the engine's estimate is undefined.
    public static double ImpliedVolatility(in Lab15Model m, double strike, double maturity, NodeSet nodes)
    {
        var integral = Integral(m, maturity, nodes, strike);
        var forward = m.Spot * Math.Exp(m.Rate * maturity);
        var (type, price) = strike <= forward
            ? (OptionType.Put, strike * Math.Exp(-m.Rate * maturity) - integral)
            : (OptionType.Call, m.Spot - integral);
        var floor = Math.Max(1e-9 * m.Spot, 1000 * nodes.TruncationBound);
        if (!(price >= floor)
            || !BlackScholes.TryImpliedVolatility(type, price, m.Spot, strike, maturity, m.Rate, out var volatility))
        {
            return double.NaN;
        }

        return volatility;
    }

    private static NodeSet Build(in Lab15Model m, double maturity, double span, double highestStrike)
    {
        var forward = m.Spot * Math.Exp(m.Rate * maturity);
        var tailScale = Math.Sqrt(forward * highestStrike) * Math.Exp(-m.Rate * maturity) / Math.PI;
        var tolerance = 1e-14 * m.Spot;
        var spread = Math.Sqrt(AverageVariance(m, maturity) * maturity);
        var width = Math.Min(span == 0 ? double.PositiveInfinity : 12 / span, 4 / spread);

        var breakpoints = new List<double> { 0.0 };
        var breakpoint = 0.5;
        var truncationBound = 0.0;
        while (true)
        {
            breakpoints.Add(breakpoint);
            var tail = tailScale * Complex.Abs(CharacteristicFunction(new Complex(breakpoint, -0.5), m, maturity))
                / breakpoint;
            if (!double.IsFinite(tail))
            {
                tail = double.PositiveInfinity;
            }

            if (tail <= tolerance)
            {
                break;
            }

            if (breakpoints.Count - 1 == 512)
            {
                truncationBound = tail;
                break;
            }

            breakpoint += Math.Min(breakpoint, width);
        }

        var panelCount = breakpoints.Count - 1;
        var nodeCount = panelCount * 16;
        var abscissas = new double[nodeCount];
        var weights = new double[nodeCount];
        var values = new Complex[nodeCount];
        for (var p = 0; p < panelCount; p++)
        {
            var start = breakpoints[p];
            var panelWidth = breakpoints[p + 1] - start;
            for (var j = 0; j < 16; j++)
            {
                var k = p * 16 + j;
                abscissas[k] = start + panelWidth * Lab15Quadrature.Nodes[j];
                weights[k] = panelWidth * Lab15Quadrature.Weights[j];
                values[k] = CharacteristicFunction(new Complex(abscissas[k], -0.5), m, maturity);
            }
        }

        return new NodeSet(abscissas, weights, values, panelCount, truncationBound, nodeCount + panelCount);
    }

    private static double AverageVariance(in Lab15Model m, double maturity)
    {
        var x = m.MeanReversion * maturity;
        return m.LongRunVariance + (m.InitialVariance - m.LongRunVariance) * (1 - Math.Exp(-x)) / x;
    }

    private static Complex Log1p(Complex q)
    {
        var x = q.Real;
        var y = q.Imaginary;
        return new Complex(0.5 * Log1p(x * (2 + x) + y * y), Math.Atan2(y, 1 + x));
    }

    private static double Log1p(double t)
    {
        var w = 1 + t;
        return w == 1 ? t : Math.Log(w) * t / (w - 1);
    }
}
