using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// LAB11, "Dupire and local volatility" (path <c>/labs/dupire-and-local-volatility</c>,
/// DEC-237): its identity, its random stream, its work level, its initial price and its
/// definition - parameters, presets and "Try this" experiments (spec Q-037). Volatilities are
/// fractions in the link (<c>sigma0=0.2</c> is 20 %). Every parameter always applies; there is no
/// constraint, no product limit, no size parameter and no progress bound, so a state has no
/// progress (spec Q-032).
/// </summary>
public static class Lab11
{
    /// <summary>The lab id.</summary>
    public const string Id = "lab11";

    /// <summary>The URL slug.</summary>
    public const string Slug = "dupire-and-local-volatility";

    /// <summary>The name of the quote noise stream (ENG-31); quote cell <c>(m, q)</c> is its item <c>m * 51 + q</c>.</summary>
    public const string StreamName = "noise";

    /// <summary>The progress unit: the work item. No progress is shown (spec Q-032).</summary>
    public const string ProgressUnit = "item";

    /// <summary>
    /// The work above which the page shows the work notice (ENG-63): the whole run,
    /// <see cref="Lab11Grid.WorkItems"/>, so the notice never shows.
    /// </summary>
    public const int WorkWarningLevel = Lab11Grid.WorkItems;

    /// <summary>The initial price S0, fixed (rates and dividends are zero).</summary>
    public const double InitialPrice = 100;

    /// <summary>Parameter id of the base volatility sigma0.</summary>
    public const string BaseVolatilityId = "sigma0";

    /// <summary>Parameter id of the skew s.</summary>
    public const string SkewId = "skew";

    /// <summary>Parameter id of the curvature c.</summary>
    public const string CurvatureId = "curv";

    /// <summary>Parameter id of the term slope tau.</summary>
    public const string TermSlopeId = "slope";

    /// <summary>Parameter id of the quote noise eps.</summary>
    public const string NoiseId = "noise";

    /// <summary>Parameter id of the smoothing bandwidth h.</summary>
    public const string SmoothingId = "smooth";

    /// <summary>Parameter id of the slice maturity T*.</summary>
    public const string SliceMaturityId = "tstar";

    /// <summary>Parameter id of the surface choice (<see cref="Lab11Surface"/>).</summary>
    public const string SurfaceId = "surface";

    /// <summary>LAB11's definition.</summary>
    public static LabDefinition Definition { get; } = new(
        Id,
        Slug,
        ProgressUnit,
        null,
        [
            Real(BaseVolatilityId, "sigma0", ParameterClass.Model, 0.05, 0.60, 0.20),
            Real(SkewId, "skew", ParameterClass.Model, -0.5, 0.5, -0.3),
            Real(CurvatureId, "curv", ParameterClass.Model, 0, 0.5, 0.1),
            Real(TermSlopeId, "slope", ParameterClass.Model, -0.3, 0.5, 0),
            Real(NoiseId, "noise", ParameterClass.Model, 0, 0.05, 0),
            Real(SmoothingId, "smooth", ParameterClass.Model, 0, 10, 0),
            Real(SliceMaturityId, "tstar", ParameterClass.View, 0.02, 1.98, 0.5),
            new(
                SurfaceId,
                "surface",
                ParameterKind.Choice,
                ParameterClass.View,
                0,
                4,
                (int)Lab11Surface.Recovered,
                ["local", "price", "implied", "recovered", "error"],
                null),
        ],
        [],
        [
            new Preset("flat", Model(0.20, 0, 0, 0)),
            new Preset("equity-skew", Model(0.20, -0.3, 0.1, 0)),
            new Preset("smile", Model(0.20, 0, 0.4, 0)),
            new Preset("rising-term", Model(0.20, -0.3, 0.1, 0.4)),
        ],
        [
            new TryThis(
                "try-flat-control",
                Set(
                    (BaseVolatilityId, 0.20),
                    (SkewId, 0),
                    (CurvatureId, 0),
                    (TermSlopeId, 0),
                    (NoiseId, 0),
                    (SmoothingId, 0),
                    (SurfaceId, (int)Lab11Surface.Recovered)),
                ProgressDirective.Keep),
            new TryThis(
                "try-implied-flatter",
                Set(
                    (BaseVolatilityId, 0.20),
                    (SkewId, -0.3),
                    (CurvatureId, 0.1),
                    (TermSlopeId, 0),
                    (NoiseId, 0),
                    (SmoothingId, 0),
                    (SliceMaturityId, 0.5)),
                ProgressDirective.Keep),
            new TryThis(
                "try-noise",
                Set(
                    (BaseVolatilityId, 0.20),
                    (SkewId, -0.3),
                    (CurvatureId, 0.1),
                    (TermSlopeId, 0),
                    (NoiseId, 0.01),
                    (SmoothingId, 0),
                    (SurfaceId, (int)Lab11Surface.Recovered)),
                ProgressDirective.Keep),
            new TryThis(
                "try-smoothing",
                Set(
                    (BaseVolatilityId, 0.20),
                    (SkewId, -0.3),
                    (CurvatureId, 0.1),
                    (TermSlopeId, 0),
                    (NoiseId, 0.01),
                    (SmoothingId, 4),
                    (SurfaceId, (int)Lab11Surface.Recovered)),
                ProgressDirective.Keep),
            new TryThis(
                "try-term",
                Set(
                    (BaseVolatilityId, 0.20),
                    (SkewId, -0.3),
                    (CurvatureId, 0.1),
                    (TermSlopeId, 0.4),
                    (NoiseId, 0),
                    (SmoothingId, 0),
                    (SurfaceId, (int)Lab11Surface.Local)),
                ProgressDirective.Keep),
        ]);

    private static ParameterDefinition Real(
        string id, string key, ParameterClass @class, double min, double max, double @default) =>
        new(id, key, ParameterKind.Real, @class, min, max, @default, [], null);

    // A preset sets the four model values of the local volatility family and keeps the noise,
    // the smoothing, the views and the seed (DEC-338).
    private static IReadOnlyDictionary<string, double> Model(double baseVolatility, double skew, double curvature, double termSlope) =>
        Set((BaseVolatilityId, baseVolatility), (SkewId, skew), (CurvatureId, curvature), (TermSlopeId, termSlope));

    private static IReadOnlyDictionary<string, double> Set(params (string Id, double Value)[] values) =>
        values.ToDictionary(v => v.Id, v => v.Value, StringComparer.Ordinal);
}
