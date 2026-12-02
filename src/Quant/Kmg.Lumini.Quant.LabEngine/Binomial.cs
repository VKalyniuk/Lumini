namespace Kmg.Lumini.Quant.LabEngine;

/// <summary>
/// The binomial distribution's inverse CDF (ENG-34, engine v1 items 8 and 9). The CDF table is
/// built once per instance; a degenerate distribution (no trials, or probability 0 or 1) has
/// no table and is exact.
/// </summary>
public sealed class Binomial
{
    /// <summary>The engine limit on <c>trials</c>.</summary>
    internal const int MaxTrials = 100_000;

    // F(x) for x = 0..trials; null for a degenerate distribution.
    private readonly double[]? _cdf;

    // The only value of a degenerate distribution.
    private readonly int _degenerateValue;

    private readonly int _trials;

    // ln p, ln(1 - p) and ln(trials!) for the pmf; unused by a degenerate distribution.
    private readonly double _logP;
    private readonly double _logQ;
    private readonly double _logFactorialTrials;

    /// <param name="trials">The number of trials, 0..100 000.</param>
    /// <param name="probability">The success probability in [0, 1], not NaN.</param>
    /// <exception cref="ArgumentOutOfRangeException">An argument is outside its range.</exception>
    public Binomial(int trials, double probability)
    {
        if (trials < 0 || trials > MaxTrials)
        {
            throw new ArgumentOutOfRangeException(nameof(trials), trials, "Must be in 0..100000.");
        }

        if (!(probability >= 0.0 && probability <= 1.0))
        {
            throw new ArgumentOutOfRangeException(nameof(probability), probability, "Must be in [0, 1].");
        }

        _trials = trials;
        if (trials == 0 || probability == 0.0)
        {
            _degenerateValue = 0;
        }
        else if (probability == 1.0)
        {
            _degenerateValue = trials;
        }
        else
        {
            _logP = Math.Log(probability);
            _logQ = Math.Log(1.0 - probability);
            _logFactorialTrials = LogFactorial.Of(trials);
            _cdf = BuildCdf(trials, _logP, _logQ, _logFactorialTrials);
        }

        DisplayRange = (InverseCdf(DiscreteCdf.DisplayLowerQuantile), InverseCdf(DiscreteCdf.DisplayUpperQuantile));
    }

    /// <summary>
    /// The values a discrete histogram shows: <c>(Q(0.0005), Q(0.9995))</c> with <c>Q</c> this
    /// inverse CDF (ENG-52). A degenerate distribution gives its one value.
    /// </summary>
    public (int Lower, int Upper) DisplayRange { get; }

    /// <summary>The table's raw <c>F(x)</c>, for tests; a degenerate distribution has no table.</summary>
    internal double TableCdf(int x) => _cdf![x];

    /// <summary>
    /// <c>P(X = x)</c> as <c>exp(log pmf(x))</c> from log-factorials; 0 outside <c>0..trials</c>.
    /// A degenerate distribution has mass exactly 1 at its one value and 0 elsewhere.
    /// </summary>
    public double Mass(int x)
    {
        if (_cdf is null)
        {
            return x == _degenerateValue ? 1.0 : 0.0;
        }

        return x < 0 || x > _trials ? 0.0 : Math.Exp(LogPmf(x, _trials, _logP, _logQ, _logFactorialTrials));
    }

    /// <summary>
    /// <c>P(X &lt;= x)</c>: 0 for <c>x &lt; 0</c>; the table value clamped to at most 1 inside
    /// the table; 1 at or above the table's last value (<c>trials</c>). A degenerate
    /// distribution is 0 below its one value and 1 at or above it; no table is read.
    /// </summary>
    public double Cdf(int x)
    {
        if (_cdf is null)
        {
            return x < _degenerateValue ? 0.0 : 1.0;
        }

        if (x < 0)
        {
            return 0.0;
        }

        return x >= _cdf.Length - 1 ? 1.0 : Math.Min(_cdf[x], 1.0);
    }

    /// <summary>The smallest <c>x</c> in <c>0..trials</c> with <c>F(x) &gt;= u</c>; <c>trials</c> if none (rounding in <c>F</c>).</summary>
    /// <param name="u">A uniform in the open interval (0, 1).</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="u"/> is NaN or outside (0, 1).</exception>
    public int InverseCdf(double u)
    {
        DiscreteCdf.EnsureOpenUnit(u, nameof(u));
        return _cdf is null ? _degenerateValue : DiscreteCdf.Search(_cdf, u);
    }

    // pmf(x) = exp(lf(m) - lf(x) - lf(m - x) + x ln p + (m - x) ln(1 - p)), accumulated from x = 0.
    private static double[] BuildCdf(int trials, double logP, double logQ, double logFactorialTrials)
    {
        var table = new double[trials + 1];
        for (var x = 0; x <= trials; x++)
        {
            table[x] = Math.Exp(LogPmf(x, trials, logP, logQ, logFactorialTrials));
        }

        return DiscreteCdf.Accumulate(table);
    }

    private static double LogPmf(int x, int trials, double logP, double logQ, double logFactorialTrials) =>
        logFactorialTrials - LogFactorial.Of(x) - LogFactorial.Of(trials - x)
        + x * logP + (trials - x) * logQ;
}
