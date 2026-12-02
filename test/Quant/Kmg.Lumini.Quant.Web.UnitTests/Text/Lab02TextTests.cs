using System.Text.RegularExpressions;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Text;

// LAB02's copy (spec Q-011, "LAB02 copy"): the work warning, the texts above the work-warning level
// (DEC-54), the Theory block per distribution, and the Q-010 rule that presets and Try this promise
// no exact outcome.
public class Lab02TextTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const string Nnbsp = " ";
    private const string Nbsp = " ";

    private static readonly string[] Hedges = ["Close to", "close to", "near", "about", "roughly", "≈"];

    [Fact]
    public void WorkWarning_UsesTimesSignAndReadsDraws()
    {
        En.Lab02.WorkWarning(100_000, 5).ShouldBe("n × M = 500" + Nbsp + "000 draws");
        En.Lab02.WorkWarning(100_000, 25).ShouldBe("n × M = 2.5" + Nbsp + "M draws");
        En.Lab02.WorkWarning(100_000, 10).ShouldBe("n × M = 1.0" + Nbsp + "M draws");
        En.Lab02.WorkWarning(100_000, 50).ShouldBe("n × M = 5.0" + Nbsp + "M draws");
    }

    [Fact]
    public void StageChartsLabel_NamesBothCharts() =>
        En.Lab02.StageChartsLabel.ShouldBe(
            "Running means of the sequences, and below, errors of the running means on log-log axes");

    [Fact]
    public void AboveLevel_CaptionAndReason_AreVerbatim()
    {
        En.Lab.AboveLevelCaption.ShouldBe(
            "Too many draws to compute in advance - this run is computed in your browser.");
        En.Lab.AboveLevelReason.ShouldBe("Too many draws to compute in advance.");
        En.Lab.Computing.ShouldBe("Computing…");
    }

    [Fact]
    public void Theory_FormulasAreForTheSelectedDistributionOnly()
    {
        var catalogue = Enum.GetValues<Lab02Distribution>().Where(d => d != Lab02Distribution.Cauchy).ToArray();

        foreach (var distribution in catalogue)
        {
            var formulas = En.Formulas.Lab02Theory(distribution);
            formulas.Count.ShouldBe(4);
            formulas[0].ShouldBe(En.Formulas.RunningMean);
            formulas[1].ShouldBe(En.Formulas.Band);

            var moments = formulas.Skip(2).Select(f => f.Value).ToHashSet(StringComparer.Ordinal);
            foreach (var other in catalogue.Where(o => o != distribution))
            {
                En.Formulas.Lab02Theory(other).Skip(2).ShouldAllBe(f => !moments.Contains(f.Value));
            }

            En.Lab02.Theory(distribution).ShouldBeEmpty();
        }
    }

    // Normal's σ formula reads "√Var[X] = σ", never the tautological "σ = σ" (product-owner).
    [Fact]
    public void Theory_NormalStandardDeviation_IsRootVarianceEqualsSigma()
    {
        En.Formulas.Lab02Theory(Lab02Distribution.Normal)[3].ShouldBe(En.Formulas.Lab02NormalStandardDeviation);
        En.Formulas.Lab02NormalStandardDeviation.Value.ShouldContain(
            "<msqrt><mrow><mi>Var</mi><mo stretchy=\"false\">[</mo><mi>X</mi><mo stretchy=\"false\">]</mo></mrow></msqrt><mo>=</mo><mi>σ</mi>");
    }

    [Fact]
    public void Theory_Cauchy_HasUndefinedMeanAndNoBandFormula()
    {
        var formulas = En.Formulas.Lab02Theory(Lab02Distribution.Cauchy);

        formulas.ShouldBe([En.Formulas.RunningMean]);
        formulas.ShouldNotContain(En.Formulas.Band);
        En.Lab02.Theory(Lab02Distribution.Cauchy).ShouldBe([
            "E[X] and σ are undefined.",
            "The Cauchy distribution has no finite mean, so the law of large numbers does not apply: one extreme draw "
            + "can move the average at any time, however many draws came before. The average of k Cauchy draws has the "
            + "same distribution as a single draw, whatever k is.",
        ]);
    }

    [Fact]
    public void TryThisAndPresets_PromiseNoExactOutcome()
    {
        foreach (var tryThis in Lab02.Definition.TryThis)
        {
            var text = En.Lab02.TryThisText(tryThis.Id);
            text.ShouldNotContain("exactly");
            text.ShouldNotContain("always");

            foreach (Match share in Regex.Matches(text, @"\d+(\.\d+)?\s?%|0\.95"))
            {
                var before = text[Math.Max(0, share.Index - 12)..share.Index];
                Hedges.ShouldContain(h => before.Contains(h, StringComparison.Ordinal), $"\"{share.Value}\" in {tryThis.Id}");
            }
        }

        foreach (var preset in Lab02.Definition.Presets)
        {
            En.Lab02.PresetLabel(preset.Id).ShouldNotMatch(@"\d|%");
        }
    }

    [Fact]
    public void Lab02Text_EveryDefinedParameterPresetTryThisAndDistribution_HasText()
    {
        foreach (var parameter in Lab02.Definition.Parameters)
        {
            En.Lab02.ParameterLabel(parameter.Id).ShouldNotBeNullOrWhiteSpace();
            var (name, symbol) = En.Lab02.ParameterLabelParts(parameter.Id);
            (symbol is null ? name : name + " " + symbol).ShouldBe(En.Lab02.ParameterLabel(parameter.Id));
        }

        foreach (var preset in Lab02.Definition.Presets)
        {
            En.Lab02.PresetLabel(preset.Id).ShouldNotBeNullOrWhiteSpace();
        }

        foreach (var tryThis in Lab02.Definition.TryThis)
        {
            En.Lab02.TryThisTitle(tryThis.Id).ShouldNotBeNullOrWhiteSpace();
            En.Lab02.TryThisText(tryThis.Id).ShouldNotBeNullOrWhiteSpace();
        }

        foreach (var distribution in Enum.GetValues<Lab02Distribution>())
        {
            En.Lab02.DistributionName(distribution).ShouldNotBeNullOrWhiteSpace();
        }
    }

    [Fact]
    public void ParameterLabelParts_CauchyAndSizes_SplitBeforeTheSymbol()
    {
        En.Lab02.ParameterLabelParts(Lab02.CauchyLocationId).ShouldBe(("Location", "x₀"));
        En.Lab02.ParameterLabelParts(Lab02.CauchyScaleId).ShouldBe(("Scale", "γ"));
        En.Lab02.ParameterLabelParts(Lab02.SequencesId).ShouldBe(("Sequences", "M"));
        En.Lab02.ParameterLabelParts(Lab02.XAxisId).ShouldBe(("Running means x-axis", (string?)null));
    }

    [Fact]
    public void Undefined_And_BandUnavailable_AreTheCauchyTexts()
    {
        En.Lab.ForUndefined(new NoFiniteMean()).ShouldBe("Undefined - LLN does not apply.");
        En.Lab02.BandUnavailable.ShouldBe("No band: Cauchy has no finite mean.");
    }

    [Fact]
    public void UniformGapMessage_IsTheSpecText() =>
        En.Lab.GapMessage(En.Lab02.ParameterSymbol(Lab02.AId), En.Lab02.ParameterSymbol(Lab02.BId), Lab02.MinUniformWidth).ShouldBe("b must be at least 0.01 greater than a.");

    [Fact]
    public void ChartSummary_BandOn_NamesLineInsideBandAndErrors() =>
        En.Lab02.ChartSummary(Lab02Distribution.Exponential, 0, 2000, 5, showBand: true, sigma: 1, errorMessage: Lab02ErrorMessage.None).ShouldBe(
            "Running means of 5 sequences over 0 / 2" + Nbsp + "000 observations from the Exponential distribution: "
            + "sequence 1 highlighted, the mean E[X] as a dashed line inside the shaded ≈ 95 % band; "
            + "below, each sequence's error on log-log axes next to the typical error σ/√k.");

    [Fact]
    public void ChartSummary_BandOff_HasNoBand() =>
        En.Lab02.ChartSummary(Lab02Distribution.Normal, 1, 2, 1, showBand: false, sigma: 1, errorMessage: Lab02ErrorMessage.None).ShouldBe(
            "Running means of 1 sequence over 1 / 2 observations from the Normal distribution: "
            + "sequence 1 highlighted, the mean E[X] as a dashed line; "
            + "below, each sequence's error on log-log axes next to the typical error σ/√k.");

    [Fact]
    public void ChartSummary_Cauchy_HasNoLineNoBandNoErrors() =>
        En.Lab02.ChartSummary(Lab02Distribution.Cauchy, 0, 2000, 5, showBand: true, sigma: double.NaN, errorMessage: Lab02ErrorMessage.Undefined).ShouldBe(
            "Running means of 5 sequences over 0 / 2" + Nbsp + "000 observations from the Cauchy distribution: "
            + "sequence 1 highlighted, no mean line and no band, since Cauchy has no finite mean; "
            + "below, no errors, since there is no mean to measure them from.");

    // Spec Q-027 rule 8, DEC-203 amended after review UX-1: at n = 1 the band is the whisker and the
    // Error chart is empty.
    [Fact]
    public void ChartSummary_ObservationsOneBandOn_NamesVerticalBarAndEmptyErrorChart() =>
        En.Lab02.ChartSummary(Lab02Distribution.Exponential, 1, 1, 5, showBand: true, sigma: 1, errorMessage: Lab02ErrorMessage.None).ShouldBe(
            "Running means of 5 sequences over 1 / 1 observation from the Exponential distribution: "
            + "sequence 1 highlighted, the mean E[X] as a dashed line, crossed at k = 1 by the ≈ 95 % band drawn as a vertical bar; "
            + "below, the error chart is empty: it needs at least 2 observations to show a trend.");

    [Fact]
    public void ChartSummary_ObservationsOneBandOff_OmitsBand() =>
        En.Lab02.ChartSummary(Lab02Distribution.Exponential, 1, 1, 5, showBand: false, sigma: 1, errorMessage: Lab02ErrorMessage.None).ShouldBe(
            "Running means of 5 sequences over 1 / 1 observation from the Exponential distribution: "
            + "sequence 1 highlighted, the mean E[X] as a dashed line; "
            + "below, the error chart is empty: it needs at least 2 observations to show a trend.");

    // DEC-205: at σ = 0 no whisker is drawn, so the summary names none.
    [Fact]
    public void ChartSummary_ObservationsOneZeroSigma_OmitsBand() =>
        En.Lab02.ChartSummary(Lab02Distribution.Binomial, 1, 1, 5, showBand: true, sigma: 0, errorMessage: Lab02ErrorMessage.None).ShouldBe(
            "Running means of 5 sequences over 1 / 1 observation from the Binomial distribution: "
            + "sequence 1 highlighted, the mean E[X] as a dashed line; "
            + "below, the error chart is empty: it needs at least 2 observations to show a trend.");

    [Fact]
    public void ChartSummary_ObservationsOneCauchy_Unchanged() =>
        En.Lab02.ChartSummary(Lab02Distribution.Cauchy, 1, 1, 5, showBand: true, sigma: double.NaN, errorMessage: Lab02ErrorMessage.Undefined).ShouldBe(
            "Running means of 5 sequences over 1 / 1 observation from the Cauchy distribution: "
            + "sequence 1 highlighted, no mean line and no band, since Cauchy has no finite mean; "
            + "below, no errors, since there is no mean to measure them from.");

    [Fact]
    public void ChartSummary_ObservationsTwo_Unchanged() =>
        En.Lab02.ChartSummary(Lab02Distribution.Exponential, 1, 2, 5, showBand: true, sigma: 1, errorMessage: Lab02ErrorMessage.None).ShouldBe(
            "Running means of 5 sequences over 1 / 2 observations from the Exponential distribution: "
            + "sequence 1 highlighted, the mean E[X] as a dashed line inside the shaded ≈ 95 % band; "
            + "below, each sequence's error on log-log axes next to the typical error σ/√k.");

    // DEC-397: at σ = 0 the band is not drawn at any n, and when every error is 0 the summary
    // names the Error chart's message.
    [Fact]
    public void ChartSummary_EveryErrorZeroAtSigmaZero_SaysErrorChartEmpty() =>
        En.Lab02.ChartSummary(Lab02Distribution.Binomial, 100, 2000, 5, showBand: true, sigma: 0, errorMessage: Lab02ErrorMessage.AllZero).ShouldBe(
            "Running means of 5 sequences over 100 / 2" + Nbsp + "000 observations from the Binomial distribution: "
            + "sequence 1 highlighted, the mean E[X] as a dashed line; "
            + "below, the error chart is empty: every error is 0, so there is nothing to show on a log scale.");

    [Fact]
    public void ChartSummary_EveryErrorZeroBySigmaPositive_SaysOnlyTypicalErrorDrawn() =>
        En.Lab02.ChartSummary(Lab02Distribution.Poisson, 1, 2000, 1, showBand: true, sigma: 1, errorMessage: Lab02ErrorMessage.AllZero).ShouldBe(
            "Running means of 1 sequence over 1 / 2" + Nbsp + "000 observations from the Poisson distribution: "
            + "sequence 1 highlighted, the mean E[X] as a dashed line inside the shaded ≈ 95 % band; "
            + "below, every error is 0 so far, which a log scale cannot show, so only the typical error σ/√k is drawn.");

    [Fact]
    public void ChartSummary_SigmaZeroBandOn_OmitsBandClause() =>
        En.Lab02.ChartSummary(Lab02Distribution.Binomial, 0, 2000, 5, showBand: true, sigma: 0, errorMessage: Lab02ErrorMessage.None).ShouldBe(
            "Running means of 5 sequences over 0 / 2" + Nbsp + "000 observations from the Binomial distribution: "
            + "sequence 1 highlighted, the mean E[X] as a dashed line; "
            + "below, each sequence's error on log-log axes next to the typical error σ/√k.");

    [Fact]
    public void ChartLabels_AreTheChartNames()
    {
        En.Lab02.RunningMeansChartLabel.ShouldBe("Running means of the sequences");
        En.Lab02.ErrorChartLabel.ShouldBe("Errors of the running means on log-log axes");
    }

    [Fact]
    public void StripLabels_AreEmpiricalThenTheoryPairs()
    {
        Lab02Text.StripMean.ShouldBe("x̄ₖ | E[X]");
        Lab02Text.StripError.ShouldBe("|x̄ₖ − E[X]| | σ/√k");
    }

    [Fact]
    public void ReadoutAnnouncement_ProgressZero_HasProgressTheoryAndUndefinedDraws() =>
        En.Lab02.ReadoutAnnouncement(new Lab02Run(Lab02Parameters.From(Lab02.Definition.Defaults()), Seed.Default).Snapshot(0), 2000)
            .ShouldBe("0 / 2" + Nnbsp + "000 observations. Running mean x̄ₖ —, Mean E[X] 1.000. "
                + "Error |x̄ₖ − E[X]| —, Standard error σ/√k —. Inside the band —.");

    // The paper section (spec Q-049; DEC-420, DEC-421).

    [Fact]
    public void Paper_IsYearParagraphsAndCitation()
    {
        // W1, E1: the year, the essay and the citation, verbatim from the copy file.
        var paper = En.Lab02.Paper;

        paper.Year.ShouldBe(1713);
        paper.Citation.ShouldBe(Lab02Text.PaperCitation);
        Lab02Text.PaperCitation.ShouldBe("J. Bernoulli, \"Ars conjectandi\", Thurneysen, Basel, 1713.");
        paper.Paragraphs.ShouldBeSameAs(En.Lab02.PaperParagraphs);
        paper.Paragraphs.ShouldBe(
        [
            "Games of chance gave probability its first calculations in the seventeenth century, through Pascal, "
            + "Fermat and Huygens, but in a game the chances are known in advance: a fair die shows each face equally "
            + "often. Jakob Bernoulli, professor of mathematics at Basel, asked the reverse question, which matters "
            + "for nearly everything outside games: when the chances are unknown, as for the weather or the length of "
            + "a life, can they be learned from how often something has happened before?",
            "His answer, which he said he had pondered for twenty years, appeared in Ars conjectandi, The Art of "
            + "Conjecturing, printed in 1713, eight years after his death and seen through the press by his nephew "
            + "Nicolaus. Its fourth part proves that as the number of trials grows, the share of successes comes as "
            + "close as one likes to the true chance, with a probability as near to certainty as one likes. Bernoulli "
            + "did not stop at the limit: he worked out how many trials would be enough for a given closeness and "
            + "certainty, and found the number uncomfortably large.",
            "Poisson gave the result the name law of large numbers in the 1830s, and Chebyshev, Markov and "
            + "Kolmogorov later proved it under ever weaker conditions. The law is why an average of many draws can "
            + "be trusted at all, and also why it can fail: it needs the distribution to have a mean, which the "
            + "Cauchy distribution does not. The lab plots the running means of many sequences of draws, so the band "
            + "can be seen tightening around the mean while the Cauchy averages never settle.",
        ]);
    }

    [Fact]
    public void PaperParagraphs_LengthsAndCount_AreWithinTheEssayBudget()
    {
        // E2 (DEC-419): two to three paragraphs of 70-130 words each, 220-330 words in all.
        var words = En.Lab02.PaperParagraphs
            .Select(paragraph => paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length)
            .ToList();

        words.Count.ShouldBeInRange(2, 3);
        words.ShouldAllBe(count => count >= 70 && count <= 130);
        words.Sum().ShouldBeInRange(220, 330);
    }

    [Fact]
    public void PaperParagraphs_HoldNoAddress()
    {
        // E2: the essay names no address; the citation under it is plain text (DEC-418).
        foreach (var paragraph in En.Lab02.PaperParagraphs)
        {
            paragraph.ShouldNotContain("http", Case.Insensitive);
            paragraph.ShouldNotContain("www.", Case.Insensitive);
            paragraph.ShouldNotContain("doi", Case.Insensitive);
        }
    }

    [Fact]
    public void PaperParagraphs_HoldNoFormulaSymbols()
    {
        // E3 (DEC-423): no formula symbol and no superscript digit; the audience knows high-school
        // algebra.
        foreach (var paragraph in En.Lab02.PaperParagraphs)
        {
            foreach (var symbol in new[] { "=", "√", "σ", "μ", "λ", "π", "⁰", "¹", "²", "³", "⁴", "⁵", "⁶", "⁷", "⁸", "⁹" })
            {
                paragraph.ShouldNotContain(symbol);
            }
        }
    }

    [Fact]
    public void Paper_IsBookInLatin()
    {
        // W2 (DEC-422): Ars conjectandi is a book, in Latin.
        Lab02Text.PaperIsBook.ShouldBeTrue();
        En.Lab02.PaperLanguage.ShouldBe("in Latin");
    }
}
