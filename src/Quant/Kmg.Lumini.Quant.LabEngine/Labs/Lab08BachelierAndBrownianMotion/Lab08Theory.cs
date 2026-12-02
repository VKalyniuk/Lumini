using Kmg.Lumini.Quant.LabEngine.Distributions;

namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// LAB08's theoretical values for the current parameters (spec Q-028 Domain item 7): at any step
/// <c>k</c> in <c>0..Steps</c>, with <c>t = k T / K</c>, the Bachelier price's mean
/// <c>S0 + nu t</c>, variance <c>sigma_abs^2 t</c>, band half width <c>BandZ sigma_abs sqrt(t)</c>
/// and share below zero; the price density, the increment density, the price histogram's range
/// and the GBM overlay's volatility and drift (DEC-208, DEC-209).
/// </summary>
public sealed record Lab08Theory
{
    // The 99.9 % quantile of the standard normal, by the engine's own inverse CDF (ENG-52).
    private static readonly double UpperQuantile = -Normal.InverseCdf(0.001);

    private static readonly NormalDistribution StandardNormal = new(0, 1);

    private static readonly Estimate NoGeometricVolatility = Estimate.Undefined(new NoGeometricVolatility());

    private Lab08Theory(Lab08Parameters parameters)
    {
        InitialPrice = parameters.InitialPrice;
        Volatility = parameters.Volatility;
        Drift = parameters.Drift;
        Horizon = parameters.Horizon;
        Steps = parameters.Steps;
        PriceRange = Envelope(InitialPrice, Volatility, Drift, Horizon);

        // The overlay is undefined for the whole state when S0 is 0 or sigma_g^2 overflows (a
        // subnormal S0): with sigma_g^2 finite no inf - inf can arise in a point (DEC-209).
        var geometricVolatility = Volatility / InitialPrice;
        if (InitialPrice == 0 || !double.IsFinite(geometricVolatility * geometricVolatility))
        {
            GbmVolatility = NoGeometricVolatility;
            GbmDrift = NoGeometricVolatility;
        }
        else
        {
            GbmVolatility = Estimate.Of(geometricVolatility);
            GbmDrift = Estimate.Of(Drift / InitialPrice);
        }
    }

    /// <summary>The initial price S0.</summary>
    public double InitialPrice { get; }

    /// <summary>The absolute volatility sigma_abs.</summary>
    public double Volatility { get; }

    /// <summary>The absolute drift nu.</summary>
    public double Drift { get; }

    /// <summary>The horizon T.</summary>
    public double Horizon { get; }

    /// <summary>The number of steps K; the theory is defined at steps <c>0..Steps</c>.</summary>
    public int Steps { get; }

    /// <summary>
    /// The range of the histogram of <c>S_k</c> (DEC-210): the envelope over <c>t</c> in
    /// <c>[0, T]</c> of <c>S0 + nu t -+ a sqrt(t)</c>, <c>a = q sigma_abs</c>,
    /// <c>q = -Phi^-1(0.001)</c>. It contains S0, depends on the model values only and is ENG-52's
    /// range of the horizon's distribution when <c>nu = 0</c>.
    /// </summary>
    public (double Lower, double Upper) PriceRange { get; }

    /// <summary>
    /// The GBM overlay's volatility <c>sigma_g = sigma_abs / S0</c>; undefined with
    /// <see cref="LabEngine.NoGeometricVolatility"/> when S0 is 0 or <c>sigma_g^2</c> is not finite.
    /// </summary>
    public Estimate GbmVolatility { get; }

    /// <summary>
    /// The GBM overlay's drift <c>mu = nu / S0</c>; undefined with
    /// <see cref="LabEngine.NoGeometricVolatility"/> exactly when <see cref="GbmVolatility"/> is.
    /// </summary>
    public Estimate GbmDrift { get; }

    /// <summary>The time at step <c>k</c>, <c>k T / K</c>, computed left to right.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="k"/> is outside <c>0..Steps</c>.</exception>
    public double TimeAt(int k)
    {
        EnsureStep(k);
        return k * Horizon / Steps;
    }

    /// <summary>The mean of <c>S_k</c>, <c>S0 + nu t</c>.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="k"/> is outside <c>0..Steps</c>.</exception>
    public double PriceMeanAt(int k) => InitialPrice + Drift * TimeAt(k);

    /// <summary>The variance of <c>S_k</c>, <c>sigma_abs^2 t</c>.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="k"/> is outside <c>0..Steps</c>.</exception>
    public double PriceVarianceAt(int k) => Volatility * Volatility * TimeAt(k);

    /// <summary>The band half width at step <c>k</c>, <c>BandZ sigma_abs sqrt(t)</c>.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="k"/> is outside <c>0..Steps</c>.</exception>
    public double BandHalfWidthAt(int k) => Lab08.BandZ * Volatility * Math.Sqrt(TimeAt(k));

    /// <summary>The variance of <c>W_k</c>, <c>t</c>.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="k"/> is outside <c>0..Steps</c>.</exception>
    public double BrownianVarianceAt(int k) => TimeAt(k);

    /// <summary>
    /// The share of paths below zero at step <c>k</c>, <c>Phi(-(S0 + nu t) / (sigma_abs sqrt(t)))</c>;
    /// 0 at <c>k = 0</c>, where every path is at <c>S0 &gt;= 0</c>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="k"/> is outside <c>0..Steps</c>.</exception>
    public double NegativeShareAt(int k)
    {
        var t = TimeAt(k);
        if (k == 0)
        {
            return 0;
        }

        return Normal.Cdf(-(InitialPrice + Drift * t) / (Volatility * Math.Sqrt(t)));
    }

    /// <summary>The density of <c>S_k</c> at <paramref name="x"/>, that of <c>N(PriceMeanAt(k), PriceVarianceAt(k))</c>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="k"/> is outside <c>1..Steps</c>, or <paramref name="x"/> is NaN.
    /// </exception>
    public double PriceDensityAt(int k, double x)
    {
        if (k < 1 || k > Steps)
        {
            throw new ArgumentOutOfRangeException(nameof(k), k, $"Must be in 1..{Steps}.");
        }

        var t = TimeAt(k);
        return new NormalDistribution(InitialPrice + Drift * t, Volatility * Math.Sqrt(t)).Density(x);
    }

    /// <summary>The standard normal density at <paramref name="z"/>, the density of every increment <c>Z_i</c>.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="z"/> is NaN.</exception>
    public static double IncrementDensity(double z) => StandardNormal.Density(z);

    /// <summary>
    /// The theory of <paramref name="parameters"/> alone, with no run: equal, member by member, to
    /// the theory of any run's snapshot with the same parameters.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public static Lab08Theory For(Lab08Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var violations = Lab08.Definition.Violations(parameters.ToValues());
        if (violations.Count > 0)
        {
            throw new ArgumentException(
                $"LAB08 parameter values are not valid: {string.Join(", ", violations)}.", nameof(parameters));
        }

        return Of(parameters);
    }

    // The theory of valid parameters; the run builds its own here too, so both are equal by
    // construction.
    internal static Lab08Theory Of(Lab08Parameters parameters) => new(parameters);

    // The envelope over t in [0, T] of S0 + nu t -+ a sqrt(t), in closed form. The upper curve
    // S0 + nu t + a sqrt(t) is increasing for nu >= 0; for nu < 0 it peaks at t* = a^2 / (4 nu^2)
    // with S0 + a^2 / (4 |nu|), unless t* >= T. The lower curve mirrors it. At nu = 0, t* is
    // infinite and both ends are at T.
    private static (double Lower, double Upper) Envelope(double initialPrice, double volatility, double drift, double horizon)
    {
        var a = UpperQuantile * volatility;
        var peak = a * a / (4 * drift * drift);
        var spread = a * Math.Sqrt(horizon);
        var upper = drift >= 0 || peak >= horizon
            ? initialPrice + drift * horizon + spread
            : initialPrice + a * a / (4 * -drift);
        var lower = drift <= 0 || peak >= horizon
            ? initialPrice + drift * horizon - spread
            : initialPrice - a * a / (4 * drift);
        return (lower, upper);
    }

    private void EnsureStep(int k)
    {
        if (k < 0 || k > Steps)
        {
            throw new ArgumentOutOfRangeException(nameof(k), k, $"Must be in 0..{Steps}.");
        }
    }
}
