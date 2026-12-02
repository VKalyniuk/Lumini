using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// LAB09, "Sharpe and the CAPM" (path <c>/labs/sharpe-and-the-capm</c>, DEC-237): its identity, its
/// random streams, its work level, its significance level, the betas of the Security Market Line
/// assets and its definition - parameters, presets and "Try this" experiments (spec Q-030). Values
/// are fractions per month (<c>0.006</c> is 0.6 %, DEC-240). Every parameter always applies; there
/// is no constraint and no product limit.
/// </summary>
public static class Lab09
{
    /// <summary>The lab id.</summary>
    public const string Id = "lab09";

    /// <summary>The URL slug.</summary>
    public const string Slug = "sharpe-and-the-capm";

    /// <summary>The name of the market stream (ENG-31); its item 0 draws the market shocks.</summary>
    public const string MarketStreamName = "market";

    /// <summary>
    /// The name of the asset stream (ENG-31); item 0 draws the studied asset's shocks and items
    /// <c>1..5</c> those of the Security Market Line assets, in <see cref="SmlBetas"/> order.
    /// </summary>
    public const string AssetStreamName = "asset";

    /// <summary>The progress unit: the period (a month).</summary>
    public const string ProgressUnit = "period";

    /// <summary>
    /// The number of periods <c>n</c> above which the page shows the work notice (ENG-63): N* = 2 000,
    /// the largest <c>n</c>, so the notice is unreachable. Measured at x6 (Release publish, Production,
    /// median of 3, spec Q-031) both 2 000 cases pass ENG-61's 500 ms: the n flick 3 -> 2 000 reaches
    /// its final draw in 299 ms and a seed change at n = 2 000 in 410 ms; no curated item sets <c>n</c>
    /// above it (DEC-56).
    /// </summary>
    public const int WorkWarningLevel = 2_000;

    /// <summary>The level of the two-sided Student t test of the alpha estimate.</summary>
    public const double SignificanceLevel = 0.05;

    /// <summary>Parameter id of the market's mean excess return m_x.</summary>
    public const string MarketMeanId = "mx";

    /// <summary>Parameter id of the market's volatility s_x.</summary>
    public const string MarketVolatilityId = "sx";

    /// <summary>Parameter id of the studied asset's beta.</summary>
    public const string BetaId = "beta";

    /// <summary>Parameter id of the studied asset's alpha.</summary>
    public const string AlphaId = "alpha";

    /// <summary>Parameter id of the idiosyncratic volatility s_eps.</summary>
    public const string IdiosyncraticVolatilityId = "se";

    /// <summary>Parameter id of the risk-free rate R_f.</summary>
    public const string RiskFreeId = "rf";

    /// <summary>Parameter id of the number of periods n, the size for progress.</summary>
    public const string PeriodsId = "n";

    /// <summary>Parameter id of the raw returns view choice; choice index <see cref="Off"/> is <c>off</c>.</summary>
    public const string RawId = "raw";

    /// <summary>The choice index of <c>off</c> in the <c>raw</c> choice.</summary>
    public const int Off = 0;

    /// <summary>The choice index of <c>on</c> in the <c>raw</c> choice.</summary>
    public const int On = 1;

    /// <summary>The betas of the five Security Market Line assets, in stream item order (items <c>1..5</c>).</summary>
    public static IReadOnlyList<double> SmlBetas { get; } = [0.5, 0.8, 1.0, 1.5, 2.0];

    /// <summary>LAB09's definition.</summary>
    public static LabDefinition Definition { get; } = new(
        Id,
        Slug,
        ProgressUnit,
        PeriodsId,
        [
            Real(MarketMeanId, "mx", -0.02, 0.03, 0.006),
            Real(MarketVolatilityId, "sx", 0.01, 0.10, 0.045),
            Real(BetaId, "beta", -1, 3, 1.2),
            Real(AlphaId, "alpha", -0.02, 0.02, 0),
            Real(IdiosyncraticVolatilityId, "se", 0, 0.10, 0.05),
            Real(RiskFreeId, "rf", 0, 0.01, 0.0025),
            new(PeriodsId, "n", ParameterKind.Integer, ParameterClass.Size, 3, 2_000, 120, [], null),
            new(RawId, "raw", ParameterKind.Choice, ParameterClass.View, 0, 1, Off, ["off", "on"], null),
        ],
        [],
        [
            new Preset("typical", Asset(1.2, 0, 0.05)),
            new Preset("defensive", Asset(0.6, 0, 0.03)),
            new Preset("aggressive", Asset(1.8, 0, 0.08)),
            new Preset("index-fund", Asset(1, 0, 0)),
        ],
        [
            new TryThis(
                "try-one-year",
                Set(
                    (MarketMeanId, 0.006),
                    (MarketVolatilityId, 0.045),
                    (BetaId, 1.2),
                    (AlphaId, 0),
                    (IdiosyncraticVolatilityId, 0.05),
                    (RiskFreeId, 0.0025),
                    (PeriodsId, 12)),
                ProgressDirective.End),
            new TryThis(
                "try-noise-alpha",
                Set(
                    (MarketMeanId, 0.006),
                    (MarketVolatilityId, 0.045),
                    (BetaId, 1.2),
                    (AlphaId, 0),
                    (IdiosyncraticVolatilityId, 0.05),
                    (RiskFreeId, 0.0025),
                    (PeriodsId, 60)),
                ProgressDirective.End),
            new TryThis(
                "try-true-alpha",
                Set(
                    (MarketMeanId, 0.006),
                    (MarketVolatilityId, 0.045),
                    (BetaId, 1.2),
                    (AlphaId, 0.005),
                    (IdiosyncraticVolatilityId, 0.02),
                    (RiskFreeId, 0.0025),
                    (PeriodsId, 240)),
                ProgressDirective.End),
            new TryThis(
                "try-diversifiable",
                Set(
                    (MarketMeanId, 0.006),
                    (MarketVolatilityId, 0.045),
                    (BetaId, 1),
                    (AlphaId, 0),
                    (IdiosyncraticVolatilityId, 0.10),
                    (RiskFreeId, 0.0025),
                    (PeriodsId, 120)),
                ProgressDirective.End),
            new TryThis(
                "try-sml",
                Set(
                    (MarketMeanId, 0.006),
                    (MarketVolatilityId, 0.045),
                    (BetaId, 1.2),
                    (AlphaId, 0),
                    (IdiosyncraticVolatilityId, 0.05),
                    (RiskFreeId, 0.0025),
                    (PeriodsId, 2_000)),
                ProgressDirective.End),
        ]);

    private static ParameterDefinition Real(string id, string key, double min, double max, double @default) =>
        new(id, key, ParameterKind.Real, ParameterClass.Model, min, max, @default, [], null);

    // A preset sets the studied asset's beta, alpha and s_eps and keeps the market, R_f, n, the
    // view, the seed and progress.
    private static IReadOnlyDictionary<string, double> Asset(double beta, double alpha, double idiosyncraticVolatility) =>
        Set((BetaId, beta), (AlphaId, alpha), (IdiosyncraticVolatilityId, idiosyncraticVolatility));

    private static IReadOnlyDictionary<string, double> Set(params (string Id, double Value)[] values) =>
        values.ToDictionary(v => v.Id, v => v.Value, StringComparer.Ordinal);
}
