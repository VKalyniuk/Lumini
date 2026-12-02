using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// LAB04, "Estimation and confidence intervals" (path
/// <c>/labs/estimation-and-confidence-intervals</c>, DEC-48, DEC-75): its identity, its random
/// stream, its work level, its interval stack size and its definition - parameters, presets and
/// "Try this" experiments (spec Q-015). It has no constraint and no product limit: <c>n x R</c> is
/// at most 400 000 within the ranges.
/// </summary>
public static class Lab04
{
    /// <summary>The lab id.</summary>
    public const string Id = "lab04";

    /// <summary>The URL slug.</summary>
    public const string Slug = "estimation-and-confidence-intervals";

    /// <summary>The name of the observation stream (ENG-31); replicate <c>r</c> is its item <c>r</c>.</summary>
    public const string StreamName = "obs";

    /// <summary>The progress unit: the replicate.</summary>
    public const string ProgressUnit = "replicate";

    /// <summary>
    /// The total work <c>n x R</c>, in observations, above which the page shows the work notice
    /// (ENG-63): N*, the largest of 100 000, 200 000 and 400 000 at which an <c>n</c> flick from
    /// <c>n = 2</c> at <c>R = 2 000</c> reached its final draw within ENG-61's 500 ms of the last
    /// input at x6 (spec Q-017, task 11: 100 000 passed, 386-428 ms; 200 000 missed, 546-581 ms).
    /// No curated item sets <c>n x R</c> above it (DEC-56).
    /// </summary>
    public const int WorkWarningLevel = 100_000;

    /// <summary>The number of most recent intervals a snapshot holds for the interval stack.</summary>
    public const int IntervalStackSize = 100;

    /// <summary>Parameter id of the true mean mu.</summary>
    public const string MuId = "mu";

    /// <summary>Parameter id of the true standard deviation sigma.</summary>
    public const string SigmaId = "sigma";

    /// <summary>Parameter id of the number of observations per replicate, n.</summary>
    public const string ObservationsId = "n";

    /// <summary>Parameter id of the confidence level <c>1 - alpha</c>, a fraction.</summary>
    public const string ConfidenceId = "conf";

    /// <summary>Parameter id of the interval method choice.</summary>
    public const string MethodId = "method";

    /// <summary>Parameter id of the number of replicates R, the size for progress.</summary>
    public const string ReplicatesId = "reps";

    private const int StudentT = (int)Lab04Method.StudentT;
    private const int NaiveZ = (int)Lab04Method.NaiveZ;

    /// <summary>LAB04's definition.</summary>
    public static LabDefinition Definition { get; } = new(
        Id,
        Slug,
        ProgressUnit,
        ReplicatesId,
        [
            Real(MuId, "mu", -10, 10, 0),
            Real(SigmaId, "sigma", 0.1, 5, 1),
            Integer(ObservationsId, "n", 2, 200, 10),
            Real(ConfidenceId, "conf", 0.50, 0.999, 0.95),
            Choice(MethodId, "method", ["t", "z"], StudentT),
            Integer(ReplicatesId, "reps", 1, 2_000, 200),
        ],
        [],
        [
            new Preset("conf-90", Set((ConfidenceId, 0.90))),
            new Preset("conf-95", Set((ConfidenceId, 0.95))),
            new Preset("conf-99", Set((ConfidenceId, 0.99))),
        ],
        [
            new TryThis(
                "try-drag-confidence",
                Set(
                    (MuId, 0),
                    (SigmaId, 1),
                    (ObservationsId, 10),
                    (ConfidenceId, 0.95),
                    (MethodId, StudentT),
                    (ReplicatesId, 200)),
                ProgressDirective.End),
            new TryThis(
                "try-move-mu-sigma",
                Set(
                    (MuId, 0),
                    (SigmaId, 1),
                    (ObservationsId, 10),
                    (ConfidenceId, 0.95),
                    (MethodId, StudentT),
                    (ReplicatesId, 2_000)),
                ProgressDirective.End),
            new TryThis(
                "try-naive-z",
                Set((MethodId, NaiveZ), (ObservationsId, 3), (ConfidenceId, 0.95), (ReplicatesId, 2_000)),
                ProgressDirective.End),
            new TryThis(
                "try-large-n",
                Set((MethodId, NaiveZ), (ObservationsId, 100), (ConfidenceId, 0.95), (ReplicatesId, 1_000)),
                ProgressDirective.End),
            new TryThis(
                "try-bias-small-n",
                Set((MethodId, StudentT), (ObservationsId, 2), (ReplicatesId, 2_000)),
                ProgressDirective.End),
        ]);

    private static ParameterDefinition Real(string id, string key, double min, double max, double @default) =>
        new(id, key, ParameterKind.Real, ParameterClass.Model, min, max, @default, [], null);

    private static ParameterDefinition Integer(string id, string key, double min, double max, double @default) =>
        new(id, key, ParameterKind.Integer, ParameterClass.Size, min, max, @default, [], null);

    private static ParameterDefinition Choice(string id, string key, string[] choices, int @default) =>
        new(id, key, ParameterKind.Choice, ParameterClass.Model, 0, choices.Length - 1, @default, choices, null);

    private static IReadOnlyDictionary<string, double> Set(params (string Id, double Value)[] values) =>
        values.ToDictionary(v => v.Id, v => v.Value, StringComparer.Ordinal);
}
