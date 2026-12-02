using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// LAB13, "Joint distributions, covariance and correlation" (path
/// <c>/labs/joint-distributions-covariance-and-correlation</c>, DEC-448): its identity, its random
/// stream, its work level, the family constants, the slice and histogram constants and its
/// definition - parameters, presets and "Try this" experiments (spec Q-063). <c>rho</c> applies to
/// every family but the parabola; <c>z</c> and <c>ellipse</c> apply to the normal family only.
/// There is no constraint and no product limit.
/// </summary>
public static class Lab13
{
    /// <summary>The lab id.</summary>
    public const string Id = "lab13";

    /// <summary>The URL slug.</summary>
    public const string Slug = "joint-distributions-covariance-and-correlation";

    /// <summary>The name of the point stream (ENG-31); point <c>i</c> is its item <c>i</c>.</summary>
    public const string PointStreamName = "point";

    /// <summary>The progress unit: the point.</summary>
    public const string ProgressUnit = "point";

    /// <summary>
    /// The number of points <c>n</c> above which the page shows the work notice (ENG-63): N* = 5 000,
    /// the largest <c>n</c>, so the notice is unreachable. Measured at x6 (Release publish, Production,
    /// median of 3, spec Q-064) both 5 000 cases pass ENG-61's 500 ms: the n flick to 5 000 reaches
    /// its final draw in 339 ms and a seed change at n = 5 000 in 485 ms (R1).
    /// </summary>
    public const int WorkWarningLevel = 5_000;

    /// <summary>The Student t family's degrees of freedom.</summary>
    public const int StudentDegrees = 3;

    /// <summary>The mixture family's cluster weight p.</summary>
    public const double MixtureWeight = 0.05;

    /// <summary>The parabola family's noise tau.</summary>
    public const double ParabolaNoise = 0.5;

    /// <summary>The slice's half-width h around x0: a point is in the slice when <c>|x - x0| &lt;= h</c>.</summary>
    public const double SliceHalfWidth = 0.25;

    /// <summary>The axis and histogram range, in standardised units per side (times sigma).</summary>
    public const double AxisRange = 4.5;

    /// <summary>The number of bins of each marginal histogram.</summary>
    public const int MarginalBinCount = 36;

    /// <summary>The number of bins of the slice histogram.</summary>
    public const int SliceBinCount = 24;

    /// <summary>
    /// The relative threshold of a singular sample covariance: <c>det &lt;= SingularThreshold S11 S22</c>
    /// leaves the sample Cholesky factor undefined.
    /// </summary>
    public const double SingularThreshold = 1e-12;

    /// <summary>Parameter id of the family choice.</summary>
    public const string FamilyId = "family";

    /// <summary>Parameter id of the correlation rho.</summary>
    public const string CorrelationId = "rho";

    /// <summary>Parameter id of the scale sigma_x.</summary>
    public const string ScaleXId = "sx";

    /// <summary>Parameter id of the scale sigma_y.</summary>
    public const string ScaleYId = "sy";

    /// <summary>Parameter id of the number of points n, the size for progress.</summary>
    public const string PointsId = "n";

    /// <summary>Parameter id of the slice centre x0.</summary>
    public const string SliceCentreId = "x0";

    /// <summary>Parameter id of the independent pair view choice; choice index <see cref="IndependentOff"/> is <c>off</c>.</summary>
    public const string IndependentId = "z";

    /// <summary>Parameter id of the ellipse view choice; choice index <see cref="EllipseOn"/> is <c>on</c>.</summary>
    public const string EllipseId = "ellipse";

    /// <summary>The choice index of <c>normal</c> in the <c>family</c> choice.</summary>
    public const int Normal = (int)Lab13Family.Normal;

    /// <summary>The choice index of <c>student-t</c> in the <c>family</c> choice.</summary>
    public const int StudentT = (int)Lab13Family.StudentT;

    /// <summary>The choice index of <c>mixture</c> in the <c>family</c> choice.</summary>
    public const int Mixture = (int)Lab13Family.Mixture;

    /// <summary>The choice index of <c>parabola</c> in the <c>family</c> choice.</summary>
    public const int Parabola = (int)Lab13Family.Parabola;

    /// <summary>The choice index of <c>off</c> in the <c>z</c> choice.</summary>
    public const int IndependentOff = 0;

    /// <summary>The choice index of <c>on</c> in the <c>z</c> choice.</summary>
    public const int IndependentOn = 1;

    /// <summary>The choice index of <c>on</c> in the <c>ellipse</c> choice.</summary>
    public const int EllipseOn = 0;

    /// <summary>The choice index of <c>off</c> in the <c>ellipse</c> choice.</summary>
    public const int EllipseOff = 1;

    // In this order, so the link writes spec Q-062's key order.
    private static readonly ParameterDefinition[] Parameters =
    [
        Choice(FamilyId, "family", ParameterClass.Model, ["normal", "student-t", "mixture", "parabola"], Normal, null),
        Real(CorrelationId, "rho", ParameterClass.Model, -0.99, 0.99, 0.6, When(Normal, StudentT, Mixture)),
        Real(ScaleXId, "sx", ParameterClass.Model, 0.5, 2, 1, null),
        Real(ScaleYId, "sy", ParameterClass.Model, 0.5, 2, 1, null),
        new(PointsId, "n", ParameterKind.Integer, ParameterClass.Size, 2, 5_000, 500, [], null),
        Real(SliceCentreId, "x0", ParameterClass.View, -2.5, 2.5, 1, null),
        Choice(IndependentId, "z", ParameterClass.View, ["off", "on"], IndependentOff, When(Normal)),
        Choice(EllipseId, "ellipse", ParameterClass.View, ["on", "off"], EllipseOn, When(Normal)),
    ];

    /// <summary>LAB13's definition.</summary>
    public static LabDefinition Definition { get; } = new(
        Id,
        Slug,
        ProgressUnit,
        PointsId,
        Parameters,
        [],
        [
            new Preset("independent", Set((FamilyId, Normal), (CorrelationId, 0))),
            new Preset("strong-positive", Set((FamilyId, Normal), (CorrelationId, 0.8))),
            new Preset("negative", Set((FamilyId, Normal), (CorrelationId, -0.6))),
            new Preset("heavy-tails", Set((FamilyId, StudentT), (CorrelationId, 0.6))),
        ],
        [
            new TryThis("try-scale", Standard((ScaleXId, 2)), ProgressDirective.End),
            new TryThis("try-same-r", Standard((FamilyId, Mixture)), ProgressDirective.End),
            new TryThis("try-zero-not-independent", Standard((FamilyId, Parabola)), ProgressDirective.End),
            new TryThis("try-small-sample", Standard((CorrelationId, 0), (PointsId, 20)), ProgressDirective.End),
            new TryThis("try-condition", Standard((CorrelationId, 0.8), (SliceCentreId, 2)), ProgressDirective.End),
            new TryThis("try-cholesky", Standard((IndependentId, IndependentOn)), ProgressDirective.End),
            new TryThis("try-near-singular", Standard((CorrelationId, 0.99)), ProgressDirective.End),
        ]);

    private static AppliesWhen When(params int[] families) => new(FamilyId, families);

    private static ParameterDefinition Real(
        string id, string key, ParameterClass @class, double min, double max, double @default, AppliesWhen? when) =>
        new(id, key, ParameterKind.Real, @class, min, max, @default, [], when);

    private static ParameterDefinition Choice(
        string id, string key, ParameterClass @class, string[] choices, int @default, AppliesWhen? when) =>
        new(id, key, ParameterKind.Choice, @class, 0, choices.Length - 1, @default, choices, when);

    // A Try this sets the default of every parameter, then its listed values; it keeps the seed.
    private static IReadOnlyDictionary<string, double> Standard(params (string Id, double Value)[] values) =>
        Set([
            .. Parameters.Where(p => values.All(v => v.Id != p.Id)).Select(p => (p.Id, p.Default)),
            .. values,
        ]);

    private static IReadOnlyDictionary<string, double> Set(params (string Id, double Value)[] values) =>
        values.ToDictionary(v => v.Id, v => v.Value, StringComparer.Ordinal);
}
