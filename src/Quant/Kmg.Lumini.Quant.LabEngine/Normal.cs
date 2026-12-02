namespace Kmg.Lumini.Quant.LabEngine;

/// <summary>The standard normal distribution (ENG-33).</summary>
public static class Normal
{
    private const double Split1 = 0.425;
    private const double Split2 = 5.0;
    private const double Const1 = 0.180625;
    private const double Const2 = 1.6;

    // Cody's ANORM branch points for Cdf: the central approximation up to 0.66291, the
    // intermediate one up to sqrt(32), the asymptotic one beyond, and 0 from 40 on.
    private const double CdfSplit1 = 0.66291;
    private const double CdfSplit2 = 5.656854249492380195206754896838792314;
    private const double CdfZeroFrom = 40.0;
    private const double InverseSqrtTwoPi = 0.398942280401432677939946059934;

    /// <summary>
    /// <c>Phi^-1(p)</c> by Wichura's Algorithm AS241 (PPND16), with the coefficients of the
    /// published algorithm. The upper half is computed from <c>1 - p</c>, which is exact for
    /// every double <c>p &gt;= 0.5</c> (Sterbenz).
    /// </summary>
    /// <param name="p">A probability in the open interval (0, 1).</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="p"/> is NaN, 0, 1 or outside (0, 1).</exception>
    public static double InverseCdf(double p)
    {
        if (!(p > 0.0 && p < 1.0))
        {
            throw new ArgumentOutOfRangeException(nameof(p), p, "Must be in the open interval (0, 1).");
        }

        var q = p - 0.5;
        if (Math.Abs(q) <= Split1)
        {
            var r = Const1 - q * q;
            return q * (((((((2.5090809287301226727e+3 * r + 3.3430575583588128105e+4) * r
                           + 6.7265770927008700853e+4) * r + 4.5921953931549871457e+4) * r
                           + 1.3731693765509461125e+4) * r + 1.9715909503065514427e+3) * r
                           + 1.3314166789178437745e+2) * r + 3.3871328727963666080e+0)
                   / (((((((5.2264952788528545610e+3 * r + 2.8729085735721942674e+4) * r
                           + 3.9307895800092710610e+4) * r + 2.1213794301586595867e+4) * r
                           + 5.3941960214247511077e+3) * r + 6.8718700749205790830e+2) * r
                           + 4.2313330701600911252e+1) * r + 1.0);
        }

        var tail = q < 0.0 ? p : 1.0 - p;
        var s = Math.Sqrt(-Math.Log(tail));
        double value;
        if (s <= Split2)
        {
            s -= Const2;
            value = (((((((7.74545014278341407640e-4 * s + 2.27238449892691845833e-2) * s
                         + 2.41780725177450611770e-1) * s + 1.27045825245236838258e+0) * s
                         + 3.64784832476320460504e+0) * s + 5.76949722146069140550e+0) * s
                         + 4.63033784615654529590e+0) * s + 1.42343711074968357734e+0)
                    / (((((((1.05075007164441684324e-9 * s + 5.47593808499534494600e-4) * s
                         + 1.51986665636164571966e-2) * s + 1.48103976427480074590e-1) * s
                         + 6.89767334985100004550e-1) * s + 1.67638483018380384940e+0) * s
                         + 2.05319162663775882187e+0) * s + 1.0);
        }
        else
        {
            s -= Split2;
            value = (((((((2.01033439929228813265e-7 * s + 2.71155556874348757815e-5) * s
                         + 1.24266094738807843860e-3) * s + 2.65321895265761230930e-2) * s
                         + 2.96560571828504891230e-1) * s + 1.78482653991729133580e+0) * s
                         + 5.46378491116411436990e+0) * s + 6.65790464350110377720e+0)
                    / (((((((2.04426310338993978564e-15 * s + 1.42151175831644588870e-7) * s
                         + 1.84631831751005468180e-5) * s + 7.86869131145613259100e-4) * s
                         + 1.48753612908506148525e-2) * s + 1.36929880922735805310e-1) * s
                         + 5.99832206555887937690e-1) * s + 1.0);
        }

        return q < 0.0 ? -value : value;
    }

    /// <summary>
    /// <c>Phi(x)</c> (engine v1, spec Q-018 Domain item 1). The smaller side
    /// <c>S = min(Phi, 1 - Phi)</c> is computed on <c>a = |x|</c> by W. J. Cody's rational
    /// Chebyshev approximations (Math. Comp. 23 (1969) 631-637), with the coefficients published
    /// in ACM TOMS Algorithm 715, ANORM (1993); the code is written from that description, not
    /// from TOMS 715 or any translation of it. <c>Phi</c> is <c>S</c> for <c>x &lt; 0</c> and
    /// <c>1 - S</c> for <c>x &gt; 0</c>, so a caller wanting a small tail calls
    /// <c>Cdf(-Math.Abs(x))</c>. <c>S</c> is within relative 1e-13 wherever <c>S &gt;= 1e-300</c>
    /// (about <c>|x| &lt;= 37</c>); beyond that it is subnormal and then 0, never negative or NaN.
    /// <c>Cdf(0)</c> is exactly 0.5, <c>Cdf(+infinity)</c> 1 and <c>Cdf(-infinity)</c> 0.
    /// </summary>
    /// <param name="x">The point; any non-NaN value, infinities included.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="x"/> is NaN.</exception>
    public static double Cdf(double x)
    {
        if (double.IsNaN(x))
        {
            throw new ArgumentOutOfRangeException(nameof(x), x, "Must not be NaN.");
        }

        if (double.IsPositiveInfinity(x))
        {
            return 1.0;
        }

        if (double.IsNegativeInfinity(x))
        {
            return 0.0;
        }

        var small = SmallSide(Math.Abs(x));
        return x < 0.0 ? small : 1.0 - small;
    }

    // Cody's ANORM on a = |x| >= 0, finite: S = Phi(-a).
    private static double SmallSide(double a)
    {
        if (a <= CdfSplit1)
        {
            // S = 0.5 - a * A(a^2) / B(a^2).
            var z = a * a;
            var num = 6.5682337918207449113e-2 * z;
            var den = z;
            num = (num + 2.2352520354606839287e+0) * z;
            den = (den + 4.7202581904688241870e+1) * z;
            num = (num + 1.6102823106855587881e+2) * z;
            den = (den + 9.7609855173777669322e+2) * z;
            num = (num + 1.0676894854603709582e+3) * z;
            den = (den + 1.0260932208618978205e+4) * z;
            return 0.5 - a * (num + 1.8154981253343561249e+4) / (den + 4.5507789335026729956e+4);
        }

        // The true S(40) is about 1.5e-349, below the smallest subnormal, so 0 is the correctly
        // rounded value; the cutoff also keeps 16 a finite near double.MaxValue.
        if (a >= CdfZeroFrom)
        {
            return 0.0;
        }

        if (a <= CdfSplit2)
        {
            // S = E(a) * P(a) / Q(a).
            var num = 1.0765576773720192317e-8 * a;
            var den = a;
            num = (num + 3.9894151208813466764e-1) * a;
            den = (den + 2.2266688044328115691e+1) * a;
            num = (num + 8.8831497943883759412e+0) * a;
            den = (den + 2.3538790178262499861e+2) * a;
            num = (num + 9.3506656132177855979e+1) * a;
            den = (den + 1.5193775994075548050e+3) * a;
            num = (num + 5.9727027639480026226e+2) * a;
            den = (den + 6.4855582982667607550e+3) * a;
            num = (num + 2.4945375852903726711e+3) * a;
            den = (den + 1.8615571640885098091e+4) * a;
            num = (num + 6.8481904505362823326e+3) * a;
            den = (den + 3.4900952721145977266e+4) * a;
            num = (num + 1.1602651437647350124e+4) * a;
            den = (den + 3.8912003286093271411e+4) * a;
            return HalfSquareExp(a) * (num + 9.8427148383839780218e+3) / (den + 1.9685429676859990727e+4);
        }

        {
            // S = E(a) / a * (1 / sqrt(2 pi) - y * R(y) / T(y)), y = 1 / a^2.
            var y = 1.0 / (a * a);
            var num = 2.307344176494017303e-2 * y;
            var den = y;
            num = (num + 2.1589853405795699e-1) * y;
            den = (den + 1.28426009614491121e+0) * y;
            num = (num + 1.274011611602473639e-1) * y;
            den = (den + 4.68238212480865118e-1) * y;
            num = (num + 2.2235277870649807e-2) * y;
            den = (den + 6.59881378689285515e-2) * y;
            num = (num + 1.421619193227893466e-3) * y;
            den = (den + 3.78239633202758244e-3) * y;
            var r = y * (num + 2.9112874951168792e-5) / (den + 7.29751555083966205e-5);
            return HalfSquareExp(a) / a * (InverseSqrtTwoPi - r);
        }
    }

    // exp(-a^2 / 2), split at a rounded down to a multiple of 1/16 so the rounding of a^2 does not
    // reach the result: xs^2 is exact, and del = a^2 - xs^2 is small.
    private static double HalfSquareExp(double a)
    {
        var xs = Math.Truncate(a * 16.0) / 16.0;
        var del = (a - xs) * (a + xs);
        return Math.Exp(-xs * xs / 2.0) * Math.Exp(-del / 2.0);
    }
}
