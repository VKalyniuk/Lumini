using System.Numerics;

namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// LAB15's Heston model in semi-closed form (spec Q-067 Domains 1 and 2): the characteristic
/// function of <c>X = ln(S_T / F)</c> in the cancellation-free "little trap" form, the
/// <c>log(1 + q)</c> it needs, and the call price from Lewis's integral on a
/// <see cref="Lab15Nodes"/> set.
/// </summary>
internal static class Lab15Heston
{
    // A price outside its no-arbitrage interval by at most this, times S0, is rounding and is
    // clamped into it; further outside it is returned as computed (Domain 2, T3).
    private const double ClampTolerance = 1e-10;

    /// <summary>
    /// The call price at <paramref name="strike"/> and <paramref name="maturity"/> on its own
    /// <see cref="Lab15Nodes.ForStrike"/> set, and that set's truncation bound E (0 when converged).
    /// </summary>
    public static (double Price, double TruncationBound) CallPrice(in Lab15Model m, double strike, double maturity)
    {
        var nodes = Lab15Nodes.ForStrike(m, strike, maturity);
        return (CallPriceOf(m, strike, maturity, Integral(m, maturity, nodes, strike)), nodes.TruncationBound);
    }

    /// <summary>
    /// The call price at each of <paramref name="strikes"/> into <paramref name="prices"/>, all on
    /// the one set <paramref name="nodes"/> of <paramref name="m"/> and <paramref name="maturity"/>.
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="prices"/> is not as long as <paramref name="strikes"/>.</exception>
    public static void CallPrices(
        in Lab15Model m, double maturity, Lab15Nodes nodes, ReadOnlySpan<double> strikes, Span<double> prices)
    {
        if (prices.Length != strikes.Length)
        {
            throw new ArgumentException("There must be one price per strike.", nameof(prices));
        }

        for (var i = 0; i < strikes.Length; i++)
        {
            prices[i] = CallPriceOf(m, strikes[i], maturity, Integral(m, maturity, nodes, strikes[i]));
        }
    }

    /// <summary>
    /// Lewis's integral <c>J = (sqrt(F K) e^(-rT) / pi) int_0^inf Re[e^(i u ln(F/K)) phi(u - i/2)] / (u^2 + 1/4) du</c>
    /// on <paramref name="nodes"/>: the call is <c>S0 - J</c> and the put <c>K e^(-rT) - J</c>.
    /// </summary>
    public static double Integral(in Lab15Model m, double maturity, Lab15Nodes nodes, double strike)
    {
        var forward = m.Spot * Math.Exp(m.Rate * maturity);
        var logMoneyness = Math.Log(forward / strike);
        var abscissas = nodes.Abscissas;
        var weights = nodes.Weights;
        var values = nodes.Values;
        var sum = 0.0;
        for (var j = 0; j < abscissas.Length; j++)
        {
            var u = abscissas[j];
            var (sin, cos) = Math.SinCos(u * logMoneyness);
            sum += weights[j] * (cos * values[j].Real - sin * values[j].Imaginary) / (u * u + 0.25);
        }

        return Math.Sqrt(forward * strike) * Math.Exp(-m.Rate * maturity) / Math.PI * sum;
    }

    /// <summary>
    /// The call price <c>S0 - J</c> from Lewis's integral <paramref name="integral"/>, clamped into
    /// <c>[max(S0 - K e^(-rT), 0), S0]</c> only when it lies outside by at most 1e-10 S0; further
    /// outside it is returned as computed, so the caller sees it (the internal seam of Domain 2's clamp).
    /// </summary>
    public static double CallPriceOf(in Lab15Model m, double strike, double maturity, double integral)
    {
        var price = m.Spot - integral;
        var lower = Math.Max(m.Spot - strike * Math.Exp(-m.Rate * maturity), 0.0);
        var upper = m.Spot;
        var slack = ClampTolerance * m.Spot;
        if (price < lower && price >= lower - slack)
        {
            return lower;
        }

        return price > upper && price <= upper + slack ? upper : price;
    }

    /// <summary>
    /// The average expected variance over <c>[0, T]</c>,
    /// <c>v-bar = theta + (v0 - theta)(1 - e^(-kappa T)) / (kappa T)</c>.
    /// </summary>
    public static double AverageVariance(in Lab15Model m, double maturity)
    {
        var x = m.MeanReversion * maturity;
        return m.LongRunVariance + (m.InitialVariance - m.LongRunVariance) * (1 - Math.Exp(-x)) / x;
    }

    /// <summary>
    /// The characteristic function <c>phi(u) = E[e^{i u X}]</c>, <c>X = ln(S_T / F)</c>,
    /// <c>F = S0 e^{rT}</c>, for complex <paramref name="u"/>: the little-trap form (Albrecher,
    /// Mayer, Schoutens and Tistaert 2007) with <c>b - d</c> written as <c>-xi^2 a / (b + d)</c>, so
    /// no difference <c>b - d</c> is formed and <c>1 / xi^2</c> multiplies only <c>Log1p(q) = O(xi^2)</c>.
    /// Independent of S0 and r.
    /// </summary>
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

    /// <summary>
    /// <c>log(1 + q)</c> on the principal branch, accurate for small <c>|q|</c>: for <c>q = x + i y</c>,
    /// <c>(0.5 log1p(x (2 + x) + y^2), atan2(y, 1 + x))</c>.
    /// </summary>
    public static Complex Log1p(Complex q)
    {
        var x = q.Real;
        var y = q.Imaginary;
        return new Complex(0.5 * Log1p(x * (2 + x) + y * y), Math.Atan2(y, 1 + x));
    }

    /// <summary>
    /// <c>log(1 + t)</c>, accurate for small <c>|t|</c> (Goldberg 1991, Theorem 4): <c>t</c> when
    /// <c>1 + t == 1</c>, else <c>log(1 + t) t / ((1 + t) - 1)</c>.
    /// </summary>
    public static double Log1p(double t)
    {
        var w = 1 + t;
        return w == 1 ? t : Math.Log(w) * t / (w - 1);
    }
}
