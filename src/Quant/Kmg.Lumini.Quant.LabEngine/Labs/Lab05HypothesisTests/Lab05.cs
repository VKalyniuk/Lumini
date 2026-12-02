using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// LAB05, "Hypothesis tests" (path <c>/labs/hypothesis-tests</c>, DEC-48, DEC-101): its identity,
/// its random stream, its work levels, its histogram constants and its definition - parameters,
/// the product limit on <c>n x R</c>, presets and "Try this" experiments (spec Q-018). Every
/// parameter always applies and there is no constraint.
/// </summary>
public static class Lab05
{
    /// <summary>The lab id.</summary>
    public const string Id = "lab05";

    /// <summary>The URL slug.</summary>
    public const string Slug = "hypothesis-tests";

    /// <summary>The name of the observation stream (ENG-31); replicate <c>r</c> is its item <c>r</c>.</summary>
    public const string StreamName = "obs";

    /// <summary>The progress unit: the replicate.</summary>
    public const string ProgressUnit = "replicate";

    /// <summary>The largest total work <c>n x R</c>, in observations: the product limit's maximum.</summary>
    public const int WorkLimit = 2_000_000;

    /// <summary>
    /// The total work <c>n x R</c>, in observations, above which the page shows the work notice
    /// (ENG-63): N*, the largest of 200 000, 500 000 and 1 000 000 at which an <c>n</c> flick from
    /// <c>n = 1</c> at <c>R = 10 000</c> reached its final draw within ENG-61's 500 ms of the last
    /// input at x6 (spec Q-020, task 11: 200 000 passed, 482-486 ms; 500 000 missed, 849-868 ms).
    /// No curated item sets <c>n x R</c> above it (DEC-56).
    /// </summary>
    public const int WorkWarningLevel = 200_000;

    /// <summary>The half-width of the histogram's range over <c>W = Z - Delta</c>: <c>-ZRange .. ZRange</c>.</summary>
    public const double ZRange = 4;

    /// <summary>The number of bins over <c>-ZRange .. ZRange</c> (width 0.2, DEC-60).</summary>
    public const int BinCount = 40;

    /// <summary>Parameter id of the null-hypothesis mean mu0.</summary>
    public const string Mu0Id = "mu0";

    /// <summary>Parameter id of the true mean mu.</summary>
    public const string MuId = "mu";

    /// <summary>Parameter id of the known standard deviation sigma.</summary>
    public const string SigmaId = "sigma";

    /// <summary>Parameter id of the number of observations per replicate, n.</summary>
    public const string ObservationsId = "n";

    /// <summary>Parameter id of the significance level alpha, a fraction.</summary>
    public const string AlphaId = "alpha";

    /// <summary>Parameter id of the number of replicates R, the size for progress.</summary>
    public const string ReplicatesId = "reps";

    /// <summary>Parameter id of the family size m, the number of consecutive tests in a family.</summary>
    public const string FamilySizeId = "family";

    /// <summary>LAB05's definition.</summary>
    public static LabDefinition Definition { get; } = new(
        Id,
        Slug,
        ProgressUnit,
        ReplicatesId,
        [
            Real(Mu0Id, "mu0", -5, 5, 0),
            Real(MuId, "mu", -5, 5, 0),
            Real(SigmaId, "sigma", 0.1, 5, 1),
            Integer(ObservationsId, "n", ParameterClass.Size, 1, 500, 25),
            Real(AlphaId, "alpha", 0.001, 0.5, 0.05),
            Integer(ReplicatesId, "reps", ParameterClass.Size, 1, 10_000, 1_000),
            Integer(FamilySizeId, "family", ParameterClass.Model, 1, 100, 20),
        ],
        [],
        [
            new Preset("no-effect", Set((Mu0Id, 0), (SigmaId, 1), (MuId, 0))),
            new Preset("small-effect", Set((Mu0Id, 0), (SigmaId, 1), (MuId, 0.2))),
            new Preset("medium-effect", Set((Mu0Id, 0), (SigmaId, 1), (MuId, 0.5))),
            new Preset("large-effect", Set((Mu0Id, 0), (SigmaId, 1), (MuId, 0.8))),
        ],
        [
            new TryThis(
                "try-false-rejections",
                Set(
                    (Mu0Id, 0),
                    (MuId, 0),
                    (SigmaId, 1),
                    (ObservationsId, 25),
                    (AlphaId, 0.05),
                    (ReplicatesId, 1_000),
                    (FamilySizeId, 20)),
                ProgressDirective.End),
            new TryThis(
                "try-family-of-20",
                Set(
                    (Mu0Id, 0),
                    (MuId, 0),
                    (SigmaId, 1),
                    (ObservationsId, 25),
                    (AlphaId, 0.05),
                    (ReplicatesId, 2_000),
                    (FamilySizeId, 20)),
                ProgressDirective.End),
            new TryThis(
                "try-small-effect",
                Set(
                    (Mu0Id, 0),
                    (MuId, 0.2),
                    (SigmaId, 1),
                    (ObservationsId, 25),
                    (AlphaId, 0.05),
                    (ReplicatesId, 1_000)),
                ProgressDirective.End),
            new TryThis(
                "try-grow-n",
                Set(
                    (Mu0Id, 0),
                    (MuId, 0.2),
                    (SigmaId, 1),
                    (ObservationsId, 25),
                    (AlphaId, 0.05),
                    (ReplicatesId, 500)),
                ProgressDirective.End),
            new TryThis(
                "try-alpha-tradeoff",
                Set(
                    (Mu0Id, 0),
                    (MuId, 0.5),
                    (SigmaId, 1),
                    (ObservationsId, 25),
                    (AlphaId, 0.05),
                    (ReplicatesId, 1_000)),
                ProgressDirective.End),
        ])
    {
        ProductLimits = [new ProductLimit(ObservationsId, ReplicatesId, WorkLimit)],
    };

    private static ParameterDefinition Real(string id, string key, double min, double max, double @default) =>
        new(id, key, ParameterKind.Real, ParameterClass.Model, min, max, @default, [], null);

    private static ParameterDefinition Integer(
        string id, string key, ParameterClass @class, double min, double max, double @default) =>
        new(id, key, ParameterKind.Integer, @class, min, max, @default, [], null);

    private static IReadOnlyDictionary<string, double> Set(params (string Id, double Value)[] values) =>
        values.ToDictionary(v => v.Id, v => v.Value, StringComparer.Ordinal);
}
