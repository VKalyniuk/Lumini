using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// LAB15, "Heston and stochastic volatility" (path <c>/labs/heston-and-stochastic-volatility</c>,
/// DEC-448): its identity, its random stream, its progress unit, its smile, term and surface grid
/// sizes, the implied-volatility floors and its definition - parameters, presets and "Try this"
/// experiments (spec Q-067). Rates and variances are fractions (<c>v0=0.04</c> is a 20 %
/// volatility, DEC-452). Every parameter applies on every tab, so a tab switch never loses state
/// (DEC-271). There is no constraint and no product limit (a Feller violation is allowed,
/// DEC-452), and no size parameter: progress follows the tab (<see cref="LabDefinition.ProgressBound"/>),
/// none on the Smile tab, the paths on the Paths tab.
/// </summary>
public static class Lab15
{
    /// <summary>The lab id.</summary>
    public const string Id = "lab15";

    /// <summary>The URL slug.</summary>
    public const string Slug = "heston-and-stochastic-volatility";

    /// <summary>The name of the Paths tab's stream (ENG-31, spec Q-068).</summary>
    public const string PathsStreamName = "paths";

    /// <summary>The progress unit: the path, on the Paths tab; the Smile tab has no progress.</summary>
    public const string ProgressUnit = "path";

    /// <summary>
    /// The Paths tab's work, in path-steps (paths x <see cref="StepCount"/>), above which the page
    /// shows the work notice and fills nothing before live (ENG-63, DEC-54; spec Q-068 R1). A work
    /// level, not a product limit. Measured: 100 x 252, the median of 3 seed-change clicks at x6, cold
    /// click included, 492 ms; 200 x 252 fails (spec Q-070 *Review*, rule 7; DEC-581).
    /// </summary>
    public const int PathsWorkWarningLevel = 25_200;

    /// <summary>
    /// The default number of paths (DEC-581): the largest of 2 000, 1 000, 500, 200 and 100 whose 252
    /// steps of one year stay at or below <see cref="PathsWorkWarningLevel"/> - 100 at the measured
    /// level - so the defaults, <c>try-variance-hits-zero</c> and the presets fill before live
    /// (DEC-56); more paths is the learner's change above the level (DEC-54).
    /// </summary>
    public const int DefaultPaths =
        2_000 * DefaultStepsPerYear <= PathsWorkWarningLevel ? 2_000
        : 1_000 * DefaultStepsPerYear <= PathsWorkWarningLevel ? 1_000
        : 500 * DefaultStepsPerYear <= PathsWorkWarningLevel ? 500
        : 200 * DefaultStepsPerYear <= PathsWorkWarningLevel ? 200
        : 100;

    /// <summary>The default number of steps per year: daily.</summary>
    public const int DefaultStepsPerYear = 252;

    /// <summary>The number of paths the Paths tab draws and the run keeps in full: the first 50.</summary>
    public const int DrawnPathCount = 50;

    /// <summary>The number of bins of the Paths tab's histogram of <c>ln S_T</c>.</summary>
    public const int TerminalBinCount = 40;

    /// <summary>The number of strikes of each smile: K/S0 from 0.7 to 1.4 in steps of 1/80.</summary>
    public const int SmileStrikeCount = 57;

    /// <summary>The number of maturities of the at-the-money term structure: T j/40, j = 1..40.</summary>
    public const int TermPointCount = 40;

    /// <summary>The number of strikes of the surface: K/S0 from 0.7 to 1.4 in steps of 1/40.</summary>
    public const int SurfaceStrikeCount = 29;

    /// <summary>The number of maturities of the surface: T j/20, j = 1..20.</summary>
    public const int SurfaceMaturityCount = 20;

    /// <summary>The lowest moneyness K/S0 of the smile and the surface.</summary>
    public const double MoneynessLow = 0.7;

    /// <summary>The highest moneyness K/S0 of the smile and the surface.</summary>
    public const double MoneynessHigh = 1.4;

    /// <summary>
    /// The out-of-the-money price, times S0, below which an implied volatility is undefined (DEC-533).
    /// </summary>
    public const double ImpliedPriceFloor = 1e-9;

    /// <summary>
    /// The multiple of the pricer's truncation bound E below which an out-of-the-money price has no
    /// implied volatility (DEC-533).
    /// </summary>
    public const double TruncationFloorMultiple = 1000;

    /// <summary>Parameter id of the tab choice, a view; its value is a <see cref="Lab15Tab"/>.</summary>
    public const string TabId = "tab";

    /// <summary>Parameter id of the spot S0.</summary>
    public const string SpotId = "s0";

    /// <summary>Parameter id of the risk-free rate r, a fraction per year.</summary>
    public const string RateId = "rate";

    /// <summary>Parameter id of the initial variance v0.</summary>
    public const string InitialVarianceId = "v0";

    /// <summary>Parameter id of the long-run variance theta.</summary>
    public const string LongRunVarianceId = "theta";

    /// <summary>Parameter id of the mean reversion speed kappa.</summary>
    public const string MeanReversionId = "kappa";

    /// <summary>Parameter id of the volatility of variance xi.</summary>
    public const string VolOfVolId = "xi";

    /// <summary>Parameter id of the correlation rho of the two Brownian motions.</summary>
    public const string CorrelationId = "rho";

    /// <summary>Parameter id of the longest maturity T in years.</summary>
    public const string MaturityId = "maturity";

    /// <summary>Parameter id of the Paths tab's check moneyness K*/S0.</summary>
    public const string CheckMoneynessId = "kstar";

    /// <summary>Parameter id of the Paths tab's number of paths, its progress bound.</summary>
    public const string PathsId = "paths";

    /// <summary>Parameter id of the Paths tab's number of steps per year.</summary>
    public const string StepsId = "steps";

    /// <summary>The choice index of <c>smile</c> in the <c>tab</c> choice.</summary>
    public const int Smile = (int)Lab15Tab.Smile;

    /// <summary>The choice index of <c>paths</c> in the <c>tab</c> choice.</summary>
    public const int Paths = (int)Lab15Tab.Paths;

    // In this order, so the link writes doc 05's key order.
    private static readonly ParameterDefinition[] Parameters =
    [
        new(TabId, "tab", ParameterKind.Choice, ParameterClass.View, 0, 1, Smile, ["smile", "paths"], null),
        Real(SpotId, "s0", 10, 300, 100),
        Real(RateId, "rate", -0.02, 0.10, 0.03),
        Real(InitialVarianceId, "v0", 0.0025, 0.25, 0.04),
        Real(LongRunVarianceId, "theta", 0.0025, 0.25, 0.04),
        Real(MeanReversionId, "kappa", 0.1, 10, 2),
        Real(VolOfVolId, "xi", 0.01, 1.5, 0.3),
        Real(CorrelationId, "rho", -0.95, 0.95, -0.7),
        Real(MaturityId, "maturity", 0.1, 3, 1),
        Real(CheckMoneynessId, "kstar", 0.5, 2, 1),
        Integer(PathsId, "paths", ParameterClass.Size, 100, 20_000, DefaultPaths),
        Integer(StepsId, "steps", ParameterClass.Structure, 12, 504, DefaultStepsPerYear),
    ];

    /// <summary>LAB15's definition.</summary>
    public static LabDefinition Definition { get; } = new(
        Id,
        Slug,
        ProgressUnit,
        null,
        Parameters,
        [],
        [
            new Preset("equity-skew", VarianceProcess(0.04, 0.04, 2, 0.5, -0.7)),
            new Preset("symmetric-smile", VarianceProcess(0.04, 0.04, 2, 0.8, 0)),
            new Preset("near-black-scholes", VarianceProcess(0.04, 0.04, 2, 0.01, 0)),
            new Preset("rising-term", VarianceProcess(0.02, 0.06, 1.5, 0.4, -0.5)),
        ],
        [
            new TryThis("try-flip-skew", Standard((CorrelationId, 0.6)), ProgressDirective.Keep),
            new TryThis("try-vol-of-vol", Standard((VolOfVolId, 1.2)), ProgressDirective.Keep),
            new TryThis("try-fast-reversion", Standard((MeanReversionId, 8)), ProgressDirective.Keep),
            new TryThis("try-falling-term", Standard((InitialVarianceId, 0.09)), ProgressDirective.Keep),
            new TryThis(
                "try-black-scholes", Standard((VolOfVolId, 0.01), (CorrelationId, 0)), ProgressDirective.Keep),
            new TryThis(
                "try-variance-hits-zero",
                Standard((TabId, Paths), (VolOfVolId, 1), (MeanReversionId, 1)),
                ProgressDirective.End),
        ])
    {
        ProgressBound = static values => (int)values[TabId] == Paths ? (int)values[PathsId] : null,
    };

    /// <summary>
    /// The number of steps of every path over maturity <paramref name="maturity"/> at
    /// <paramref name="stepsPerYear"/>: <c>max(1, round(stepsPerYear T))</c>, half away from zero,
    /// at most 1 512 within the ranges (spec Q-068, *Contracts*).
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="maturity"/> is not finite or not above 0, or <paramref name="stepsPerYear"/> is below 1.
    /// </exception>
    public static int StepCount(double maturity, int stepsPerYear)
    {
        if (!(maturity > 0 && double.IsFinite(maturity)))
        {
            throw new ArgumentOutOfRangeException(nameof(maturity), maturity, "Must be finite and above 0.");
        }

        ArgumentOutOfRangeException.ThrowIfLessThan(stepsPerYear, 1);
        return Math.Max(1, (int)Math.Round(stepsPerYear * maturity, MidpointRounding.AwayFromZero));
    }

    private static ParameterDefinition Real(string id, string key, double min, double max, double @default) =>
        new(id, key, ParameterKind.Real, ParameterClass.Model, min, max, @default, [], null);

    private static ParameterDefinition Integer(
        string id, string key, ParameterClass @class, double min, double max, double @default) =>
        new(id, key, ParameterKind.Integer, @class, min, max, @default, [], null);

    // A preset sets v0, theta, kappa, xi and rho and keeps S0, r, T, the Paths tab's values, the
    // tab, the seed and progress.
    private static IReadOnlyDictionary<string, double> VarianceProcess(
        double initialVariance, double longRunVariance, double meanReversion, double volOfVol, double correlation) =>
        Set(
            (InitialVarianceId, initialVariance),
            (LongRunVarianceId, longRunVariance),
            (MeanReversionId, meanReversion),
            (VolOfVolId, volOfVol),
            (CorrelationId, correlation));

    // A Try this sets the default of every parameter, the tab smile included, then its listed
    // values; it keeps the seed.
    private static IReadOnlyDictionary<string, double> Standard(params (string Id, double Value)[] values) =>
        Set([
            .. Parameters.Where(p => values.All(v => v.Id != p.Id)).Select(p => (p.Id, p.Default)),
            .. values,
        ]);

    private static IReadOnlyDictionary<string, double> Set(params (string Id, double Value)[] values) =>
        values.ToDictionary(v => v.Id, v => v.Value, StringComparer.Ordinal);
}
