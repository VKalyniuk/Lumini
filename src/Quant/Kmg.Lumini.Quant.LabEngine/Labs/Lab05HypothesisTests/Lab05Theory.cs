namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// LAB05's theoretical values for the current parameters (spec Q-018 Domain item 10): the two-sided
/// z test's critical value <c>z_(1-alpha/2)</c>, the standardised effect
/// <c>Delta = sqrt(n) (mu - mu0) / sigma</c>, the power <c>Phi(-c + Delta) + Phi(-c - Delta)</c>, the
/// expected rejection rate (alpha under H0, the power otherwise), the expected family rate
/// <c>1 - (1 - rate)^m</c>, and the power at any mu.
/// </summary>
public sealed record Lab05Theory
{
    private readonly double _mu0;
    private readonly double _sigma;
    private readonly int _observations;

    private Lab05Theory(Lab05Parameters parameters)
    {
        _mu0 = parameters.Mu0;
        _sigma = parameters.Sigma;
        _observations = parameters.Observations;

        Alpha = parameters.Alpha;
        CriticalValue = -Normal.InverseCdf(parameters.Alpha / 2);
        Delta = DeltaAt(parameters.Mu);
        IsNullTrue = parameters.Mu == parameters.Mu0;
        Power = PowerOf(CriticalValue, Delta);
        ExpectedRejectionRate = IsNullTrue ? Alpha : Power;
        ExpectedFamilyRate = 1 - Math.Pow(1 - ExpectedRejectionRate, parameters.FamilySize);
    }

    /// <summary>The significance level alpha, as a fraction.</summary>
    public double Alpha { get; }

    /// <summary>The critical value <c>z_(1-alpha/2) = -Phi^-1(alpha / 2)</c>; a test rejects when <c>|Z| &gt; CriticalValue</c>.</summary>
    public double CriticalValue { get; }

    /// <summary>The standardised effect <c>Delta = sqrt(n) (mu - mu0) / sigma</c>, the mean of Z.</summary>
    public double Delta { get; }

    /// <summary>Whether the null hypothesis holds: <c>mu == mu0</c>.</summary>
    public bool IsNullTrue { get; }

    /// <summary>The power <c>Phi(-c + Delta) + Phi(-c - Delta)</c>; alpha up to rounding when <c>mu == mu0</c>.</summary>
    public double Power { get; }

    /// <summary>The expected rejection rate: <see cref="Alpha"/> when the null holds, <see cref="Power"/> otherwise.</summary>
    public double ExpectedRejectionRate { get; }

    /// <summary>The expected share of families of m independent tests with at least one rejection, <c>1 - (1 - rate)^m</c>.</summary>
    public double ExpectedFamilyRate { get; }

    /// <summary>
    /// The power at the true mean <paramref name="mu"/>, with this theory's mu0, sigma, n and alpha;
    /// <c>PowerAt(parameters.Mu)</c> equals <see cref="Power"/> bitwise.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="mu"/> is NaN or an infinity.</exception>
    public double PowerAt(double mu)
    {
        if (!double.IsFinite(mu))
        {
            throw new ArgumentOutOfRangeException(nameof(mu), mu, "Must be finite.");
        }

        return PowerOf(CriticalValue, DeltaAt(mu));
    }

    /// <summary>
    /// The theory of <paramref name="parameters"/> alone, with no run: equal to the theory of any
    /// run's snapshot with the same parameters.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public static Lab05Theory For(Lab05Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var violations = Lab05.Definition.Violations(parameters.ToValues());
        if (violations.Count > 0)
        {
            throw new ArgumentException(
                $"LAB05 parameter values are not valid: {string.Join(", ", violations)}.", nameof(parameters));
        }

        return Of(parameters);
    }

    // The theory of valid parameters; the run builds its own here too, so both are equal by
    // construction.
    internal static Lab05Theory Of(Lab05Parameters parameters) => new(parameters);

    // The one Delta expression (spec Q-018 Domain item 3), shared by the theory and PowerAt.
    private double DeltaAt(double mu) => Math.Sqrt(_observations) * (mu - _mu0) / _sigma;

    private static double PowerOf(double criticalValue, double delta) =>
        Normal.Cdf(-criticalValue + delta) + Normal.Cdf(-criticalValue - delta);
}
