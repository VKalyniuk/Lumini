using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// LAB01, "Distributions" (path <c>/labs/distributions</c>, DEC-18, DEC-29): its identity, its
/// random stream and its definition - parameters, the Uniform minimum width, presets and
/// "Try this" experiments (spec Q-005).
/// </summary>
public static class Lab01
{
    /// <summary>The lab id.</summary>
    public const string Id = "lab01";

    /// <summary>The URL slug.</summary>
    public const string Slug = "distributions";

    /// <summary>The name of the observation stream (ENG-31).</summary>
    public const string StreamName = "obs";

    /// <summary>How many of the last observations the sample strip shows.</summary>
    public const int RecentCount = 60;

    /// <summary>The progress unit.</summary>
    public const string ProgressUnit = "observation";

    /// <summary>Parameter id of the distribution choice.</summary>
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

    /// <summary>Parameter id of the sample size.</summary>
    public const string SampleSizeId = "n";

    /// <summary>Parameter id of the number of histogram bins.</summary>
    public const string BinsId = "bins";

    /// <summary>Parameter id of the y-axis choice.</summary>
    public const string YAxisId = "y";

    /// <summary>The Uniform minimum width <c>b - a</c>.</summary>
    public const double MinUniformWidth = 0.01;

    private const int Normal = (int)Lab01Distribution.Normal;
    private const int Uniform = (int)Lab01Distribution.Uniform;
    private const int Exponential = (int)Lab01Distribution.Exponential;
    private const int Binomial = (int)Lab01Distribution.Binomial;
    private const int Poisson = (int)Lab01Distribution.Poisson;

    /// <summary>LAB01's definition.</summary>
    public static LabDefinition Definition { get; } = new(
        Id,
        Slug,
        ProgressUnit,
        SampleSizeId,
        [
            Choice(DistributionId, "dist", ParameterClass.Structure, ["normal", "uniform", "exp", "binom", "pois"], Normal, null),
            Real(MuId, "mu", -10, 10, 0, When(Normal)),
            Real(SigmaId, "sigma", 0.05, 5, 1, When(Normal)),
            Real(AId, "a", -10, 10, 0, When(Uniform)),
            Real(BId, "b", -10, 10, 1, When(Uniform)),
            Real(ExponentialRateId, "lambda", 0.1, 5, 1, When(Exponential)),
            Integer(TrialsId, "m", ParameterClass.Model, 1, 200, 20, When(Binomial)),
            Real(ProbabilityId, "p", 0, 1, 0.3, When(Binomial)),
            Real(PoissonRateId, "lambda", 0.1, 50, 4, When(Poisson)),
            Integer(SampleSizeId, "n", ParameterClass.Size, 1, 100_000, 5_000, null),
            Integer(BinsId, "bins", ParameterClass.View, 10, 100, 40, When(Normal, Uniform, Exponential)),
            Choice(YAxisId, "y", ParameterClass.View, ["density", "freq"], (int)Lab01YAxis.Density, When(Normal, Uniform, Exponential)),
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
                "try-small-sample",
                Set((DistributionId, Normal), (MuId, 0), (SigmaId, 1), (SampleSizeId, 50), (BinsId, 20)),
                ProgressDirective.End),
            new TryThis(
                "try-large-sample",
                Set((DistributionId, Normal), (MuId, 0), (SigmaId, 1), (SampleSizeId, 100_000), (BinsId, 100)),
                ProgressDirective.Keep),
            new TryThis(
                "try-bins",
                Set((DistributionId, Exponential), (ExponentialRateId, 1), (SampleSizeId, 5_000), (BinsId, 10)),
                ProgressDirective.End),
            new TryThis(
                "try-shift-scale",
                Set(
                    (DistributionId, Normal),
                    (MuId, 0),
                    (SigmaId, 1),
                    (SampleSizeId, 5_000),
                    (BinsId, 40),
                    (YAxisId, (int)Lab01YAxis.Density)),
                ProgressDirective.End),
            new TryThis(
                "try-binomial-shape",
                Set((DistributionId, Binomial), (TrialsId, 200), (ProbabilityId, 0.5), (SampleSizeId, 5_000)),
                ProgressDirective.End),
        ]);

    private static AppliesWhen When(params int[] distributions) => new(DistributionId, distributions);

    private static ParameterDefinition Real(string id, string key, double min, double max, double @default, AppliesWhen? when) =>
        new(id, key, ParameterKind.Real, ParameterClass.Model, min, max, @default, [], when);

    private static ParameterDefinition Integer(
        string id, string key, ParameterClass @class, double min, double max, double @default, AppliesWhen? when) =>
        new(id, key, ParameterKind.Integer, @class, min, max, @default, [], when);

    private static ParameterDefinition Choice(
        string id, string key, ParameterClass @class, string[] choices, int @default, AppliesWhen? when) =>
        new(id, key, ParameterKind.Choice, @class, 0, choices.Length - 1, @default, choices, when);

    private static IReadOnlyDictionary<string, double> Set(params (string Id, double Value)[] values) =>
        values.ToDictionary(v => v.Id, v => v.Value, StringComparer.Ordinal);
}
