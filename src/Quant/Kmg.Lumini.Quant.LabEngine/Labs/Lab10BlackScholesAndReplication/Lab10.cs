using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// LAB10, "Black-Scholes and replication" (path <c>/labs/black-scholes-and-replication</c>,
/// DEC-237): its identity, its random streams, its progress units, its work level, its histogram
/// and hedge step constants and its definition - parameters, presets and "Try this" experiments
/// (spec Q-033). Rates, volatilities and the cost are fractions per year (<c>sigma=0.2</c> is
/// 20 %, DEC-278). Every tab-specific parameter applies on every tab, so a tab switch never loses
/// state (DEC-271); only <c>sigmah</c> depends on a choice (<c>hvol = own</c>). There is no
/// constraint and no product limit, and no size parameter: progress follows the tab
/// (<see cref="LabDefinition.ProgressBound"/>).
/// </summary>
public static class Lab10
{
    /// <summary>The lab id.</summary>
    public const string Id = "lab10";

    /// <summary>The URL slug.</summary>
    public const string Slug = "black-scholes-and-replication";

    /// <summary>The name of tab B's stream (ENG-31); path <c>i</c> (0-based) is its item <c>i</c>.</summary>
    public const string MonteCarloStreamName = "mc";

    /// <summary>The name of tab C's stream (ENG-31, spec Q-034).</summary>
    public const string HedgeStreamName = "hedge";

    /// <summary>The definition's progress unit: the path. Nothing reads it; each tab has its own unit.</summary>
    public const string ProgressUnit = "path";

    /// <summary>Tab B's progress unit: the path.</summary>
    public const string MonteCarloProgressUnit = "path";

    /// <summary>Tab C's progress unit: the hedge step.</summary>
    public const string HedgeProgressUnit = "step";

    /// <summary>
    /// The number of paths N on tab B above which the page shows the work notice (ENG-63): N* = 50 000,
    /// the largest N whose slowest case passes ENG-61's 500 ms. Measured at x6 (Chrome 155 headless,
    /// idle rAF 18 ms, median of 3, spec Q-035): at N = 20 000 the probes paths flick reaches its final
    /// draw in 362.1 ms, a seed change in 412.3 ms and a sigma release in 379.5 ms; at 50 000 in
    /// 489.0 / 446.0 / 416.2 ms; at 100 000 it fails with 663.5 / 635.5 / 474.1 ms. N* is above the
    /// default N and the Try this paths values, so DEC-56's lowering does not apply.
    /// </summary>
    public const int MonteCarloWorkWarningLevel = 50_000;

    /// <summary>
    /// The path-steps on tab C (M times the hedge steps) above which the page shows the work notice
    /// (ENG-63): N* = 25 200, M = 100 at T = 1 (252 steps), the largest M whose slowest case passes
    /// ENG-61's 500 ms. Measured at x6 (spec Q-036), from the last input to the final draw: at M = 500
    /// the probes hpaths flick takes 1 055.9 ms, a seed change 883.4 ms and a sigma_h release 759.7 ms
    /// (fail); at M = 200 625.4 / 622.7 / 436.2 ms (fail); at M = 100 460.5 / 443.5 / 402.9 ms (pass).
    /// N* is below the former default M of 500, so DEC-56's lowering applies: the default M and the
    /// Hedging Try this items use M = 100 (DEC-319).
    /// </summary>
    public const int HedgeWorkWarningLevel = 25_200;

    /// <summary>The number of bins of the histogram of <c>S_T</c> on tab B (DEC-275).</summary>
    public const int TerminalBinCount = 40;

    /// <summary>Parameter id of the tab choice, a view; its value is a <see cref="Lab10Tab"/>.</summary>
    public const string TabId = "tab";

    /// <summary>Parameter id of the option type choice; its value is an <see cref="OptionType"/>.</summary>
    public const string TypeId = "type";

    /// <summary>Parameter id of the spot price S0.</summary>
    public const string SpotId = "s0";

    /// <summary>Parameter id of the strike K.</summary>
    public const string StrikeId = "strike";

    /// <summary>Parameter id of the maturity T in years.</summary>
    public const string MaturityId = "maturity";

    /// <summary>Parameter id of the risk-free rate r, a fraction per year.</summary>
    public const string RateId = "rate";

    /// <summary>Parameter id of the volatility sigma, a fraction per year.</summary>
    public const string VolatilityId = "sigma";

    /// <summary>Parameter id of the real-world drift mu, a fraction per year.</summary>
    public const string DriftId = "mu";

    /// <summary>Parameter id of tab B's number of paths N, its progress bound.</summary>
    public const string PathsId = "paths";

    /// <summary>Parameter id of tab B's measure choice; its value is a <see cref="Lab10Measure"/>.</summary>
    public const string MeasureId = "measure";

    /// <summary>Parameter id of tab C's number of hedged paths M.</summary>
    public const string HedgePathsId = "hpaths";

    /// <summary>Parameter id of tab C's rebalancing choice; its value is a <see cref="Lab10Rebalancing"/>.</summary>
    public const string RebalancingId = "rebal";

    /// <summary>
    /// Parameter id of tab C's hedge volatility choice: <see cref="Same"/> hedges with sigma,
    /// <see cref="Own"/> with <see cref="HedgeVolatilityId"/>.
    /// </summary>
    public const string HedgeVolatilityChoiceId = "hvol";

    /// <summary>Parameter id of tab C's own hedge volatility sigma_h; it applies only when <c>hvol = own</c>.</summary>
    public const string HedgeVolatilityId = "sigmah";

    /// <summary>Parameter id of tab C's proportional transaction cost kappa, a fraction.</summary>
    public const string CostId = "cost";

    /// <summary>The choice index of <c>same</c> in the <c>hvol</c> choice.</summary>
    public const int Same = 0;

    /// <summary>The choice index of <c>own</c> in the <c>hvol</c> choice.</summary>
    public const int Own = 1;

    /// <summary>LAB10's definition.</summary>
    public static LabDefinition Definition { get; } = new(
        Id,
        Slug,
        ProgressUnit,
        null,
        [
            Choice(TabId, "tab", ParameterClass.View, ["price", "monte-carlo", "hedging"], (int)Lab10Tab.Price, null),
            Choice(TypeId, "type", ParameterClass.Model, ["call", "put"], (int)OptionType.Call, null),
            Real(SpotId, "s0", 10, 300, 100, null),
            Real(StrikeId, "strike", 10, 300, 100, null),
            Real(MaturityId, "maturity", 0, 3, 1, null),
            Real(RateId, "rate", -0.02, 0.10, 0.03, null),
            Real(VolatilityId, "sigma", 0, 1, 0.2, null),
            Real(DriftId, "mu", -0.20, 0.30, 0.08, null),
            Integer(PathsId, "paths", 1, 200_000, 20_000),
            Choice(MeasureId, "measure", ParameterClass.Model, ["q", "p"], (int)Lab10Measure.Q, null),
            Integer(HedgePathsId, "hpaths", 1, 2_000, 100),
            Choice(
                RebalancingId,
                "rebal",
                ParameterClass.Model,
                ["daily", "weekly", "monthly", "quarterly"],
                (int)Lab10Rebalancing.Weekly,
                null),
            Choice(HedgeVolatilityChoiceId, "hvol", ParameterClass.Model, ["same", "own"], Same, null),
            Real(HedgeVolatilityId, "sigmah", 0.01, 1, 0.2, new AppliesWhen(HedgeVolatilityChoiceId, [Own])),
            Real(CostId, "cost", 0, 0.01, 0, null),
        ],
        [],
        [
            new Preset("at-the-money", Model(OptionType.Call, 100, 100, 1, 0.03, 0.2)),
            new Preset("in-the-money", Model(OptionType.Call, 120, 100, 1, 0.03, 0.2)),
            new Preset("out-of-the-money", Model(OptionType.Call, 80, 100, 1, 0.03, 0.2)),
            new Preset("high-volatility", Model(OptionType.Call, 100, 100, 1, 0.03, 0.6)),
        ],
        [
            new TryThis("try-mu-moves-nothing", AtTheMoney(Lab10Tab.Price, (DriftId, 0.25)), ProgressDirective.Keep),
            new TryThis("try-near-expiry", AtTheMoney(Lab10Tab.Price, (MaturityId, 0.05)), ProgressDirective.Keep),
            new TryThis("try-parity", AtTheMoney(Lab10Tab.Price, (TypeId, (int)OptionType.Put)), ProgressDirective.Keep),
            new TryThis(
                "try-monte-carlo-converges",
                AtTheMoney(Lab10Tab.MonteCarlo, (PathsId, 20_000), (MeasureId, (int)Lab10Measure.Q)),
                ProgressDirective.End),
            new TryThis(
                "try-wrong-measure",
                AtTheMoney(Lab10Tab.MonteCarlo, (PathsId, 20_000), (MeasureId, (int)Lab10Measure.P), (DriftId, 0.2)),
                ProgressDirective.End),
            new TryThis(
                "try-deep-out-of-the-money",
                AtTheMoney(Lab10Tab.MonteCarlo, (StrikeId, 160), (PathsId, 20_000), (MeasureId, (int)Lab10Measure.Q)),
                ProgressDirective.End),
            new TryThis("try-hedge-weekly", HedgeWeekly(), ProgressDirective.End),
            new TryThis(
                "try-hedge-daily",
                HedgeWeekly((RebalancingId, (int)Lab10Rebalancing.Daily)),
                ProgressDirective.End),
            new TryThis(
                "try-wrong-hedge-volatility",
                HedgeWeekly((HedgeVolatilityChoiceId, Own), (HedgeVolatilityId, 0.3)),
                ProgressDirective.End),
            new TryThis(
                "try-costs",
                HedgeWeekly((RebalancingId, (int)Lab10Rebalancing.Daily), (CostId, 0.005)),
                ProgressDirective.End),
        ])
    {
        ProgressBound = static values => (Lab10Tab)(int)values[TabId] switch
        {
            Lab10Tab.MonteCarlo => (int)values[PathsId],
            Lab10Tab.Hedging when BlackScholes.HasDiffusion(values[MaturityId], values[VolatilityId])
                => HedgeSteps(values[MaturityId]),
            _ => null,
        },
    };

    /// <summary>
    /// The number of hedge steps over maturity <paramref name="maturity"/> (tab C's progress bound):
    /// <c>max(1, round(252 T))</c>, half away from zero, at most 756 within the range.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maturity"/> is not finite or not above 0.</exception>
    public static int HedgeSteps(double maturity)
    {
        if (!(maturity > 0 && double.IsFinite(maturity)))
        {
            throw new ArgumentOutOfRangeException(nameof(maturity), maturity, "Must be finite and above 0.");
        }

        return Math.Max(1, (int)Math.Round(252 * maturity, MidpointRounding.AwayFromZero));
    }

    /// <summary>The trading days between two rebalances: 1, 5, 21 or 63.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="rebalancing"/> is not a defined value.</exception>
    public static int StepsBetween(Lab10Rebalancing rebalancing) => rebalancing switch
    {
        Lab10Rebalancing.Daily => 1,
        Lab10Rebalancing.Weekly => 5,
        Lab10Rebalancing.Monthly => 21,
        Lab10Rebalancing.Quarterly => 63,
        _ => throw new ArgumentOutOfRangeException(nameof(rebalancing), rebalancing, "Not a rebalancing frequency."),
    };

    private static ParameterDefinition Real(string id, string key, double min, double max, double @default, AppliesWhen? when) =>
        new(id, key, ParameterKind.Real, ParameterClass.Model, min, max, @default, [], when);

    private static ParameterDefinition Integer(string id, string key, double min, double max, double @default) =>
        new(id, key, ParameterKind.Integer, ParameterClass.Size, min, max, @default, [], null);

    private static ParameterDefinition Choice(
        string id, string key, ParameterClass @class, string[] choices, int @default, AppliesWhen? when) =>
        new(id, key, ParameterKind.Choice, @class, 0, choices.Length - 1, @default, choices, when);

    // A preset sets the option and the market and keeps mu, the tab, the tab parameters, the
    // sizes, the seed and progress (DEC-273).
    private static IReadOnlyDictionary<string, double> Model(
        OptionType type, double spot, double strike, double maturity, double rate, double volatility) =>
        Set(ModelValues(type, spot, strike, maturity, rate, volatility));

    private static (string Id, double Value)[] ModelValues(
        OptionType type, double spot, double strike, double maturity, double rate, double volatility) =>
    [
        (TypeId, (int)type),
        (SpotId, spot),
        (StrikeId, strike),
        (MaturityId, maturity),
        (RateId, rate),
        (VolatilityId, volatility),
    ];

    // A Try this sets the tab and the at-the-money values, then its own values over them, and
    // keeps the seed (DEC-274).
    private static IReadOnlyDictionary<string, double> AtTheMoney(Lab10Tab tab, params (string Id, double Value)[] values)
    {
        var result = new Dictionary<string, double>(StringComparer.Ordinal) { [TabId] = (int)tab };
        foreach (var (id, value) in ModelValues(OptionType.Call, 100, 100, 1, 0.03, 0.2).Concat(values))
        {
            result[id] = value;
        }

        return result;
    }

    private static IReadOnlyDictionary<string, double> HedgeWeekly(params (string Id, double Value)[] values) =>
        AtTheMoney(
            Lab10Tab.Hedging,
            [
                (HedgePathsId, 100),
                (RebalancingId, (int)Lab10Rebalancing.Weekly),
                (HedgeVolatilityChoiceId, Same),
                (CostId, 0),
                .. values,
            ]);

    private static IReadOnlyDictionary<string, double> Set(params (string Id, double Value)[] values) =>
        values.ToDictionary(v => v.Id, v => v.Value, StringComparer.Ordinal);
}
