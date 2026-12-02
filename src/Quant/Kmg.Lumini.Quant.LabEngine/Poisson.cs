namespace Kmg.Lumini.Quant.LabEngine;

/// <summary>
/// The Poisson distribution's inverse CDF (ENG-34, engine v1 items 8 and 9). The CDF table is
/// built once per instance and spans <c>0..xmax</c>, where <c>xmax</c> is the first <c>x</c>
/// above the mode <c>floor(rate)</c> with <c>pmf(x) &lt; 2^-60</c>.
/// </summary>
public sealed class Poisson
{
    /// <summary>The engine limit on <c>rate</c>.</summary>
    internal const double MaxRate = 100_000.0;

    // 2^-60: the pmf below which the table ends, once past the mode.
    private const double TailCutoff = 1.0 / (1UL << 60);

    // F(x) for x = 0..xmax.
    private readonly double[] _cdf;

    private readonly double _rate;
    private readonly double _logRate;

    /// <param name="rate">The mean, in (0, 100 000], finite.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="rate"/> is outside its range.</exception>
    public Poisson(double rate)
    {
        if (!(rate > 0.0 && rate <= MaxRate))
        {
            throw new ArgumentOutOfRangeException(nameof(rate), rate, "Must be in (0, 100000].");
        }

        _rate = rate;
        _logRate = Math.Log(rate);
        _cdf = BuildCdf(rate, _logRate);
        DisplayRange = (InverseCdf(DiscreteCdf.DisplayLowerQuantile), InverseCdf(DiscreteCdf.DisplayUpperQuantile));
    }

    /// <summary>
    /// The values a discrete histogram shows: <c>(Q(0.0005), Q(0.9995))</c> with <c>Q</c> this
    /// inverse CDF (ENG-52).
    /// </summary>
    public (int Lower, int Upper) DisplayRange { get; }

    /// <summary>The largest value in the table (<c>xmax</c>).</summary>
    internal int TableMax => _cdf.Length - 1;

    /// <summary>The table's raw <c>F(x)</c>, for tests.</summary>
    internal double TableCdf(int x) => _cdf[x];

    /// <summary><c>P(X = x)</c> as <c>exp(log pmf(x))</c> from log-factorials; 0 for <c>x &lt; 0</c>.</summary>
    public double Mass(int x) => x < 0 ? 0.0 : Math.Exp(LogPmf(x, _rate, _logRate));

    /// <summary>
    /// <c>P(X &lt;= x)</c>: 0 for <c>x &lt; 0</c>; the table value clamped to at most 1 inside
    /// the table; 1 at or above the table's last value (<c>xmax</c>).
    /// </summary>
    public double Cdf(int x)
    {
        if (x < 0)
        {
            return 0.0;
        }

        return x >= TableMax ? 1.0 : Math.Min(_cdf[x], 1.0);
    }

    /// <summary>The smallest <c>x</c> in <c>0..xmax</c> with <c>F(x) &gt;= u</c>; <c>xmax</c> if none (rounding in <c>F</c>).</summary>
    /// <param name="u">A uniform in the open interval (0, 1).</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="u"/> is NaN or outside (0, 1).</exception>
    public int InverseCdf(double u)
    {
        DiscreteCdf.EnsureOpenUnit(u, nameof(u));
        return DiscreteCdf.Search(_cdf, u);
    }

    // pmf(x) = exp(x ln(rate) - rate - lf(x)), accumulated from x = 0.
    private static double[] BuildCdf(double rate, double logRate)
    {
        var mode = (int)Math.Floor(rate);

        var pmf = new List<double>(mode + 64);
        for (var x = 0; ; x++)
        {
            var value = Math.Exp(LogPmf(x, rate, logRate));
            pmf.Add(value);
            if (x > mode && value < TailCutoff)
            {
                break;
            }
        }

        return DiscreteCdf.Accumulate(pmf.ToArray());
    }

    private static double LogPmf(int x, double rate, double logRate) => x * logRate - rate - LogFactorial.Of(x);
}
