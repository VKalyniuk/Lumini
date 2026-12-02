using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// LAB07, "Monte Carlo" (path <c>/labs/monte-carlo</c>, DEC-48, DEC-155): its identity, its two
/// random streams, its work levels, its spread histogram constants and its definition -
/// parameters, the product limit on <c>N x R</c>, presets and "Try this" experiments (spec Q-023).
/// Every parameter always applies and there is no constraint.
/// </summary>
public static class Lab07
{
    /// <summary>The lab id.</summary>
    public const string Id = "lab07";

    /// <summary>The URL slug.</summary>
    public const string Slug = "monte-carlo";

    /// <summary>The name of the main run's point stream (ENG-31); point <c>i</c> is its item <c>i</c>.</summary>
    public const string PointStreamName = "points";

    /// <summary>
    /// The name of the replicate stream (ENG-31); run <c>r</c> in <c>1..R-1</c> is its item <c>r</c>,
    /// and item 0 is never used.
    /// </summary>
    public const string ReplicateStreamName = "reps";

    /// <summary>The progress unit: the point.</summary>
    public const string ProgressUnit = "point";

    /// <summary>The largest total work <c>N x R</c>, in point pairs: the product limit's maximum.</summary>
    public const int WorkLimit = 5_000_000;

    /// <summary>
    /// The total work <c>N x R</c>, in point pairs, above which the page shows the work notice
    /// (ENG-63): N*, the largest of 100 000, 200 000, 500 000 and 1 000 000 at which a <c>reps</c>
    /// flick 1 -> 1 000 at t = N (from <c>n=P/1000&amp;reps=1&amp;t=P/1000</c>) reached its final
    /// draw within ENG-61's 500 ms from the last input at x6 (spec Q-024, task 12: 200 000 missed,
    /// 625-643 ms; 100 000 passed, 458-479 ms). No curated item and no default sets <c>N x R</c>
    /// above it, and the defaults are at it (DEC-56, Q-023 R1's 100 000 row).
    /// </summary>
    public const int WorkWarningLevel = 100_000;

    /// <summary>
    /// The half-width of the spread histogram's range over <c>T = (pi-hat - pi) / SpreadScale</c>:
    /// <c>-SpreadRange .. SpreadRange</c>.
    /// </summary>
    public const double SpreadRange = 4;

    /// <summary>The number of bins over <c>-SpreadRange .. SpreadRange</c> (width 0.2, DEC-60).</summary>
    public const int SpreadBinCount = 40;

    /// <summary>Parameter id of the number of points N, the size for progress.</summary>
    public const string PointsId = "n";

    /// <summary>Parameter id of the estimator choice.</summary>
    public const string EstimatorId = "est";

    /// <summary>Parameter id of the number of runs R, the main run included.</summary>
    public const string ReplicatesId = "reps";

    private const int HitOrMiss = (int)Lab07Estimator.HitOrMiss;
    private const int MeanValue = (int)Lab07Estimator.MeanValue;

    /// <summary>LAB07's definition.</summary>
    public static LabDefinition Definition { get; } = new(
        Id,
        Slug,
        ProgressUnit,
        PointsId,
        [
            Integer(PointsId, "n", 1, 1_000_000, 20_000),
            Choice(EstimatorId, "est", ["hit", "mean"], HitOrMiss),
            Integer(ReplicatesId, "reps", 1, 1_000, 5),
        ],
        [],
        [
            new Preset("hit-or-miss", Set((EstimatorId, HitOrMiss))),
            new Preset("mean-value", Set((EstimatorId, MeanValue))),
            new Preset("few-points", Set((PointsId, 1_000))),
            new Preset("many-points", Set((PointsId, 100_000), (ReplicatesId, 1))),
        ],
        [
            new TryThis(
                "try-switch-estimator",
                Set((EstimatorId, HitOrMiss), (PointsId, 2_000), (ReplicatesId, 50)),
                ProgressDirective.End),
            new TryThis(
                "try-four-times-n",
                Set((EstimatorId, HitOrMiss), (PointsId, 500), (ReplicatesId, 50)),
                ProgressDirective.End),
            new TryThis(
                "try-one-run-vs-many",
                Set((EstimatorId, HitOrMiss), (PointsId, 1_000), (ReplicatesId, 100)),
                ProgressDirective.End),
            new TryThis(
                "try-first-points",
                Set((EstimatorId, HitOrMiss), (PointsId, 100), (ReplicatesId, 200)),
                ProgressDirective.End),
            new TryThis(
                "try-long-run",
                Set((EstimatorId, HitOrMiss), (PointsId, 100_000), (ReplicatesId, 1)),
                ProgressDirective.End),
        ])
    {
        ProductLimits = [new ProductLimit(PointsId, ReplicatesId, WorkLimit)],
    };

    private static ParameterDefinition Integer(string id, string key, double min, double max, double @default) =>
        new(id, key, ParameterKind.Integer, ParameterClass.Size, min, max, @default, [], null);

    private static ParameterDefinition Choice(string id, string key, string[] choices, int @default) =>
        new(id, key, ParameterKind.Choice, ParameterClass.Model, 0, choices.Length - 1, @default, choices, null);

    private static IReadOnlyDictionary<string, double> Set(params (string Id, double Value)[] values) =>
        values.ToDictionary(v => v.Id, v => v.Value, StringComparer.Ordinal);
}
