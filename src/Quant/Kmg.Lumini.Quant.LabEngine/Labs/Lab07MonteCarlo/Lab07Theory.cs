namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// LAB07's theoretical values for the current parameters (spec Q-023 Domain item 8): pi, the
/// per-point variances of both estimators, the selected one, and the standard error
/// <c>sqrt(v / k)</c> of <c>pi-hat</c> after k points.
/// </summary>
public sealed record Lab07Theory
{
    /// <summary>The per-point variance of the hit-or-miss term <c>4 1{hit}</c>: <c>pi (4 - pi)</c>, about 2.696766.</summary>
    public const double HitVariance = Math.PI * (4 - Math.PI);

    /// <summary>The per-point variance of the mean-value height <c>4 sqrt(1 - U^2)</c>: <c>32 / 3 - pi^2</c>, about 0.797062.</summary>
    public const double MeanValueVariance = 32.0 / 3 - Math.PI * Math.PI;

    private Lab07Theory(Lab07Estimator estimator)
    {
        Estimator = estimator;
        VariancePerPoint = estimator == Lab07Estimator.MeanValue ? MeanValueVariance : HitVariance;
    }

    /// <summary>The selected estimator.</summary>
    public Lab07Estimator Estimator { get; }

    /// <summary>The value estimated, <see cref="Math.PI"/>.</summary>
    public double Pi => Math.PI;

    /// <summary>The selected estimator's per-point variance: <see cref="HitVariance"/> or <see cref="MeanValueVariance"/>.</summary>
    public double VariancePerPoint { get; }

    /// <summary>
    /// The standard error of <c>pi-hat</c> after <paramref name="k"/> points, <c>sqrt(VariancePerPoint / k)</c>
    /// for <c>k &gt;= 1</c>; undefined, needing one observation, at <c>k = 0</c>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="k"/> is negative.</exception>
    public Estimate StandardErrorAt(int k)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(k);
        return k == 0
            ? Estimate.Undefined(new NeedsAtLeastObservations(1))
            : Estimate.Of(Math.Sqrt(VariancePerPoint / k));
    }

    /// <summary>
    /// The theory of <paramref name="parameters"/> alone, with no run: equal to the theory of any
    /// run's snapshot with the same parameters.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public static Lab07Theory For(Lab07Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var violations = Lab07.Definition.Violations(parameters.ToValues());
        if (violations.Count > 0)
        {
            throw new ArgumentException(
                $"LAB07 parameter values are not valid: {string.Join(", ", violations)}.", nameof(parameters));
        }

        return Of(parameters);
    }

    // The theory of valid parameters; the run builds its own here too, so both are equal by
    // construction.
    internal static Lab07Theory Of(Lab07Parameters parameters) => new(parameters.Estimator);
}
