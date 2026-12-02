namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// LAB12's analytic side for the current model values (spec Q-039 Domain items 1, 8 and 10): the
/// Black-Scholes call price, the Monte Carlo reference strikes, the strike and accuracy windows,
/// the log forward <c>m</c> of the characteristic function and the integrand's decay point. None
/// of it depends on the grid, the method choices, the paths or the seed.
/// </summary>
public sealed record Lab12Theory
{
    private Lab12Theory(Lab12Parameters parameters)
    {
        Spot = parameters.Spot;
        Rate = parameters.Rate;
        Volatility = parameters.Volatility;
        Maturity = parameters.Maturity;
        Window = (Lab12.WindowLow * Spot, Lab12.WindowHigh * Spot);
        AccuracyWindow = (Lab12.AccuracyLow * Spot, Lab12.AccuracyHigh * Spot);
        LogForward = Math.Log(Spot) + (Rate - 0.5 * Volatility * Volatility) * Maturity;
        DecayPoint = Math.Sqrt(2 * Math.Log(1e8) / (Volatility * Volatility * Maturity));
    }

    /// <summary>The spot S0.</summary>
    public double Spot { get; }

    /// <summary>The rate r, a fraction per year.</summary>
    public double Rate { get; }

    /// <summary>The volatility sigma, a fraction per year.</summary>
    public double Volatility { get; }

    /// <summary>The maturity T in years.</summary>
    public double Maturity { get; }

    /// <summary>
    /// The seven Monte Carlo reference strikes <c>S0 2^((s - 3) / 3)</c>, <c>s = 0..6</c>, from
    /// <c>S0 / 2</c> to <c>2 S0</c> evenly in log strike; a fresh list on every read.
    /// </summary>
    public IReadOnlyList<double> McStrikes
    {
        get
        {
            var strikes = new double[Lab12.McStrikeCount];
            for (var s = 0; s < strikes.Length; s++)
            {
                strikes[s] = Spot * Math.Pow(2.0, (s - 3) / 3.0);
            }

            return strikes;
        }
    }

    /// <summary>The strike window <c>[0.5 S0, 2 S0]</c>.</summary>
    public (double Low, double High) Window { get; }

    /// <summary>The accuracy window <c>[0.7 S0, 1.4 S0]</c> of the error readouts.</summary>
    public (double Low, double High) AccuracyWindow { get; }

    /// <summary>The log forward <c>m = ln S0 + (r - sigma^2 / 2) T</c> of the characteristic function.</summary>
    public double LogForward { get; }

    /// <summary>
    /// The frequency <c>sqrt(2 ln(1e8) / (sigma^2 T))</c> at which the Gaussian envelope
    /// <c>exp(-sigma^2 T v^2 / 2)</c> of the damped transform has fallen to 1e-8, an upper bound
    /// for the integrand's axis; <see cref="double.PositiveInfinity"/> at <c>sigma = 0</c>. A
    /// display helper, not engine-versioned.
    /// </summary>
    public double DecayPoint { get; }

    /// <summary>The Black-Scholes call price at <paramref name="strike"/> (spec Q-033).</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="strike"/> is not above 0 or not finite.</exception>
    public double CallPrice(double strike) =>
        BlackScholes.Price(OptionType.Call, Spot, strike, Maturity, Rate, Volatility);

    /// <summary>
    /// The theory of <paramref name="parameters"/> alone, with no run: equal, member by member, to
    /// the theory of any run's snapshot with the same parameters.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public static Lab12Theory For(Lab12Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var violations = Lab12.Definition.Violations(parameters.ToValues());
        if (violations.Count > 0)
        {
            throw new ArgumentException(
                $"LAB12 parameter values are not valid: {string.Join(", ", violations)}.", nameof(parameters));
        }

        return Of(parameters);
    }

    // The theory of valid parameters; the run builds its own here too, so both are equal by
    // construction.
    internal static Lab12Theory Of(Lab12Parameters parameters) => new(parameters);
}
