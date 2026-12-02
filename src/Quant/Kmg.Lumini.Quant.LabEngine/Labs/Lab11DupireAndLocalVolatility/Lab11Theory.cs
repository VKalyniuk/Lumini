namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// LAB11's true local volatility for the current model values (spec Q-037 Domain item 2):
/// <c>sigma_loc(t, s) = [sigma0 (1 + skew u + curv u^2)] (1 + slope t)</c>, <c>u = tanh(ln(s / 100))</c>.
/// Over the parameter ranges it lies in <c>[0.01, 2.4]</c>, bounded and strictly positive.
/// </summary>
public sealed record Lab11Theory
{
    private Lab11Theory(Lab11Parameters parameters)
    {
        BaseVolatility = parameters.BaseVolatility;
        Skew = parameters.Skew;
        Curvature = parameters.Curvature;
        TermSlope = parameters.TermSlope;
    }

    /// <summary>The base volatility sigma0.</summary>
    public double BaseVolatility { get; }

    /// <summary>The skew s.</summary>
    public double Skew { get; }

    /// <summary>The curvature c.</summary>
    public double Curvature { get; }

    /// <summary>The term slope tau.</summary>
    public double TermSlope { get; }

    /// <summary>
    /// The true local volatility at time <paramref name="t"/> and price <paramref name="s"/>,
    /// evaluated left to right as the spec writes it.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="t"/> is outside <c>[0, 2]</c> or not finite, or <paramref name="s"/> is not
    /// positive or not finite.
    /// </exception>
    public double LocalVolatility(double t, double s)
    {
        if (!double.IsFinite(t) || t < 0 || t > Lab11Grid.MaturityMax)
        {
            throw new ArgumentOutOfRangeException(nameof(t), t, $"Must be in [0, {Lab11Grid.MaturityMax}].");
        }

        if (!double.IsFinite(s) || s <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(s), s, "Must be positive and finite.");
        }

        var x = Math.Log(s / Lab11.InitialPrice);
        var u = Math.Tanh(x);
        return BaseVolatility * (1 + Skew * u + Curvature * u * u) * (1 + TermSlope * t);
    }

    /// <summary>
    /// The theory of <paramref name="parameters"/> alone, with no run: equal, member by member, to
    /// the theory of any run's snapshot with the same parameters.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public static Lab11Theory For(Lab11Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var violations = Lab11.Definition.Violations(parameters.ToValues());
        if (violations.Count > 0)
        {
            throw new ArgumentException(
                $"LAB11 parameter values are not valid: {string.Join(", ", violations)}.", nameof(parameters));
        }

        return Of(parameters);
    }

    // The theory of valid parameters; the run builds its own here too, so both are equal by
    // construction.
    internal static Lab11Theory Of(Lab11Parameters parameters) => new(parameters);
}
