using Kmg.Lumini.Quant.LabEngine.Distributions;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

public class LabDefinitionTests
{
    private static readonly LabDefinition Definition = Lab01.Definition;

    private static ParameterValues UniformValues(double a, double b) =>
        Definition.Defaults()
            .With(Lab01.DistributionId, (int)Lab01Distribution.Uniform)
            .With(Lab01.AId, a)
            .With(Lab01.BId, b);

    [Fact]
    public void Defaults_Lab01_AreTheTableDefaults()
    {
        var defaults = Definition.Defaults();

        defaults[Lab01.DistributionId].ShouldBe(0);
        defaults[Lab01.MuId].ShouldBe(0);
        defaults[Lab01.SigmaId].ShouldBe(1);
        defaults[Lab01.AId].ShouldBe(0);
        defaults[Lab01.BId].ShouldBe(1);
        defaults[Lab01.ExponentialRateId].ShouldBe(1);
        defaults[Lab01.TrialsId].ShouldBe(20);
        defaults[Lab01.ProbabilityId].ShouldBe(0.3);
        defaults[Lab01.PoissonRateId].ShouldBe(4);
        defaults[Lab01.SampleSizeId].ShouldBe(5_000);
        defaults[Lab01.BinsId].ShouldBe(40);
        defaults[Lab01.YAxisId].ShouldBe(0);

        Definition.Id.ShouldBe("lab01");
        Definition.Slug.ShouldBe("distributions");
        Definition.ProgressUnit.ShouldBe("observation");
        Definition.SizeParameterId.ShouldBe("n");
        Lab01.StreamName.ShouldBe("obs");
        Lab01.RecentCount.ShouldBe(60);

        Definition.Parameters.Select(p => (p.Id, p.Key, p.Kind, p.Class, p.Min, p.Max)).ShouldBe(
        [
            ("dist", "dist", ParameterKind.Choice, ParameterClass.Structure, 0, 4),
            ("mu", "mu", ParameterKind.Real, ParameterClass.Model, -10, 10),
            ("sigma", "sigma", ParameterKind.Real, ParameterClass.Model, 0.05, 5),
            ("a", "a", ParameterKind.Real, ParameterClass.Model, -10, 10),
            ("b", "b", ParameterKind.Real, ParameterClass.Model, -10, 10),
            ("exp-rate", "lambda", ParameterKind.Real, ParameterClass.Model, 0.1, 5),
            ("binom-trials", "m", ParameterKind.Integer, ParameterClass.Model, 1, 200),
            ("binom-p", "p", ParameterKind.Real, ParameterClass.Model, 0, 1),
            ("pois-rate", "lambda", ParameterKind.Real, ParameterClass.Model, 0.1, 50),
            ("n", "n", ParameterKind.Integer, ParameterClass.Size, 1, 100_000),
            ("bins", "bins", ParameterKind.Integer, ParameterClass.View, 10, 100),
            ("y", "y", ParameterKind.Choice, ParameterClass.View, 0, 1),
        ]);
        Definition.Parameter(Lab01.DistributionId).Choices.ShouldBe(["normal", "uniform", "exp", "binom", "pois"]);
        Definition.Parameter(Lab01.YAxisId).Choices.ShouldBe(["density", "freq"]);
        Definition.Constraints.ShouldBe([new Constraint("a", "b", 0.01)]);
    }

    [Fact]
    public void Applies_ParameterWithAppliesWhen_FollowsTheChoice()
    {
        var normal = Definition.Defaults();
        var exponential = normal.With(Lab01.DistributionId, (int)Lab01Distribution.Exponential);
        var poisson = normal.With(Lab01.DistributionId, (int)Lab01Distribution.Poisson);

        Definition.Applies(Lab01.MuId, normal).ShouldBeTrue();
        Definition.Applies(Lab01.MuId, exponential).ShouldBeFalse();
        Definition.Applies(Lab01.ExponentialRateId, exponential).ShouldBeTrue();
        Definition.Applies(Lab01.PoissonRateId, exponential).ShouldBeFalse();
        Definition.Applies(Lab01.PoissonRateId, poisson).ShouldBeTrue();
        Definition.Applies(Lab01.BinsId, exponential).ShouldBeTrue();
        Definition.Applies(Lab01.BinsId, poisson).ShouldBeFalse();
        Definition.Applies(Lab01.YAxisId, poisson).ShouldBeFalse();
        Definition.Applies(Lab01.SampleSizeId, poisson).ShouldBeTrue();
        Definition.Applies(Lab01.DistributionId, poisson).ShouldBeTrue();
    }

    [Theory]
    [InlineData(Lab01.SigmaId, 0.04)]
    [InlineData(Lab01.SigmaId, 5.01)]
    [InlineData(Lab01.MuId, -10.5)]
    [InlineData(Lab01.SampleSizeId, 0)]
    [InlineData(Lab01.SampleSizeId, 100_001)]
    public void Check_ValueOutsideRange_IsOutOfRange(string id, double value)
    {
        Definition.Check(id, value, Definition.Defaults()).ShouldBe(ParameterCheck.OutOfRange);
    }

    [Fact]
    public void Check_FractionalInteger_IsNotInteger()
    {
        var defaults = Definition.Defaults();

        Definition.Check(Lab01.SampleSizeId, 50.5, defaults).ShouldBe(ParameterCheck.NotInteger);
        Definition.Check(Lab01.BinsId, 20.25, defaults).ShouldBe(ParameterCheck.NotInteger);
        Definition.Check(Lab01.SampleSizeId, 50, defaults).ShouldBe(ParameterCheck.Valid);
    }

    [Theory]
    [InlineData(Lab01.DistributionId, 5)]
    [InlineData(Lab01.DistributionId, -1)]
    [InlineData(Lab01.DistributionId, 1.5)]
    [InlineData(Lab01.YAxisId, 2)]
    public void Check_UnknownChoiceIndex_IsNotAChoice(string id, double value)
    {
        Definition.Check(id, value, Definition.Defaults()).ShouldBe(ParameterCheck.NotAChoice);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Check_NonFinite_IsOutOfRange(double value)
    {
        var defaults = Definition.Defaults();

        Definition.Check(Lab01.MuId, value, defaults).ShouldBe(ParameterCheck.OutOfRange);
        Definition.Check(Lab01.SampleSizeId, value, defaults).ShouldBe(ParameterCheck.OutOfRange);
        Definition.Check(Lab01.DistributionId, value, defaults).ShouldBe(ParameterCheck.OutOfRange);
    }

    [Fact]
    public void Check_UniformNarrowerThanMinGap_IsConstraintViolated()
    {
        var values = UniformValues(0, 1);

        Definition.Check(Lab01.BId, 0.009, values).ShouldBe(ParameterCheck.ConstraintViolated);
        Definition.Check(Lab01.AId, 0.995, values).ShouldBe(ParameterCheck.ConstraintViolated);
        Definition.Check(Lab01.BId, Math.BitIncrement(0.0), values).ShouldBe(ParameterCheck.ConstraintViolated);
        Definition.Check(Lab01.BId, -1, values).ShouldBe(ParameterCheck.ConstraintViolated);
    }

    [Fact]
    public void Check_UniformExactlyMinGapAfterRounding_IsValid()
    {
        (0.11 - 0.1).ShouldBeLessThan(0.01);
        var values = UniformValues(0.1, 0.11);

        Definition.Check(Lab01.AId, 0.1, values).ShouldBe(ParameterCheck.Valid);
        Definition.Check(Lab01.BId, 0.11, values).ShouldBe(ParameterCheck.Valid);
        Definition.Violations(values).ShouldBeEmpty();
    }

    [Fact]
    public void Violations_ConstraintViolated_NamesBothEnds()
    {
        var values = UniformValues(2, 1).With(Lab01.SampleSizeId, 0);

        Definition.Violations(values).ShouldBe([Lab01.AId, Lab01.BId, Lab01.SampleSizeId]);
    }

    [Fact]
    public void Violations_ConstraintOnNonApplyingParameters_IsIgnored()
    {
        var values = UniformValues(2, 1)
            .With(Lab01.DistributionId, (int)Lab01Distribution.Normal)
            .With(Lab01.TrialsId, 0.5);

        Definition.Violations(values).ShouldBeEmpty();
    }

    [Fact]
    public void Lab01_DefinitionInvariants_Hold()
    {
        LabDefinitionInvariants.AssertHold(Lab01.Definition);
    }

    [Fact]
    public void Lab01_PresetsAndTryThis_HaveTheDecidedIdsAndValues()
    {
        static Dictionary<string, double> Set(params (string Id, double Value)[] values) =>
            values.ToDictionary(v => v.Id, v => v.Value);

        Definition.Presets.Select(p => p.Id)
            .ShouldBe(["bell-curve", "flat", "waiting-times", "coin-flips", "rare-events"]);
        Definition.Presets.Select(p => p.Values).ShouldBe(
        [
            Set(("dist", 0), ("mu", 0), ("sigma", 1)),
            Set(("dist", 1), ("a", 0), ("b", 1)),
            Set(("dist", 2), ("exp-rate", 1)),
            Set(("dist", 3), ("binom-trials", 20), ("binom-p", 0.5)),
            Set(("dist", 4), ("pois-rate", 1.5)),
        ]);

        Definition.TryThis.Select(t => (t.Id, t.Progress)).ShouldBe(
        [
            ("try-small-sample", ProgressDirective.End),
            ("try-large-sample", ProgressDirective.Keep),
            ("try-bins", ProgressDirective.End),
            ("try-shift-scale", ProgressDirective.End),
            ("try-binomial-shape", ProgressDirective.End),
        ]);
        Definition.TryThis.Select(t => t.Values).ShouldBe(
        [
            Set(("dist", 0), ("mu", 0), ("sigma", 1), ("n", 50), ("bins", 20)),
            Set(("dist", 0), ("mu", 0), ("sigma", 1), ("n", 100_000), ("bins", 100)),
            Set(("dist", 2), ("exp-rate", 1), ("n", 5_000), ("bins", 10)),
            Set(("dist", 0), ("mu", 0), ("sigma", 1), ("n", 5_000), ("bins", 40), ("y", 0)),
            Set(("dist", 3), ("binom-trials", 200), ("binom-p", 0.5), ("n", 5_000)),
        ]);
    }

    [Fact]
    public void Defaults_Lab02_AreTheTableDefaults()
    {
        var definition = Lab02.Definition;
        var defaults = definition.Defaults();

        defaults[Lab02.DistributionId].ShouldBe(2);
        defaults[Lab02.MuId].ShouldBe(0);
        defaults[Lab02.SigmaId].ShouldBe(1);
        defaults[Lab02.AId].ShouldBe(0);
        defaults[Lab02.BId].ShouldBe(1);
        defaults[Lab02.ExponentialRateId].ShouldBe(1);
        defaults[Lab02.TrialsId].ShouldBe(20);
        defaults[Lab02.ProbabilityId].ShouldBe(0.3);
        defaults[Lab02.PoissonRateId].ShouldBe(4);
        defaults[Lab02.CauchyLocationId].ShouldBe(0);
        defaults[Lab02.CauchyScaleId].ShouldBe(1);
        defaults[Lab02.ObservationsId].ShouldBe(2_000);
        defaults[Lab02.SequencesId].ShouldBe(5);
        defaults[Lab02.XAxisId].ShouldBe(0);
        defaults[Lab02.BandId].ShouldBe(0);

        definition.Id.ShouldBe("lab02");
        definition.ProgressUnit.ShouldBe("observation");
        definition.SizeParameterId.ShouldBe("n");
        Lab02.StreamName.ShouldBe("obs");
        Lab02.BandZ.ShouldBe(1.96);

        definition.Parameters.Select(p => (p.Id, p.Kind, p.Class, p.Min, p.Max)).ShouldBe(
        [
            ("dist", ParameterKind.Choice, ParameterClass.Structure, 0, 5),
            ("mu", ParameterKind.Real, ParameterClass.Model, -10, 10),
            ("sigma", ParameterKind.Real, ParameterClass.Model, 0.05, 5),
            ("a", ParameterKind.Real, ParameterClass.Model, -10, 10),
            ("b", ParameterKind.Real, ParameterClass.Model, -10, 10),
            ("exp-rate", ParameterKind.Real, ParameterClass.Model, 0.1, 5),
            ("binom-trials", ParameterKind.Integer, ParameterClass.Model, 1, 200),
            ("binom-p", ParameterKind.Real, ParameterClass.Model, 0, 1),
            ("pois-rate", ParameterKind.Real, ParameterClass.Model, 0.1, 50),
            ("cauchy-x0", ParameterKind.Real, ParameterClass.Model, -5, 5),
            ("cauchy-gamma", ParameterKind.Real, ParameterClass.Model, 0.1, 5),
            ("n", ParameterKind.Integer, ParameterClass.Size, 1, 100_000),
            ("seqs", ParameterKind.Integer, ParameterClass.Size, 1, 50),
            ("x", ParameterKind.Choice, ParameterClass.View, 0, 1),
            ("band", ParameterKind.Choice, ParameterClass.View, 0, 1),
        ]);
        definition.Parameters
            .Select(p => p.AppliesWhen is null ? "always" : string.Join(",", p.AppliesWhen.ChoiceIndexes))
            .ShouldBe(["always", "0", "0", "1", "1", "2", "3", "3", "4", "5", "5", "always", "always", "always", "0,1,2,3,4"]);
        definition.Parameters.Where(p => p.AppliesWhen is not null)
            .ShouldAllBe(p => p.AppliesWhen!.ParameterId == Lab02.DistributionId);
        definition.Constraints.ShouldBe([new Constraint("a", "b", 0.01)]);
    }

    [Fact]
    public void Lab02_DefinitionInvariants_Hold()
    {
        LabDefinitionInvariants.AssertHold(Lab02.Definition);
    }

    [Fact]
    public void Lab02_SlugAndKeys_AreTheDecidedValues()
    {
        var definition = Lab02.Definition;

        Lab02.Id.ShouldBe("lab02");
        Lab02.Slug.ShouldBe("law-of-large-numbers");
        definition.Slug.ShouldBe("law-of-large-numbers");
        definition.Parameters.Select(p => (p.Id, p.Key)).ShouldBe(
        [
            ("dist", "dist"),
            ("mu", "mu"),
            ("sigma", "sigma"),
            ("a", "a"),
            ("b", "b"),
            ("exp-rate", "lambda"),
            ("binom-trials", "m"),
            ("binom-p", "p"),
            ("pois-rate", "lambda"),
            ("cauchy-x0", "x0"),
            ("cauchy-gamma", "gamma"),
            ("n", "n"),
            ("seqs", "seqs"),
            ("x", "x"),
            ("band", "band"),
        ]);
        definition.Parameter(Lab02.DistributionId).Choices
            .ShouldBe(["normal", "uniform", "exp", "binom", "pois", "cauchy"]);
        definition.Parameter(Lab02.XAxisId).Choices.ShouldBe(["log", "lin"]);
        definition.Parameter(Lab02.BandId).Choices.ShouldBe(["on", "off"]);

        // The catalogue rows keep LAB01's ids and keys (DEC-29).
        foreach (var parameter in Lab01.Definition.Parameters.Where(p => p.Class == ParameterClass.Model))
        {
            definition.Parameter(parameter.Id).Key.ShouldBe(parameter.Key, parameter.Id);
        }
    }

    [Fact]
    public void Lab02_PresetsAndTryThis_HaveTheDecidedIdsAndValues()
    {
        static Dictionary<string, double> Set(params (string Id, double Value)[] values) =>
            values.ToDictionary(v => v.Id, v => v.Value);

        var definition = Lab02.Definition;

        definition.Presets.Select(p => p.Id)
            .ShouldBe(["bell-curve", "waiting-times", "coin-flips", "rare-events", "heavy-tails"]);
        definition.Presets.Select(p => p.Values).ShouldBe(
        [
            Set(("dist", 0), ("mu", 0), ("sigma", 1)),
            Set(("dist", 2), ("exp-rate", 1)),
            Set(("dist", 3), ("binom-trials", 20), ("binom-p", 0.5)),
            Set(("dist", 4), ("pois-rate", 1.5)),
            Set(("dist", 5), ("cauchy-x0", 0), ("cauchy-gamma", 1)),
        ]);

        definition.TryThis.Select(t => (t.Id, t.Progress)).ShouldBe(
        [
            ("try-more-sequences", ProgressDirective.End),
            ("try-long-run", ProgressDirective.End),
            ("try-no-noise", ProgressDirective.End),
            ("try-cauchy", ProgressDirective.End),
            ("try-one-sequence", ProgressDirective.End),
        ]);
        definition.TryThis.Select(t => t.Values).ShouldBe(
        [
            Set(("dist", 0), ("mu", 0), ("sigma", 1), ("n", 2_000), ("seqs", 50), ("band", 0)),
            Set(("dist", 2), ("exp-rate", 1), ("n", 20_000), ("seqs", 5)),
            Set(("dist", 3), ("binom-trials", 20), ("binom-p", 1), ("n", 2_000)),
            Set(("dist", 5), ("cauchy-x0", 0), ("cauchy-gamma", 1), ("n", 20_000), ("seqs", 5)),
            Set(("dist", 2), ("exp-rate", 1), ("n", 2_000), ("seqs", 1), ("x", 1)),
        ]);
    }

    [Fact]
    public void WorkWarningLevel_IsOneTwoFiveValueNotBelowHundredThousand()
    {
        // N* (spec Q-011, DEC-53): a 1-2-5 value of n x M, never below DEC-53's floor of 100 000.
        var level = Lab02.WorkWarningLevel;
        level.ShouldBeGreaterThanOrEqualTo(100_000);
        var magnitude = 1;
        while (level / magnitude >= 10)
        {
            magnitude *= 10;
        }

        (level % magnitude).ShouldBe(0);
        new[] { 1, 2, 5 }.ShouldContain(level / magnitude);

        // The ranges cap the work at n x M = 5 000 000 draws, above the warning level.
        var definition = Lab02.Definition;
        var maxWork = definition.Parameter(Lab02.ObservationsId).Max * definition.Parameter(Lab02.SequencesId).Max;
        maxWork.ShouldBe(5_000_000);
        maxWork.ShouldBeGreaterThan(Lab02.WorkWarningLevel);
    }

    [Fact]
    public void Lab02_TryThis_WorkNotAboveWorkWarningLevel()
    {
        // DEC-56: every Try this runs at or below N*. An item that sets no n or M keeps the
        // visitor's value, so it counts that parameter's maximum.
        var definition = Lab02.Definition;
        foreach (var tryThis in definition.TryThis)
        {
            var n = tryThis.Values.TryGetValue(Lab02.ObservationsId, out var observations)
                ? observations
                : definition.Parameter(Lab02.ObservationsId).Max;
            var m = tryThis.Values.TryGetValue(Lab02.SequencesId, out var sequences)
                ? sequences
                : definition.Parameter(Lab02.SequencesId).Max;

            (n * m).ShouldBeLessThanOrEqualTo(Lab02.WorkWarningLevel, tryThis.Id);
        }
    }

    [Fact]
    public void Check_Lab02UniformNarrowerThanMinGap_IsConstraintViolated()
    {
        var definition = Lab02.Definition;
        var values = definition.Defaults()
            .With(Lab02.DistributionId, (int)Lab02Distribution.Uniform)
            .With(Lab02.AId, 0)
            .With(Lab02.BId, 1);

        definition.Check(Lab02.BId, 0.009, values).ShouldBe(ParameterCheck.ConstraintViolated);
        definition.Check(Lab02.AId, 0.995, values).ShouldBe(ParameterCheck.ConstraintViolated);
        definition.Check(Lab02.BId, -1, values).ShouldBe(ParameterCheck.ConstraintViolated);
        definition.Check(Lab02.BId, 0.01, values).ShouldBe(ParameterCheck.Valid);
        definition.Violations(values.With(Lab02.BId, 0.005)).ShouldBe([Lab02.AId, Lab02.BId]);
    }

    [Fact]
    public void Defaults_Lab03_AreTheTableDefaults()
    {
        var definition = Lab03.Definition;
        var defaults = definition.Defaults();

        defaults[Lab03.DistributionId].ShouldBe(2);
        defaults[Lab03.MuId].ShouldBe(0);
        defaults[Lab03.SigmaId].ShouldBe(1);
        defaults[Lab03.AId].ShouldBe(0);
        defaults[Lab03.BId].ShouldBe(1);
        defaults[Lab03.ExponentialRateId].ShouldBe(1);
        defaults[Lab03.TrialsId].ShouldBe(20);
        defaults[Lab03.ProbabilityId].ShouldBe(0.3);
        defaults[Lab03.PoissonRateId].ShouldBe(4);
        defaults[Lab03.ObservationsId].ShouldBe(1);
        defaults[Lab03.ReplicatesId].ShouldBe(4_000);
        defaults[Lab03.ShowId].ShouldBe(0);

        definition.Id.ShouldBe("lab03");
        definition.ProgressUnit.ShouldBe("replicate");
        definition.SizeParameterId.ShouldBe("reps");
        Lab03.StreamName.ShouldBe("obs");
        Lab03.ProgressUnit.ShouldBe("replicate");
        Lab03.WorkLimit.ShouldBe(2_000_000);
        Lab03.ZRange.ShouldBe(4);
        Lab03.TargetBinWidth.ShouldBe(0.2);
        Lab03.ContinuousBinCount.ShouldBe(40);
        Lab03.MinUniformWidth.ShouldBe(0.01);

        definition.Parameters.Select(p => (p.Id, p.Kind, p.Class, p.Min, p.Max)).ShouldBe(
        [
            ("dist", ParameterKind.Choice, ParameterClass.Structure, 0, 4),
            ("mu", ParameterKind.Real, ParameterClass.Model, -10, 10),
            ("sigma", ParameterKind.Real, ParameterClass.Model, 0.05, 5),
            ("a", ParameterKind.Real, ParameterClass.Model, -10, 10),
            ("b", ParameterKind.Real, ParameterClass.Model, -10, 10),
            ("exp-rate", ParameterKind.Real, ParameterClass.Model, 0.1, 5),
            ("binom-trials", ParameterKind.Integer, ParameterClass.Model, 1, 200),
            ("binom-p", ParameterKind.Real, ParameterClass.Model, 0.01, 0.99),
            ("pois-rate", ParameterKind.Real, ParameterClass.Model, 0.1, 50),
            ("n", ParameterKind.Integer, ParameterClass.Size, 1, 500),
            ("reps", ParameterKind.Integer, ParameterClass.Size, 1, 20_000),
            ("show", ParameterKind.Choice, ParameterClass.View, 0, 1),
        ]);
        definition.Parameters
            .Select(p => p.AppliesWhen is null ? "always" : string.Join(",", p.AppliesWhen.ChoiceIndexes))
            .ShouldBe(["always", "0", "0", "1", "1", "2", "3", "3", "4", "always", "always", "always"]);
        definition.Parameters.Where(p => p.AppliesWhen is not null)
            .ShouldAllBe(p => p.AppliesWhen!.ParameterId == Lab03.DistributionId);
        definition.Constraints.ShouldBe([new Constraint("a", "b", 0.01)]);
        definition.ProductLimits.ShouldBe([new ProductLimit("n", "reps", 2_000_000)]);
    }

    [Fact]
    public void Lab03_DefinitionInvariants_Hold()
    {
        LabDefinitionInvariants.AssertHold(Lab03.Definition);
    }

    [Fact]
    public void Lab03_SlugAndKeys_AreTheDecidedValues()
    {
        var definition = Lab03.Definition;

        Lab03.Id.ShouldBe("lab03");
        Lab03.Slug.ShouldBe("central-limit-theorem");
        definition.Slug.ShouldBe("central-limit-theorem");
        definition.Parameters.Select(p => (p.Id, p.Key)).ShouldBe(
        [
            ("dist", "dist"),
            ("mu", "mu"),
            ("sigma", "sigma"),
            ("a", "a"),
            ("b", "b"),
            ("exp-rate", "lambda"),
            ("binom-trials", "m"),
            ("binom-p", "p"),
            ("pois-rate", "lambda"),
            ("n", "n"),
            ("reps", "reps"),
            ("show", "show"),
        ]);
        definition.Parameter(Lab03.DistributionId).Choices.ShouldBe(["normal", "uniform", "exp", "binom", "pois"]);
        definition.Parameter(Lab03.ShowId).Choices.ShouldBe(["z", "mean"]);

        // The catalogue rows keep LAB01's ids and keys (DEC-29).
        foreach (var parameter in Lab01.Definition.Parameters.Where(p => p.Class == ParameterClass.Model))
        {
            definition.Parameter(parameter.Id).Key.ShouldBe(parameter.Key, parameter.Id);
        }
    }

    [Fact]
    public void Lab03_PresetsAndTryThis_HaveTheDecidedIdsAndValues()
    {
        static Dictionary<string, double> Set(params (string Id, double Value)[] values) =>
            values.ToDictionary(v => v.Id, v => v.Value);

        var definition = Lab03.Definition;

        definition.Presets.Select(p => p.Id)
            .ShouldBe(["bell-curve", "flat", "waiting-times", "coin-flips", "rare-events"]);
        definition.Presets.Select(p => p.Values).ShouldBe(
        [
            Set(("dist", 0), ("mu", 0), ("sigma", 1)),
            Set(("dist", 1), ("a", 0), ("b", 1)),
            Set(("dist", 2), ("exp-rate", 1)),
            Set(("dist", 3), ("binom-trials", 20), ("binom-p", 0.5)),
            Set(("dist", 4), ("pois-rate", 1.5)),
        ]);

        definition.TryThis.Select(t => (t.Id, t.Progress)).ShouldBe(
        [
            ("try-drag-n", ProgressDirective.End),
            ("try-normal-in", ProgressDirective.End),
            ("try-uniform-fast", ProgressDirective.End),
            ("try-rare-events", ProgressDirective.End),
            ("try-raw-means", ProgressDirective.End),
        ]);
        definition.TryThis.Select(t => t.Values).ShouldBe(
        [
            Set(("dist", 2), ("exp-rate", 1), ("n", 1), ("reps", 4_000)),
            Set(("dist", 0), ("mu", 0), ("sigma", 1), ("n", 1), ("reps", 4_000)),
            Set(("dist", 1), ("a", 0), ("b", 1), ("n", 5), ("reps", 4_000)),
            Set(("dist", 3), ("binom-trials", 1), ("binom-p", 0.01), ("n", 30), ("reps", 4_000)),
            Set(("dist", 2), ("exp-rate", 1), ("n", 50), ("reps", 4_000), ("show", 1)),
        ]);
    }

    [Fact]
    public void Lab03_WorkWarningLevel_IsNStarOneTwoFiveValue()
    {
        // N* (spec Q-014, task 12): bisected over the 1-2-5 values 100 000 .. 2 000 000 at x6;
        // 200 000 passed ENG-61's 500 ms on every release, 500 000 missed.
        Lab03.WorkWarningLevel.ShouldBeOneOf(100_000, 200_000, 500_000, 1_000_000, 2_000_000);
        Lab03.WorkWarningLevel.ShouldBe(200_000);
    }

    [Fact]
    public void Lab03_NoCuratedItem_IsAboveTheWorkWarningLevel()
    {
        // DEC-56: no preset or Try this, applied to the defaults, sets n x R above the level.
        var definition = Lab03.Definition;
        var defaults = definition.Defaults();
        var items = definition.Presets.Select(p => (p.Id, Values: p.ApplyTo(defaults)))
            .Concat(definition.TryThis.Select(t => (t.Id, Values: t.ApplyTo(defaults))));

        foreach (var (id, values) in items)
        {
            (values[Lab03.ObservationsId] * values[Lab03.ReplicatesId])
                .ShouldBeLessThanOrEqualTo(Lab03.WorkWarningLevel, id);
        }

        definition.TryThis.Select(t => t.Values[Lab03.ObservationsId] * t.Values[Lab03.ReplicatesId])
            .ShouldBe([4_000, 4_000, 20_000, 120_000, 200_000]);
    }

    [Fact]
    public void Lab03_EveryApplyingRangeCorner_HasPositiveSigma()
    {
        // LAB03-2: every source has sigma > 0 at every value of its applying parameters.
        var definition = Lab03.Definition;
        var defaults = definition.Defaults();
        foreach (var source in Enum.GetValues<Lab03Distribution>())
        {
            var state = defaults.With(Lab03.DistributionId, (int)source);
            var model = definition.Parameters
                .Where(p => p.Class == ParameterClass.Model && definition.Applies(p.Id, state))
                .ToArray();
            model.ShouldNotBeEmpty(source.ToString());

            var corners = new List<ParameterValues> { state };
            foreach (var parameter in model)
            {
                corners = corners
                    .SelectMany(c => new[] { c.With(parameter.Id, parameter.Min), c.With(parameter.Id, parameter.Max) })
                    .ToList();
            }

            if (source == Lab03Distribution.Uniform)
            {
                // a = b at a corner breaks the constraint; the narrowest valid corners are at the minimum gap.
                corners.Add(state.With(Lab03.AId, -10).With(Lab03.BId, -10 + Lab03.MinUniformWidth));
                corners.Add(state.With(Lab03.AId, 10 - Lab03.MinUniformWidth).With(Lab03.BId, 10));
            }

            var checkedCorners = 0;
            foreach (var corner in corners.Where(c => definition.Violations(c).Count == 0))
            {
                var parameters = Lab03Parameters.From(corner);
                Variance(parameters).ShouldBeGreaterThan(0, $"{source}: {Describe(model, corner)}");
                checkedCorners++;
            }

            checkedCorners.ShouldBeGreaterThanOrEqualTo(2, source.ToString());
        }

        static double Variance(Lab03Parameters p) => p.Distribution switch
        {
            Lab03Distribution.Normal => new NormalDistribution(p.Mu, p.Sigma).Variance,
            Lab03Distribution.Uniform => new UniformDistribution(p.A, p.B).Variance,
            Lab03Distribution.Exponential => new ExponentialDistribution(p.ExponentialRate).Variance,
            Lab03Distribution.Binomial => new BinomialDistribution(p.Trials, p.Probability).Variance,
            _ => new PoissonDistribution(p.PoissonRate).Variance,
        };

        static string Describe(IEnumerable<ParameterDefinition> model, ParameterValues values) =>
            string.Join(", ", model.Select(p => $"{p.Id}={values[p.Id]}"));
    }

    [Fact]
    public void Check_Lab03UniformNarrowerThanMinGap_IsConstraintViolated()
    {
        var definition = Lab03.Definition;
        var values = definition.Defaults()
            .With(Lab03.DistributionId, (int)Lab03Distribution.Uniform)
            .With(Lab03.AId, 0)
            .With(Lab03.BId, 1);

        definition.Check(Lab03.BId, 0.009, values).ShouldBe(ParameterCheck.ConstraintViolated);
        definition.Check(Lab03.AId, 0.995, values).ShouldBe(ParameterCheck.ConstraintViolated);
        definition.Check(Lab03.BId, -1, values).ShouldBe(ParameterCheck.ConstraintViolated);
        definition.Check(Lab03.BId, 0.01, values).ShouldBe(ParameterCheck.Valid);
        definition.Violations(values.With(Lab03.BId, 0.005)).ShouldBe([Lab03.AId, Lab03.BId]);
    }

    [Fact]
    public void Lab01AndLab02_HaveNoProductLimits()
    {
        Lab01.Definition.ProductLimits.ShouldBeEmpty();
        Lab02.Definition.ProductLimits.ShouldBeEmpty();
    }

    [Fact]
    public void Defaults_Lab04_AreTheTableDefaults()
    {
        var definition = Lab04.Definition;
        var defaults = definition.Defaults();

        defaults[Lab04.MuId].ShouldBe(0);
        defaults[Lab04.SigmaId].ShouldBe(1);
        defaults[Lab04.ObservationsId].ShouldBe(10);
        defaults[Lab04.ConfidenceId].ShouldBe(0.95);
        defaults[Lab04.MethodId].ShouldBe((int)Lab04Method.StudentT);
        defaults[Lab04.ReplicatesId].ShouldBe(200);

        definition.Id.ShouldBe("lab04");
        definition.ProgressUnit.ShouldBe("replicate");
        definition.SizeParameterId.ShouldBe("reps");
        Lab04.StreamName.ShouldBe("obs");
        Lab04.ProgressUnit.ShouldBe("replicate");
        Lab04.IntervalStackSize.ShouldBe(100);

        definition.Parameters.Select(p => (p.Id, p.Kind, p.Class, p.Min, p.Max)).ShouldBe(
        [
            ("mu", ParameterKind.Real, ParameterClass.Model, -10, 10),
            ("sigma", ParameterKind.Real, ParameterClass.Model, 0.1, 5),
            ("n", ParameterKind.Integer, ParameterClass.Size, 2, 200),
            ("conf", ParameterKind.Real, ParameterClass.Model, 0.50, 0.999),
            ("method", ParameterKind.Choice, ParameterClass.Model, 0, 1),
            ("reps", ParameterKind.Integer, ParameterClass.Size, 1, 2_000),
        ]);

        // Every parameter always applies.
        definition.Parameters.ShouldAllBe(p => p.AppliesWhen == null);
    }

    [Fact]
    public void Lab04_DefinitionInvariants_Hold()
    {
        LabDefinitionInvariants.AssertHold(Lab04.Definition);
    }

    [Fact]
    public void Lab04_SlugAndKeys_AreTheDecidedValues()
    {
        var definition = Lab04.Definition;

        Lab04.Id.ShouldBe("lab04");
        Lab04.Slug.ShouldBe("estimation-and-confidence-intervals");
        definition.Slug.ShouldBe("estimation-and-confidence-intervals");
        definition.Parameters.Select(p => (p.Id, p.Key)).ShouldBe(
        [
            ("mu", "mu"),
            ("sigma", "sigma"),
            ("n", "n"),
            ("conf", "conf"),
            ("method", "method"),
            ("reps", "reps"),
        ]);

        // t and z are values of method, not keys, so t does not collide with the progress key.
        definition.Parameter(Lab04.MethodId).Choices.ShouldBe(["t", "z"]);
        ((int)Lab04Method.StudentT).ShouldBe(0);
        ((int)Lab04Method.NaiveZ).ShouldBe(1);
    }

    [Fact]
    public void Lab04_PresetsAndTryThis_HaveTheDecidedIdsAndValues()
    {
        static Dictionary<string, double> Set(params (string Id, double Value)[] values) =>
            values.ToDictionary(v => v.Id, v => v.Value);

        var definition = Lab04.Definition;

        definition.Presets.Select(p => p.Id).ShouldBe(["conf-90", "conf-95", "conf-99"]);
        definition.Presets.Select(p => p.Values).ShouldBe(
        [
            Set(("conf", 0.90)),
            Set(("conf", 0.95)),
            Set(("conf", 0.99)),
        ]);

        definition.TryThis.Select(t => (t.Id, t.Progress)).ShouldBe(
        [
            ("try-drag-confidence", ProgressDirective.End),
            ("try-move-mu-sigma", ProgressDirective.End),
            ("try-naive-z", ProgressDirective.End),
            ("try-large-n", ProgressDirective.End),
            ("try-bias-small-n", ProgressDirective.End),
        ]);
        definition.TryThis.Select(t => t.Values).ShouldBe(
        [
            Set(("mu", 0), ("sigma", 1), ("n", 10), ("conf", 0.95), ("method", 0), ("reps", 200)),
            Set(("mu", 0), ("sigma", 1), ("n", 10), ("conf", 0.95), ("method", 0), ("reps", 2_000)),
            Set(("method", 1), ("n", 3), ("conf", 0.95), ("reps", 2_000)),
            Set(("method", 1), ("n", 100), ("conf", 0.95), ("reps", 1_000)),
            Set(("method", 0), ("n", 2), ("reps", 2_000)),
        ]);
    }

    [Fact]
    public void Lab04_NoCuratedItem_IsAboveTheWorkWarningLevel()
    {
        // DEC-56: no preset or Try this, applied to the defaults, sets n x R above the level.
        var definition = Lab04.Definition;
        var defaults = definition.Defaults();
        var items = definition.Presets.Select(p => (p.Id, Values: p.ApplyTo(defaults)))
            .Concat(definition.TryThis.Select(t => (t.Id, Values: t.ApplyTo(defaults))));

        foreach (var (id, values) in items)
        {
            (values[Lab04.ObservationsId] * values[Lab04.ReplicatesId])
                .ShouldBeLessThanOrEqualTo(Lab04.WorkWarningLevel, id);
        }

        definition.TryThis.Select(t => t.ApplyTo(defaults))
            .Select(v => v[Lab04.ObservationsId] * v[Lab04.ReplicatesId])
            .ShouldBe([2_000, 20_000, 6_000, 100_000, 4_000]);

        // The ranges' largest n x R, 400 000, is above the level: the work warning is reachable.
        (definition.Parameter(Lab04.ObservationsId).Max * definition.Parameter(Lab04.ReplicatesId).Max)
            .ShouldBe(400_000);
        (definition.Parameter(Lab04.ObservationsId).Max * definition.Parameter(Lab04.ReplicatesId).Max)
            .ShouldBeGreaterThan(Lab04.WorkWarningLevel);
    }

    [Fact]
    public void Lab04_WorkWarningLevel_IsNStarValue()
    {
        // N* (spec Q-017, R1, task 11): the largest probe of 100 000, 200 000 and 400 000 whose n
        // flick reached its final draw within 500 ms at x6 - 100 000 passed, 200 000 missed.
        new[] { 100_000, 200_000, 400_000 }.ShouldContain(Lab04.WorkWarningLevel);
        Lab04.WorkWarningLevel.ShouldBe(100_000);
    }

    [Fact]
    public void Lab04_ObservationsRange_StartsAtTwo()
    {
        // LAB04-1: s needs n >= 2, so n = 1 is out of range.
        var definition = Lab04.Definition;
        var defaults = definition.Defaults();

        definition.Parameter(Lab04.ObservationsId).Min.ShouldBe(2);
        definition.Check(Lab04.ObservationsId, 1, defaults).ShouldBe(ParameterCheck.OutOfRange);
        definition.Check(Lab04.ObservationsId, 2, defaults).ShouldBe(ParameterCheck.Valid);
    }

    [Fact]
    public void Lab04_HasNoConstraintOrProductLimit()
    {
        Lab04.Definition.Constraints.ShouldBeEmpty();
        Lab04.Definition.ProductLimits.ShouldBeEmpty();
    }

    [Fact]
    public void Defaults_Lab05_AreTheTableDefaults()
    {
        var definition = Lab05.Definition;
        var defaults = definition.Defaults();

        defaults[Lab05.Mu0Id].ShouldBe(0);
        defaults[Lab05.MuId].ShouldBe(0);
        defaults[Lab05.SigmaId].ShouldBe(1);
        defaults[Lab05.ObservationsId].ShouldBe(25);
        defaults[Lab05.AlphaId].ShouldBe(0.05);
        defaults[Lab05.ReplicatesId].ShouldBe(1_000);
        defaults[Lab05.FamilySizeId].ShouldBe(20);

        definition.Id.ShouldBe("lab05");
        definition.ProgressUnit.ShouldBe("replicate");
        definition.SizeParameterId.ShouldBe("reps");
        Lab05.StreamName.ShouldBe("obs");
        Lab05.ProgressUnit.ShouldBe("replicate");
        Lab05.WorkLimit.ShouldBe(2_000_000);
        Lab05.WorkWarningLevel.ShouldBe(200_000);
        Lab05.ZRange.ShouldBe(4);
        Lab05.BinCount.ShouldBe(40);

        definition.Parameters.Select(p => (p.Id, p.Kind, p.Class, p.Min, p.Max)).ShouldBe(
        [
            ("mu0", ParameterKind.Real, ParameterClass.Model, -5, 5),
            ("mu", ParameterKind.Real, ParameterClass.Model, -5, 5),
            ("sigma", ParameterKind.Real, ParameterClass.Model, 0.1, 5),
            ("n", ParameterKind.Integer, ParameterClass.Size, 1, 500),
            ("alpha", ParameterKind.Real, ParameterClass.Model, 0.001, 0.5),
            ("reps", ParameterKind.Integer, ParameterClass.Size, 1, 10_000),
            ("family", ParameterKind.Integer, ParameterClass.Model, 1, 100),
        ]);

        // Every parameter always applies; no constraint.
        definition.Parameters.ShouldAllBe(p => p.AppliesWhen == null);
        definition.Constraints.ShouldBeEmpty();
        definition.ProductLimits.ShouldBe([new ProductLimit("n", "reps", 2_000_000)]);
    }

    [Fact]
    public void Lab05_DefinitionInvariants_Hold()
    {
        LabDefinitionInvariants.AssertHold(Lab05.Definition);
    }

    [Fact]
    public void Lab05_SlugAndKeys_AreTheDecidedValues()
    {
        var definition = Lab05.Definition;

        Lab05.Id.ShouldBe("lab05");
        Lab05.Slug.ShouldBe("hypothesis-tests");
        definition.Slug.ShouldBe("hypothesis-tests");
        definition.Parameters.Select(p => (p.Id, p.Key)).ShouldBe(
        [
            ("mu0", "mu0"),
            ("mu", "mu"),
            ("sigma", "sigma"),
            ("n", "n"),
            ("alpha", "alpha"),
            ("reps", "reps"),
            ("family", "family"),
        ]);

        // The family key avoids m, which means Binomial trials in LAB01-LAB03 links.
        definition.Parameter(Lab05.FamilySizeId).Key.ShouldBe("family");
        definition.Parameters.ShouldNotContain(p => p.Key == "m");

        // No view key: every LAB05 view is always shown.
        definition.Parameters.ShouldNotContain(p => p.Class == ParameterClass.View);
    }

    [Fact]
    public void Lab05_PresetsAndTryThis_HaveTheDecidedIdsAndValues()
    {
        static Dictionary<string, double> Set(params (string Id, double Value)[] values) =>
            values.ToDictionary(v => v.Id, v => v.Value);

        var definition = Lab05.Definition;

        definition.Presets.Select(p => p.Id)
            .ShouldBe(["no-effect", "small-effect", "medium-effect", "large-effect"]);
        definition.Presets.Select(p => p.Values).ShouldBe(
        [
            Set(("mu0", 0), ("sigma", 1), ("mu", 0)),
            Set(("mu0", 0), ("sigma", 1), ("mu", 0.2)),
            Set(("mu0", 0), ("sigma", 1), ("mu", 0.5)),
            Set(("mu0", 0), ("sigma", 1), ("mu", 0.8)),
        ]);

        definition.TryThis.Select(t => (t.Id, t.Progress)).ShouldBe(
        [
            ("try-false-rejections", ProgressDirective.End),
            ("try-family-of-20", ProgressDirective.End),
            ("try-small-effect", ProgressDirective.End),
            ("try-grow-n", ProgressDirective.End),
            ("try-alpha-tradeoff", ProgressDirective.End),
        ]);
        definition.TryThis.Select(t => t.Values).ShouldBe(
        [
            Set(("mu0", 0), ("mu", 0), ("sigma", 1), ("n", 25), ("alpha", 0.05), ("reps", 1_000), ("family", 20)),
            Set(("mu0", 0), ("mu", 0), ("sigma", 1), ("n", 25), ("alpha", 0.05), ("reps", 2_000), ("family", 20)),
            Set(("mu0", 0), ("mu", 0.2), ("sigma", 1), ("n", 25), ("alpha", 0.05), ("reps", 1_000)),
            Set(("mu0", 0), ("mu", 0.2), ("sigma", 1), ("n", 25), ("alpha", 0.05), ("reps", 500)),
            Set(("mu0", 0), ("mu", 0.5), ("sigma", 1), ("n", 25), ("alpha", 0.05), ("reps", 1_000)),
        ]);
    }

    [Fact]
    public void Lab05_NoCuratedItem_IsAboveTheWorkWarningLevel()
    {
        // DEC-56: no preset or Try this, applied to the defaults, sets n x R above the level.
        var definition = Lab05.Definition;
        var defaults = definition.Defaults();
        var items = definition.Presets.Select(p => (p.Id, Values: p.ApplyTo(defaults)))
            .Concat(definition.TryThis.Select(t => (t.Id, Values: t.ApplyTo(defaults))));

        foreach (var (id, values) in items)
        {
            (values[Lab05.ObservationsId] * values[Lab05.ReplicatesId])
                .ShouldBeLessThanOrEqualTo(Lab05.WorkWarningLevel, id);
        }

        definition.TryThis.Select(t => t.ApplyTo(defaults))
            .Select(v => v[Lab05.ObservationsId] * v[Lab05.ReplicatesId])
            .ShouldBe([25_000, 50_000, 25_000, 12_500, 25_000]);

        // try-grow-n's text asks to drag n to 200: 200 x 500 = 100 000, still under the level.
        var growN = definition.TryThis.Single(t => t.Id == "try-grow-n").ApplyTo(defaults);
        (200 * growN[Lab05.ReplicatesId]).ShouldBeLessThanOrEqualTo(Lab05.WorkWarningLevel);
    }

    [Fact]
    public void Lab05_WorkWarningLevel_IsNStarValue()
    {
        // N* (spec Q-020, R1, task 11): the largest probe of 100 000, 200 000, 500 000 and 1 000 000
        // whose n flick reached its final draw within 500 ms at x6 - 200 000 passed, 500 000 missed.
        new[] { 100_000, 200_000, 500_000, 1_000_000 }.ShouldContain(Lab05.WorkWarningLevel);
        Lab05.WorkWarningLevel.ShouldBe(200_000);
    }

    [Fact]
    public void Lab06_WorkWarningLevel_IsNStarValue()
    {
        // N* (spec Q-022, R1, task 11): the largest probe of 100 000, 250 000, 500 000, 1 000 000 and
        // 2 000 000 at which both the paths flick (from the last input) and the p release (from the
        // release) reached their final draw within 500 ms at x6 - 100 000 passed, 250 000 missed.
        new[] { 100_000, 250_000, 500_000, 1_000_000, 2_000_000 }.ShouldContain(Lab06.WorkWarningLevel);
        Lab06.WorkWarningLevel.ShouldBe(100_000);
    }

    [Fact]
    public void Lab05_ProductLimit_IsNTimesRepsTwoMillion()
    {
        var definition = Lab05.Definition;
        var defaults = definition.Defaults();

        definition.ProductLimits.ShouldBe([new ProductLimit(Lab05.ObservationsId, Lab05.ReplicatesId, Lab05.WorkLimit)]);
        definition.EffectiveMax(Lab05.ReplicatesId, defaults.With(Lab05.ObservationsId, 500)).ShouldBe(4_000);
        definition.EffectiveMax(Lab05.ObservationsId, defaults.With(Lab05.ReplicatesId, 10_000)).ShouldBe(200);
        definition.EffectiveMax(Lab05.ReplicatesId, defaults).ShouldBe(10_000);
        definition.EffectiveMax(Lab05.ObservationsId, defaults).ShouldBe(500);

        definition.Violations(defaults.With(Lab05.ObservationsId, 500).With(Lab05.ReplicatesId, 4_000)).ShouldBeEmpty();
        definition.Violations(defaults.With(Lab05.ObservationsId, 500).With(Lab05.ReplicatesId, 4_001))
            .ShouldBe([Lab05.ObservationsId, Lab05.ReplicatesId]);
    }

    [Fact]
    public void Defaults_Lab06_AreTheTableDefaults()
    {
        var definition = Lab06.Definition;
        var defaults = definition.Defaults();

        defaults[Lab06.UpProbabilityId].ShouldBe(0.5);
        defaults[Lab06.StepsId].ShouldBe(500);
        defaults[Lab06.PathsId].ShouldBe(200);

        definition.Id.ShouldBe("lab06");
        definition.ProgressUnit.ShouldBe("step");
        definition.SizeParameterId.ShouldBe("steps");
        Lab06.StreamName.ShouldBe("steps");
        Lab06.ProgressUnit.ShouldBe("step");
        Lab06.WorkLimit.ShouldBe(5_000_000);
        Lab06.WorkWarningLevel.ShouldBe(100_000);
        Lab06.BandZ.ShouldBe(2);
        Lab06.TimeAboveBinCount.ShouldBe(20);

        definition.Parameters.Select(p => (p.Id, p.Kind, p.Class, p.Min, p.Max)).ShouldBe(
        [
            ("p", ParameterKind.Real, ParameterClass.Model, 0, 1),
            ("steps", ParameterKind.Integer, ParameterClass.Size, 1, 10_000),
            ("paths", ParameterKind.Integer, ParameterClass.Size, 1, 5_000),
        ]);

        // Every parameter always applies; no constraint.
        definition.Parameters.ShouldAllBe(p => p.AppliesWhen == null);
        definition.Constraints.ShouldBeEmpty();
        definition.ProductLimits.ShouldBe([new ProductLimit("steps", "paths", 5_000_000)]);
    }

    [Fact]
    public void Lab06_DefinitionInvariants_Hold()
    {
        LabDefinitionInvariants.AssertHold(Lab06.Definition);
    }

    [Fact]
    public void Lab06_SlugAndKeys_AreTheDecidedValues()
    {
        var definition = Lab06.Definition;

        Lab06.Id.ShouldBe("lab06");
        Lab06.Slug.ShouldBe("random-walks");
        definition.Slug.ShouldBe("random-walks");
        definition.Parameters.Select(p => (p.Id, p.Key)).ShouldBe(
        [
            ("p", "p"),
            ("steps", "steps"),
            ("paths", "paths"),
        ]);

        // No view key: the paths, the position distribution and the time above zero are always shown.
        definition.Parameters.ShouldNotContain(p => p.Class == ParameterClass.View);
    }

    [Fact]
    public void Lab06_PresetsAndTryThis_HaveTheDecidedIdsAndValues()
    {
        static Dictionary<string, double> Set(params (string Id, double Value)[] values) =>
            values.ToDictionary(v => v.Id, v => v.Value);

        var definition = Lab06.Definition;

        definition.Presets.Select(p => p.Id)
            .ShouldBe(["fair", "slight-drift", "drift-down", "strong-drift"]);
        definition.Presets.Select(p => p.Values).ShouldBe(
        [
            Set(("p", 0.5)),
            Set(("p", 0.55)),
            Set(("p", 0.45)),
            Set(("p", 0.75)),
        ]);

        definition.TryThis.Select(t => (t.Id, t.Progress)).ShouldBe(
        [
            ("try-one-vs-crowd", ProgressDirective.End),
            ("try-sqrt-spread", ProgressDirective.End),
            ("try-drift-wins", ProgressDirective.End),
            ("try-arcsine", ProgressDirective.End),
            ("try-certain", ProgressDirective.End),
        ]);
        definition.TryThis.Select(t => t.Values).ShouldBe(
        [
            Set(("p", 0.5), ("steps", 500), ("paths", 1)),
            Set(("p", 0.5), ("steps", 2_000), ("paths", 50)),
            Set(("p", 0.55), ("steps", 5_000), ("paths", 20)),
            Set(("p", 0.5), ("steps", 1_000), ("paths", 100)),
            Set(("p", 1), ("steps", 500), ("paths", 200)),
        ]);
    }

    [Fact]
    public void Lab06_NoCuratedItem_IsAboveTheDefaultWork()
    {
        // DEC-56, kept robust to a lower N*: no preset or Try this, applied to the defaults, sets
        // K x M above the defaults' 100 000 (DEC-151), which is itself at or below the level.
        var definition = Lab06.Definition;
        var defaults = definition.Defaults();
        var defaultWork = defaults[Lab06.StepsId] * defaults[Lab06.PathsId];
        defaultWork.ShouldBe(100_000);
        defaultWork.ShouldBeLessThanOrEqualTo(Lab06.WorkWarningLevel);

        var items = definition.Presets.Select(p => (p.Id, Values: p.ApplyTo(defaults)))
            .Concat(definition.TryThis.Select(t => (t.Id, Values: t.ApplyTo(defaults))));

        foreach (var (id, values) in items)
        {
            (values[Lab06.StepsId] * values[Lab06.PathsId]).ShouldBeLessThanOrEqualTo(defaultWork, id);
        }

        definition.TryThis.Select(t => t.ApplyTo(defaults))
            .Select(v => v[Lab06.StepsId] * v[Lab06.PathsId])
            .ShouldBe([500, 100_000, 100_000, 100_000, 100_000]);

        // try-one-vs-crowd's text asks to raise paths to 200: 500 x 200 = 100 000, still at the defaults' work.
        var oneVsCrowd = definition.TryThis.Single(t => t.Id == "try-one-vs-crowd").ApplyTo(defaults);
        (oneVsCrowd[Lab06.StepsId] * 200).ShouldBeLessThanOrEqualTo(defaultWork);
    }

    [Fact]
    public void Lab06_ProductLimit_IsStepsTimesPathsFiveMillion()
    {
        var definition = Lab06.Definition;
        var defaults = definition.Defaults();

        definition.ProductLimits.ShouldBe([new ProductLimit(Lab06.StepsId, Lab06.PathsId, Lab06.WorkLimit)]);
        definition.EffectiveMax(Lab06.PathsId, defaults.With(Lab06.StepsId, 10_000)).ShouldBe(500);
        definition.EffectiveMax(Lab06.StepsId, defaults.With(Lab06.PathsId, 5_000)).ShouldBe(1_000);
        definition.EffectiveMax(Lab06.PathsId, defaults).ShouldBe(5_000);
        definition.EffectiveMax(Lab06.StepsId, defaults).ShouldBe(10_000);

        definition.Violations(defaults.With(Lab06.StepsId, 10_000).With(Lab06.PathsId, 500)).ShouldBeEmpty();
        definition.Violations(defaults.With(Lab06.StepsId, 10_000).With(Lab06.PathsId, 501))
            .ShouldBe([Lab06.StepsId, Lab06.PathsId]);
    }

    [Fact]
    public void Defaults_Lab07_AreTheTableDefaults()
    {
        var definition = Lab07.Definition;
        var defaults = definition.Defaults();

        defaults[Lab07.PointsId].ShouldBe(20_000);
        defaults[Lab07.EstimatorId].ShouldBe((int)Lab07Estimator.HitOrMiss);
        defaults[Lab07.ReplicatesId].ShouldBe(5);

        definition.Id.ShouldBe("lab07");
        definition.ProgressUnit.ShouldBe("point");
        definition.SizeParameterId.ShouldBe("n");
        Lab07.PointStreamName.ShouldBe("points");
        Lab07.ReplicateStreamName.ShouldBe("reps");
        Lab07.ProgressUnit.ShouldBe("point");
        Lab07.WorkLimit.ShouldBe(5_000_000);
        Lab07.WorkWarningLevel.ShouldBe(100_000);
        Lab07.SpreadRange.ShouldBe(4);
        Lab07.SpreadBinCount.ShouldBe(40);

        definition.Parameters.Select(p => (p.Id, p.Kind, p.Class, p.Min, p.Max)).ShouldBe(
        [
            ("n", ParameterKind.Integer, ParameterClass.Size, 1, 1_000_000),
            ("est", ParameterKind.Choice, ParameterClass.Model, 0, 1),
            ("reps", ParameterKind.Integer, ParameterClass.Size, 1, 1_000),
        ]);

        // Every parameter always applies; no constraint.
        definition.Parameters.ShouldAllBe(p => p.AppliesWhen == null);
        definition.Constraints.ShouldBeEmpty();
        definition.ProductLimits.ShouldBe([new ProductLimit("n", "reps", 5_000_000)]);
    }

    [Fact]
    public void Lab07_DefinitionInvariants_Hold()
    {
        LabDefinitionInvariants.AssertHold(Lab07.Definition);
    }

    [Fact]
    public void Lab07_SlugAndKeys_AreTheDecidedValues()
    {
        var definition = Lab07.Definition;

        Lab07.Id.ShouldBe("lab07");
        Lab07.Slug.ShouldBe("monte-carlo");
        definition.Slug.ShouldBe("monte-carlo");
        definition.Parameters.Select(p => (p.Id, p.Key)).ShouldBe(
        [
            ("n", "n"),
            ("est", "est"),
            ("reps", "reps"),
        ]);

        definition.Parameter(Lab07.EstimatorId).Choices.ShouldBe(["hit", "mean"]);
        ((int)Lab07Estimator.HitOrMiss).ShouldBe(0);
        ((int)Lab07Estimator.MeanValue).ShouldBe(1);

        // No view key: the square, the convergence and the spread are always shown.
        definition.Parameters.ShouldNotContain(p => p.Class == ParameterClass.View);
    }

    [Fact]
    public void Lab07_PresetsAndTryThis_HaveTheDecidedIdsAndValues()
    {
        static Dictionary<string, double> Set(params (string Id, double Value)[] values) =>
            values.ToDictionary(v => v.Id, v => v.Value);

        var definition = Lab07.Definition;
        const int hit = (int)Lab07Estimator.HitOrMiss;
        const int mean = (int)Lab07Estimator.MeanValue;

        definition.Presets.Select(p => p.Id)
            .ShouldBe(["hit-or-miss", "mean-value", "few-points", "many-points"]);
        definition.Presets.Select(p => p.Values).ShouldBe(
        [
            Set(("est", hit)),
            Set(("est", mean)),
            Set(("n", 1_000)),
            Set(("n", 100_000), ("reps", 1)),
        ]);

        definition.TryThis.Select(t => (t.Id, t.Progress)).ShouldBe(
        [
            ("try-switch-estimator", ProgressDirective.End),
            ("try-four-times-n", ProgressDirective.End),
            ("try-one-run-vs-many", ProgressDirective.End),
            ("try-first-points", ProgressDirective.End),
            ("try-long-run", ProgressDirective.End),
        ]);
        definition.TryThis.Select(t => t.Values).ShouldBe(
        [
            Set(("est", hit), ("n", 2_000), ("reps", 50)),
            Set(("est", hit), ("n", 500), ("reps", 50)),
            Set(("est", hit), ("n", 1_000), ("reps", 100)),
            Set(("est", hit), ("n", 100), ("reps", 200)),
            Set(("est", hit), ("n", 100_000), ("reps", 1)),
        ]);
    }

    [Fact]
    public void Lab07_NoCuratedItemOrDefault_IsAboveTheWorkWarningLevel()
    {
        // DEC-56: neither the defaults nor any preset or Try this, applied to the defaults, sets
        // N x R above the level.
        var definition = Lab07.Definition;
        var defaults = definition.Defaults();
        var items = new[] { (Id: "defaults", Values: defaults) }
            .Concat(definition.Presets.Select(p => (p.Id, Values: p.ApplyTo(defaults))))
            .Concat(definition.TryThis.Select(t => (t.Id, Values: t.ApplyTo(defaults))));

        foreach (var (id, values) in items)
        {
            (values[Lab07.PointsId] * values[Lab07.ReplicatesId])
                .ShouldBeLessThanOrEqualTo(Lab07.WorkWarningLevel, id);
        }

        (defaults[Lab07.PointsId] * defaults[Lab07.ReplicatesId]).ShouldBe(100_000);
        definition.TryThis.Select(t => t.ApplyTo(defaults))
            .Select(v => v[Lab07.PointsId] * v[Lab07.ReplicatesId])
            .ShouldBe([100_000, 25_000, 100_000, 20_000, 100_000]);

        // try-four-times-n's text asks to set N to 2 000: 2 000 x 50 = 100 000, still at the level.
        var fourTimesN = definition.TryThis.Single(t => t.Id == "try-four-times-n").ApplyTo(defaults);
        (2_000 * fourTimesN[Lab07.ReplicatesId]).ShouldBeLessThanOrEqualTo(Lab07.WorkWarningLevel);
    }

    [Fact]
    public void Lab07_WorkWarningLevel_IsNStarValue()
    {
        // N* (spec Q-024, R1, task 12): the largest probe of 100 000, 200 000, 500 000 and 1 000 000
        // at which a reps flick 1 -> 1 000 at t = N reached its final draw within 500 ms of the last
        // input at x6 - 200 000 missed, 100 000 passed.
        new[] { 100_000, 200_000, 500_000, 1_000_000 }.ShouldContain(Lab07.WorkWarningLevel);
        Lab07.WorkWarningLevel.ShouldBe(100_000);
    }

    [Fact]
    public void Lab07_ProductLimit_IsPointsTimesRepsFiveMillion()
    {
        var definition = Lab07.Definition;
        var defaults = definition.Defaults();

        definition.ProductLimits.ShouldBe([new ProductLimit(Lab07.PointsId, Lab07.ReplicatesId, Lab07.WorkLimit)]);
        definition.EffectiveMax(Lab07.ReplicatesId, defaults.With(Lab07.PointsId, 1_000_000)).ShouldBe(5);
        definition.EffectiveMax(Lab07.PointsId, defaults.With(Lab07.ReplicatesId, 1_000)).ShouldBe(5_000);
        definition.EffectiveMax(Lab07.ReplicatesId, defaults).ShouldBe(250);
        definition.EffectiveMax(Lab07.PointsId, defaults).ShouldBe(1_000_000);

        definition.Violations(defaults.With(Lab07.PointsId, 1_000_000).With(Lab07.ReplicatesId, 5)).ShouldBeEmpty();
        definition.Violations(defaults.With(Lab07.PointsId, 1_000_000).With(Lab07.ReplicatesId, 6))
            .ShouldBe([Lab07.PointsId, Lab07.ReplicatesId]);
    }

    [Fact]
    public void Defaults_Lab08_AreTheTableDefaults()
    {
        var definition = Lab08.Definition;
        var defaults = definition.Defaults();

        defaults[Lab08.InitialPriceId].ShouldBe(100);
        defaults[Lab08.VolatilityId].ShouldBe(20);
        defaults[Lab08.DriftId].ShouldBe(0);
        defaults[Lab08.HorizonId].ShouldBe(1);
        defaults[Lab08.StepsId].ShouldBe(250);
        defaults[Lab08.PathsId].ShouldBe(400);
        defaults[Lab08.GbmId].ShouldBe(Lab08.Off);
        defaults[Lab08.IncrementsId].ShouldBe(Lab08.Off);

        definition.Id.ShouldBe("lab08");
        definition.ProgressUnit.ShouldBe("step");
        definition.SizeParameterId.ShouldBe("steps");
        Lab08.StreamName.ShouldBe("z");
        Lab08.ProgressUnit.ShouldBe("step");
        Lab08.WorkWarningLevel.ShouldBe(100_000);
        Lab08.BandZ.ShouldBe(2);
        Lab08.PriceBinCount.ShouldBe(40);
        Lab08.IncrementBinCount.ShouldBe(40);
        Lab08.IncrementRange.ShouldBe(4);
        Lab08.Off.ShouldBe(0);
        Lab08.On.ShouldBe(1);

        definition.Parameters.Select(p => (p.Id, p.Kind, p.Class, p.Min, p.Max)).ShouldBe(
        [
            ("s0", ParameterKind.Real, ParameterClass.Model, 0, 200),
            ("sigma", ParameterKind.Real, ParameterClass.Model, 0.5, 50),
            ("nu", ParameterKind.Real, ParameterClass.Model, -50, 50),
            ("horizon", ParameterKind.Real, ParameterClass.Model, 0.1, 5),
            ("steps", ParameterKind.Integer, ParameterClass.Structure, 10, 1_000),
            ("paths", ParameterKind.Integer, ParameterClass.Size, 1, 5_000),
            ("gbm", ParameterKind.Choice, ParameterClass.View, 0, 1),
            ("incr", ParameterKind.Choice, ParameterClass.View, 0, 1),
        ]);

        // Every parameter always applies; no constraint.
        definition.Parameters.ShouldAllBe(p => p.AppliesWhen == null);
        definition.Constraints.ShouldBeEmpty();
    }

    [Fact]
    public void Lab08_WorkWarningLevel_IsNStarValue()
    {
        // N* (spec Q-029, R1, item 20): R1's floor - at x6 the 250 000 probe missed 500 ms (the
        // paths flick 1 055 ms) and so did the 100 000 probe (the flick 567 ms) before the levers;
        // the level stays at the floor, and the defaults are at it (DEC-232).
        new[] { 100_000, 250_000 }.ShouldContain(Lab08.WorkWarningLevel);
        Lab08.WorkWarningLevel.ShouldBe(100_000);
    }

    [Fact]
    public void Lab08_DefinitionInvariants_Hold()
    {
        LabDefinitionInvariants.AssertHold(Lab08.Definition);
    }

    [Fact]
    public void Lab08_SlugKeysAndClasses_AreTheDecidedValues()
    {
        var definition = Lab08.Definition;

        Lab08.Id.ShouldBe("lab08");
        Lab08.Slug.ShouldBe("bachelier-and-brownian-motion");
        definition.Slug.ShouldBe("bachelier-and-brownian-motion");
        definition.Parameters.Select(p => (p.Id, p.Key, p.Class)).ShouldBe(
        [
            ("s0", "s0", ParameterClass.Model),
            ("sigma", "sigma", ParameterClass.Model),
            ("nu", "nu", ParameterClass.Model),
            ("horizon", "horizon", ParameterClass.Model),
            ("steps", "steps", ParameterClass.Structure),
            ("paths", "paths", ParameterClass.Size),
            ("gbm", "gbm", ParameterClass.View),
            ("incr", "incr", ParameterClass.View),
        ]);

        definition.Parameter(Lab08.GbmId).Choices.ShouldBe(["off", "on"]);
        definition.Parameter(Lab08.IncrementsId).Choices.ShouldBe(["off", "on"]);
    }

    [Fact]
    public void Lab08_PresetsAndTryThis_HaveTheDecidedIdsAndValues()
    {
        static Dictionary<string, double> Set(params (string Id, double Value)[] values) =>
            values.ToDictionary(v => v.Id, v => v.Value);

        var definition = Lab08.Definition;
        const int on = Lab08.On;

        definition.Presets.Select(p => p.Id)
            .ShouldBe(["standard", "drift-up", "drift-down", "near-zero"]);
        definition.Presets.Select(p => p.Values).ShouldBe(
        [
            Set(("s0", 100), ("sigma", 20), ("nu", 0), ("horizon", 1)),
            Set(("s0", 100), ("sigma", 20), ("nu", 20), ("horizon", 1)),
            Set(("s0", 100), ("sigma", 20), ("nu", -20), ("horizon", 1)),
            Set(("s0", 20), ("sigma", 20), ("nu", 0), ("horizon", 1)),
        ]);

        definition.TryThis.Select(t => (t.Id, t.Progress)).ShouldBe(
        [
            ("try-one-path", ProgressDirective.End),
            ("try-scaling", ProgressDirective.End),
            ("try-negative-prices", ProgressDirective.End),
            ("try-gbm-agrees", ProgressDirective.End),
            ("try-gbm-diverges", ProgressDirective.End),
            ("try-increments", ProgressDirective.End),
        ]);
        definition.TryThis.Select(t => t.Values).ShouldBe(
        [
            Set(("s0", 100), ("sigma", 20), ("nu", 0), ("horizon", 1), ("steps", 250), ("paths", 1)),
            Set(("s0", 100), ("sigma", 20), ("nu", 0), ("horizon", 4), ("steps", 250), ("paths", 400)),
            Set(("s0", 20), ("sigma", 20), ("nu", 0), ("horizon", 5), ("steps", 250), ("paths", 400)),
            Set(("gbm", on), ("s0", 100), ("sigma", 5), ("nu", 0), ("horizon", 0.25), ("steps", 250), ("paths", 400)),
            Set(("gbm", on), ("s0", 40), ("sigma", 20), ("nu", 0), ("horizon", 5), ("steps", 250), ("paths", 400)),
            Set(("incr", on), ("s0", 100), ("sigma", 20), ("nu", 0), ("horizon", 1), ("steps", 250), ("paths", 400)),
        ]);
    }

    [Fact]
    public void Lab08_NoCuratedItem_IsAboveOneHundredThousand()
    {
        // DEC-206 (DEC-53's floor): no Try this sets K x M above 100 000, from any reachable state,
        // and no preset sets a size, so none raises the work already chosen.
        var definition = Lab08.Definition;
        var defaults = definition.Defaults();
        (defaults[Lab08.StepsId] * defaults[Lab08.PathsId]).ShouldBe(Lab08.WorkWarningLevel);

        foreach (var preset in definition.Presets)
        {
            preset.Values.Keys.ShouldNotContain(Lab08.StepsId, preset.Id);
            preset.Values.Keys.ShouldNotContain(Lab08.PathsId, preset.Id);
        }

        foreach (var state in LabDefinitionInvariants.ReachableStates(definition))
        {
            foreach (var tryThis in definition.TryThis)
            {
                var values = tryThis.ApplyTo(state);
                (values[Lab08.StepsId] * values[Lab08.PathsId]).ShouldBeLessThanOrEqualTo(100_000, tryThis.Id);
            }
        }

        definition.TryThis.Select(t => t.ApplyTo(defaults))
            .Select(v => v[Lab08.StepsId] * v[Lab08.PathsId])
            .ShouldBe([250, 100_000, 100_000, 100_000, 100_000, 100_000]);

        // try-one-path's text asks to raise paths to 400: 250 x 400 = 100 000, still at the floor.
        var onePath = definition.TryThis.Single(t => t.Id == "try-one-path").ApplyTo(defaults);
        (onePath[Lab08.StepsId] * 400).ShouldBeLessThanOrEqualTo(100_000);
    }

    [Fact]
    public void Lab08_HasNoProductLimit()
    {
        var definition = Lab08.Definition;
        var defaults = definition.Defaults();

        definition.ProductLimits.ShouldBeEmpty();
        definition.EffectiveMax(Lab08.StepsId, defaults.With(Lab08.PathsId, 5_000)).ShouldBe(1_000);
        definition.EffectiveMax(Lab08.PathsId, defaults.With(Lab08.StepsId, 1_000)).ShouldBe(5_000);

        // 1 000 x 5 000 = 5 000 000 is the ceiling by range alone.
        definition.Violations(defaults.With(Lab08.StepsId, 1_000).With(Lab08.PathsId, 5_000)).ShouldBeEmpty();
    }

    [Fact]
    public void Defaults_Lab09_AreTheTableDefaults()
    {
        var definition = Lab09.Definition;
        var defaults = definition.Defaults();

        defaults[Lab09.MarketMeanId].ShouldBe(0.006);
        defaults[Lab09.MarketVolatilityId].ShouldBe(0.045);
        defaults[Lab09.BetaId].ShouldBe(1.2);
        defaults[Lab09.AlphaId].ShouldBe(0);
        defaults[Lab09.IdiosyncraticVolatilityId].ShouldBe(0.05);
        defaults[Lab09.RiskFreeId].ShouldBe(0.0025);
        defaults[Lab09.PeriodsId].ShouldBe(120);
        defaults[Lab09.RawId].ShouldBe(Lab09.Off);

        definition.Id.ShouldBe("lab09");
        definition.ProgressUnit.ShouldBe("period");
        definition.SizeParameterId.ShouldBe("n");
        Lab09.MarketStreamName.ShouldBe("market");
        Lab09.AssetStreamName.ShouldBe("asset");
        Lab09.ProgressUnit.ShouldBe("period");
        Lab09.SignificanceLevel.ShouldBe(0.05);
        Lab09.Off.ShouldBe(0);
        Lab09.On.ShouldBe(1);

        definition.Parameters.Select(p => (p.Id, p.Kind, p.Class, p.Min, p.Max)).ShouldBe(
        [
            ("mx", ParameterKind.Real, ParameterClass.Model, -0.02, 0.03),
            ("sx", ParameterKind.Real, ParameterClass.Model, 0.01, 0.10),
            ("beta", ParameterKind.Real, ParameterClass.Model, -1, 3),
            ("alpha", ParameterKind.Real, ParameterClass.Model, -0.02, 0.02),
            ("se", ParameterKind.Real, ParameterClass.Model, 0, 0.10),
            ("rf", ParameterKind.Real, ParameterClass.Model, 0, 0.01),
            ("n", ParameterKind.Integer, ParameterClass.Size, 3, 2_000),
            ("raw", ParameterKind.Choice, ParameterClass.View, 0, 1),
        ]);

        // Every parameter always applies; no constraint.
        definition.Parameters.ShouldAllBe(p => p.AppliesWhen == null);
        definition.Constraints.ShouldBeEmpty();
    }

    [Fact]
    public void Lab09_WorkWarningLevel_IsTwoThousand()
    {
        // Spec Q-030, R1: the level starts at the largest n, so the notice is unreachable unless
        // spec Q-031's measurement lowers it.
        Lab09.WorkWarningLevel.ShouldBe(2_000);
        Lab09.WorkWarningLevel.ShouldBe((int)Lab09.Definition.Parameter(Lab09.PeriodsId).Max);
    }

    [Fact]
    public void Lab09_SmlBetas_AreTheFiveDocValues()
    {
        Lab09.SmlBetas.ShouldBe([0.5, 0.8, 1.0, 1.5, 2.0]);
    }

    [Fact]
    public void Lab09_DefinitionInvariants_Hold()
    {
        LabDefinitionInvariants.AssertHold(Lab09.Definition);
    }

    [Fact]
    public void Lab09_SlugKeysAndClasses_AreTheDecidedValues()
    {
        var definition = Lab09.Definition;

        Lab09.Id.ShouldBe("lab09");
        Lab09.Slug.ShouldBe("sharpe-and-the-capm");
        definition.Slug.ShouldBe("sharpe-and-the-capm");
        definition.Parameters.Select(p => (p.Id, p.Key, p.Class)).ShouldBe(
        [
            ("mx", "mx", ParameterClass.Model),
            ("sx", "sx", ParameterClass.Model),
            ("beta", "beta", ParameterClass.Model),
            ("alpha", "alpha", ParameterClass.Model),
            ("se", "se", ParameterClass.Model),
            ("rf", "rf", ParameterClass.Model),
            ("n", "n", ParameterClass.Size),
            ("raw", "raw", ParameterClass.View),
        ]);

        definition.Parameter(Lab09.RawId).Choices.ShouldBe(["off", "on"]);
    }

    [Fact]
    public void Lab09_PresetsAndTryThis_HaveTheDecidedIdsAndValues()
    {
        static Dictionary<string, double> Set(params (string Id, double Value)[] values) =>
            values.ToDictionary(v => v.Id, v => v.Value);

        var definition = Lab09.Definition;

        definition.Presets.Select(p => p.Id)
            .ShouldBe(["typical", "defensive", "aggressive", "index-fund"]);
        definition.Presets.Select(p => p.Values).ShouldBe(
        [
            Set(("beta", 1.2), ("alpha", 0), ("se", 0.05)),
            Set(("beta", 0.6), ("alpha", 0), ("se", 0.03)),
            Set(("beta", 1.8), ("alpha", 0), ("se", 0.08)),
            Set(("beta", 1), ("alpha", 0), ("se", 0)),
        ]);

        definition.TryThis.Select(t => (t.Id, t.Progress)).ShouldBe(
        [
            ("try-one-year", ProgressDirective.End),
            ("try-noise-alpha", ProgressDirective.End),
            ("try-true-alpha", ProgressDirective.End),
            ("try-diversifiable", ProgressDirective.End),
            ("try-sml", ProgressDirective.End),
        ]);
        definition.TryThis.Select(t => t.Values).ShouldBe(
        [
            Set(("mx", 0.006), ("sx", 0.045), ("beta", 1.2), ("alpha", 0), ("se", 0.05), ("rf", 0.0025), ("n", 12)),
            Set(("mx", 0.006), ("sx", 0.045), ("beta", 1.2), ("alpha", 0), ("se", 0.05), ("rf", 0.0025), ("n", 60)),
            Set(("mx", 0.006), ("sx", 0.045), ("beta", 1.2), ("alpha", 0.005), ("se", 0.02), ("rf", 0.0025), ("n", 240)),
            Set(("mx", 0.006), ("sx", 0.045), ("beta", 1), ("alpha", 0), ("se", 0.10), ("rf", 0.0025), ("n", 120)),
            Set(("mx", 0.006), ("sx", 0.045), ("beta", 1.2), ("alpha", 0), ("se", 0.05), ("rf", 0.0025), ("n", 2_000)),
        ]);

        // No curated item sets the view; raw and the seed are kept.
        definition.Presets.ShouldAllBe(p => !p.Values.ContainsKey(Lab09.RawId));
        definition.TryThis.ShouldAllBe(t => !t.Values.ContainsKey(Lab09.RawId));
    }

    [Fact]
    public void Lab09_NoCuratedItem_IsAboveWorkWarningLevel()
    {
        // DEC-56 (F2): no Try this sets n above the level, from any reachable state, and no preset
        // sets n, so none raises the work already chosen; try-sml takes the largest rung at or below it.
        var definition = Lab09.Definition;
        var defaults = definition.Defaults();
        defaults[Lab09.PeriodsId].ShouldBeLessThanOrEqualTo(Lab09.WorkWarningLevel);

        foreach (var preset in definition.Presets)
        {
            preset.Values.Keys.ShouldNotContain(Lab09.PeriodsId, preset.Id);
        }

        foreach (var state in LabDefinitionInvariants.ReachableStates(definition))
        {
            foreach (var tryThis in definition.TryThis)
            {
                tryThis.ApplyTo(state)[Lab09.PeriodsId].ShouldBeLessThanOrEqualTo(Lab09.WorkWarningLevel, tryThis.Id);
            }
        }

        definition.TryThis.Single(t => t.Id == "try-sml").Values[Lab09.PeriodsId].ShouldBe(Lab09.WorkWarningLevel);
    }

    [Fact]
    public void Lab09_HasNoProductLimit()
    {
        var definition = Lab09.Definition;
        var defaults = definition.Defaults();

        definition.ProductLimits.ShouldBeEmpty();
        definition.EffectiveMax(Lab09.PeriodsId, defaults).ShouldBe(2_000);
        definition.Violations(defaults.With(Lab09.PeriodsId, 2_000)).ShouldBeEmpty();
    }

    [Fact]
    public void Defaults_Lab10_AreTheTableDefaults()
    {
        var definition = Lab10.Definition;
        var defaults = definition.Defaults();

        defaults[Lab10.TabId].ShouldBe((int)Lab10Tab.Price);
        defaults[Lab10.TypeId].ShouldBe((int)OptionType.Call);
        defaults[Lab10.SpotId].ShouldBe(100);
        defaults[Lab10.StrikeId].ShouldBe(100);
        defaults[Lab10.MaturityId].ShouldBe(1);
        defaults[Lab10.RateId].ShouldBe(0.03);
        defaults[Lab10.VolatilityId].ShouldBe(0.2);
        defaults[Lab10.DriftId].ShouldBe(0.08);
        defaults[Lab10.PathsId].ShouldBe(20_000);
        defaults[Lab10.MeasureId].ShouldBe((int)Lab10Measure.Q);
        defaults[Lab10.HedgePathsId].ShouldBe(100);
        defaults[Lab10.RebalancingId].ShouldBe((int)Lab10Rebalancing.Weekly);
        defaults[Lab10.HedgeVolatilityChoiceId].ShouldBe(Lab10.Same);
        defaults[Lab10.HedgeVolatilityId].ShouldBe(0.2);
        defaults[Lab10.CostId].ShouldBe(0);

        definition.Id.ShouldBe("lab10");
        definition.ProgressUnit.ShouldBe("path");
        definition.SizeParameterId.ShouldBeNull();
        definition.ProgressBound.ShouldNotBeNull();

        definition.Parameters.Select(p => (p.Id, p.Kind, p.Min, p.Max)).ShouldBe(
        [
            ("tab", ParameterKind.Choice, 0, 2),
            ("type", ParameterKind.Choice, 0, 1),
            ("s0", ParameterKind.Real, 10, 300),
            ("strike", ParameterKind.Real, 10, 300),
            ("maturity", ParameterKind.Real, 0, 3),
            ("rate", ParameterKind.Real, -0.02, 0.10),
            ("sigma", ParameterKind.Real, 0, 1),
            ("mu", ParameterKind.Real, -0.20, 0.30),
            ("paths", ParameterKind.Integer, 1, 200_000),
            ("measure", ParameterKind.Choice, 0, 1),
            ("hpaths", ParameterKind.Integer, 1, 2_000),
            ("rebal", ParameterKind.Choice, 0, 3),
            ("hvol", ParameterKind.Choice, 0, 1),
            ("sigmah", ParameterKind.Real, 0.01, 1),
            ("cost", ParameterKind.Real, 0, 0.01),
        ]);

        // No constraint, no product limit.
        definition.Constraints.ShouldBeEmpty();
        definition.ProductLimits.ShouldBeEmpty();
    }

    [Fact]
    public void Lab10_DefinitionInvariants_Hold()
    {
        LabDefinitionInvariants.AssertHold(Lab10.Definition);
    }

    [Fact]
    public void Lab10_SlugKeysAndClasses_AreTheDecidedValues()
    {
        var definition = Lab10.Definition;

        Lab10.Id.ShouldBe("lab10");
        Lab10.Slug.ShouldBe("black-scholes-and-replication");
        definition.Slug.ShouldBe("black-scholes-and-replication");
        definition.Parameters.Select(p => (p.Id, p.Key, p.Class)).ShouldBe(
        [
            ("tab", "tab", ParameterClass.View),
            ("type", "type", ParameterClass.Model),
            ("s0", "s0", ParameterClass.Model),
            ("strike", "strike", ParameterClass.Model),
            ("maturity", "maturity", ParameterClass.Model),
            ("rate", "rate", ParameterClass.Model),
            ("sigma", "sigma", ParameterClass.Model),
            ("mu", "mu", ParameterClass.Model),
            ("paths", "paths", ParameterClass.Size),
            ("measure", "measure", ParameterClass.Model),
            ("hpaths", "hpaths", ParameterClass.Size),
            ("rebal", "rebal", ParameterClass.Model),
            ("hvol", "hvol", ParameterClass.Model),
            ("sigmah", "sigmah", ParameterClass.Model),
            ("cost", "cost", ParameterClass.Model),
        ]);

        definition.Parameter(Lab10.TabId).Choices.ShouldBe(["price", "monte-carlo", "hedging"]);
        definition.Parameter(Lab10.TypeId).Choices.ShouldBe(["call", "put"]);
        definition.Parameter(Lab10.MeasureId).Choices.ShouldBe(["q", "p"]);
        definition.Parameter(Lab10.RebalancingId).Choices.ShouldBe(["daily", "weekly", "monthly", "quarterly"]);
        definition.Parameter(Lab10.HedgeVolatilityChoiceId).Choices.ShouldBe(["same", "own"]);

        // The choice indexes are the enums' values.
        ((int)Lab10Tab.Price, (int)Lab10Tab.MonteCarlo, (int)Lab10Tab.Hedging).ShouldBe((0, 1, 2));
        ((int)OptionType.Call, (int)OptionType.Put).ShouldBe((0, 1));
        ((int)Lab10Measure.Q, (int)Lab10Measure.P).ShouldBe((0, 1));
        ((int)Lab10Rebalancing.Daily, (int)Lab10Rebalancing.Weekly, (int)Lab10Rebalancing.Monthly,
            (int)Lab10Rebalancing.Quarterly).ShouldBe((0, 1, 2, 3));
        (Lab10.Same, Lab10.Own).ShouldBe((0, 1));
    }

    [Fact]
    public void Lab10_TabSpecificParameters_ApplyOnEveryTab()
    {
        // Spec Q-033, question 5: no parameter depends on the tab, so a tab switch never loses state.
        var definition = Lab10.Definition;

        definition.Parameters.ShouldAllBe(p => p.AppliesWhen == null || p.AppliesWhen.ParameterId != Lab10.TabId);
        foreach (var tab in new[] { Lab10Tab.Price, Lab10Tab.MonteCarlo, Lab10Tab.Hedging })
        {
            var values = definition.Defaults().With(Lab10.TabId, (int)tab);
            foreach (var parameter in definition.Parameters.Where(p => p.Id != Lab10.HedgeVolatilityId))
            {
                definition.Applies(parameter.Id, values).ShouldBeTrue($"{tab}: {parameter.Id}");
            }
        }
    }

    [Fact]
    public void Lab10_HedgeVolatility_AppliesOnlyWhenOwn()
    {
        var definition = Lab10.Definition;
        var defaults = definition.Defaults();

        var condition = definition.Parameter(Lab10.HedgeVolatilityId).AppliesWhen.ShouldNotBeNull();
        condition.ParameterId.ShouldBe(Lab10.HedgeVolatilityChoiceId);
        condition.ChoiceIndexes.ShouldBe([Lab10.Own]);
        definition.Parameters.Where(p => p.Id != Lab10.HedgeVolatilityId).ShouldAllBe(p => p.AppliesWhen == null);
        definition.Applies(Lab10.HedgeVolatilityId, defaults).ShouldBeFalse();
        definition.Applies(Lab10.HedgeVolatilityId, defaults.With(Lab10.HedgeVolatilityChoiceId, Lab10.Own)).ShouldBeTrue();

        // Under same an out-of-range sigmah is never checked.
        definition.Violations(defaults.With(Lab10.HedgeVolatilityId, 0)).ShouldBeEmpty();
        definition.Violations(defaults.With(Lab10.HedgeVolatilityChoiceId, Lab10.Own).With(Lab10.HedgeVolatilityId, 0))
            .ShouldBe([Lab10.HedgeVolatilityId]);
    }

    [Fact]
    public void Lab10_ProgressMaxOf_IsNoneOnPricePathsOnMonteCarloStepsOnHedging()
    {
        var definition = Lab10.Definition;
        var defaults = definition.Defaults();
        var price = defaults.With(Lab10.TabId, (int)Lab10Tab.Price);
        var monteCarlo = defaults.With(Lab10.TabId, (int)Lab10Tab.MonteCarlo);
        var hedging = defaults.With(Lab10.TabId, (int)Lab10Tab.Hedging);

        definition.ProgressMaxOf(price).ShouldBeNull();
        definition.ProgressMaxOf(price.With(Lab10.PathsId, 7).With(Lab10.MaturityId, 3)).ShouldBeNull();

        definition.ProgressMaxOf(monteCarlo).ShouldBe(20_000);
        definition.ProgressMaxOf(monteCarlo.With(Lab10.PathsId, 7)).ShouldBe(7);
        definition.ProgressMaxOf(monteCarlo.With(Lab10.MaturityId, 0)).ShouldBe(20_000);

        definition.ProgressMaxOf(hedging).ShouldBe(252);
        definition.ProgressMaxOf(hedging.With(Lab10.MaturityId, 3)).ShouldBe(756);
        definition.ProgressMaxOf(hedging.With(Lab10.MaturityId, 0.125)).ShouldBe(32);
        definition.ProgressMaxOf(hedging.With(Lab10.HedgePathsId, 7)).ShouldBe(252);
        definition.ProgressMaxOf(hedging.With(Lab10.MaturityId, 0)).ShouldBeNull();
        definition.ProgressMaxOf(hedging.With(Lab10.VolatilityId, 0)).ShouldBeNull();
        definition.ProgressMaxOf(hedging.With(Lab10.MaturityId, 0.04).With(Lab10.VolatilityId, 5e-324)).ShouldBeNull();
        definition.ProgressMaxOf(hedging.With(Lab10.MaturityId, 0.04)).ShouldBe(10);
    }

    [Fact]
    public void Lab10_HedgeSteps_RoundsHalfAwayWithAtLeastOne()
    {
        Lab10.HedgeSteps(0.001).ShouldBe(1);
        Lab10.HedgeSteps(1).ShouldBe(252);
        Lab10.HedgeSteps(3).ShouldBe(756);
        Lab10.HedgeSteps(0.125).ShouldBe(32);
        Lab10.HedgeSteps(1e-300).ShouldBe(1);

        Should.Throw<ArgumentOutOfRangeException>(() => Lab10.HedgeSteps(0));
        Should.Throw<ArgumentOutOfRangeException>(() => Lab10.HedgeSteps(-1));
        Should.Throw<ArgumentOutOfRangeException>(() => Lab10.HedgeSteps(double.NaN));
        Should.Throw<ArgumentOutOfRangeException>(() => Lab10.HedgeSteps(double.PositiveInfinity));
    }

    [Fact]
    public void Lab10_StepsBetween_IsOneFiveTwentyOneSixtyThree()
    {
        Lab10.StepsBetween(Lab10Rebalancing.Daily).ShouldBe(1);
        Lab10.StepsBetween(Lab10Rebalancing.Weekly).ShouldBe(5);
        Lab10.StepsBetween(Lab10Rebalancing.Monthly).ShouldBe(21);
        Lab10.StepsBetween(Lab10Rebalancing.Quarterly).ShouldBe(63);
        Should.Throw<ArgumentOutOfRangeException>(() => Lab10.StepsBetween((Lab10Rebalancing)4));
    }

    [Fact]
    public void Lab10_PresetsAndTryThis_HaveTheDecidedIdsAndValues()
    {
        static Dictionary<string, double> Set(params (string Id, double Value)[] values) =>
            values.ToDictionary(v => v.Id, v => v.Value);

        static (string, double)[] Atm(int tab) =>
            [("tab", tab), ("type", 0), ("s0", 100), ("strike", 100), ("maturity", 1), ("rate", 0.03), ("sigma", 0.2)];

        var definition = Lab10.Definition;

        definition.Presets.Select(p => p.Id)
            .ShouldBe(["at-the-money", "in-the-money", "out-of-the-money", "high-volatility"]);
        definition.Presets.Select(p => p.Values).ShouldBe(
        [
            Set(("type", 0), ("s0", 100), ("strike", 100), ("maturity", 1), ("rate", 0.03), ("sigma", 0.2)),
            Set(("type", 0), ("s0", 120), ("strike", 100), ("maturity", 1), ("rate", 0.03), ("sigma", 0.2)),
            Set(("type", 0), ("s0", 80), ("strike", 100), ("maturity", 1), ("rate", 0.03), ("sigma", 0.2)),
            Set(("type", 0), ("s0", 100), ("strike", 100), ("maturity", 1), ("rate", 0.03), ("sigma", 0.6)),
        ]);

        definition.TryThis.Select(t => (t.Id, t.Progress)).ShouldBe(
        [
            ("try-mu-moves-nothing", ProgressDirective.Keep),
            ("try-near-expiry", ProgressDirective.Keep),
            ("try-parity", ProgressDirective.Keep),
            ("try-monte-carlo-converges", ProgressDirective.End),
            ("try-wrong-measure", ProgressDirective.End),
            ("try-deep-out-of-the-money", ProgressDirective.End),
            ("try-hedge-weekly", ProgressDirective.End),
            ("try-hedge-daily", ProgressDirective.End),
            ("try-wrong-hedge-volatility", ProgressDirective.End),
            ("try-costs", ProgressDirective.End),
        ]);

        (string, double)[] hedge = [.. Atm(2), ("hpaths", 100), ("rebal", 1), ("hvol", 0), ("cost", 0)];
        Dictionary<string, double>[] expected =
        [
            Set([.. Atm(0), ("mu", 0.25)]),
            Set([.. Atm(0).Where(v => v.Item1 != "maturity"), ("maturity", 0.05)]),
            Set([.. Atm(0).Where(v => v.Item1 != "type"), ("type", 1)]),
            Set([.. Atm(1), ("paths", 20_000), ("measure", 0)]),
            Set([.. Atm(1), ("paths", 20_000), ("measure", 1), ("mu", 0.2)]),
            Set([.. Atm(1).Where(v => v.Item1 != "strike"), ("strike", 160), ("paths", 20_000), ("measure", 0)]),
            Set(hedge),
            Set([.. hedge.Where(v => v.Item1 != "rebal"), ("rebal", 0)]),
            Set([.. hedge.Where(v => v.Item1 != "hvol"), ("hvol", 1), ("sigmah", 0.3)]),
            Set([.. hedge.Where(v => v.Item1 is not ("rebal" or "cost")), ("rebal", 0), ("cost", 0.005)]),
        ];
        definition.TryThis.Count.ShouldBe(expected.Length);
        for (var i = 0; i < expected.Length; i++)
        {
            definition.TryThis[i].Values.ShouldBe(expected[i], ignoreOrder: true, definition.TryThis[i].Id);
        }

        // Three items per tab on price and monte-carlo, four on hedging; presets keep the tab and mu.
        definition.TryThis.GroupBy(t => t.Values[Lab10.TabId]).Select(g => (g.Key, g.Count()))
            .ShouldBe([(0, 3), (1, 3), (2, 4)]);
        definition.Presets.ShouldAllBe(p => !p.Values.ContainsKey(Lab10.TabId) && !p.Values.ContainsKey(Lab10.DriftId));
    }

    [Fact]
    public void Lab10_NoCuratedSize_IsAboveTheTabDefault()
    {
        // DEC-274: every curated size at or below the tab's default; no preset sets a size.
        var definition = Lab10.Definition;
        var defaults = definition.Defaults();

        foreach (var preset in definition.Presets)
        {
            preset.Values.Keys.ShouldNotContain(Lab10.PathsId, preset.Id);
            preset.Values.Keys.ShouldNotContain(Lab10.HedgePathsId, preset.Id);
        }

        foreach (var tryThis in definition.TryThis)
        {
            if (tryThis.Values.TryGetValue(Lab10.PathsId, out var paths))
            {
                paths.ShouldBeLessThanOrEqualTo(defaults[Lab10.PathsId], tryThis.Id);
            }

            if (tryThis.Values.TryGetValue(Lab10.HedgePathsId, out var hedgePaths))
            {
                hedgePaths.ShouldBeLessThanOrEqualTo(defaults[Lab10.HedgePathsId], tryThis.Id);
            }
        }

        defaults[Lab10.PathsId].ShouldBeLessThanOrEqualTo(Lab10.MonteCarloWorkWarningLevel);
    }

    [Fact]
    public void Lab10_ConstantsAreTheDecidedValues()
    {
        Lab10.MonteCarloStreamName.ShouldBe("mc");
        Lab10.HedgeStreamName.ShouldBe("hedge");
        Lab10.ProgressUnit.ShouldBe("path");
        Lab10.MonteCarloProgressUnit.ShouldBe("path");
        Lab10.HedgeProgressUnit.ShouldBe("step");
        Lab10.TerminalBinCount.ShouldBe(40);
    }

    [Fact]
    public void Lab10_MonteCarloWorkWarningLevel_IsNStarValue()
    {
        // N* (spec Q-035, R1): Q-029's method on the 1-2-5 ladder from 20 000. The level stays at
        // the default N until the review round measures tab B at x6.
        new[] { 5_000, 10_000, 20_000, 50_000, 100_000, 200_000 }.ShouldContain(Lab10.MonteCarloWorkWarningLevel);
        Lab10.MonteCarloWorkWarningLevel.ShouldBe(50_000);
    }

    [Fact]
    public void Lab10_HedgeWorkWarningLevel_IsNStarValue()
    {
        // N* (spec Q-036, R1): the largest passing M x 252 on the M ladder 100, 200, 500, 1 000,
        // 2 000 at T = 1, measured at x6: M 100 passes, M 200 fails (DEC-319).
        new[] { 100 * 252, 200 * 252, 500 * 252, 1_000 * 252, 2_000 * 252 }.ShouldContain(Lab10.HedgeWorkWarningLevel);
        Lab10.HedgeWorkWarningLevel.ShouldBe(25_200);
    }

    [Fact]
    public void Defaults_Lab11_AreTheTableDefaults()
    {
        var definition = Lab11.Definition;
        var defaults = definition.Defaults();

        defaults[Lab11.BaseVolatilityId].ShouldBe(0.20);
        defaults[Lab11.SkewId].ShouldBe(-0.3);
        defaults[Lab11.CurvatureId].ShouldBe(0.1);
        defaults[Lab11.TermSlopeId].ShouldBe(0);
        defaults[Lab11.NoiseId].ShouldBe(0);
        defaults[Lab11.SmoothingId].ShouldBe(0);
        defaults[Lab11.SliceMaturityId].ShouldBe(0.5);
        defaults[Lab11.SurfaceId].ShouldBe((int)Lab11Surface.Recovered);

        definition.Id.ShouldBe("lab11");
        definition.ProgressUnit.ShouldBe("item");
        Lab11.StreamName.ShouldBe("noise");
        Lab11.ProgressUnit.ShouldBe("item");
        Lab11.InitialPrice.ShouldBe(100);

        definition.Parameters.Select(p => (p.Id, p.Kind, p.Class, p.Min, p.Max)).ShouldBe(
        [
            ("sigma0", ParameterKind.Real, ParameterClass.Model, 0.05, 0.60),
            ("skew", ParameterKind.Real, ParameterClass.Model, -0.5, 0.5),
            ("curv", ParameterKind.Real, ParameterClass.Model, 0, 0.5),
            ("slope", ParameterKind.Real, ParameterClass.Model, -0.3, 0.5),
            ("noise", ParameterKind.Real, ParameterClass.Model, 0, 0.05),
            ("smooth", ParameterKind.Real, ParameterClass.Model, 0, 10),
            ("tstar", ParameterKind.Real, ParameterClass.View, 0.02, 1.98),
            ("surface", ParameterKind.Choice, ParameterClass.View, 0, 4),
        ]);

        // Every parameter always applies; no constraint, no product limit.
        definition.Parameters.ShouldAllBe(p => p.AppliesWhen == null);
        definition.Constraints.ShouldBeEmpty();
        definition.ProductLimits.ShouldBeEmpty();
    }

    [Fact]
    public void Lab11_DefinitionInvariants_Hold()
    {
        LabDefinitionInvariants.AssertHold(Lab11.Definition);
    }

    [Fact]
    public void Lab11_SlugKeysAndClasses_AreTheDecidedValues()
    {
        var definition = Lab11.Definition;

        Lab11.Id.ShouldBe("lab11");
        Lab11.Slug.ShouldBe("dupire-and-local-volatility");
        definition.Slug.ShouldBe("dupire-and-local-volatility");
        definition.Parameters.Select(p => (p.Id, p.Key, p.Class)).ShouldBe(
        [
            ("sigma0", "sigma0", ParameterClass.Model),
            ("skew", "skew", ParameterClass.Model),
            ("curv", "curv", ParameterClass.Model),
            ("slope", "slope", ParameterClass.Model),
            ("noise", "noise", ParameterClass.Model),
            ("smooth", "smooth", ParameterClass.Model),
            ("tstar", "tstar", ParameterClass.View),
            ("surface", "surface", ParameterClass.View),
        ]);
        (Lab11.BaseVolatilityId, Lab11.SkewId, Lab11.CurvatureId, Lab11.TermSlopeId)
            .ShouldBe(("sigma0", "skew", "curv", "slope"));
        (Lab11.NoiseId, Lab11.SmoothingId, Lab11.SliceMaturityId, Lab11.SurfaceId)
            .ShouldBe(("noise", "smooth", "tstar", "surface"));

        definition.Parameter(Lab11.SurfaceId).Choices.ShouldBe(["local", "price", "implied", "recovered", "error"]);
        ((int)Lab11Surface.Local, (int)Lab11Surface.Price, (int)Lab11Surface.Implied, (int)Lab11Surface.Recovered,
            (int)Lab11Surface.Error).ShouldBe((0, 1, 2, 3, 4));
    }

    [Fact]
    public void Lab11_PresetsAndTryThis_HaveTheDecidedIdsAndValues()
    {
        static Dictionary<string, double> Set(params (string Id, double Value)[] values) =>
            values.ToDictionary(v => v.Id, v => v.Value);

        var definition = Lab11.Definition;
        const int local = (int)Lab11Surface.Local;
        const int recovered = (int)Lab11Surface.Recovered;

        // DEC-338: each preset sets sigma0, skew, curv and slope only.
        definition.Presets.Select(p => p.Id).ShouldBe(["flat", "equity-skew", "smile", "rising-term"]);
        definition.Presets.Select(p => p.Values).ShouldBe(
        [
            Set(("sigma0", 0.20), ("skew", 0), ("curv", 0), ("slope", 0)),
            Set(("sigma0", 0.20), ("skew", -0.3), ("curv", 0.1), ("slope", 0)),
            Set(("sigma0", 0.20), ("skew", 0), ("curv", 0.4), ("slope", 0)),
            Set(("sigma0", 0.20), ("skew", -0.3), ("curv", 0.1), ("slope", 0.4)),
        ]);

        // equity-skew is the defaults' model values.
        var defaults = definition.Defaults();
        definition.Presets.Single(p => p.Id == "equity-skew").ApplyTo(defaults).ShouldBe(defaults);

        // DEC-339: in this order, each keeping the seed and progress (no progress, spec Q-032 C4).
        definition.TryThis.Select(t => (t.Id, t.Progress)).ShouldBe(
        [
            ("try-flat-control", ProgressDirective.Keep),
            ("try-implied-flatter", ProgressDirective.Keep),
            ("try-noise", ProgressDirective.Keep),
            ("try-smoothing", ProgressDirective.Keep),
            ("try-term", ProgressDirective.Keep),
        ]);

        Dictionary<string, double>[] expected =
        [
            Set(("sigma0", 0.20), ("skew", 0), ("curv", 0), ("slope", 0), ("noise", 0), ("smooth", 0), ("surface", recovered)),
            Set(("sigma0", 0.20), ("skew", -0.3), ("curv", 0.1), ("slope", 0), ("noise", 0), ("smooth", 0), ("tstar", 0.5)),
            Set(("sigma0", 0.20), ("skew", -0.3), ("curv", 0.1), ("slope", 0), ("noise", 0.01), ("smooth", 0), ("surface", recovered)),
            Set(("sigma0", 0.20), ("skew", -0.3), ("curv", 0.1), ("slope", 0), ("noise", 0.01), ("smooth", 4), ("surface", recovered)),
            Set(("sigma0", 0.20), ("skew", -0.3), ("curv", 0.1), ("slope", 0.4), ("noise", 0), ("smooth", 0), ("surface", local)),
        ];
        definition.TryThis.Count.ShouldBe(expected.Length);
        for (var i = 0; i < expected.Length; i++)
        {
            definition.TryThis[i].Values.ShouldBe(expected[i], ignoreOrder: true, definition.TryThis[i].Id);
        }

        // try-noise and try-smoothing hold the defaults' model values.
        foreach (var id in new[] { "try-noise", "try-smoothing" })
        {
            var applied = definition.TryThis.Single(t => t.Id == id).ApplyTo(defaults);
            foreach (var model in new[] { Lab11.BaseVolatilityId, Lab11.SkewId, Lab11.CurvatureId, Lab11.TermSlopeId })
            {
                applied[model].ShouldBe(defaults[model], $"{id}: {model}");
            }
        }
    }

    [Fact]
    public void Lab11_HasNoProgress()
    {
        // Spec Q-032: no size parameter, no bound, so no state has progress.
        var definition = Lab11.Definition;

        definition.SizeParameterId.ShouldBeNull();
        definition.ProgressBound.ShouldBeNull();
        foreach (var state in LabDefinitionInvariants.ReachableStates(definition))
        {
            definition.ProgressMaxOf(state).ShouldBeNull();
        }

        definition.ProgressMaxOf(definition.Defaults().With(Lab11.SmoothingId, 10).With(Lab11.NoiseId, 0.05)).ShouldBeNull();
    }

    [Fact]
    public void Lab11_WorkWarningLevel_IsWorkItems()
    {
        // The whole run is the level, so the work notice never shows (spec Q-037, question 7).
        Lab11.WorkWarningLevel.ShouldBe(Lab11Grid.WorkItems);
        Lab11.WorkWarningLevel.ShouldBe(2_850);
    }

    [Fact]
    public void Lab12_WorkWarningLevelAndGridExponent_AreNStarValues()
    {
        Lab12.WorkWarningLevel.ShouldBe(50_000);
        Lab12.GridWarningExponent.ShouldBe(14);
    }

    [Fact]
    public void Defaults_Lab12_AreTheTableDefaults()
    {
        var definition = Lab12.Definition;
        var defaults = definition.Defaults();

        defaults[Lab12.SpotId].ShouldBe(100);
        defaults[Lab12.RateId].ShouldBe(0.03);
        defaults[Lab12.VolatilityId].ShouldBe(0.2);
        defaults[Lab12.MaturityId].ShouldBe(1);
        defaults[Lab12.GridExponentId].ShouldBe(12);
        defaults[Lab12.FrequencyStepId].ShouldBe(0.25);
        defaults[Lab12.DampingId].ShouldBe(1.5);
        defaults[Lab12.QuadratureId].ShouldBe(Lab12.Simpson);
        defaults[Lab12.InterpolationId].ShouldBe(Lab12.Cubic);
        defaults[Lab12.PathsId].ShouldBe(50_000);
        defaults[Lab12.IntegrandStrikeId].ShouldBe(1);

        definition.Id.ShouldBe("lab12");
        definition.ProgressUnit.ShouldBe("path");
        Lab12.StreamName.ShouldBe("z");
        Lab12.ProgressUnit.ShouldBe("path");
        Lab12.WorkWarningLevel.ShouldBe(50_000);
        Lab12.GridWarningExponent.ShouldBe(14);
        (Lab12.McStrikeCount, Lab12.AccuracyStrikeCount).ShouldBe((7, 141));
        (Lab12.WindowLow, Lab12.WindowHigh, Lab12.AccuracyLow, Lab12.AccuracyHigh).ShouldBe((0.5, 2.0, 0.7, 1.4));

        definition.Parameters.Select(p => (p.Id, p.Kind, p.Class, p.Min, p.Max)).ShouldBe(
        [
            ("s0", ParameterKind.Real, ParameterClass.Model, 10, 300),
            ("rate", ParameterKind.Real, ParameterClass.Model, -0.02, 0.10),
            ("sigma", ParameterKind.Real, ParameterClass.Model, 0, 1),
            ("maturity", ParameterKind.Real, ParameterClass.Model, 0.05, 3),
            ("n", ParameterKind.Integer, ParameterClass.Structure, 6, 16),
            ("eta", ParameterKind.Real, ParameterClass.Structure, 0.01, 1),
            ("damping", ParameterKind.Real, ParameterClass.Model, 0.1, 5),
            ("quad", ParameterKind.Choice, ParameterClass.Structure, 0, 1),
            ("interp", ParameterKind.Choice, ParameterClass.Structure, 0, 1),
            ("paths", ParameterKind.Integer, ParameterClass.Size, 1_000, 200_000),
            ("kstar", ParameterKind.Real, ParameterClass.View, 0.5, 2),
        ]);

        // Every parameter always applies; no constraint.
        definition.Parameters.ShouldAllBe(p => p.AppliesWhen == null);
        definition.Constraints.ShouldBeEmpty();
    }

    [Fact]
    public void Lab12_DefinitionInvariants_Hold()
    {
        LabDefinitionInvariants.AssertHold(Lab12.Definition);
    }

    [Fact]
    public void Lab12_SlugKeysAndClasses_AreTheDecidedValues()
    {
        var definition = Lab12.Definition;

        Lab12.Id.ShouldBe("lab12");
        Lab12.Slug.ShouldBe("carr-madan-and-fft-pricing");
        definition.Slug.ShouldBe("carr-madan-and-fft-pricing");
        definition.Parameters.Select(p => (p.Id, p.Key, p.Class)).ShouldBe(
        [
            ("s0", "s0", ParameterClass.Model),
            ("rate", "rate", ParameterClass.Model),
            ("sigma", "sigma", ParameterClass.Model),
            ("maturity", "maturity", ParameterClass.Model),
            ("n", "n", ParameterClass.Structure),
            ("eta", "eta", ParameterClass.Structure),
            ("damping", "damping", ParameterClass.Model),
            ("quad", "quad", ParameterClass.Structure),
            ("interp", "interp", ParameterClass.Structure),
            ("paths", "paths", ParameterClass.Size),
            ("kstar", "kstar", ParameterClass.View),
        ]);
        (Lab12.SpotId, Lab12.RateId, Lab12.VolatilityId, Lab12.MaturityId)
            .ShouldBe(("s0", "rate", "sigma", "maturity"));
        (Lab12.GridExponentId, Lab12.FrequencyStepId, Lab12.DampingId, Lab12.QuadratureId, Lab12.InterpolationId)
            .ShouldBe(("n", "eta", "damping", "quad", "interp"));
        (Lab12.PathsId, Lab12.IntegrandStrikeId).ShouldBe(("paths", "kstar"));

        // The model keys are LAB10's (spec Q-033), maturity from 0.05 the one deviation.
        (Lab12.SpotId, Lab12.RateId, Lab12.VolatilityId, Lab12.MaturityId)
            .ShouldBe((Lab10.SpotId, Lab10.RateId, Lab10.VolatilityId, Lab10.MaturityId));

        definition.Parameter(Lab12.QuadratureId).Choices.ShouldBe(["simpson", "trapezoid"]);
        definition.Parameter(Lab12.InterpolationId).Choices.ShouldBe(["cubic", "linear"]);
        (Lab12.Simpson, Lab12.Trapezoid, Lab12.Cubic, Lab12.Linear).ShouldBe((0, 1, 0, 1));
        ((int)Lab12Quadrature.Simpson, (int)Lab12Quadrature.Trapezoid).ShouldBe((0, 1));
        ((int)Lab12Interpolation.Cubic, (int)Lab12Interpolation.Linear).ShouldBe((0, 1));
    }

    [Fact]
    public void Lab12_HasNoProgress()
    {
        // Spec Q-032: no size parameter, no bound, so no state has progress; paths is not the size parameter.
        var definition = Lab12.Definition;

        definition.SizeParameterId.ShouldBeNull();
        definition.ProgressBound.ShouldBeNull();
        definition.ProgressMaxOf(definition.Defaults()).ShouldBeNull();
        foreach (var tryThis in definition.TryThis)
        {
            definition.ProgressMaxOf(tryThis.ApplyTo(definition.Defaults())).ShouldBeNull(tryThis.Id);
        }

        foreach (var state in LabDefinitionInvariants.ReachableStates(definition))
        {
            definition.ProgressMaxOf(state).ShouldBeNull();
        }

        definition.ProgressMaxOf(definition.Defaults().With(Lab12.PathsId, 200_000).With(Lab12.GridExponentId, 16))
            .ShouldBeNull();
    }

    [Fact]
    public void Lab12_DampingMinimumIsPositive()
    {
        // LAB12-1: a > 0 is enforced by the range.
        var definition = Lab12.Definition;
        var damping = definition.Parameter(Lab12.DampingId);

        damping.Min.ShouldBe(0.1);
        damping.Min.ShouldBeGreaterThan(0);
        definition.Violations(definition.Defaults().With(Lab12.DampingId, 0)).ShouldBe([Lab12.DampingId]);
        definition.Violations(definition.Defaults().With(Lab12.DampingId, 0.0999)).ShouldBe([Lab12.DampingId]);
        definition.Violations(definition.Defaults().With(Lab12.DampingId, 0.1)).ShouldBeEmpty();
    }

    [Fact]
    public void Lab12_PresetsAndTryThis_HaveTheDecidedIdsAndValues()
    {
        static Dictionary<string, double> Set(params (string Id, double Value)[] values) =>
            values.ToDictionary(v => v.Id, v => v.Value);

        var definition = Lab12.Definition;

        // Question 10: each preset sets s0, rate, sigma and maturity only.
        definition.Presets.Select(p => p.Id).ShouldBe(["standard", "short-dated", "long-dated", "high-volatility"]);
        definition.Presets.Select(p => p.Values).ShouldBe(
        [
            Set(("s0", 100), ("rate", 0.03), ("sigma", 0.2), ("maturity", 1)),
            Set(("s0", 100), ("rate", 0.03), ("sigma", 0.2), ("maturity", 0.05)),
            Set(("s0", 100), ("rate", 0.03), ("sigma", 0.2), ("maturity", 3)),
            Set(("s0", 100), ("rate", 0.03), ("sigma", 0.6), ("maturity", 1)),
        ]);

        // standard is the defaults' model values.
        var defaults = definition.Defaults();
        definition.Presets.Single(p => p.Id == "standard").ApplyTo(defaults).ShouldBe(defaults);

        // In this order, each keeping the seed and progress (no progress, spec Q-032).
        definition.TryThis.Select(t => (t.Id, t.Progress)).ShouldBe(
        [
            ("try-coarse-grid", ProgressDirective.Keep),
            ("try-coarse-frequency", ProgressDirective.Keep),
            ("try-weak-damping", ProgressDirective.Keep),
            ("try-trapezoid", ProgressDirective.Keep),
            ("try-linear", ProgressDirective.Keep),
            ("try-few-paths", ProgressDirective.Keep),
        ]);

        // DEC-377: the four standard model values, every error-source default, then the listed value.
        (string Id, double Value)[] standard =
        [
            ("s0", 100), ("rate", 0.03), ("sigma", 0.2), ("maturity", 1),
            ("n", 12), ("eta", 0.25), ("damping", 1.5), ("quad", Lab12.Simpson), ("interp", Lab12.Cubic), ("paths", 50_000),
        ];
        Dictionary<string, double> Own((string Id, double Value) value) =>
            Set([.. standard.Where(v => v.Id != value.Id), value]);
        Dictionary<string, double>[] expected =
        [
            Own(("n", 6)),
            Own(("eta", 1)),
            Own(("damping", 0.1)),
            Own(("quad", Lab12.Trapezoid)),
            Own(("interp", Lab12.Linear)),
            Own(("paths", 1_000)),
        ];
        definition.TryThis.Count.ShouldBe(expected.Length);
        for (var i = 0; i < expected.Length; i++)
        {
            definition.TryThis[i].Values.ShouldBe(expected[i], ignoreOrder: true, definition.TryThis[i].Id);
        }
    }

    [Fact]
    public void Lab12_TryThis_SetsStandardAndDefaultsExceptItsOwnValue()
    {
        var definition = Lab12.Definition;
        var defaults = definition.Defaults();
        var start = definition.TryThis.Single(t => t.Id == "try-weak-damping")
            .ApplyTo(definition.TryThis.Single(t => t.Id == "try-coarse-frequency").ApplyTo(defaults))
            .With(Lab12.IntegrandStrikeId, 1.7);

        foreach (var tryThis in definition.TryThis)
        {
            var applied = tryThis.ApplyTo(start);

            // kstar is kept; every other parameter is its default except the one the Try this lists.
            applied[Lab12.IntegrandStrikeId].ShouldBe(1.7, tryThis.Id);
            var differing = definition.Parameters
                .Where(p => p.Id != Lab12.IntegrandStrikeId && applied[p.Id] != defaults[p.Id])
                .Select(p => p.Id)
                .ToList();
            differing.ShouldBe([.. tryThis.Values.Keys.Where(id => tryThis.Values[id] != defaults[id])], ignoreOrder: true, tryThis.Id);
            differing.Count.ShouldBe(1, tryThis.Id);
        }
    }

    [Fact]
    public void Lab12_HasNoProductLimit()
    {
        Lab12.Definition.ProductLimits.ShouldBeEmpty();
    }

    [Fact]
    public void Defaults_Lab13_AreTheTableDefaults()
    {
        var definition = Lab13.Definition;
        var defaults = definition.Defaults();

        defaults[Lab13.FamilyId].ShouldBe(Lab13.Normal);
        defaults[Lab13.CorrelationId].ShouldBe(0.6);
        defaults[Lab13.ScaleXId].ShouldBe(1);
        defaults[Lab13.ScaleYId].ShouldBe(1);
        defaults[Lab13.PointsId].ShouldBe(500);
        defaults[Lab13.SliceCentreId].ShouldBe(1);
        defaults[Lab13.IndependentId].ShouldBe(Lab13.IndependentOff);
        defaults[Lab13.EllipseId].ShouldBe(Lab13.EllipseOn);

        definition.Id.ShouldBe("lab13");
        definition.ProgressUnit.ShouldBe("point");
        definition.SizeParameterId.ShouldBe("n");
        Lab13.PointStreamName.ShouldBe("point");
        Lab13.ProgressUnit.ShouldBe("point");
        Lab13.WorkWarningLevel.ShouldBe(5_000);
        Lab13.WorkWarningLevel.ShouldBe((int)definition.Parameter(Lab13.PointsId).Max);
        Lab13.StudentDegrees.ShouldBe(3);
        (Lab13.MixtureWeight, Lab13.ParabolaNoise, Lab13.SliceHalfWidth, Lab13.AxisRange).ShouldBe((0.05, 0.5, 0.25, 4.5));
        (Lab13.MarginalBinCount, Lab13.SliceBinCount).ShouldBe((36, 24));
        Lab13.SingularThreshold.ShouldBe(1e-12);

        definition.Parameters.Select(p => (p.Id, p.Kind, p.Class, p.Min, p.Max)).ShouldBe(
        [
            ("family", ParameterKind.Choice, ParameterClass.Model, 0, 3),
            ("rho", ParameterKind.Real, ParameterClass.Model, -0.99, 0.99),
            ("sx", ParameterKind.Real, ParameterClass.Model, 0.5, 2),
            ("sy", ParameterKind.Real, ParameterClass.Model, 0.5, 2),
            ("n", ParameterKind.Integer, ParameterClass.Size, 2, 5_000),
            ("x0", ParameterKind.Real, ParameterClass.View, -2.5, 2.5),
            ("z", ParameterKind.Choice, ParameterClass.View, 0, 1),
            ("ellipse", ParameterKind.Choice, ParameterClass.View, 0, 1),
        ]);

        definition.Constraints.ShouldBeEmpty();
    }

    [Fact]
    public void Lab13_WorkWarningLevel_IsFiveThousand()
    {
        // Spec Q-063, R1; spec Q-064, *Manual verification* 3: the level starts at the largest n, so
        // the notice is unreachable unless the measurement lowers it.
        Lab13.WorkWarningLevel.ShouldBe(5_000);
        Lab13.WorkWarningLevel.ShouldBe((int)Lab13.Definition.Parameter(Lab13.PointsId).Max);
    }

    [Fact]
    public void Lab13_DefinitionInvariants_Hold()
    {
        LabDefinitionInvariants.AssertHold(Lab13.Definition);
    }

    [Fact]
    public void Lab13_SlugKeysClassesAndOrder_AreTheDecidedValues()
    {
        var definition = Lab13.Definition;

        Lab13.Id.ShouldBe("lab13");
        Lab13.Slug.ShouldBe("joint-distributions-covariance-and-correlation");
        definition.Slug.ShouldBe("joint-distributions-covariance-and-correlation");

        // In this order, so the link writes spec Q-062's key order.
        definition.Parameters.Select(p => (p.Id, p.Key, p.Class)).ShouldBe(
        [
            ("family", "family", ParameterClass.Model),
            ("rho", "rho", ParameterClass.Model),
            ("sx", "sx", ParameterClass.Model),
            ("sy", "sy", ParameterClass.Model),
            ("n", "n", ParameterClass.Size),
            ("x0", "x0", ParameterClass.View),
            ("z", "z", ParameterClass.View),
            ("ellipse", "ellipse", ParameterClass.View),
        ]);
        (Lab13.FamilyId, Lab13.CorrelationId, Lab13.ScaleXId, Lab13.ScaleYId)
            .ShouldBe(("family", "rho", "sx", "sy"));
        (Lab13.PointsId, Lab13.SliceCentreId, Lab13.IndependentId, Lab13.EllipseId)
            .ShouldBe(("n", "x0", "z", "ellipse"));

        definition.Parameter(Lab13.FamilyId).Choices.ShouldBe(["normal", "student-t", "mixture", "parabola"]);
        definition.Parameter(Lab13.IndependentId).Choices.ShouldBe(["off", "on"]);
        definition.Parameter(Lab13.EllipseId).Choices.ShouldBe(["on", "off"]);
        (Lab13.Normal, Lab13.StudentT, Lab13.Mixture, Lab13.Parabola).ShouldBe((0, 1, 2, 3));
        ((int)Lab13Family.Normal, (int)Lab13Family.StudentT, (int)Lab13Family.Mixture, (int)Lab13Family.Parabola)
            .ShouldBe((0, 1, 2, 3));
        (Lab13.IndependentOff, Lab13.IndependentOn, Lab13.EllipseOn, Lab13.EllipseOff).ShouldBe((0, 1, 0, 1));
    }

    [Fact]
    public void Lab13_RhoAppliesExceptParabola()
    {
        // LAB13-4, the engine half: rho applies to normal, Student t and mixture, not to the parabola.
        var definition = Lab13.Definition;
        var defaults = definition.Defaults();

        definition.Parameter(Lab13.FamilyId).AppliesWhen.ShouldBeNull();
        definition.Applies(Lab13.CorrelationId, defaults.With(Lab13.FamilyId, Lab13.Normal)).ShouldBeTrue();
        definition.Applies(Lab13.CorrelationId, defaults.With(Lab13.FamilyId, Lab13.StudentT)).ShouldBeTrue();
        definition.Applies(Lab13.CorrelationId, defaults.With(Lab13.FamilyId, Lab13.Mixture)).ShouldBeTrue();
        definition.Applies(Lab13.CorrelationId, defaults.With(Lab13.FamilyId, Lab13.Parabola)).ShouldBeFalse();

        // A non-applying rho is not checked.
        definition.Violations(defaults.With(Lab13.FamilyId, Lab13.Parabola).With(Lab13.CorrelationId, 7)).ShouldBeEmpty();
        definition.Violations(defaults.With(Lab13.CorrelationId, 7)).ShouldBe([Lab13.CorrelationId]);

        // sx, sy, n and x0 always apply.
        foreach (var family in new[] { Lab13.Normal, Lab13.StudentT, Lab13.Mixture, Lab13.Parabola })
        {
            var values = defaults.With(Lab13.FamilyId, family);
            foreach (var id in new[] { Lab13.ScaleXId, Lab13.ScaleYId, Lab13.PointsId, Lab13.SliceCentreId })
            {
                definition.Applies(id, values).ShouldBeTrue($"{family}: {id}");
            }
        }
    }

    [Fact]
    public void Lab13_IndependentAndEllipseApplyToNormalOnly()
    {
        var definition = Lab13.Definition;
        var defaults = definition.Defaults();

        foreach (var family in new[] { Lab13.Normal, Lab13.StudentT, Lab13.Mixture, Lab13.Parabola })
        {
            var values = defaults.With(Lab13.FamilyId, family);

            definition.Applies(Lab13.IndependentId, values).ShouldBe(family == Lab13.Normal, $"z under {family}");
            definition.Applies(Lab13.EllipseId, values).ShouldBe(family == Lab13.Normal, $"ellipse under {family}");
        }

        foreach (var id in new[] { Lab13.IndependentId, Lab13.EllipseId })
        {
            var condition = definition.Parameter(id).AppliesWhen.ShouldNotBeNull(id);
            condition.ParameterId.ShouldBe(Lab13.FamilyId, id);
            condition.ChoiceIndexes.ShouldBe([Lab13.Normal], id);
        }
    }

    [Fact]
    public void Lab13_PresetsAndTryThis_HaveTheDecidedIdsAndValues()
    {
        static Dictionary<string, double> Set(params (string Id, double Value)[] values) =>
            values.ToDictionary(v => v.Id, v => v.Value);

        var definition = Lab13.Definition;

        // Each preset sets family and rho only.
        definition.Presets.Select(p => p.Id).ShouldBe(["independent", "strong-positive", "negative", "heavy-tails"]);
        definition.Presets.Select(p => p.Values).ShouldBe(
        [
            Set(("family", Lab13.Normal), ("rho", 0)),
            Set(("family", Lab13.Normal), ("rho", 0.8)),
            Set(("family", Lab13.Normal), ("rho", -0.6)),
            Set(("family", Lab13.StudentT), ("rho", 0.6)),
        ]);

        // In this order, each ending progress and keeping the seed.
        definition.TryThis.Select(t => (t.Id, t.Progress)).ShouldBe(
        [
            ("try-scale", ProgressDirective.End),
            ("try-same-r", ProgressDirective.End),
            ("try-zero-not-independent", ProgressDirective.End),
            ("try-small-sample", ProgressDirective.End),
            ("try-condition", ProgressDirective.End),
            ("try-cholesky", ProgressDirective.End),
            ("try-near-singular", ProgressDirective.End),
        ]);

        // Each sets every parameter: the listed values, the defaults otherwise.
        (string Id, double Value)[] defaults =
        [
            ("family", Lab13.Normal), ("rho", 0.6), ("sx", 1), ("sy", 1), ("n", 500), ("x0", 1),
            ("z", Lab13.IndependentOff), ("ellipse", Lab13.EllipseOn),
        ];
        Dictionary<string, double> Own(params (string Id, double Value)[] values) =>
            Set([.. defaults.Where(d => values.All(v => v.Id != d.Id)), .. values]);
        Dictionary<string, double>[] expected =
        [
            Own(("sx", 2)),
            Own(("family", Lab13.Mixture)),
            Own(("family", Lab13.Parabola)),
            Own(("rho", 0), ("n", 20)),
            Own(("rho", 0.8), ("x0", 2)),
            Own(("z", Lab13.IndependentOn)),
            Own(("rho", 0.99)),
        ];
        definition.TryThis.Count.ShouldBe(expected.Length);
        for (var i = 0; i < expected.Length; i++)
        {
            definition.TryThis[i].Values.ShouldBe(expected[i], ignoreOrder: true, definition.TryThis[i].Id);
        }

        // try-zero-not-independent keeps rho at its default, where it does not apply.
        var parabola = definition.TryThis.Single(t => t.Id == "try-zero-not-independent").ApplyTo(definition.Defaults());
        parabola[Lab13.CorrelationId].ShouldBe(0.6);
        definition.Applies(Lab13.CorrelationId, parabola).ShouldBeFalse();
    }

    [Fact]
    public void Lab13_HasNoProductLimit()
    {
        var definition = Lab13.Definition;
        var defaults = definition.Defaults();

        definition.ProductLimits.ShouldBeEmpty();
        definition.EffectiveMax(Lab13.PointsId, defaults).ShouldBe(5_000);
        definition.Violations(defaults.With(Lab13.PointsId, 5_000)).ShouldBeEmpty();
    }

    [Fact]
    public void Defaults_Lab14_AreTheTableDefaults()
    {
        var definition = Lab14.Definition;
        var defaults = definition.Defaults();

        defaults[Lab14.InterceptId].ShouldBe(1);
        defaults[Lab14.SlopeId].ShouldBe(0.8);
        defaults[Lab14.NoiseId].ShouldBe(1);
        defaults[Lab14.HeteroskedasticityId].ShouldBe(0);
        defaults[Lab14.PointsId].ShouldBe(50);
        defaults[Lab14.TrialInterceptId].ShouldBe(0);
        defaults[Lab14.TrialSlopeId].ShouldBe(0);
        defaults[Lab14.ExtraId].ShouldBe(Lab14.Off);
        defaults[Lab14.ExtraXId].ShouldBe(5);
        defaults[Lab14.ExtraYId].ShouldBe(-5);
        defaults[Lab14.SquaresId].ShouldBe(Lab14.Off);
        defaults[Lab14.ReverseId].ShouldBe(Lab14.Off);

        definition.Id.ShouldBe("lab14");
        definition.ProgressUnit.ShouldBe("point");
        definition.SizeParameterId.ShouldBe("n");
        Lab14.XStreamName.ShouldBe("x");
        Lab14.NoiseStreamName.ShouldBe("eps");
        Lab14.ProgressUnit.ShouldBe("point");
        Lab14.SignificanceLevel.ShouldBe(0.05);
        Lab14.ConfidenceLevel.ShouldBe(0.95);
        Lab14.DesignHalfWidth.ShouldBe(3);
        Lab14.Off.ShouldBe(0);
        Lab14.On.ShouldBe(1);

        definition.Parameters.Select(p => (p.Id, p.Kind, p.Class, p.Min, p.Max)).ShouldBe(
        [
            ("b0", ParameterKind.Real, ParameterClass.Model, -5, 5),
            ("b1", ParameterKind.Real, ParameterClass.Model, -3, 3),
            ("noise", ParameterKind.Real, ParameterClass.Model, 0, 3),
            ("h", ParameterKind.Real, ParameterClass.Model, 0, 2),
            ("n", ParameterKind.Integer, ParameterClass.Size, 3, 1_000),
            ("c0", ParameterKind.Real, ParameterClass.View, -10, 10),
            ("c1", ParameterKind.Real, ParameterClass.View, -5, 5),
            ("extra", ParameterKind.Choice, ParameterClass.Model, 0, 1),
            ("xo", ParameterKind.Real, ParameterClass.Model, -6, 6),
            ("yo", ParameterKind.Real, ParameterClass.Model, -15, 15),
            ("squares", ParameterKind.Choice, ParameterClass.View, 0, 1),
            ("reverse", ParameterKind.Choice, ParameterClass.View, 0, 1),
        ]);

        // xo and yo apply while extra is on; every other parameter always applies; no constraint.
        definition.Parameters.Where(p => p.Id is not ("xo" or "yo")).ShouldAllBe(p => p.AppliesWhen == null);
        definition.Constraints.ShouldBeEmpty();
    }

    [Fact]
    public void Lab14_WorkWarningLevel_IsOneThousand()
    {
        // Spec Q-065, R1: the level starts at the largest n, so the notice is unreachable unless
        // spec Q-066's measurement lowers it.
        Lab14.WorkWarningLevel.ShouldBe(1_000);
        Lab14.WorkWarningLevel.ShouldBe((int)Lab14.Definition.Parameter(Lab14.PointsId).Max);
    }

    [Fact]
    public void Lab14_DefinitionInvariants_Hold()
    {
        LabDefinitionInvariants.AssertHold(Lab14.Definition);
    }

    [Fact]
    public void Lab14_SlugKeysAndClasses_AreTheDecidedValues()
    {
        var definition = Lab14.Definition;

        Lab14.Id.ShouldBe("lab14");
        Lab14.Slug.ShouldBe("linear-regression-and-least-squares");
        definition.Slug.ShouldBe("linear-regression-and-least-squares");
        definition.Parameters.Select(p => (p.Id, p.Key, p.Class)).ShouldBe(
        [
            ("b0", "b0", ParameterClass.Model),
            ("b1", "b1", ParameterClass.Model),
            ("noise", "noise", ParameterClass.Model),
            ("h", "h", ParameterClass.Model),
            ("n", "n", ParameterClass.Size),
            ("c0", "c0", ParameterClass.View),
            ("c1", "c1", ParameterClass.View),
            ("extra", "extra", ParameterClass.Model),
            ("xo", "xo", ParameterClass.Model),
            ("yo", "yo", ParameterClass.Model),
            ("squares", "squares", ParameterClass.View),
            ("reverse", "reverse", ParameterClass.View),
        ]);
        (Lab14.InterceptId, Lab14.SlopeId, Lab14.NoiseId, Lab14.HeteroskedasticityId, Lab14.PointsId, Lab14.TrialInterceptId)
            .ShouldBe(("b0", "b1", "noise", "h", "n", "c0"));
        (Lab14.TrialSlopeId, Lab14.ExtraId, Lab14.ExtraXId, Lab14.ExtraYId, Lab14.SquaresId, Lab14.ReverseId)
            .ShouldBe(("c1", "extra", "xo", "yo", "squares", "reverse"));

        definition.Parameter(Lab14.ExtraId).Choices.ShouldBe(["off", "on"]);
        definition.Parameter(Lab14.SquaresId).Choices.ShouldBe(["off", "on"]);
        definition.Parameter(Lab14.ReverseId).Choices.ShouldBe(["off", "on"]);
    }

    [Fact]
    public void Lab14_ExtraPointKeys_ApplyOnlyWhenExtraIsOn()
    {
        var definition = Lab14.Definition;
        var off = definition.Defaults();
        var on = off.With(Lab14.ExtraId, Lab14.On);

        foreach (var id in new[] { Lab14.ExtraXId, Lab14.ExtraYId })
        {
            var condition = definition.Parameter(id).AppliesWhen.ShouldNotBeNull(id);
            condition.ParameterId.ShouldBe(Lab14.ExtraId, id);
            condition.ChoiceIndexes.ShouldBe([Lab14.On], id);
            definition.Applies(id, off).ShouldBeFalse(id);
            definition.Applies(id, on).ShouldBeTrue(id);
        }

        // With extra off, xo and yo are not checked; with it on they are.
        definition.Violations(off.With(Lab14.ExtraXId, 7).With(Lab14.ExtraYId, -16)).ShouldBeEmpty();
        definition.Violations(on.With(Lab14.ExtraXId, 7).With(Lab14.ExtraYId, -16))
            .ShouldBe([Lab14.ExtraXId, Lab14.ExtraYId]);

        // Every other parameter applies either way.
        foreach (var parameter in definition.Parameters.Where(p => p.Id is not ("xo" or "yo")))
        {
            definition.Applies(parameter.Id, off).ShouldBeTrue(parameter.Id);
            definition.Applies(parameter.Id, on).ShouldBeTrue(parameter.Id);
        }
    }

    [Fact]
    public void Lab14_ParameterIds_AvoidLinkKeys()
    {
        // No general guard in LabDefinition: the noise is keyed noise, never s, which LabLink reads
        // as the seed (spec Q-065).
        string[] linkKeys = [LabLink.VersionKey, LabLink.SeedKey, LabLink.ProgressKey];

        foreach (var parameter in Lab14.Definition.Parameters)
        {
            linkKeys.ShouldNotContain(parameter.Id, parameter.Id);
            linkKeys.ShouldNotContain(parameter.Key, parameter.Id);
        }

        Lab14.Definition.Parameter(Lab14.NoiseId).Key.ShouldBe("noise");
    }

    [Fact]
    public void Lab14_PresetsAndTryThis_HaveTheDecidedIdsAndValues()
    {
        static Dictionary<string, double> Set(params (string Id, double Value)[] values) =>
            values.ToDictionary(v => v.Id, v => v.Value);

        var definition = Lab14.Definition;

        // Each preset sets b1, s and h only.
        definition.Presets.Select(p => p.Id).ShouldBe(["clean", "noisy", "fan", "flat"]);
        definition.Presets.Select(p => p.Values).ShouldBe(
        [
            Set(("b1", 0.8), ("noise", 0.3), ("h", 0)),
            Set(("b1", 0.8), ("noise", 2.5), ("h", 0)),
            Set(("b1", 0.8), ("noise", 1), ("h", 1.5)),
            Set(("b1", 0), ("noise", 1), ("h", 0)),
        ]);

        // In this order, each ending progress and keeping the seed.
        definition.TryThis.Select(t => (t.Id, t.Progress)).ShouldBe(
        [
            ("try-fit", ProgressDirective.End),
            ("try-leverage", ProgressDirective.End),
            ("try-no-leverage", ProgressDirective.End),
            ("try-fan", ProgressDirective.End),
            ("try-few", ProgressDirective.End),
            ("try-two-lines", ProgressDirective.End),
            ("try-no-slope", ProgressDirective.End),
        ]);

        // Each sets every parameter, view ids included: the listed values, the defaults otherwise.
        (string Id, double Value)[] defaults =
        [
            ("b0", 1), ("b1", 0.8), ("noise", 1), ("h", 0), ("n", 50), ("c0", 0), ("c1", 0),
            ("extra", Lab14.Off), ("xo", 5), ("yo", -5), ("squares", Lab14.Off), ("reverse", Lab14.Off),
        ];
        Dictionary<string, double> Own(params (string Id, double Value)[] values) =>
            Set([.. defaults.Where(d => values.All(v => v.Id != d.Id)), .. values]);
        Dictionary<string, double>[] expected =
        [
            Own(("c0", 1), ("c1", 0.8)),
            Own(("extra", Lab14.On), ("xo", 6), ("yo", -10)),
            Own(("extra", Lab14.On), ("xo", 0), ("yo", 10)),
            Own(("h", 2)),
            Own(("n", 5)),
            Own(("noise", 2), ("reverse", Lab14.On)),
            Own(("b1", 0), ("n", 30)),
        ];
        definition.TryThis.Count.ShouldBe(expected.Length);
        for (var i = 0; i < expected.Length; i++)
        {
            definition.TryThis[i].Values.ShouldBe(expected[i], ignoreOrder: true, definition.TryThis[i].Id);
        }
    }

    [Fact]
    public void Lab14_NoCuratedItem_IsAboveWorkWarningLevel()
    {
        // DEC-56 (F2): no Try this sets n above the level, from any reachable state, and no preset
        // sets n, so none raises the work already chosen.
        var definition = Lab14.Definition;
        var defaults = definition.Defaults();
        defaults[Lab14.PointsId].ShouldBeLessThanOrEqualTo(Lab14.WorkWarningLevel);

        foreach (var preset in definition.Presets)
        {
            preset.Values.Keys.ShouldNotContain(Lab14.PointsId, preset.Id);
        }

        foreach (var state in LabDefinitionInvariants.ReachableStates(definition))
        {
            foreach (var tryThis in definition.TryThis)
            {
                tryThis.ApplyTo(state)[Lab14.PointsId].ShouldBeLessThanOrEqualTo(Lab14.WorkWarningLevel, tryThis.Id);
            }
        }
    }

    [Fact]
    public void Lab14_HasNoProductLimit()
    {
        var definition = Lab14.Definition;
        var defaults = definition.Defaults();

        definition.ProductLimits.ShouldBeEmpty();
        definition.EffectiveMax(Lab14.PointsId, defaults).ShouldBe(1_000);
        definition.Violations(defaults.With(Lab14.PointsId, 1_000)).ShouldBeEmpty();
    }

    [Fact]
    public void Defaults_Lab15_AreTheTableDefaults()
    {
        var definition = Lab15.Definition;
        var defaults = definition.Defaults();

        defaults[Lab15.TabId].ShouldBe(Lab15.Smile);
        defaults[Lab15.SpotId].ShouldBe(100);
        defaults[Lab15.RateId].ShouldBe(0.03);
        defaults[Lab15.InitialVarianceId].ShouldBe(0.04);
        defaults[Lab15.LongRunVarianceId].ShouldBe(0.04);
        defaults[Lab15.MeanReversionId].ShouldBe(2);
        defaults[Lab15.VolOfVolId].ShouldBe(0.3);
        defaults[Lab15.CorrelationId].ShouldBe(-0.7);
        defaults[Lab15.MaturityId].ShouldBe(1);
        defaults[Lab15.CheckMoneynessId].ShouldBe(1);
        defaults[Lab15.PathsId].ShouldBe(Lab15.DefaultPaths);
        // DEC-581: the largest of 2 000, 1 000, 500, 200 and 100 whose 252 steps stay at or below the
        // level; 100 at the measured level.
        int[] rungs = [2_000, 1_000, 500, 200, 100];
        Lab15.DefaultPaths.ShouldBe(rungs.FirstOrDefault(rung => rung * 252L <= Lab15.PathsWorkWarningLevel, 100));
        Lab15.DefaultPaths.ShouldBe(100);
        defaults[Lab15.StepsId].ShouldBe(252);

        definition.Id.ShouldBe("lab15");
        definition.ProgressUnit.ShouldBe("path");
        definition.SizeParameterId.ShouldBeNull();
        definition.ProgressBound.ShouldNotBeNull();

        definition.Parameters.Select(p => (p.Id, p.Kind, p.Min, p.Max)).ShouldBe(
        [
            ("tab", ParameterKind.Choice, 0, 1),
            ("s0", ParameterKind.Real, 10, 300),
            ("rate", ParameterKind.Real, -0.02, 0.10),
            ("v0", ParameterKind.Real, 0.0025, 0.25),
            ("theta", ParameterKind.Real, 0.0025, 0.25),
            ("kappa", ParameterKind.Real, 0.1, 10),
            ("xi", ParameterKind.Real, 0.01, 1.5),
            ("rho", ParameterKind.Real, -0.95, 0.95),
            ("maturity", ParameterKind.Real, 0.1, 3),
            ("kstar", ParameterKind.Real, 0.5, 2),
            ("paths", ParameterKind.Integer, 100, 20_000),
            ("steps", ParameterKind.Integer, 12, 504),
        ]);

        // s0 and rate are LAB10's keys, units and ranges (Q-033 R6); maturity starts at 0.1, not 0.
        foreach (var id in new[] { Lab15.SpotId, Lab15.RateId })
        {
            var lab15 = definition.Parameter(id);
            var lab10 = Lab10.Definition.Parameter(id);
            (lab15.Key, lab15.Kind, lab15.Min, lab15.Max, lab15.Default)
                .ShouldBe((lab10.Key, lab10.Kind, lab10.Min, lab10.Max, lab10.Default), id);
        }

        // The grid and floor constants (spec Q-067, LAB15 definition).
        Lab15.PathsStreamName.ShouldBe("paths");
        Lab15.ProgressUnit.ShouldBe("path");
        (Lab15.SmileStrikeCount, Lab15.TermPointCount, Lab15.SurfaceStrikeCount, Lab15.SurfaceMaturityCount)
            .ShouldBe((57, 40, 29, 20));
        (Lab15.MoneynessLow, Lab15.MoneynessHigh).ShouldBe((0.7, 1.4));
        Lab15.ImpliedPriceFloor.ShouldBe(1e-9);
        Lab15.TruncationFloorMultiple.ShouldBe(1000);
    }

    [Fact]
    public void Lab15_DefinitionInvariants_Hold()
    {
        LabDefinitionInvariants.AssertHold(Lab15.Definition);
    }

    [Fact]
    public void Lab15_SlugKeysAndClasses_AreTheDecidedValues()
    {
        var definition = Lab15.Definition;

        Lab15.Id.ShouldBe("lab15");
        Lab15.Slug.ShouldBe("heston-and-stochastic-volatility");
        definition.Slug.ShouldBe("heston-and-stochastic-volatility");
        definition.Parameters.Select(p => (p.Id, p.Key, p.Class)).ShouldBe(
        [
            ("tab", "tab", ParameterClass.View),
            ("s0", "s0", ParameterClass.Model),
            ("rate", "rate", ParameterClass.Model),
            ("v0", "v0", ParameterClass.Model),
            ("theta", "theta", ParameterClass.Model),
            ("kappa", "kappa", ParameterClass.Model),
            ("xi", "xi", ParameterClass.Model),
            ("rho", "rho", ParameterClass.Model),
            ("maturity", "maturity", ParameterClass.Model),
            ("kstar", "kstar", ParameterClass.Model),
            ("paths", "paths", ParameterClass.Size),
            ("steps", "steps", ParameterClass.Structure),
        ]);
        (Lab15.TabId, Lab15.SpotId, Lab15.RateId, Lab15.InitialVarianceId, Lab15.LongRunVarianceId,
            Lab15.MeanReversionId).ShouldBe(("tab", "s0", "rate", "v0", "theta", "kappa"));
        (Lab15.VolOfVolId, Lab15.CorrelationId, Lab15.MaturityId, Lab15.CheckMoneynessId, Lab15.PathsId,
            Lab15.StepsId).ShouldBe(("xi", "rho", "maturity", "kstar", "paths", "steps"));

        definition.Parameter(Lab15.TabId).Choices.ShouldBe(["smile", "paths"]);

        // The choice indexes are the enum's values.
        ((int)Lab15Tab.Smile, (int)Lab15Tab.Paths).ShouldBe((0, 1));
        (Lab15.Smile, Lab15.Paths).ShouldBe((0, 1));

        // No parameter depends on another, so a tab switch never loses state (DEC-271).
        definition.Parameters.ShouldAllBe(p => p.AppliesWhen == null);
        foreach (var tab in new[] { Lab15.Smile, Lab15.Paths })
        {
            var values = definition.Defaults().With(Lab15.TabId, tab);
            foreach (var parameter in definition.Parameters)
            {
                definition.Applies(parameter.Id, values).ShouldBeTrue($"{tab}: {parameter.Id}");
            }
        }

        // v, s and t are the link's own keys (DEC-29).
        definition.Parameters.Select(p => p.Key).ShouldNotContain("v");
        definition.Parameters.Select(p => p.Key).ShouldNotContain("s");
        definition.Parameters.Select(p => p.Key).ShouldNotContain("t");
    }

    [Fact]
    public void Lab15_ProgressMaxOf_IsNullOnSmileAndPathsOnPaths()
    {
        var definition = Lab15.Definition;
        var defaults = definition.Defaults();
        var smile = defaults.With(Lab15.TabId, Lab15.Smile);
        var paths = defaults.With(Lab15.TabId, Lab15.Paths);

        definition.ProgressMaxOf(smile).ShouldBeNull();
        definition.ProgressMaxOf(smile.With(Lab15.PathsId, 20_000).With(Lab15.MaturityId, 3)).ShouldBeNull();

        definition.ProgressMaxOf(paths).ShouldBe(Lab15.DefaultPaths);
        definition.ProgressMaxOf(paths.With(Lab15.PathsId, 100)).ShouldBe(100);
        definition.ProgressMaxOf(paths.With(Lab15.PathsId, 20_000)).ShouldBe(20_000);
        definition.ProgressMaxOf(paths.With(Lab15.StepsId, 12).With(Lab15.MaturityId, 3)).ShouldBe(Lab15.DefaultPaths);
    }

    [Fact]
    public void Lab15_PresetsAndTryThis_HaveTheDecidedIdsAndValues()
    {
        static Dictionary<string, double> Set(params (string Id, double Value)[] values) =>
            values.ToDictionary(v => v.Id, v => v.Value);

        var definition = Lab15.Definition;

        // Each preset sets v0, theta, kappa, xi and rho only.
        definition.Presets.Select(p => p.Id)
            .ShouldBe(["equity-skew", "symmetric-smile", "near-black-scholes", "rising-term"]);
        definition.Presets.Select(p => p.Values).ShouldBe(
        [
            Set(("v0", 0.04), ("theta", 0.04), ("kappa", 2), ("xi", 0.5), ("rho", -0.7)),
            Set(("v0", 0.04), ("theta", 0.04), ("kappa", 2), ("xi", 0.8), ("rho", 0)),
            Set(("v0", 0.04), ("theta", 0.04), ("kappa", 2), ("xi", 0.01), ("rho", 0)),
            Set(("v0", 0.02), ("theta", 0.06), ("kappa", 1.5), ("xi", 0.4), ("rho", -0.5)),
        ]);

        // In this order; the Smile items keep progress, the Paths items end it (DEC-532).
        definition.TryThis.Select(t => (t.Id, t.Progress)).ShouldBe(
        [
            ("try-flip-skew", ProgressDirective.Keep),
            ("try-vol-of-vol", ProgressDirective.Keep),
            ("try-fast-reversion", ProgressDirective.Keep),
            ("try-falling-term", ProgressDirective.Keep),
            ("try-black-scholes", ProgressDirective.Keep),
            ("try-variance-hits-zero", ProgressDirective.End),
        ]);

        // Each sets every parameter, the tab included: the listed values, the defaults otherwise.
        (string Id, double Value)[] defaults =
        [
            ("tab", Lab15.Smile), ("s0", 100), ("rate", 0.03), ("v0", 0.04), ("theta", 0.04), ("kappa", 2),
            ("xi", 0.3), ("rho", -0.7), ("maturity", 1), ("kstar", 1), ("paths", Lab15.DefaultPaths), ("steps", 252),
        ];
        Dictionary<string, double> Own(params (string Id, double Value)[] values) =>
            Set([.. defaults.Where(d => values.All(v => v.Id != d.Id)), .. values]);
        Dictionary<string, double>[] expected =
        [
            Own(("rho", 0.6)),
            Own(("xi", 1.2)),
            Own(("kappa", 8)),
            Own(("v0", 0.09)),
            Own(("xi", 0.01), ("rho", 0)),
            Own(("tab", Lab15.Paths), ("xi", 1), ("kappa", 1)),
        ];
        definition.TryThis.Count.ShouldBe(expected.Length);
        for (var i = 0; i < expected.Length; i++)
        {
            definition.TryThis[i].Values.ShouldBe(expected[i], ignoreOrder: true, definition.TryThis[i].Id);
        }

        // Every Try this size is at or below the default; no preset sets a size or the tab.
        definition.TryThis.ShouldAllBe(t => t.Values[Lab15.PathsId] <= Lab15.DefaultPaths && t.Values[Lab15.StepsId] <= 252);
        definition.Presets.ShouldAllBe(p =>
            !p.Values.ContainsKey(Lab15.TabId) && !p.Values.ContainsKey(Lab15.PathsId) && !p.Values.ContainsKey(Lab15.StepsId));
    }

    [Fact]
    public void Lab15_HasNoConstraintOrProductLimit()
    {
        var definition = Lab15.Definition;
        var defaults = definition.Defaults();

        definition.Constraints.ShouldBeEmpty();
        definition.ProductLimits.ShouldBeEmpty();
        definition.EffectiveMax(Lab15.PathsId, defaults).ShouldBe(20_000);
        definition.EffectiveMax(Lab15.StepsId, defaults).ShouldBe(504);
        definition.Violations(defaults.With(Lab15.PathsId, 20_000).With(Lab15.StepsId, 504).With(Lab15.MaturityId, 3))
            .ShouldBeEmpty();

        // A Feller violation is allowed, never clamped (DEC-452): 2 kappa theta = 0.0005 < xi^2 = 2.25.
        var violated = defaults
            .With(Lab15.MeanReversionId, 0.1)
            .With(Lab15.LongRunVarianceId, 0.0025)
            .With(Lab15.VolOfVolId, 1.5);
        definition.Violations(violated).ShouldBeEmpty();
    }

    private static readonly LabDefinition[] Lab01To09 =
    [
        Lab01.Definition, Lab02.Definition, Lab03.Definition, Lab04.Definition, Lab05.Definition,
        Lab06.Definition, Lab07.Definition, Lab08.Definition, Lab09.Definition,
    ];

    [Fact]
    public void ProgressMaxOf_SizeParameterOnly_IsItsValue()
    {
        foreach (var definition in Lab01To09)
        {
            definition.ProgressBound.ShouldBeNull(definition.Id);
            var sizeId = definition.SizeParameterId.ShouldNotBeNull(definition.Id);
            var defaults = definition.Defaults();

            definition.ProgressMaxOf(defaults).ShouldBe((int)defaults[sizeId], definition.Id);
            definition.ProgressMaxOf(defaults.With(sizeId, 7)).ShouldBe(7, definition.Id);
        }
    }

    [Fact]
    public void ProgressMaxOf_NoSizeAndNoBound_IsNull()
    {
        var definition = ModeLab.Definition with { ProgressBound = null };

        definition.ProgressMaxOf(definition.Defaults()).ShouldBeNull();
        definition.ProgressMaxOf(definition.Defaults().With(ModeLab.ModeId, ModeLab.Size)).ShouldBeNull();
    }

    [Fact]
    public void Invariants_SizeParameterAndBound_BothSet_Fail()
    {
        var definition = Lab01.Definition with { ProgressBound = static _ => 5 };

        Should.Throw<ShouldAssertException>(() => LabDefinitionInvariants.AssertHold(definition));
    }

    [Fact]
    public void Invariants_SizeParameterNotAlwaysApplying_Fail()
    {
        var definition = ModeLab.Definition with { SizeParameterId = ModeLab.SizeId, ProgressBound = null };

        Should.Throw<ShouldAssertException>(() => LabDefinitionInvariants.AssertHold(definition));
    }

    [Fact]
    public void ProgressMaxOf_BoundOfSeveralValues_FollowsThem()
    {
        var definition = ModeLab.Definition;
        var bound = definition.Defaults().With(ModeLab.ModeId, ModeLab.Bound);

        definition.ProgressMaxOf(bound.With(ModeLab.XId, 1)).ShouldBe(252);
        definition.ProgressMaxOf(bound.With(ModeLab.XId, 0)).ShouldBeNull();
        definition.ProgressMaxOf(bound.With(ModeLab.XId, 0.5)).ShouldBe(126);
        definition.ProgressMaxOf(definition.Defaults().With(ModeLab.ModeId, ModeLab.Size).With(ModeLab.SizeId, 20))
            .ShouldBe(20);
        definition.ProgressMaxOf(definition.Defaults()).ShouldBeNull();
    }

    [Fact]
    public void ProgressMaxOf_NegativeBound_Throws()
    {
        var definition = ModeLab.Definition with { ProgressBound = static _ => -1 };

        Should.Throw<InvalidOperationException>(() => definition.ProgressMaxOf(definition.Defaults()));
    }

    [Fact]
    public void ProgressMaxOf_NullValues_Throws()
    {
        Should.Throw<ArgumentNullException>(() => ModeLab.Definition.ProgressMaxOf(null!));
        Should.Throw<ArgumentNullException>(() => Lab01.Definition.ProgressMaxOf(null!));
    }

    [Fact]
    public void ModeLab_DefinitionInvariants_Hold()
    {
        LabDefinitionInvariants.AssertHold(ModeLab.Definition);
    }

    [Fact]
    public void Invariants_TryThisWithoutProgress_MustKeep()
    {
        var definition = ModeLab.Definition with
        {
            TryThis =
            [
                new TryThis("try-end", new Dictionary<string, double> { [ModeLab.ModeId] = ModeLab.None }, ProgressDirective.End),
            ],
        };

        Should.Throw<ShouldAssertException>(() => LabDefinitionInvariants.AssertHold(definition));
    }
}
