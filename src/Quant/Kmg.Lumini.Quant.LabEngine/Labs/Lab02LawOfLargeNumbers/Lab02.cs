using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// LAB02, "Law of large numbers" (path <c>/labs/law-of-large-numbers</c>, DEC-18, DEC-48): its
/// identity, its random stream and its definition - parameters, the Uniform minimum width,
/// presets and "Try this" experiments (spec Q-010).
/// </summary>
public static class Lab02
{
    /// <summary>The lab id.</summary>
    public const string Id = "lab02";

    /// <summary>The URL slug.</summary>
    public const string Slug = "law-of-large-numbers";

    /// <summary>The name of the observation stream (ENG-31); sequence <c>j</c> is its item <c>j</c>.</summary>
    public const string StreamName = "obs";

    /// <summary>The progress unit: the observation index, across all sequences.</summary>
    public const string ProgressUnit = "observation";

    /// <summary>The z value of the band around the mean.</summary>
    public const double BandZ = 1.96;

    /// <summary>
    /// The total work <c>n x M</c>, in draws, above which the page shows the work notice (ENG-63)
    /// and computes no draw before the live island fills it (DEC-54). It is N* (spec Q-011,
    /// DEC-53): the largest 1-2-5 value of <c>n x M</c> at which ENG-61 is measured to hold at x6,
    /// never below 100 000; retuned from Q-010's 1 000 000 by Q-011's measurement.
    /// </summary>
    public const int WorkWarningLevel = 100_000;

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

    /// <summary>Parameter id of the Cauchy location.</summary>
    public const string CauchyLocationId = "cauchy-x0";

    /// <summary>Parameter id of the Cauchy scale.</summary>
    public const string CauchyScaleId = "cauchy-gamma";

    /// <summary>Parameter id of the number of observations per sequence, the size for progress.</summary>
    public const string ObservationsId = "n";

    /// <summary>Parameter id of the number of sequences M.</summary>
    public const string SequencesId = "seqs";

    /// <summary>Parameter id of the x-axis choice.</summary>
    public const string XAxisId = "x";

    /// <summary>Parameter id of the band choice; choice index 0 is <c>on</c>.</summary>
    public const string BandId = "band";

    /// <summary>The Uniform minimum width <c>b - a</c>.</summary>
    public const double MinUniformWidth = 0.01;

    private const int Normal = (int)Lab02Distribution.Normal;
    private const int Uniform = (int)Lab02Distribution.Uniform;
    private const int Exponential = (int)Lab02Distribution.Exponential;
    private const int Binomial = (int)Lab02Distribution.Binomial;
    private const int Poisson = (int)Lab02Distribution.Poisson;
    private const int Cauchy = (int)Lab02Distribution.Cauchy;
    private const int BandOn = 0;

    /// <summary>LAB02's definition.</summary>
    public static LabDefinition Definition { get; } = new(
        Id,
        Slug,
        ProgressUnit,
        ObservationsId,
        [
            Choice(DistributionId, "dist", ParameterClass.Structure, ["normal", "uniform", "exp", "binom", "pois", "cauchy"], Exponential, null),
            Real(MuId, "mu", -10, 10, 0, When(Normal)),
            Real(SigmaId, "sigma", 0.05, 5, 1, When(Normal)),
            Real(AId, "a", -10, 10, 0, When(Uniform)),
            Real(BId, "b", -10, 10, 1, When(Uniform)),
            Real(ExponentialRateId, "lambda", 0.1, 5, 1, When(Exponential)),
            Integer(TrialsId, "m", ParameterClass.Model, 1, 200, 20, When(Binomial)),
            Real(ProbabilityId, "p", 0, 1, 0.3, When(Binomial)),
            Real(PoissonRateId, "lambda", 0.1, 50, 4, When(Poisson)),
            Real(CauchyLocationId, "x0", -5, 5, 0, When(Cauchy)),
            Real(CauchyScaleId, "gamma", 0.1, 5, 1, When(Cauchy)),
            Integer(ObservationsId, "n", ParameterClass.Size, 1, 100_000, 2_000, null),
            Integer(SequencesId, "seqs", ParameterClass.Size, 1, 50, 5, null),
            Choice(XAxisId, "x", ParameterClass.View, ["log", "lin"], (int)Lab02XAxis.Log, null),
            Choice(BandId, "band", ParameterClass.View, ["on", "off"], BandOn, When(Normal, Uniform, Exponential, Binomial, Poisson)),
        ],
        [new Constraint(AId, BId, MinUniformWidth)],
        [
            new Preset("bell-curve", Set((DistributionId, Normal), (MuId, 0), (SigmaId, 1))),
            new Preset("waiting-times", Set((DistributionId, Exponential), (ExponentialRateId, 1))),
            new Preset("coin-flips", Set((DistributionId, Binomial), (TrialsId, 20), (ProbabilityId, 0.5))),
            new Preset("rare-events", Set((DistributionId, Poisson), (PoissonRateId, 1.5))),
            new Preset("heavy-tails", Set((DistributionId, Cauchy), (CauchyLocationId, 0), (CauchyScaleId, 1))),
        ],
        [
            new TryThis(
                "try-more-sequences",
                Set(
                    (DistributionId, Normal),
                    (MuId, 0),
                    (SigmaId, 1),
                    (ObservationsId, 2_000),
                    (SequencesId, 50),
                    (BandId, BandOn)),
                ProgressDirective.End),
            new TryThis(
                "try-long-run",
                Set((DistributionId, Exponential), (ExponentialRateId, 1), (ObservationsId, 20_000), (SequencesId, 5)),
                ProgressDirective.End),
            new TryThis(
                "try-no-noise",
                Set((DistributionId, Binomial), (TrialsId, 20), (ProbabilityId, 1), (ObservationsId, 2_000)),
                ProgressDirective.End),
            new TryThis(
                "try-cauchy",
                Set(
                    (DistributionId, Cauchy),
                    (CauchyLocationId, 0),
                    (CauchyScaleId, 1),
                    (ObservationsId, 20_000),
                    (SequencesId, 5)),
                ProgressDirective.End),
            new TryThis(
                "try-one-sequence",
                Set(
                    (DistributionId, Exponential),
                    (ExponentialRateId, 1),
                    (ObservationsId, 2_000),
                    (SequencesId, 1),
                    (XAxisId, (int)Lab02XAxis.Linear)),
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
