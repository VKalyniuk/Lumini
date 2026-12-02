namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// What LAB09 shows at period <c>k</c> (spec Q-030 Domain items 4 and 5), over the first <c>k</c>
/// periods: the market's and the studied asset's sample means and variances of excess returns,
/// the OLS regression of the asset on the market with its standard errors and the test of alpha,
/// the split of the asset's variance into its systematic and idiosyncratic parts, the five
/// Security Market Line assets' estimated betas and mean excess returns, and the theory. Every
/// object in it is fresh and owned by the caller; it depends only on the parameters, the seed and
/// the prefix.
/// </summary>
public sealed class Lab09Snapshot
{
    internal Lab09Snapshot(
        int progress,
        int prefix,
        int periods,
        Estimate marketMean,
        Estimate marketVariance,
        Estimate assetMean,
        Estimate assetVariance,
        Estimate beta,
        Estimate betaStandardError,
        Estimate alpha,
        Estimate alphaStandardError,
        Estimate alphaT,
        Estimate alphaPValue,
        bool? alphaSignificant,
        Estimate residualStandardError,
        Estimate rSquared,
        Estimate systematicVariance,
        Estimate idiosyncraticVariance,
        IReadOnlyList<Estimate> smlBeta,
        IReadOnlyList<Estimate> smlMean,
        Lab09Theory theory)
    {
        Progress = progress;
        Prefix = prefix;
        Periods = periods;
        MarketMean = marketMean;
        MarketVariance = marketVariance;
        AssetMean = assetMean;
        AssetVariance = assetVariance;
        Beta = beta;
        BetaStandardError = betaStandardError;
        Alpha = alpha;
        AlphaStandardError = alphaStandardError;
        AlphaT = alphaT;
        AlphaPValue = alphaPValue;
        AlphaSignificant = alphaSignificant;
        ResidualStandardError = residualStandardError;
        RSquared = rSquared;
        SystematicVariance = systematicVariance;
        IdiosyncraticVariance = idiosyncraticVariance;
        SmlBeta = smlBeta;
        SmlMean = smlMean;
        Theory = theory;
    }

    /// <summary>The progress shown, <c>k</c>: the number of periods.</summary>
    public int Progress { get; }

    /// <summary>
    /// The computed prefix every value is taken at: <see cref="Progress"/> in a final snapshot,
    /// <c>min(k, Ready)</c> in a provisional one.
    /// </summary>
    public int Prefix { get; }

    /// <summary><c>true</c> when the values are taken at fewer periods than <see cref="Progress"/>.</summary>
    public bool IsProvisional => Prefix < Progress;

    /// <summary>The run's number of periods, n.</summary>
    public int Periods { get; }

    /// <summary>The market's mean excess return; undefined, needing 1 period, at <c>k = 0</c>.</summary>
    public Estimate MarketMean { get; }

    /// <summary>
    /// The market's sample variance of excess returns (divisor <c>k - 1</c>); undefined, needing 2
    /// periods, below <c>k = 2</c>; 0 when every market shock is equal.
    /// </summary>
    public Estimate MarketVariance { get; }

    /// <summary>The studied asset's mean excess return; undefined, needing 1 period, at <c>k = 0</c>.</summary>
    public Estimate AssetMean { get; }

    /// <summary>
    /// The studied asset's sample variance of excess returns (divisor <c>k - 1</c>),
    /// <see cref="SystematicVariance"/> plus <see cref="IdiosyncraticVariance"/>; undefined, needing
    /// 2 periods, below <c>k = 2</c>, and with <see cref="LabEngine.NoSpread"/> when it is 0.
    /// </summary>
    public Estimate AssetVariance { get; }

    /// <summary>
    /// The OLS slope of the asset's excess return on the market's; undefined, needing 2 periods,
    /// below <c>k = 2</c>, and with <see cref="LabEngine.NoSpread"/> when every market shock is equal.
    /// </summary>
    public Estimate Beta { get; }

    /// <summary>The standard error of <see cref="Beta"/>; undefined, needing 3 periods, below <c>k = 3</c>.</summary>
    public Estimate BetaStandardError { get; }

    /// <summary>The OLS intercept, undefined as <see cref="Beta"/> is.</summary>
    public Estimate Alpha { get; }

    /// <summary>The standard error of <see cref="Alpha"/>; undefined, needing 3 periods, below <c>k = 3</c>.</summary>
    public Estimate AlphaStandardError { get; }

    /// <summary>
    /// The t statistic <c>Alpha / AlphaStandardError</c>; undefined with
    /// <see cref="LabEngine.NoSpread"/> when the standard error is 0.
    /// </summary>
    public Estimate AlphaT { get; }

    /// <summary>The two-sided p-value of <see cref="AlphaT"/>, Student t with <c>k - 2</c> degrees of freedom.</summary>
    public Estimate AlphaPValue { get; }

    /// <summary>
    /// <c>AlphaPValue &lt; </c><see cref="Lab09.SignificanceLevel"/>; <c>null</c> when the p-value is
    /// undefined.
    /// </summary>
    public bool? AlphaSignificant { get; }

    /// <summary>The residual standard error <c>sqrt(SSR / (k - 2))</c>; undefined, needing 3 periods, below <c>k = 3</c>.</summary>
    public Estimate ResidualStandardError { get; }

    /// <summary>
    /// The systematic share <c>SystematicVariance / AssetVariance</c>, which is R^2; undefined with
    /// <see cref="LabEngine.NoSpread"/> when the asset variance is 0.
    /// </summary>
    public Estimate RSquared { get; }

    /// <summary>The systematic part of the asset's variance, <c>Beta^2 MarketVariance</c>.</summary>
    public Estimate SystematicVariance { get; }

    /// <summary>The idiosyncratic part of the asset's variance, <c>SSR / (k - 1)</c>.</summary>
    public Estimate IdiosyncraticVariance { get; }

    /// <summary>The five Security Market Line assets' estimated betas, in <see cref="Lab09.SmlBetas"/> order.</summary>
    public IReadOnlyList<Estimate> SmlBeta { get; }

    /// <summary>The five Security Market Line assets' mean excess returns, in <see cref="Lab09.SmlBetas"/> order.</summary>
    public IReadOnlyList<Estimate> SmlMean { get; }

    /// <summary>The theoretical values for the current parameters.</summary>
    public Lab09Theory Theory { get; }
}
