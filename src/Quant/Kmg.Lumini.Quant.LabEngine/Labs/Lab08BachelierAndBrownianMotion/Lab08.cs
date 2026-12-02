using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// LAB08, "Bachelier and Brownian motion" (path <c>/labs/bachelier-and-brownian-motion</c>,
/// DEC-206): its identity, its random stream, its work level, its band and histogram constants and
/// its definition - parameters, presets and "Try this" experiments (spec Q-028). Every parameter
/// always applies; there is no constraint and no product limit (<c>1 000 x 5 000</c> is the
/// 5 M ceiling).
/// </summary>
public static class Lab08
{
    /// <summary>The lab id.</summary>
    public const string Id = "lab08";

    /// <summary>The URL slug.</summary>
    public const string Slug = "bachelier-and-brownian-motion";

    /// <summary>The name of the increment stream (ENG-31); path <c>j</c> (0-based) is its item <c>j</c>.</summary>
    public const string StreamName = "z";

    /// <summary>The progress unit: the step, across all paths.</summary>
    public const string ProgressUnit = "step";

    /// <summary>
    /// The total work <c>K x M</c>, in steps, above which the page shows the work notice (ENG-63):
    /// N* = 100 000, R1's floor. At x6 the 250 000 probe failed (the paths flick 1 055 ms, the seed
    /// 880 ms, the shrink 390 ms) and the 100 000 probe failed (the flick 567 ms, the seed 644 ms,
    /// the shrink 504 ms) before the levers of spec Q-029, item 20. No curated item sets
    /// <c>K x M</c> above it, and the defaults are at it (DEC-206, DEC-232).
    /// </summary>
    public const int WorkWarningLevel = 100_000;

    /// <summary>The multiple of the theoretical standard deviation for the band around the mean.</summary>
    public const double BandZ = 2;

    /// <summary>The number of bins of the histogram of <c>S_k</c> over the price range (DEC-210).</summary>
    public const int PriceBinCount = 40;

    /// <summary>The number of bins of the increment histogram over <c>[-IncrementRange, IncrementRange]</c> (DEC-210).</summary>
    public const int IncrementBinCount = 40;

    /// <summary>The half width of the increment histogram's range: its bins lie on <c>[-4, 4]</c>.</summary>
    public const double IncrementRange = 4;

    /// <summary>Parameter id of the initial price S0.</summary>
    public const string InitialPriceId = "s0";

    /// <summary>Parameter id of the absolute volatility sigma_abs.</summary>
    public const string VolatilityId = "sigma";

    /// <summary>Parameter id of the absolute drift nu.</summary>
    public const string DriftId = "nu";

    /// <summary>Parameter id of the horizon T.</summary>
    public const string HorizonId = "horizon";

    /// <summary>Parameter id of the number of steps K, the size for progress.</summary>
    public const string StepsId = "steps";

    /// <summary>Parameter id of the number of paths M.</summary>
    public const string PathsId = "paths";

    /// <summary>Parameter id of the GBM overlay choice; choice index <see cref="Off"/> is <c>off</c>.</summary>
    public const string GbmId = "gbm";

    /// <summary>Parameter id of the increments view choice; choice index <see cref="Off"/> is <c>off</c>.</summary>
    public const string IncrementsId = "incr";

    /// <summary>The choice index of <c>off</c> in the <c>gbm</c> and <c>incr</c> choices.</summary>
    public const int Off = 0;

    /// <summary>The choice index of <c>on</c> in the <c>gbm</c> and <c>incr</c> choices.</summary>
    public const int On = 1;

    /// <summary>LAB08's definition.</summary>
    public static LabDefinition Definition { get; } = new(
        Id,
        Slug,
        ProgressUnit,
        StepsId,
        [
            Real(InitialPriceId, "s0", 0, 200, 100),
            Real(VolatilityId, "sigma", 0.5, 50, 20),
            Real(DriftId, "nu", -50, 50, 0),
            Real(HorizonId, "horizon", 0.1, 5, 1),
            Integer(StepsId, "steps", ParameterClass.Structure, 10, 1_000, 250),
            Integer(PathsId, "paths", ParameterClass.Size, 1, 5_000, 400),
            View(GbmId, "gbm"),
            View(IncrementsId, "incr"),
        ],
        [],
        [
            new Preset("standard", Model(100, 20, 0, 1)),
            new Preset("drift-up", Model(100, 20, 20, 1)),
            new Preset("drift-down", Model(100, 20, -20, 1)),
            new Preset("near-zero", Model(20, 20, 0, 1)),
        ],
        [
            new TryThis(
                "try-one-path",
                Set(
                    (InitialPriceId, 100),
                    (VolatilityId, 20),
                    (DriftId, 0),
                    (HorizonId, 1),
                    (StepsId, 250),
                    (PathsId, 1)),
                ProgressDirective.End),
            new TryThis(
                "try-scaling",
                Set(
                    (InitialPriceId, 100),
                    (VolatilityId, 20),
                    (DriftId, 0),
                    (HorizonId, 4),
                    (StepsId, 250),
                    (PathsId, 400)),
                ProgressDirective.End),
            new TryThis(
                "try-negative-prices",
                Set(
                    (InitialPriceId, 20),
                    (VolatilityId, 20),
                    (DriftId, 0),
                    (HorizonId, 5),
                    (StepsId, 250),
                    (PathsId, 400)),
                ProgressDirective.End),
            new TryThis(
                "try-gbm-agrees",
                Set(
                    (GbmId, On),
                    (InitialPriceId, 100),
                    (VolatilityId, 5),
                    (DriftId, 0),
                    (HorizonId, 0.25),
                    (StepsId, 250),
                    (PathsId, 400)),
                ProgressDirective.End),
            new TryThis(
                "try-gbm-diverges",
                Set(
                    (GbmId, On),
                    (InitialPriceId, 40),
                    (VolatilityId, 20),
                    (DriftId, 0),
                    (HorizonId, 5),
                    (StepsId, 250),
                    (PathsId, 400)),
                ProgressDirective.End),
            new TryThis(
                "try-increments",
                Set(
                    (IncrementsId, On),
                    (InitialPriceId, 100),
                    (VolatilityId, 20),
                    (DriftId, 0),
                    (HorizonId, 1),
                    (StepsId, 250),
                    (PathsId, 400)),
                ProgressDirective.End),
        ]);

    private static ParameterDefinition Real(string id, string key, double min, double max, double @default) =>
        new(id, key, ParameterKind.Real, ParameterClass.Model, min, max, @default, [], null);

    private static ParameterDefinition Integer(
        string id, string key, ParameterClass @class, double min, double max, double @default) =>
        new(id, key, ParameterKind.Integer, @class, min, max, @default, [], null);

    private static ParameterDefinition View(string id, string key) =>
        new(id, key, ParameterKind.Choice, ParameterClass.View, 0, 1, Off, ["off", "on"], null);

    // A preset sets all four model values and keeps the sizes, the view keys, the seed and progress (DEC-211).
    private static IReadOnlyDictionary<string, double> Model(double initialPrice, double volatility, double drift, double horizon) =>
        Set((InitialPriceId, initialPrice), (VolatilityId, volatility), (DriftId, drift), (HorizonId, horizon));

    private static IReadOnlyDictionary<string, double> Set(params (string Id, double Value)[] values) =>
        values.ToDictionary(v => v.Id, v => v.Value, StringComparer.Ordinal);
}
