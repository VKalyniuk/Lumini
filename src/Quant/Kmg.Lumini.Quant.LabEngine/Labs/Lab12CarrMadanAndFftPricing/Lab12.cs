using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// LAB12, "Carr-Madan and FFT pricing" (path <c>/labs/carr-madan-and-fft-pricing</c>, DEC-237):
/// its identity, its random stream, its work levels, its strike windows and its definition -
/// parameters, presets and "Try this" experiments (spec Q-039). Rates and volatilities are
/// fractions per year in the link (<c>sigma=0.2</c> is 20 %, DEC-278); <c>s0</c>, <c>rate</c>,
/// <c>sigma</c> and <c>maturity</c> are LAB10's keys, <c>maturity</c> from 0.05 instead of 0.
/// Every parameter always applies; there is no constraint, no product limit, no size parameter
/// and no progress bound, so a state has no progress (spec Q-032).
/// </summary>
public static class Lab12
{
    /// <summary>The lab id.</summary>
    public const string Id = "lab12";

    /// <summary>The URL slug.</summary>
    public const string Slug = "carr-madan-and-fft-pricing";

    /// <summary>The name of the Monte Carlo stream (ENG-31); path <c>i</c> (0-based) is its item <c>i</c>.</summary>
    public const string StreamName = "z";

    /// <summary>The progress unit: the path, the work item. No progress is shown (spec Q-032).</summary>
    public const string ProgressUnit = "path";

    /// <summary>
    /// The number of paths above which the page shows the work notice (ENG-63): DEC-56's floor, the
    /// default paths (DEC-379). Measured at n 12 on x6 (spec Q-043; median of 3, same-session idle
    /// rAF 32.5 ms), longest task of a model flick / a sigma release in ms: 200 000 1 241.5 / 774.5,
    /// 100 000 770.0 / 501.1, 50 000 547.9 / 350.3 - the flick above budget at 50 000 is a named
    /// residual (DEC-379).
    /// </summary>
    public const int WorkWarningLevel = 50_000;

    /// <summary>
    /// The grid exponent n above which the page shows the grid warning line (DEC-379). Measured on
    /// x6 (spec Q-043; median of 3, same-session idle rAF 32.5 ms), longest task in ms: n 14 415
    /// pass, n 15 520 fail, n 16 717 fail; the corner (50 000 paths, n 14) a flick 531 / a sigma
    /// release 405.
    /// </summary>
    public const int GridWarningExponent = 14;

    /// <summary>The number of Monte Carlo reference strikes, <c>S0 2^((s - 3) / 3)</c>, <c>s = 0..6</c>.</summary>
    public const int McStrikeCount = 7;

    /// <summary>The low end of the strike window, times S0.</summary>
    public const double WindowLow = 0.5;

    /// <summary>The high end of the strike window, times S0.</summary>
    public const double WindowHigh = 2;

    /// <summary>The low end of the accuracy window, times S0.</summary>
    public const double AccuracyLow = 0.7;

    /// <summary>The high end of the accuracy window, times S0.</summary>
    public const double AccuracyHigh = 1.4;

    /// <summary>The number of strikes <c>S0 (0.7 + 0.005 i)</c>, <c>i = 0..140</c>, of the interpolated error.</summary>
    public const int AccuracyStrikeCount = 141;

    /// <summary>Parameter id of the spot price S0.</summary>
    public const string SpotId = "s0";

    /// <summary>Parameter id of the risk-free rate r, a fraction per year.</summary>
    public const string RateId = "rate";

    /// <summary>Parameter id of the volatility sigma, a fraction per year.</summary>
    public const string VolatilityId = "sigma";

    /// <summary>Parameter id of the maturity T in years.</summary>
    public const string MaturityId = "maturity";

    /// <summary>Parameter id of the grid exponent n; the grid has <c>N = 2^n</c> nodes.</summary>
    public const string GridExponentId = "n";

    /// <summary>Parameter id of the frequency step eta.</summary>
    public const string FrequencyStepId = "eta";

    /// <summary>Parameter id of the damping a.</summary>
    public const string DampingId = "damping";

    /// <summary>Parameter id of the quadrature choice (<see cref="Lab12Quadrature"/>).</summary>
    public const string QuadratureId = "quad";

    /// <summary>Parameter id of the interpolation choice (<see cref="Lab12Interpolation"/>).</summary>
    public const string InterpolationId = "interp";

    /// <summary>Parameter id of the number of Monte Carlo paths; a size, but not the definition's size parameter.</summary>
    public const string PathsId = "paths";

    /// <summary>Parameter id of the integrand's strike K*, a multiple of S0.</summary>
    public const string IntegrandStrikeId = "kstar";

    /// <summary>The choice index of <c>simpson</c> in the <c>quad</c> choice.</summary>
    public const int Simpson = (int)Lab12Quadrature.Simpson;

    /// <summary>The choice index of <c>trapezoid</c> in the <c>quad</c> choice.</summary>
    public const int Trapezoid = (int)Lab12Quadrature.Trapezoid;

    /// <summary>The choice index of <c>cubic</c> in the <c>interp</c> choice.</summary>
    public const int Cubic = (int)Lab12Interpolation.Cubic;

    /// <summary>The choice index of <c>linear</c> in the <c>interp</c> choice.</summary>
    public const int Linear = (int)Lab12Interpolation.Linear;

    private static readonly string[] ErrorSourceIds =
        [GridExponentId, FrequencyStepId, DampingId, QuadratureId, InterpolationId, PathsId];

    private static readonly ParameterDefinition[] Parameters =
    [
        Real(SpotId, "s0", ParameterClass.Model, 10, 300, 100),
        Real(RateId, "rate", ParameterClass.Model, -0.02, 0.10, 0.03),
        Real(VolatilityId, "sigma", ParameterClass.Model, 0, 1, 0.2),
        Real(MaturityId, "maturity", ParameterClass.Model, 0.05, 3, 1),
        Integer(GridExponentId, "n", ParameterClass.Structure, 6, 16, 12),
        Real(FrequencyStepId, "eta", ParameterClass.Structure, 0.01, 1, 0.25),

        // LAB12-1: the minimum 0.1 enforces a > 0.
        Real(DampingId, "damping", ParameterClass.Model, 0.1, 5, 1.5),
        Choice(QuadratureId, "quad", ParameterClass.Structure, ["simpson", "trapezoid"], Simpson),
        Choice(InterpolationId, "interp", ParameterClass.Structure, ["cubic", "linear"], Cubic),
        Integer(PathsId, "paths", ParameterClass.Size, 1_000, 200_000, 50_000),
        Real(IntegrandStrikeId, "kstar", ParameterClass.View, 0.5, 2, 1),
    ];

    /// <summary>LAB12's definition.</summary>
    public static LabDefinition Definition { get; } = new(
        Id,
        Slug,
        ProgressUnit,
        null,
        Parameters,
        [],
        [
            new Preset("standard", Model(100, 0.03, 0.2, 1)),
            new Preset("short-dated", Model(100, 0.03, 0.2, 0.05)),
            new Preset("long-dated", Model(100, 0.03, 0.2, 3)),
            new Preset("high-volatility", Model(100, 0.03, 0.6, 1)),
        ],
        [
            new TryThis("try-coarse-grid", Standard((GridExponentId, 6)), ProgressDirective.Keep),
            new TryThis("try-coarse-frequency", Standard((FrequencyStepId, 1)), ProgressDirective.Keep),
            new TryThis("try-weak-damping", Standard((DampingId, 0.1)), ProgressDirective.Keep),
            new TryThis("try-trapezoid", Standard((QuadratureId, Trapezoid)), ProgressDirective.Keep),
            new TryThis("try-linear", Standard((InterpolationId, Linear)), ProgressDirective.Keep),
            new TryThis("try-few-paths", Standard((PathsId, 1_000)), ProgressDirective.Keep),
        ]);

    private static ParameterDefinition Real(
        string id, string key, ParameterClass @class, double min, double max, double @default) =>
        new(id, key, ParameterKind.Real, @class, min, max, @default, [], null);

    private static ParameterDefinition Integer(
        string id, string key, ParameterClass @class, double min, double max, double @default) =>
        new(id, key, ParameterKind.Integer, @class, min, max, @default, [], null);

    private static ParameterDefinition Choice(
        string id, string key, ParameterClass @class, string[] choices, int @default) =>
        new(id, key, ParameterKind.Choice, @class, 0, choices.Length - 1, @default, choices, null);

    // A preset sets the four model values and keeps the grid, the damping, the method choices,
    // the paths, kstar and the seed (spec Q-039, question 10).
    private static IReadOnlyDictionary<string, double> Model(double spot, double rate, double volatility, double maturity) =>
        Set(ModelValues(spot, rate, volatility, maturity));

    private static (string Id, double Value)[] ModelValues(double spot, double rate, double volatility, double maturity) =>
    [
        (SpotId, spot),
        (RateId, rate),
        (VolatilityId, volatility),
        (MaturityId, maturity),
    ];

    // A Try this isolates one error source (spec Q-040, DEC-377): it sets the four model values of
    // "standard", then the default of every error-source parameter, then its one listed value. It
    // does not set kstar or the seed.
    private static IReadOnlyDictionary<string, double> Standard((string Id, double Value) value) =>
        Set([
            .. ModelValues(100, 0.03, 0.2, 1),
            .. ErrorSourceIds.Where(id => id != value.Id).Select(id => (id, Parameters.Single(p => p.Id == id).Default)),
            value,
        ]);

    private static IReadOnlyDictionary<string, double> Set(params (string Id, double Value)[] values) =>
        values.ToDictionary(v => v.Id, v => v.Value, StringComparer.Ordinal);
}
