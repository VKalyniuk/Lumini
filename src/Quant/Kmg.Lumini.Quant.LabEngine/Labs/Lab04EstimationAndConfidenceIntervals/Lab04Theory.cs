namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// LAB04's theoretical values for the current parameters (spec Q-015 Domain item 8): the interval's
/// quantile and its true coverage for the chosen method, the expected interval width
/// <c>2 q sigma c4(n) / sqrt(n)</c>, and the expectations of the two variance estimators.
/// </summary>
/// <param name="Quantile">The interval's quantile q: of <c>t_{n-1}</c> for t, of the standard normal for naive z.</param>
/// <param name="Coverage">The true coverage: <c>1 - alpha</c> for t, <c>2 F_{t,n-1}(q) - 1</c> for naive z.</param>
/// <param name="ExpectedWidth">The expected interval width, <c>2 q sigma c4(n) / sqrt(n)</c>.</param>
/// <param name="C4">The bias factor <c>c4(n) = E[s] / sigma</c>.</param>
/// <param name="Variance">The true variance, <c>sigma^2</c>, the expectation of <c>s^2_(n-1)</c>.</param>
/// <param name="ExpectedBiasedVariance">The expectation of <c>s^2_n</c>, <c>(n - 1) sigma^2 / n</c>.</param>
public sealed record Lab04Theory(
    double Quantile,
    double Coverage,
    double ExpectedWidth,
    double C4,
    double Variance,
    double ExpectedBiasedVariance)
{
    /// <summary>
    /// The theory of <paramref name="parameters"/> alone, with no run: equal to the theory of any
    /// run's snapshot with the same parameters.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public static Lab04Theory For(Lab04Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var violations = Lab04.Definition.Violations(parameters.ToValues());
        if (violations.Count > 0)
        {
            throw new ArgumentException(
                $"LAB04 parameter values are not valid: {string.Join(", ", violations)}.", nameof(parameters));
        }

        return Of(parameters);
    }

    // The theory of valid parameters; the run builds its own here too, so both are equal by
    // construction.
    internal static Lab04Theory Of(Lab04Parameters parameters)
    {
        var n = parameters.Observations;
        var sigma = parameters.Sigma;
        var upper = 1 - (1 - parameters.Confidence) / 2;
        var zq = Normal.InverseCdf(upper);

        double quantile, coverage;
        if (parameters.Method == Lab04Method.StudentT)
        {
            quantile = StudentT.InverseCdf(upper, n - 1);
            coverage = parameters.Confidence;
        }
        else
        {
            quantile = zq;
            coverage = 2 * StudentT.Cdf(zq, n - 1) - 1;
        }

        var c4 = C4Of(n);
        var variance = sigma * sigma;
        return new Lab04Theory(
            quantile,
            coverage,
            2 * quantile * sigma * c4 / Math.Sqrt(n),
            c4,
            variance,
            (n - 1) * variance / n);
    }

    // c4(n) = sqrt(2 / (n - 1)) Gamma(n / 2) / Gamma((n - 1) / 2), for n >= 2 (spec Q-015 Domain item 2).
    internal static double C4Of(int n) => Math.Sqrt(2.0 / (n - 1)) * StudentT.GammaHalfRatio(n);
}
