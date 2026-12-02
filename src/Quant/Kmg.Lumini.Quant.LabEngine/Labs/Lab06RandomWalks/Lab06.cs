using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// LAB06, "Random walks" (path <c>/labs/random-walks</c>, DEC-48, DEC-131): its identity, its
/// random stream, its work levels, its band and histogram constants and its definition -
/// parameters, the product limit on <c>K x M</c>, presets and "Try this" experiments (spec Q-021).
/// Every parameter always applies and there is no constraint.
/// </summary>
public static class Lab06
{
    /// <summary>The lab id.</summary>
    public const string Id = "lab06";

    /// <summary>The URL slug.</summary>
    public const string Slug = "random-walks";

    /// <summary>The name of the step stream (ENG-31); path <c>j</c> (0-based) is its item <c>j</c>.</summary>
    public const string StreamName = "steps";

    /// <summary>The progress unit: the step, across all paths.</summary>
    public const string ProgressUnit = "step";

    /// <summary>The largest total work <c>K x M</c>, in steps: the product limit's maximum.</summary>
    public const int WorkLimit = 5_000_000;

    /// <summary>
    /// The total work <c>K x M</c>, in steps, above which the page shows the work notice (ENG-63):
    /// N*, the largest of 100 000, 250 000 and 500 000 at which both a <c>paths</c> flick 1 -> 500
    /// (read from the last input) and a <c>p</c> drag 0.5 -> 0.55 with its release at M = 500 (read
    /// from the release) reached their final draw within ENG-61's 500 ms at x6 (spec Q-022, task 11:
    /// 100 000 passed, the flick 354-438 ms, the p release 354-434 ms; 250 000 missed, the flick
    /// 534-589 ms, the p release 456-502 ms; 500 000 missed, the flick 869-902 ms, the p release
    /// 693-747 ms). No curated item sets <c>K x M</c> above it, and the defaults are at it (DEC-151).
    /// </summary>
    public const int WorkWarningLevel = 100_000;

    /// <summary>The multiple of the theoretical standard deviation for the band around the mean.</summary>
    public const double BandZ = 2;

    /// <summary>The number of bins of the time-above-zero histogram over [0, 1].</summary>
    public const int TimeAboveBinCount = 20;

    /// <summary>Parameter id of the up probability p.</summary>
    public const string UpProbabilityId = "p";

    /// <summary>Parameter id of the number of steps K, the size for progress.</summary>
    public const string StepsId = "steps";

    /// <summary>Parameter id of the number of paths M.</summary>
    public const string PathsId = "paths";

    /// <summary>LAB06's definition.</summary>
    public static LabDefinition Definition { get; } = new(
        Id,
        Slug,
        ProgressUnit,
        StepsId,
        [
            Real(UpProbabilityId, "p", 0, 1, 0.5),
            Integer(StepsId, "steps", 1, 10_000, 500),
            Integer(PathsId, "paths", 1, 5_000, 200),
        ],
        [],
        [
            new Preset("fair", Set((UpProbabilityId, 0.5))),
            new Preset("slight-drift", Set((UpProbabilityId, 0.55))),
            new Preset("drift-down", Set((UpProbabilityId, 0.45))),
            new Preset("strong-drift", Set((UpProbabilityId, 0.75))),
        ],
        [
            new TryThis(
                "try-one-vs-crowd",
                Set((UpProbabilityId, 0.5), (StepsId, 500), (PathsId, 1)),
                ProgressDirective.End),
            new TryThis(
                "try-sqrt-spread",
                Set((UpProbabilityId, 0.5), (StepsId, 2_000), (PathsId, 50)),
                ProgressDirective.End),
            new TryThis(
                "try-drift-wins",
                Set((UpProbabilityId, 0.55), (StepsId, 5_000), (PathsId, 20)),
                ProgressDirective.End),
            new TryThis(
                "try-arcsine",
                Set((UpProbabilityId, 0.5), (StepsId, 1_000), (PathsId, 100)),
                ProgressDirective.End),
            new TryThis(
                "try-certain",
                Set((UpProbabilityId, 1), (StepsId, 500), (PathsId, 200)),
                ProgressDirective.End),
        ])
    {
        ProductLimits = [new ProductLimit(StepsId, PathsId, WorkLimit)],
    };

    private static ParameterDefinition Real(string id, string key, double min, double max, double @default) =>
        new(id, key, ParameterKind.Real, ParameterClass.Model, min, max, @default, [], null);

    private static ParameterDefinition Integer(string id, string key, double min, double max, double @default) =>
        new(id, key, ParameterKind.Integer, ParameterClass.Size, min, max, @default, [], null);

    private static IReadOnlyDictionary<string, double> Set(params (string Id, double Value)[] values) =>
        values.ToDictionary(v => v.Id, v => v.Value, StringComparer.Ordinal);
}
