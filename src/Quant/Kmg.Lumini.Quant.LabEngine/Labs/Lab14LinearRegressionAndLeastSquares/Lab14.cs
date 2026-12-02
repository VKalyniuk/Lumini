using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// LAB14, "Linear regression and least squares" (path <c>/labs/linear-regression-and-least-squares</c>,
/// DEC-448): its identity, its random streams, its work level, its significance and confidence
/// levels, the design's half-width and its definition - parameters, presets and "Try this"
/// experiments (spec Q-065). <c>xo</c> and <c>yo</c> apply while <c>extra</c> is <c>on</c>; every
/// other parameter always applies. There is no constraint and no product limit.
/// </summary>
public static class Lab14
{
    /// <summary>The lab id.</summary>
    public const string Id = "lab14";

    /// <summary>The URL slug.</summary>
    public const string Slug = "linear-regression-and-least-squares";

    /// <summary>The name of the x stream (ENG-31); its item 0 draws the uniforms of the design.</summary>
    public const string XStreamName = "x";

    /// <summary>
    /// The name of the noise stream (ENG-31); its item 0 draws the standard normal shocks. It is a
    /// stream name, not the URL key of the noise parameter (<see cref="NoiseId"/>).
    /// </summary>
    public const string NoiseStreamName = "eps";

    /// <summary>The progress unit: the point.</summary>
    public const string ProgressUnit = "point";

    /// <summary>
    /// The number of points <c>n</c> above which the page shows the work notice (ENG-63): N* = 1 000,
    /// the largest <c>n</c>, so the notice is unreachable. Measured at x6 (Release publish, Production,
    /// median of 3, spec Q-066) both 1 000 cases pass ENG-61's 500 ms: the n flick to 1 000 reaches
    /// its final draw in 293 ms and a seed change at n = 1 000 in 461 ms (R1).
    /// </summary>
    public const int WorkWarningLevel = 1_000;

    /// <summary>The level of the two-sided Student t test of the slope estimate.</summary>
    public const double SignificanceLevel = 0.05;

    /// <summary>The confidence level of the intercept's and the slope's intervals.</summary>
    public const double ConfidenceLevel = 0.95;

    /// <summary>The design's half-width: x is uniform on <c>[-DesignHalfWidth, DesignHalfWidth]</c>.</summary>
    public const double DesignHalfWidth = 3;

    /// <summary>Parameter id of the true intercept b0.</summary>
    public const string InterceptId = "b0";

    /// <summary>Parameter id of the true slope b1.</summary>
    public const string SlopeId = "b1";

    /// <summary>
    /// Parameter id of the noise s; its key is <c>noise</c>, never <c>s</c>, the seed's key.
    /// </summary>
    public const string NoiseId = "noise";

    /// <summary>Parameter id of the heteroskedasticity h.</summary>
    public const string HeteroskedasticityId = "h";

    /// <summary>Parameter id of the number of drawn points n, the size for progress.</summary>
    public const string PointsId = "n";

    /// <summary>Parameter id of the trial line's intercept c0.</summary>
    public const string TrialInterceptId = "c0";

    /// <summary>Parameter id of the trial line's slope c1.</summary>
    public const string TrialSlopeId = "c1";

    /// <summary>Parameter id of the extra point choice; choice index <see cref="Off"/> is <c>off</c>.</summary>
    public const string ExtraId = "extra";

    /// <summary>Parameter id of the extra point's x_o; it applies while <see cref="ExtraId"/> is <c>on</c>.</summary>
    public const string ExtraXId = "xo";

    /// <summary>Parameter id of the extra point's y_o; it applies while <see cref="ExtraId"/> is <c>on</c>.</summary>
    public const string ExtraYId = "yo";

    /// <summary>Parameter id of the residual squares view choice; choice index <see cref="Off"/> is <c>off</c>.</summary>
    public const string SquaresId = "squares";

    /// <summary>Parameter id of the reverse regression view choice; choice index <see cref="Off"/> is <c>off</c>.</summary>
    public const string ReverseId = "reverse";

    /// <summary>The choice index of <c>off</c> in the <c>extra</c>, <c>squares</c> and <c>reverse</c> choices.</summary>
    public const int Off = 0;

    /// <summary>The choice index of <c>on</c> in the <c>extra</c>, <c>squares</c> and <c>reverse</c> choices.</summary>
    public const int On = 1;

    // In this order, so the link writes doc 04's key order.
    private static readonly ParameterDefinition[] Parameters =
    [
        Real(InterceptId, "b0", ParameterClass.Model, -5, 5, 1, null),
        Real(SlopeId, "b1", ParameterClass.Model, -3, 3, 0.8, null),
        Real(NoiseId, "noise", ParameterClass.Model, 0, 3, 1, null),
        Real(HeteroskedasticityId, "h", ParameterClass.Model, 0, 2, 0, null),
        new(PointsId, "n", ParameterKind.Integer, ParameterClass.Size, 3, 1_000, 50, [], null),
        Real(TrialInterceptId, "c0", ParameterClass.View, -10, 10, 0, null),
        Real(TrialSlopeId, "c1", ParameterClass.View, -5, 5, 0, null),
        Choice(ExtraId, "extra", ParameterClass.Model, Off, null),
        Real(ExtraXId, "xo", ParameterClass.Model, -6, 6, 5, WhenExtra),
        Real(ExtraYId, "yo", ParameterClass.Model, -15, 15, -5, WhenExtra),
        Choice(SquaresId, "squares", ParameterClass.View, Off, null),
        Choice(ReverseId, "reverse", ParameterClass.View, Off, null),
    ];

    /// <summary>LAB14's definition.</summary>
    public static LabDefinition Definition { get; } = new(
        Id,
        Slug,
        ProgressUnit,
        PointsId,
        Parameters,
        [],
        [
            new Preset("clean", Noise(0.8, 0.3, 0)),
            new Preset("noisy", Noise(0.8, 2.5, 0)),
            new Preset("fan", Noise(0.8, 1, 1.5)),
            new Preset("flat", Noise(0, 1, 0)),
        ],
        [
            new TryThis("try-fit", Standard((TrialInterceptId, 1), (TrialSlopeId, 0.8)), ProgressDirective.End),
            new TryThis(
                "try-leverage", Standard((ExtraId, On), (ExtraXId, 6), (ExtraYId, -10)), ProgressDirective.End),
            new TryThis(
                "try-no-leverage", Standard((ExtraId, On), (ExtraXId, 0), (ExtraYId, 10)), ProgressDirective.End),
            new TryThis("try-fan", Standard((HeteroskedasticityId, 2)), ProgressDirective.End),
            new TryThis("try-few", Standard((PointsId, 5)), ProgressDirective.End),
            new TryThis("try-two-lines", Standard((NoiseId, 2), (ReverseId, On)), ProgressDirective.End),
            new TryThis("try-no-slope", Standard((SlopeId, 0), (PointsId, 30)), ProgressDirective.End),
        ]);

    private static AppliesWhen WhenExtra => new(ExtraId, [On]);

    private static ParameterDefinition Real(
        string id, string key, ParameterClass @class, double min, double max, double @default, AppliesWhen? when) =>
        new(id, key, ParameterKind.Real, @class, min, max, @default, [], when);

    private static ParameterDefinition Choice(string id, string key, ParameterClass @class, int @default, AppliesWhen? when) =>
        new(id, key, ParameterKind.Choice, @class, 0, 1, @default, ["off", "on"], when);

    // A preset sets b1, s and h and keeps b0, n, the trial line, the extra point, the views, the
    // seed and progress.
    private static IReadOnlyDictionary<string, double> Noise(double slope, double noise, double heteroskedasticity) =>
        Set((SlopeId, slope), (NoiseId, noise), (HeteroskedasticityId, heteroskedasticity));

    // A Try this sets the default of every parameter, then its listed values; it keeps the seed.
    private static IReadOnlyDictionary<string, double> Standard(params (string Id, double Value)[] values) =>
        Set([
            .. Parameters.Where(p => values.All(v => v.Id != p.Id)).Select(p => (p.Id, p.Default)),
            .. values,
        ]);

    private static IReadOnlyDictionary<string, double> Set(params (string Id, double Value)[] values) =>
        values.ToDictionary(v => v.Id, v => v.Value, StringComparer.Ordinal);
}
