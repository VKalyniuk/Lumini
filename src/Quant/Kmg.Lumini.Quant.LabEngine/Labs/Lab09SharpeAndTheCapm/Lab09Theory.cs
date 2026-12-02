namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// LAB09's theoretical values for the current parameters (spec Q-030 Domain item 6): the model
/// values, the split of the studied asset's variance into its systematic part
/// <c>beta^2 s_x^2</c> and its idiosyncratic part <c>s_eps^2</c>, the share R^2 of the systematic
/// part, the asset's mean excess return <c>alpha + beta m_x</c>, the raw returns' intercept, the
/// Security Market Line and the ranges of the market's and the asset's excess returns.
/// </summary>
public sealed record Lab09Theory
{
    // The 99.9 % quantile of the standard normal, by the engine's own inverse CDF (ENG-52).
    private static readonly double UpperQuantile = -Normal.InverseCdf(0.001);

    private static readonly Estimate NoSpread = Estimate.Undefined(new NoSpread());

    private Lab09Theory(Lab09Parameters parameters)
    {
        MarketMean = parameters.MarketMean;
        MarketVolatility = parameters.MarketVolatility;
        Beta = parameters.Beta;
        Alpha = parameters.Alpha;
        IdiosyncraticVolatility = parameters.IdiosyncraticVolatility;
        RiskFree = parameters.RiskFree;
        SystematicVariance = Beta * Beta * MarketVolatility * MarketVolatility;
        IdiosyncraticVariance = IdiosyncraticVolatility * IdiosyncraticVolatility;
        TotalVariance = SystematicVariance + IdiosyncraticVariance;

        // Tested on the computed value: beta 0 and s_eps 0 leave no variance to share.
        RSquared = TotalVariance == 0 ? NoSpread : Estimate.Of(SystematicVariance / TotalVariance);
        AssetMean = Alpha + Beta * MarketMean;
        RawIntercept = Alpha + RiskFree * (1 - Beta);

        var marketHalfWidth = UpperQuantile * MarketVolatility;
        MarketRange = (MarketMean - marketHalfWidth, MarketMean + marketHalfWidth);
        var assetHalfWidth = UpperQuantile * Math.Sqrt(TotalVariance);
        AssetRange = (AssetMean - assetHalfWidth, AssetMean + assetHalfWidth);
    }

    /// <summary>The market's mean excess return m_x.</summary>
    public double MarketMean { get; }

    /// <summary>The market's volatility s_x.</summary>
    public double MarketVolatility { get; }

    /// <summary>The studied asset's beta.</summary>
    public double Beta { get; }

    /// <summary>The studied asset's alpha.</summary>
    public double Alpha { get; }

    /// <summary>The idiosyncratic volatility s_eps.</summary>
    public double IdiosyncraticVolatility { get; }

    /// <summary>The risk-free rate R_f.</summary>
    public double RiskFree { get; }

    /// <summary>The systematic variance of the asset's excess return, <c>beta^2 s_x^2</c>.</summary>
    public double SystematicVariance { get; }

    /// <summary>The idiosyncratic variance of the asset's excess return, <c>s_eps^2</c>.</summary>
    public double IdiosyncraticVariance { get; }

    /// <summary>The variance of the asset's excess return, systematic plus idiosyncratic.</summary>
    public double TotalVariance { get; }

    /// <summary>
    /// The systematic share of the variance, <c>SystematicVariance / TotalVariance</c>; undefined
    /// with <see cref="LabEngine.NoSpread"/> when <see cref="TotalVariance"/> is 0 (beta 0 and s_eps 0).
    /// </summary>
    public Estimate RSquared { get; }

    /// <summary>The asset's mean excess return, <c>alpha + beta m_x</c>.</summary>
    public double AssetMean { get; }

    /// <summary>The intercept of the line through raw returns, <c>alpha + R_f (1 - beta)</c>.</summary>
    public double RawIntercept { get; }

    /// <summary>
    /// The range of the market's excess return, <c>m_x -+ q s_x</c>, <c>q = -Phi^-1(0.001)</c>
    /// (ENG-52); it depends on the model values only.
    /// </summary>
    public (double Lower, double Upper) MarketRange { get; }

    /// <summary>
    /// The range of the asset's excess return, <c>AssetMean -+ q sqrt(TotalVariance)</c>,
    /// <c>q = -Phi^-1(0.001)</c> (ENG-52); it depends on the model values only and has zero width at
    /// beta 0 and s_eps 0.
    /// </summary>
    public (double Lower, double Upper) AssetRange { get; }

    /// <summary>The Security Market Line's mean excess return at <paramref name="beta"/>, <c>beta m_x</c>.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="beta"/> is not finite.</exception>
    public double SmlMeanAt(double beta)
    {
        if (!double.IsFinite(beta))
        {
            throw new ArgumentOutOfRangeException(nameof(beta), beta, "Must be finite.");
        }

        return beta * MarketMean;
    }

    /// <summary>
    /// The theory of <paramref name="parameters"/> alone, with no run: equal, member by member, to
    /// the theory of any run's snapshot with the same parameters.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public static Lab09Theory For(Lab09Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var violations = Lab09.Definition.Violations(parameters.ToValues());
        if (violations.Count > 0)
        {
            throw new ArgumentException(
                $"LAB09 parameter values are not valid: {string.Join(", ", violations)}.", nameof(parameters));
        }

        return Of(parameters);
    }

    // The theory of valid parameters; the run builds its own here too, so both are equal by
    // construction.
    internal static Lab09Theory Of(Lab09Parameters parameters) => new(parameters);
}
