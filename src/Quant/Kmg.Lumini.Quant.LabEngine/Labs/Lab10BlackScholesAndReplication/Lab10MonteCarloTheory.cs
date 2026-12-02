namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// LAB10's tab B theory for the current parameters (spec Q-033 Domain items 3 and 4): the
/// arbitrage-free price, the target of the Monte Carlo estimate under the simulation measure, the
/// discounted payoff's standard deviation and the convergence band (DEC-277), and the terminal
/// price's range and lognormal density. The drift <c>b</c> is <c>r</c> under Q and <c>mu</c> under
/// P; every closed form tests the diffusion predicate <c>v = sigma sqrt(T) &gt; 0</c> as computed.
/// </summary>
public sealed record Lab10MonteCarloTheory
{
    // The 99.9 % quantile of the standard normal, by the engine's own inverse CDF (DEC-275).
    private static readonly double UpperQuantile = -Normal.InverseCdf(0.001);

    private static readonly Estimate NoTimeOrVolatility = Estimate.Undefined(new NoTimeOrVolatility());

    // ln S_T is normal with mean _location and standard deviation _spread (v) when v > 0.
    private readonly double _location;
    private readonly double _spread;
    private readonly bool _hasDiffusion;

    private Lab10MonteCarloTheory(Lab10Parameters parameters)
    {
        var type = parameters.Type;
        var spot = parameters.Spot;
        var strike = parameters.Strike;
        var maturity = parameters.Maturity;
        var rate = parameters.Rate;
        var volatility = parameters.Volatility;

        Drift = parameters.Measure == Lab10Measure.P ? parameters.Drift : rate;
        Price = BlackScholes.Price(type, spot, strike, maturity, rate, volatility);
        Expected = BlackScholes.DiscountedExpectedPayoff(type, spot, strike, maturity, rate, Drift, volatility);
        PayoffStandardDeviation = Math.Sqrt(
            BlackScholes.DiscountedPayoffVariance(type, spot, strike, maturity, rate, Drift, volatility));

        _hasDiffusion = BlackScholes.HasDiffusion(maturity, volatility);
        _spread = volatility * Math.Sqrt(maturity);
        _location = Math.Log(spot) + (Drift - 0.5 * volatility * volatility) * maturity;

        var lower = Math.Exp(_location - UpperQuantile * _spread);
        var upper = Math.Exp(_location + UpperQuantile * _spread);
        if (!EdgesIncrease(lower, upper, Lab10.TerminalBinCount))
        {
            // No diffusion, or a range too narrow for 40 bins: [0.5 m, 1.5 m] around S_T = m.
            var m = spot * Math.Exp(Drift * maturity);
            lower = 0.5 * m;
            upper = 1.5 * m;
        }

        TerminalRange = (lower, upper);
    }

    /// <summary>The Black-Scholes price, under Q; it depends neither on mu nor on the measure (LAB10-2).</summary>
    public double Price { get; }

    /// <summary>
    /// The value the estimate converges to, <c>e^(-rT) E[payoff]</c> with drift <see cref="Drift"/>:
    /// <see cref="Price"/> under Q.
    /// </summary>
    public double Expected { get; }

    /// <summary>The standard deviation of the discounted payoff with drift <see cref="Drift"/>; 0 without a diffusion.</summary>
    public double PayoffStandardDeviation { get; }

    /// <summary>The drift <c>b</c> of the simulated price: <c>r</c> under Q, <c>mu</c> under P.</summary>
    public double Drift { get; }

    /// <summary>
    /// The range of the terminal price histogram, the lognormal 0.1 % and 99.9 % quantiles
    /// <c>[exp(a - q v), exp(a + q v)]</c> with <c>a = ln S0 + (b - sigma^2 / 2) T</c>; <c>[0.5 m, 1.5 m]</c>,
    /// <c>m = S0 e^(bT)</c>, when those edges do not increase strictly over 40 bins (DEC-275).
    /// </summary>
    public (double Lower, double Upper) TerminalRange { get; }

    /// <summary>The convergence band's standard error after <paramref name="n"/> paths, <c>PayoffStandardDeviation / sqrt(n)</c>.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="n"/> is below 1.</exception>
    public double StandardErrorAt(int n)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(n, 1);
        return PayoffStandardDeviation / Math.Sqrt(n);
    }

    /// <summary>
    /// The lognormal density of <c>S_T</c> at <paramref name="x"/>, 0 for <c>x &lt;= 0</c>; undefined
    /// with <see cref="LabEngine.NoTimeOrVolatility"/> without a diffusion or where it is not finite.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="x"/> is NaN.</exception>
    public Estimate TerminalDensityAt(double x)
    {
        if (double.IsNaN(x))
        {
            throw new ArgumentOutOfRangeException(nameof(x), x, "Must not be NaN.");
        }

        if (!_hasDiffusion)
        {
            return NoTimeOrVolatility;
        }

        if (x <= 0)
        {
            return Estimate.Of(0.0);
        }

        var z = (Math.Log(x) - _location) / _spread;
        var density = Math.Exp(-0.5 * z * z) / (x * _spread * Math.Sqrt(2.0 * Math.PI));
        return double.IsFinite(density) ? Estimate.Of(density) : NoTimeOrVolatility;
    }

    /// <summary>
    /// The theory of <paramref name="parameters"/> alone, with no run: equal to the theory of any
    /// run's snapshot with the same parameters.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public static Lab10MonteCarloTheory For(Lab10Parameters parameters)
    {
        Lab10MonteCarloRun.Check(parameters);
        return Of(parameters);
    }

    // The theory of valid parameters; the run builds its own here too, so both are equal by
    // construction.
    internal static Lab10MonteCarloTheory Of(Lab10Parameters parameters) => new(parameters);

    // ContinuousHistogram's own checks on (lower, upper, bins), so the histogram never throws.
    private static bool EdgesIncrease(double lower, double upper, int bins)
    {
        if (!double.IsFinite(lower) || !double.IsFinite(upper) || !(lower < upper))
        {
            return false;
        }

        var range = upper - lower;
        if (!double.IsFinite(range))
        {
            return false;
        }

        var previous = lower;
        for (var i = 1; i < bins; i++)
        {
            var edge = lower + range * i / bins;
            if (!(edge > previous))
            {
                return false;
            }

            previous = edge;
        }

        return upper > previous;
    }
}
