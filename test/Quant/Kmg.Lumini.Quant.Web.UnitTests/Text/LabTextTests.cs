using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Text;

// The texts with a parameter (spec Q-006): undefined reasons and the input messages, whose numbers
// come from the "en" number format.
public class LabTextTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const string Minus = "−";
    private const string Nnbsp = "\u202F";
    private const string Nbsp = "\u00A0";

    [Fact]
    public void UndefinedReason_NeedsOne_Text() =>
        En.Lab.ForUndefined(new NeedsAtLeastObservations(1)).ShouldBe("Needs at least 1 observation.");

    [Fact]
    public void UndefinedReason_NeedsTwo_Text() =>
        En.Lab.ForUndefined(new NeedsAtLeastObservations(2)).ShouldBe("Needs at least 2 observations.");

    [Fact]
    public void Undefined_NoFiniteMean_ReadsLlnDoesNotApply() =>
        En.Lab.ForUndefined(new NoFiniteMean()).ShouldBe("Undefined - LLN does not apply.");

    [Fact]
    public void RangeMessage_RealParameter_IsBetweenMinAndMax()
    {
        En.Lab.RangeMessage(En.Lab01.ParameterSymbol(Lab01.MuId), -10, 10)
            .ShouldBe("μ must be between " + Minus + "10 and 10.");
        En.Lab.RangeMessage(En.Lab01.ParameterSymbol(Lab01.SigmaId), 0.05, 5)
            .ShouldBe("σ must be between 0.05 and 5.");
    }

    [Fact]
    public void NumberMessage_Bounds_NamesSymbolAndRange() =>
        En.Lab.NumberMessage("μ", -10, 10).ShouldBe("μ must be a number between " + Minus + "10 and 10.");

    // The display unit (spec Q-044): written after each bound with U+00A0; the bounds are already
    // in display units.
    [Fact]
    public void RangeMessage_WithUnit_WritesUnitAfterEachBound() =>
        En.Lab.RangeMessage("r", -5, 12_500, "%")
            .ShouldBe("r must be between " + Minus + "5" + Nbsp + "% and 12" + Nbsp + "500" + Nbsp + "%.");

    [Fact]
    public void NumberMessage_WithUnit_WritesUnitAfterEachBound() =>
        En.Lab.NumberMessage("r", 0.1, 2.5, "%").ShouldBe("r must be a number between 0.1" + Nbsp + "% and 2.5" + Nbsp + "%.");

    [Fact]
    public void AllowedRange_WithUnit_WritesUnitAfterEachBound() =>
        En.Lab.AllowedRange(-5, 5, "%").ShouldBe("Allowed range " + Minus + "5" + Nbsp + "% to 5" + Nbsp + "%.");

    [Fact]
    public void Messages_WithoutUnit_AreUnchanged()
    {
        En.Lab.RangeMessage("μ", -10, 10, null).ShouldBe("μ must be between " + Minus + "10 and 10.");
        En.Lab.NumberMessage("μ", -10, 10, null).ShouldBe("μ must be a number between " + Minus + "10 and 10.");
        En.Lab.AllowedRange(-10, 10, null).ShouldBe("Allowed range " + Minus + "10 to 10.");
        En.Lab.RangeMessage("μ", -10, 10).ShouldBe(En.Lab.RangeMessage("μ", -10, 10, null));
    }

    [Fact]
    public void SetUp_Title_EndsWithPeriod() =>
        En.Lab.SetUp(En.Lab01.TryThisTitle("try-small-sample")).ShouldBe("Set up: Small samples are noisy.");

    [Fact]
    public void CommaDecimalMessage_IsPointHint() =>
        En.Lab.CommaDecimalMessage.ShouldBe("Use a point for decimals, like 1.5.");

    [Fact]
    public void RangeMessage_IntegerParameter_IsWholeNumberBetweenMinAndMax()
    {
        En.Lab.WholeNumberMessage(En.Lab01.ParameterSymbol(Lab01.TrialsId), 1, 200)
            .ShouldBe("m must be a whole number between 1 and 200.");
        En.Lab.WholeNumberMessage(En.Lab01.ParameterSymbol(Lab01.SampleSizeId), 1, 100_000)
            .ShouldBe("n must be a whole number between 1 and 100" + Nbsp + "000.");
    }

    [Fact]
    public void RangeMessage_LargeBounds_GroupsWithNoBreakSpace()
    {
        // A message is sans text: its groups take U+00A0, never U+202F (DEC-183).
        var message = En.Lab.RangeMessage("x", -12_500, 1_000_000);

        message.ShouldBe("x must be between " + Minus + "12" + Nbsp + "500 and 1" + Nbsp + "000" + Nbsp + "000.");
        message.ShouldNotContain(Nnbsp);
    }

    [Fact]
    public void UniformGapMessage_IsTheSpecText() =>
        En.Lab.GapMessage(En.Lab01.ParameterSymbol(Lab01.AId), En.Lab01.ParameterSymbol(Lab01.BId), Lab01.MinUniformWidth).ShouldBe("b must be at least 0.01 greater than a.");

    [Fact]
    public void VersionNotice_NamesBothVersions() =>
        En.Lab.VersionNotice(2, 1).ShouldBe(
            "This link was made with a different version of Quant's simulation engine (v2; this page uses v1). "
            + "Your settings are kept, but the random sample may differ from the one the sender saw.");

    [Fact]
    public void RejectedNotice_JoinsLabelsWithComma() =>
        En.Lab.RejectedNotice(["Mean μ", "Seed"]).ShouldBe(
            "Some settings in this link were not valid, so their default values are used: Mean μ, Seed.");

    [Fact]
    public void Lab01Text_EveryDefinedParameterPresetAndTryThis_HasText()
    {
        foreach (var parameter in Lab01.Definition.Parameters)
        {
            En.Lab01.ParameterLabel(parameter.Id).ShouldNotBeNullOrWhiteSpace();
        }

        foreach (var preset in Lab01.Definition.Presets)
        {
            En.Lab01.PresetLabel(preset.Id).ShouldNotBeNullOrWhiteSpace();
        }

        foreach (var tryThis in Lab01.Definition.TryThis)
        {
            En.Lab01.TryThisTitle(tryThis.Id).ShouldNotBeNullOrWhiteSpace();
            En.Lab01.TryThisText(tryThis.Id).ShouldNotBeNullOrWhiteSpace();
        }

        foreach (var distribution in Enum.GetValues<Lab01Distribution>())
        {
            En.Lab01.DistributionName(distribution).ShouldNotBeNullOrWhiteSpace();
            En.Lab01.Theory(distribution).ShouldNotBeNullOrWhiteSpace();
        }
    }

    [Fact]
    public void RejectedKeyLabel_SeedProgressVersion_UseTheirNames()
    {
        LabNotice.SharedKeyLabel("s", En.Lab).ShouldBe("Seed");
        LabNotice.SharedKeyLabel("t", En.Lab).ShouldBe("Progress");
        LabNotice.SharedKeyLabel("v", En.Lab).ShouldBe("Engine version");
        En.Lab01.RejectedKeyLabel("lambda", Lab01.PoissonRateId).ShouldBe("Rate λ");
    }

    [Fact]
    public void ChartSummary_Continuous_NamesBarsAndDensityCurve() =>
        En.Lab01.ChartSummary(Lab01Distribution.Normal, 0, 5000).ShouldBe(
            "Histogram of 0 / 5" + Nbsp + "000 observations from the Normal distribution: "
            + "the sample as filled bars, the theory as a dashed density curve.");

    [Fact]
    public void ChartSummary_Discrete_NamesOutlinedMarkers() =>
        En.Lab01.ChartSummary(Lab01Distribution.Poisson, 1, 1).ShouldBe(
            "Histogram of 1 / 1 observation from the Poisson distribution: "
            + "the sample as filled bars, the theory as outlined markers of the probability of each value.");

    [Fact]
    public void ObservationsProgress_ReadyState_IsGroupedWithUnit() =>
        En.Lab01.ObservationsProgress(0, 5000).ShouldBe("0 / 5" + Nnbsp + "000 observations");

    [Fact]
    public void ReadoutAnnouncement_ReadyState_HasProgressTheoryAndUndefinedSample()
    {
        var snapshot = new Lab01Run(Lab01Parameters.From(Lab01.Definition.Defaults()), Seed.Default).Snapshot(0);

        En.Lab01.ReadoutAnnouncement(snapshot, 5_000).ShouldBe(
            "0 / 5" + Nnbsp + "000 observations. Sample mean x̄ —, Mean E[X] 0.000. "
            + "Sample variance s² —, Variance Var[X] 1.000.");
    }

    [Fact]
    public void ReadoutAnnouncement_WithObservations_CarriesTheSampleStatistics()
    {
        var snapshot = new Lab01Run(Lab01Parameters.From(Lab01.Definition.Defaults()), Seed.Default).Snapshot(100);

        var text = En.Lab01.ReadoutAnnouncement(snapshot, 5_000);

        text.ShouldStartWith("100 / 5" + Nnbsp + "000 observations. ");
        text.ShouldContain("Sample mean x̄ " + NumberFormat.RealSpoken(snapshot.Statistics.Mean.Value, En.Lab01.Powers) + ",");
        text.ShouldContain("Sample variance s² " + NumberFormat.RealSpoken(snapshot.Statistics.Variance.Value, En.Lab01.Powers) + ",");
        text.ShouldNotContain("—");
    }

    [Theory]
    [InlineData(2.972e-6, "2.972 times 10 to the power minus 6")]
    [InlineData(-1.234e7, Minus + "1.234 times 10 to the power 7")]
    [InlineData(1.2e-17, "1.200 times 10 to the power minus 17")]
    public void PowerOfTenSpoken_English_ReadsTimesTenToThePower(double value, string expected)
    {
        // Every lab speaks English E notation as DEC-57 fixed it (spec Q-061, R1): no "plus", no
        // "e", no multiplication sign.
        foreach (var powers in LabPowers(En))
        {
            var spoken = NumberFormat.RealSpoken(value, powers);

            spoken.ShouldBe(expected);
            spoken.ShouldNotMatch(@"\de");
            spoken.ShouldNotContain('×');
        }
    }

    [Fact]
    public void Powers_EveryLab_SelectsItsOwnTemplates()
    {
        // Powers pairs the lab's own templates, overrides included (spec Q-061, R2).
        foreach (var language in new[] { QuantLanguage.En, QuantLanguage.Es, QuantLanguage.Uk })
        {
            var labs = LabTexts(QuantText.For(language)).ToList();
            labs.Count.ShouldBe(15, language.ToString());
            foreach (var lab in labs)
            {
                var type = lab.GetType();
                var positive = (string)type.GetProperty("PowerOfTenSpoken")!.GetValue(lab)!;
                var negative = (string)type.GetProperty("NegativePowerOfTenSpoken")!.GetValue(lab)!;
                type.GetProperty("Powers")!.GetValue(lab).ShouldBe(new SpokenPowers(positive, negative), type.Name);
            }
        }

        QuantText.For(QuantLanguage.Es).Lab06.Powers.Positive.ShouldBe("{0} por 10 elevado a {1}");
        QuantText.For(QuantLanguage.Uk).Lab06.Powers.Negative.ShouldBe("{0} помножене на 10 у степені мінус {1}");
    }

    // The bundle's lab text classes: those with spoken E notation templates.
    private static IEnumerable<object> LabTexts(QuantText bundle) =>
        typeof(QuantText).GetProperties()
            .Where(property => property.PropertyType.GetProperty("Powers")?.PropertyType == typeof(SpokenPowers))
            .Select(property => property.GetValue(bundle)!);

    private static IEnumerable<SpokenPowers> LabPowers(QuantText bundle) =>
        LabTexts(bundle).Select(lab => (SpokenPowers)lab.GetType().GetProperty("Powers")!.GetValue(lab)!);

    [Fact]
    public void LegendTheoryFor_Continuous_IsDashed() =>
        En.Lab.LegendTheoryFor(isDiscrete: false).ShouldBe("Theory (dashed)");

    [Fact]
    public void LegendTheoryFor_Discrete_IsOutlinedMarkers() =>
        En.Lab.LegendTheoryFor(isDiscrete: true).ShouldBe("Theory (outlined markers)");

    [Fact]
    public void WhatYouSee_TheorySentence_FollowsTheDrawnForm() =>
        En.Lab01.WhatYouSee.ShouldContain(
            "The theory is drawn over it: a dashed density curve for a continuous distribution, or outlined markers "
            + "for the probability of each value of a discrete one.");

    [Fact]
    public void ParameterLabelParts_SymbolLabel_SplitsBeforeTheSymbol()
    {
        En.Lab01.ParameterLabelParts(Lab01.MuId).ShouldBe(("Mean", "μ"));
        En.Lab01.ParameterLabelParts(Lab01.SigmaId).ShouldBe(("Std. deviation", "σ"));
        En.Lab01.ParameterLabelParts(Lab01.ProbabilityId).ShouldBe(("Success probability", "p"));
    }

    [Fact]
    public void ParameterLabelParts_NoSymbol_HasNullSymbol()
    {
        En.Lab01.ParameterLabelParts(Lab01.BinsId).ShouldBe(("Bins", (string?)null));
        En.Lab01.ParameterLabelParts(Lab01.DistributionId).ShouldBe(("Distribution", (string?)null));
        En.Lab01.ParameterLabelParts(Lab01.YAxisId).ShouldBe(("Y-axis", (string?)null));
    }

    [Fact]
    public void ParameterLabelParts_EveryParameter_RejoinsToTheLabel()
    {
        foreach (var parameter in Lab01.Definition.Parameters)
        {
            var (name, symbol) = En.Lab01.ParameterLabelParts(parameter.Id);
            (symbol is null ? name : name + " " + symbol).ShouldBe(En.Lab01.ParameterLabel(parameter.Id));
        }
    }

    [Fact]
    public void ProvisionalTag_Wide_ReadsFirstNOfKObservations() =>
        En.Lab01.PreviewTagWide.ShouldBe("Preview: first {0} of {1} observations");

    [Fact]
    public void ProvisionalTag_Narrow_ReadsNOfK() =>
        En.Lab.PreviewTagNarrow.ShouldBe("Preview: {0} of {1}");

    [Fact]
    public void UpdatingTag_Text() =>
        En.Lab.UpdatingTag.ShouldBe("Updating…");
}
