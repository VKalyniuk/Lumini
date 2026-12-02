namespace Kmg.Lumini.Quant.LabEngine;

/// <summary>
/// Student's t distribution for integer degrees of freedom (engine v1, spec Q-015 Domain item 1):
/// the small side of the CDF by the incomplete-beta continued fraction (A&amp;S 26.5.8, modified
/// Lentz), the quantile by safeguarded Newton in <c>ln t</c> (rtsafe).
/// </summary>
public static class StudentT
{
    /// <summary>The largest degrees of freedom the method is specified for.</summary>
    public const int MaxDegreesOfFreedom = 2_000;

    // The modified Lentz floor for a vanishing denominator.
    private const double LentzFloor = 1e-300;
    private const double LentzTolerance = 1e-15;
    private const int LentzMaxIterations = 1_000;

    private const double NewtonTolerance = 1e-14;
    private const int NewtonMaxIterations = 60;

    /// <summary>
    /// <c>F_{t,df}(t)</c>. The smaller side <c>min(F, 1 - F)</c> is computed directly as
    /// <c>I_x(df/2, 1/2) / 2</c> with <c>x = df / (df + t^2)</c>, so <c>F</c> is <c>S</c> for
    /// <c>t &lt; 0</c> and <c>1 - S</c> for <c>t &gt; 0</c>; <c>t = 0</c> gives exactly 0.5 and
    /// <c>t = +-infinity</c> gives 1 and 0.
    /// </summary>
    /// <param name="t">The point; any non-NaN value, infinities included.</param>
    /// <param name="degreesOfFreedom">The degrees of freedom, in <c>1..MaxDegreesOfFreedom</c>.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="t"/> is NaN, or <paramref name="degreesOfFreedom"/> is outside <c>1..MaxDegreesOfFreedom</c>.</exception>
    public static double Cdf(double t, int degreesOfFreedom)
    {
        CheckDegreesOfFreedom(degreesOfFreedom);
        if (double.IsNaN(t))
        {
            throw new ArgumentOutOfRangeException(nameof(t), t, "Must not be NaN.");
        }

        if (double.IsPositiveInfinity(t))
        {
            return 1.0;
        }

        if (double.IsNegativeInfinity(t))
        {
            return 0.0;
        }

        if (t == 0.0)
        {
            return 0.5;
        }

        var small = SmallSide(Math.Abs(t), degreesOfFreedom);
        return t < 0.0 ? small : 1.0 - small;
    }

    /// <summary>
    /// The <c>t</c> with <c>Cdf(t, df) = p</c>; exactly 0 for <c>p = 0.5</c>. Works from the tail
    /// <c>min(p, 1 - p)</c> (<c>1 - p</c> is exact for <c>p &gt;= 0.5</c>, Sterbenz) and applies the
    /// sign. df 1 and 2 use their closed forms; df 3 and up solve <c>ln S(e^u) = ln tail</c> in
    /// <c>u = ln t</c> by Newton, bracketed between the normal quantile and <c>1 / (pi tail)</c>,
    /// started from the Cornish-Fisher expansion (A&amp;S 26.7.5) and falling back to bisection; after
    /// 60 iterations it returns the current bracketed iterate.
    /// </summary>
    /// <param name="p">A probability in the open interval (0, 1).</param>
    /// <param name="degreesOfFreedom">The degrees of freedom, in <c>1..MaxDegreesOfFreedom</c>.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="p"/> is NaN or outside (0, 1), or <paramref name="degreesOfFreedom"/> is outside <c>1..MaxDegreesOfFreedom</c>.</exception>
    public static double InverseCdf(double p, int degreesOfFreedom)
    {
        CheckDegreesOfFreedom(degreesOfFreedom);
        if (!(p > 0.0 && p < 1.0))
        {
            throw new ArgumentOutOfRangeException(nameof(p), p, "Must be in the open interval (0, 1).");
        }

        if (p == 0.5)
        {
            return 0.0;
        }

        var lower = p < 0.5;
        var tail = lower ? p : 1.0 - p;
        var magnitude = degreesOfFreedom switch
        {
            1 => 1.0 / Math.Tan(Math.PI * tail),
            2 => (1.0 - 2.0 * tail) / Math.Sqrt(2.0 * tail * (1.0 - tail)),
            _ => SolveTail(tail, degreesOfFreedom),
        };
        return lower ? -magnitude : magnitude;
    }

    /// <summary>
    /// <c>Gamma(k / 2) / Gamma((k - 1) / 2)</c> by the exact recurrence <c>G(2) = 1 / sqrt(pi)</c>,
    /// <c>G(k + 1) = ((k - 1) / 2) / G(k)</c> (spec Q-015 Domain item 2).
    /// </summary>
    /// <param name="k">An integer of at least 2.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="k"/> is below 2.</exception>
    internal static double GammaHalfRatio(int k)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(k, 2);

        var ratio = 1.0 / Math.Sqrt(Math.PI);
        for (var j = 2; j < k; j++)
        {
            ratio = ((j - 1) / 2.0) / ratio;
        }

        return ratio;
    }

    private static void CheckDegreesOfFreedom(int degreesOfFreedom)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(degreesOfFreedom, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(degreesOfFreedom, MaxDegreesOfFreedom);
    }

    // x = df / (df + t^2), y = 1 - x, P0 = x^(df/2) sqrt(y) and the density's (1 + t^2/df)^(-(df+1)/2),
    // each computed directly: in w = |t| / sqrt(df) for w <= 1, in v = 1 / w above, so nothing
    // overflows for a huge |t| and nothing is formed as 1 - something.
    private static (double X, double Y, double P0, double DensityPower) Geometry(double absT, int df)
    {
        var exponent = -(df + 1) / 2.0;
        var w = absT / Math.Sqrt(df);
        if (w <= 1.0)
        {
            var w2 = w * w;
            var power = Math.Pow(1.0 + w2, exponent);
            return (1.0 / (1.0 + w2), w2 / (1.0 + w2), w * power, power);
        }

        var v = Math.Sqrt(df) / absT;
        var v2 = v * v;
        var vPower = Math.Pow(1.0 + v2, exponent);
        return (v2 / (1.0 + v2), 1.0 / (1.0 + v2), Math.Pow(v, df) * vPower, Math.Pow(v, df + 1) * vPower);
    }

    // S = I_x(a, 1/2) / 2 for |t| > 0, a = df / 2; the prefactor x^a sqrt(y) / B(a, 1/2) is
    // P0 * G(df + 1) / sqrt(pi). The fraction is evaluated where it converges fast.
    private static double SmallSide(double absT, int df)
    {
        var a = df / 2.0;
        var (x, y, p0, _) = Geometry(absT, df);
        var prefactor = p0 * GammaHalfRatio(df + 1) / Math.Sqrt(Math.PI);
        if (x < (a + 1.0) / (a + 2.5))
        {
            return prefactor * ContinuedFraction(a, 0.5, x) / (2.0 * a);
        }

        return (1.0 - prefactor * ContinuedFraction(0.5, a, y) / 0.5) / 2.0;
    }

    private static double Density(double absT, int df)
    {
        var (_, _, _, power) = Geometry(absT, df);
        return GammaHalfRatio(df + 1) / Math.Sqrt(df * Math.PI) * power;
    }

    // The continued fraction of I_z(p, q) (A&S 26.5.8) by the modified Lentz method; I_z(p, q) is
    // z^p (1 - z)^q / (p B(p, q)) times this value.
    private static double ContinuedFraction(double p, double q, double z)
    {
        var qab = p + q;
        var qap = p + 1.0;
        var qam = p - 1.0;
        var c = 1.0;
        var d = Floor(1.0 - qab * z / qap);
        d = 1.0 / d;
        var h = d;
        for (var m = 1; m <= LentzMaxIterations; m++)
        {
            var m2 = 2 * m;
            var even = m * (q - m) * z / ((qam + m2) * (p + m2));
            d = 1.0 / Floor(1.0 + even * d);
            c = Floor(1.0 + even / c);
            h *= d * c;

            var odd = -(p + m) * (qab + m) * z / ((p + m2) * (qap + m2));
            d = 1.0 / Floor(1.0 + odd * d);
            c = Floor(1.0 + odd / c);
            var delta = d * c;
            h *= delta;
            if (Math.Abs(delta - 1.0) <= LentzTolerance)
            {
                break;
            }
        }

        return h;
    }

    private static double Floor(double value) => Math.Abs(value) < LentzFloor ? LentzFloor : value;

    // Solves S(e^u) = tail for df >= 3 by rtsafe in u = ln t (Numerical Recipes 9.4).
    private static double SolveTail(double tail, int df)
    {
        var z = -Normal.InverseCdf(tail);
        var low = Math.Log(z);
        var high = -Math.Log(Math.PI) - Math.Log(tail);
        var logTail = Math.Log(tail);

        var u = Math.Clamp(Math.Log(CornishFisher(z, df)), low, high);
        var stepBeforeLast = high - low;
        var lastStep = stepBeforeLast;
        for (var iteration = 0; iteration < NewtonMaxIterations; iteration++)
        {
            var t = Math.Exp(u);
            var small = SmallSide(t, df);
            var g = Math.Log(small) - logTail;
            if (g > 0.0)
            {
                low = u;
            }
            else if (g < 0.0)
            {
                high = u;
            }
            else
            {
                return t;
            }

            // The Newton step in u for g(u) = ln S(e^u) - ln tail, whose derivative is -t f / S.
            var du = g * small / (t * Density(t, df));
            var next = u + du;
            if (!double.IsFinite(du) || !(next >= low && next <= high)
                || Math.Abs(du) > Math.Abs(stepBeforeLast) / 2.0)
            {
                stepBeforeLast = lastStep;
                lastStep = (high - low) / 2.0;
                next = low + lastStep;
                du = next - u;
            }
            else
            {
                stepBeforeLast = lastStep;
                lastStep = du;
            }

            u = next;
            if (Math.Abs(du) <= NewtonTolerance || high - low < NewtonTolerance)
            {
                break;
            }
        }

        return Math.Exp(u);
    }

    // A&S 26.7.5: the t quantile about the normal quantile z, to the 1/df^4 term.
    private static double CornishFisher(double z, int df)
    {
        var z2 = z * z;
        var z3 = z2 * z;
        var z5 = z3 * z2;
        var z7 = z5 * z2;
        var z9 = z7 * z2;
        var g1 = (z3 + z) / 4.0;
        var g2 = (5.0 * z5 + 16.0 * z3 + 3.0 * z) / 96.0;
        var g3 = (3.0 * z7 + 19.0 * z5 + 17.0 * z3 - 15.0 * z) / 384.0;
        var g4 = (79.0 * z9 + 776.0 * z7 + 1482.0 * z5 - 1920.0 * z3 - 945.0 * z) / 92160.0;
        double n = df;
        return z + g1 / n + g2 / (n * n) + g3 / (n * n * n) + g4 / (n * n * n * n);
    }
}
