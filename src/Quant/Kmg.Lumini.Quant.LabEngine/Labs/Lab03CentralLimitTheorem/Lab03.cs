using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// LAB03, "Central limit theorem" (path <c>/labs/central-limit-theorem</c>, DEC-59): its
/// identity, its random stream, its work levels, its bin constants and its definition -
/// parameters, the Uniform minimum width, the product limit on <c>n x R</c>, presets and
/// "Try this" experiments (spec Q-013).
/// </summary>
public static class Lab03
{
    /// <summary>The lab id.</summary>
    public const string Id = "lab03";

    /// <summary>The URL slug.</summary>
    public const string Slug = "central-limit-theorem";

    /// <summary>The name of the observation stream (ENG-31); replicate <c>r</c> is its item <c>r</c>.</summary>
    public const string StreamName = "obs";

    /// <summary>The progress unit: the replicate.</summary>
    public const string ProgressUnit = "replicate";

    /// <summary>The largest total work <c>n x R</c>, in observations: the product limit's maximum.</summary>
    public const int WorkLimit = 2_000_000;

    /// <summary>
    /// The total work <c>n x R</c>, in observations, above which the page shows the work notice
    /// (ENG-63): N*, the largest 1-2-5 value of <c>n x R</c> at which every release (a Binomial p
    /// and a Poisson lambda model-drag release, a <c>reps</c> drag release) reached its final draw
    /// within ENG-61's 500 ms at x6 (spec Q-014, task 12: 200 000 passed, 230-270 ms; 500 000
    /// missed, 530-600 ms). No curated item sets <c>n x R</c> above it (DEC-56).
    /// </summary>
    public const int WorkWarningLevel = 200_000;

    /// <summary>The half-width of the Z histogram's range: <c>-ZRange .. ZRange</c>.</summary>
    public const double ZRange = 4;

    /// <summary>The bin width a discrete source's lattice-aligned bins reach for, at least.</summary>
    public const double TargetBinWidth = 0.2;

    /// <summary>The number of bins over <c>-ZRange .. ZRange</c> for a continuous source.</summary>
    public const int ContinuousBinCount = 40;

    /// <summary>The Uniform minimum width <c>b - a</c>.</summary>
    public const double MinUniformWidth = 0.01;

    /// <summary>Parameter id of the source distribution choice.</summary>
    public const string DistributionId = "dist";

    /// <summary>Parameter id of the Normal mean.</summary>
    public const string MuId = "mu";

    /// <summary>Parameter id of the Normal standard deviation.</summary>
    public const string SigmaId = "sigma";

    /// <summary>Parameter id of the Uniform lower bound.</summary>
    public const string AId = "a";

    /// <summary>Parameter id of the Uniform upper bound.</summary>
    public const string BId = "b";

    /// <summary>Parameter id of the Exponential rate.</summary>
    public const string ExponentialRateId = "exp-rate";

    /// <summary>Parameter id of the Binomial number of trials.</summary>
    public const string TrialsId = "binom-trials";

    /// <summary>Parameter id of the Binomial success probability.</summary>
    public const string ProbabilityId = "binom-p";

    /// <summary>Parameter id of the Poisson rate.</summary>
    public const string PoissonRateId = "pois-rate";

    /// <summary>Parameter id of the number of observations per replicate, n.</summary>
    public const string ObservationsId = "n";

    /// <summary>Parameter id of the number of replicates R, the size for progress.</summary>
    public const string ReplicatesId = "reps";

    /// <summary>Parameter id of the view choice.</summary>
    public const string ShowId = "show";

    private const int Normal = (int)Lab03Distribution.Normal;
    private const int Uniform = (int)Lab03Distribution.Uniform;
    private const int Exponential = (int)Lab03Distribution.Exponential;
    private const int Binomial = (int)Lab03Distribution.Binomial;
    private const int Poisson = (int)Lab03Distribution.Poisson;

    /// <summary>LAB03's definition.</summary>
    public static LabDefinition Definition { get; } = new(
        Id,
        Slug,
        ProgressUnit,
        ReplicatesId,
        [
            Choice(DistributionId, "dist", ParameterClass.Structure, ["normal", "uniform", "exp", "binom", "pois"], Exponential),
            Real(MuId, "mu", -10, 10, 0, When(Normal)),
            Real(SigmaId, "sigma", 0.05, 5, 1, When(Normal)),
            Real(AId, "a", -10, 10, 0, When(Uniform)),
            Real(BId, "b", -10, 10, 1, When(Uniform)),
            Real(ExponentialRateId, "lambda", 0.1, 5, 1, When(Exponential)),
            Integer(TrialsId, "m", ParameterClass.Model, 1, 200, 20, When(Binomial)),
            Real(ProbabilityId, "p", 0.01, 0.99, 0.3, When(Binomial)),
            Real(PoissonRateId, "lambda", 0.1, 50, 4, When(Poisson)),
            Integer(ObservationsId, "n", ParameterClass.Size, 1, 500, 1, null),
            Integer(ReplicatesId, "reps", ParameterClass.Size, 1, 20_000, 4_000, null),
            Choice(ShowId, "show", ParameterClass.View, ["z", "mean"], (int)Lab03Show.Z),
        ],
        [new Constraint(AId, BId, MinUniformWidth)],
        [
            new Preset("bell-curve", Set((DistributionId, Normal), (MuId, 0), (SigmaId, 1))),
            new Preset("flat", Set((DistributionId, Uniform), (AId, 0), (BId, 1))),
            new Preset("waiting-times", Set((DistributionId, Exponential), (ExponentialRateId, 1))),
            new Preset("coin-flips", Set((DistributionId, Binomial), (TrialsId, 20), (ProbabilityId, 0.5))),
            new Preset("rare-events", Set((DistributionId, Poisson), (PoissonRateId, 1.5))),
        ],
        [
            new TryThis(
                "try-drag-n",
                Set((DistributionId, Exponential), (ExponentialRateId, 1), (ObservationsId, 1), (ReplicatesId, 4_000)),
                ProgressDirective.End),
            new TryThis(
                "try-normal-in",
                Set((DistributionId, Normal), (MuId, 0), (SigmaId, 1), (ObservationsId, 1), (ReplicatesId, 4_000)),
                ProgressDirective.End),
            new TryThis(
                "try-uniform-fast",
                Set((DistributionId, Uniform), (AId, 0), (BId, 1), (ObservationsId, 5), (ReplicatesId, 4_000)),
                ProgressDirective.End),
            new TryThis(
                "try-rare-events",
                Set(
                    (DistributionId, Binomial),
                    (TrialsId, 1),
                    (ProbabilityId, 0.01),
                    (ObservationsId, 30),
                    (ReplicatesId, 4_000)),
                ProgressDirective.End),
            new TryThis(
                "try-raw-means",
                Set(
                    (DistributionId, Exponential),
                    (ExponentialRateId, 1),
                    (ObservationsId, 50),
                    (ReplicatesId, 4_000),
                    (ShowId, (int)Lab03Show.Mean)),
                ProgressDirective.End),
        ])
    {
        ProductLimits = [new ProductLimit(ObservationsId, ReplicatesId, WorkLimit)],
    };

    private static AppliesWhen When(params int[] distributions) => new(DistributionId, distributions);

    private static ParameterDefinition Real(string id, string key, double min, double max, double @default, AppliesWhen? when) =>
        new(id, key, ParameterKind.Real, ParameterClass.Model, min, max, @default, [], when);

    private static ParameterDefinition Integer(
        string id, string key, ParameterClass @class, double min, double max, double @default, AppliesWhen? when) =>
        new(id, key, ParameterKind.Integer, @class, min, max, @default, [], when);

    private static ParameterDefinition Choice(string id, string key, ParameterClass @class, string[] choices, int @default) =>
        new(id, key, ParameterKind.Choice, @class, 0, choices.Length - 1, @default, choices, null);

    private static IReadOnlyDictionary<string, double> Set(params (string Id, double Value)[] values) =>
        values.ToDictionary(v => v.Id, v => v.Value, StringComparer.Ordinal);
}
