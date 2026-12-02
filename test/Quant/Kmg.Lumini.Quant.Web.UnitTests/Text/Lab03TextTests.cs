using System.Text.RegularExpressions;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Text;

// LAB03's copy (spec Q-014, "LAB03 copy"): the undefined reasons, the product-limit messages
// (DEC-59), the work warning (DEC-49), the Q-010 rule that presets and Try this promise no exact
// outcome, and the Theory formulas per source.
public class Lab03TextTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const string Nnbsp = " ";
    private const string Nbsp = " ";

    private static readonly string[] Hedges = ["Close to", "close to", "near", "about", "roughly", "≈"];

    [Fact]
    public void Undefined_NeedsThreeAndFourReplicates_AreVerbatim()
    {
        En.Lab03.Undefined(new NeedsAtLeastObservations(1)).ShouldBe("Needs at least 1 replicate.");
        En.Lab03.Undefined(new NeedsAtLeastObservations(2)).ShouldBe("Needs at least 2 replicates.");
        En.Lab03.Undefined(new NeedsAtLeastObservations(3)).ShouldBe("Needs at least 3 replicates.");
        En.Lab03.Undefined(new NeedsAtLeastObservations(4)).ShouldBe("Needs at least 4 replicates.");
    }

    [Fact]
    public void Undefined_NoSpread_IsVerbatim()
    {
        En.Lab03.Undefined(new NoSpread()).ShouldBe("Undefined - all replicate means are equal.");
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab03.Undefined(new NoFiniteMean()));
    }

    [Fact]
    public void ProductLimitMessage_NamesTheOtherSizeAndTheMaximum()
    {
        En.Lab03.ProductLimitMessage(Lab03.ObservationsId, 20_000, 100).ShouldBe(
            "n × R must be at most 2" + Nbsp + "000" + Nbsp + "000: with R = 20" + Nbsp + "000, n can be at most 100.");
        En.Lab03.ProductLimitMessage(Lab03.ReplicatesId, 500, 4_000).ShouldBe(
            "n × R must be at most 2" + Nbsp + "000" + Nbsp + "000: with n = 500, R can be at most 4" + Nbsp + "000.");
        En.Lab03.ObservationsLimitMessage(20_000, 100).ShouldBe(En.Lab03.ProductLimitMessage(Lab03.ObservationsId, 20_000, 100));
        En.Lab03.ReplicatesLimitMessage(500, 4_000).ShouldBe(En.Lab03.ProductLimitMessage(Lab03.ReplicatesId, 500, 4_000));
    }

    [Fact]
    public void WorkWarning_UsesTimesSignAndReadsDraws()
    {
        En.Lab03.WorkWarning(50, 4_000).ShouldBe("n × R = 200" + Nbsp + "000 draws");
        En.Lab03.WorkWarning(500, 4_000).ShouldBe("n × R = 2.0" + Nbsp + "M draws");
        En.Lab03.WorkWarning(100, 15_000).ShouldBe("n × R = 1.5" + Nbsp + "M draws");
    }

    [Fact]
    public void TryThisAndPresets_PromiseNoExactOutcome()
    {
        foreach (var tryThis in Lab03.Definition.TryThis)
        {
            En.Lab03.TryThisTitle(tryThis.Id).ShouldNotBeNullOrWhiteSpace();
            var text = En.Lab03.TryThisText(tryThis.Id);
            text.ShouldNotContain("exactly");
            text.ShouldNotContain("always");

            // A predicted non-zero value (1.8, a share) is hedged; "0" and the lattice values are exact.
            foreach (Match value in Regex.Matches(text, @"\d+\.\d+|\d+(\.\d+)?\s?%"))
            {
                var before = text[Math.Max(0, value.Index - 12)..value.Index];
                Hedges.ShouldContain(h => before.Contains(h, StringComparison.Ordinal), $"\"{value.Value}\" in {tryThis.Id}");
            }
        }

        foreach (var preset in Lab03.Definition.Presets)
        {
            En.Lab03.PresetLabel(preset.Id).ShouldNotMatch(@"\d|%");
        }

        En.Lab03.TheoryNoExactPromise.ShouldContain("never an exact fit");
    }

    [Fact]
    public void Theory_FormulasAreForTheSelectedSourceOnly()
    {
        var sources = Enum.GetValues<Lab03Distribution>();

        foreach (var source in sources)
        {
            var formulas = En.Formulas.Lab03Theory(source);
            formulas.Count.ShouldBe(7);
            formulas.Take(3).ShouldBe([
                En.Formulas.StandardisedMean, En.Formulas.StandardisedSkewness, En.Formulas.StandardisedExcessKurtosis]);

            // The source's own four (μ, σ, γ₁, γ₂) are no other source's four, and its μ and σ
            // formulas appear under no other source.
            var own = formulas.Skip(3).Select(f => f.Value).ToArray();
            foreach (var other in sources.Where(o => o != source))
            {
                var theirs = En.Formulas.Lab03Theory(other).Skip(3).Select(f => f.Value).ToArray();
                theirs.ShouldNotBe(own);
                theirs.ShouldNotContain(own[0]);
                theirs.ShouldNotContain(own[1]);
            }
        }

        En.Formulas.Lab03Theory(Lab03Distribution.Exponential).Skip(5)
            .ShouldBe([En.Formulas.ExponentialSkewness, En.Formulas.ExponentialExcessKurtosis]);
        En.Formulas.StandardisedMean.Value.ShouldContain("<mi>Z</mi><mo>=</mo>");
        En.Formulas.StandardisedSkewness.Value.ShouldContain("<msqrt><mi>n</mi></msqrt>");
        En.Lab03.Theory.ShouldBe([En.Lab03.TheorySpeed, En.Lab03.TheoryNoExactPromise]);
    }

    [Fact]
    public void Lab03Text_EveryDefinedParameterPresetTryThisAndDistribution_HasText()
    {
        foreach (var parameter in Lab03.Definition.Parameters)
        {
            var (name, symbol) = En.Lab03.ParameterLabelParts(parameter.Id);
            (symbol is null ? name : name + " " + symbol).ShouldBe(En.Lab03.ParameterLabel(parameter.Id));
        }

        foreach (var distribution in Enum.GetValues<Lab03Distribution>())
        {
            En.Lab03.DistributionName(distribution).ShouldNotBeNullOrWhiteSpace();
        }

        En.Lab03.ParameterLabelParts(Lab03.ObservationsId).ShouldBe(("Observations per replicate", "n"));
        En.Lab03.ParameterLabelParts(Lab03.ReplicatesId).ShouldBe(("Replicates", "R"));
        En.Lab03.ParameterLabelParts(Lab03.ShowId).ShouldBe(("Histogram shows", (string?)null));
        En.Lab03.ShowName(Lab03Show.Mean).ShouldBe("Raw means");
    }

    [Fact]
    public void PreviewTagWide_Template_UsesReplicatesAsTheUnit()
    {
        En.Lab03.PreviewTagWide.ShouldBe("Preview: first {0} of {1} replicates");
        En.Lab.PreviewTagNarrow.ShouldBe("Preview: {0} of {1}");
        En.Lab.UpdatingTag.ShouldBe("Updating…");
    }

    [Fact]
    public void AboveLevel_CaptionAndReason_AreVerbatim()
    {
        En.Lab.AboveLevelCaption.ShouldBe(
            "Too many draws to compute in advance - this run is computed in your browser.");
        En.Lab.AboveLevelReason.ShouldBe("Too many draws to compute in advance.");
        En.Lab.Computing.ShouldBe("Computing…");
    }

    [Fact]
    public void RawTooltips_AreVerbatimAndShapeTheoryTooltipsStayZs()
    {
        En.Lab03.RawSkewnessTooltip.ShouldBe(
            "How lopsided the replicate means x̄ are: 0 for a symmetric shape, positive when the right tail is longer. "
            + "Standardising does not change the shape, so this equals the skewness of Z.");
        En.Lab03.RawExcessKurtosisTooltip.ShouldBe(
            "How heavy the tails of the replicate means x̄ are compared with a normal, which has 0. "
            + "Standardising does not change the shape, so this equals the excess kurtosis of Z.");
        En.Lab03.RawMeanTooltip.ShouldBe("Average of the replicate means x̄ so far.");
        En.Lab03.RawStandardDeviationTooltip.ShouldBe("Spread of the replicate means x̄ so far, dividing by r − 1.");
    }

    [Fact]
    public void ChartLabels_AreTheAccessibleNames()
    {
        En.Lab03.HistogramChartLabel(Lab03Show.Z).ShouldBe("Histogram of the standardised means Z with the normal curve");
        En.Lab03.HistogramChartLabel(Lab03Show.Mean).ShouldBe("Histogram of the replicate means x̄ with the normal curve");
        En.Lab03.SourceChartLabel(isDiscrete: false).ShouldBe("Density of the source distribution");
        En.Lab03.SourceChartLabel(isDiscrete: true).ShouldBe("Probabilities of the source distribution");
        En.Lab03.CanvasLabel.ShouldBe("Histogram of the replicate means and the source distribution");
    }

    [Fact]
    public void ChartSummary_ZContinuous_NamesBarsCurveAndSourceDensity() =>
        En.Lab03.ChartSummary(Lab03Distribution.Exponential, 1_200, 4_000, 5, Lab03Show.Z).ShouldBe(
            "Histogram of 1" + Nbsp + "200 / 4" + Nbsp + "000 replicates, each the average of 5 draws from the Exponential "
            + "distribution: the standardised means Z as filled bars, the standard normal density φ(z) as a dashed curve; "
            + "below, the source's density as a dashed curve.");

    [Fact]
    public void ChartSummary_RawDiscrete_NamesRawMeansNormalAndSourceProbabilities() =>
        En.Lab03.ChartSummary(Lab03Distribution.Poisson, 0, 4_000, 30, Lab03Show.Mean).ShouldBe(
            "Histogram of 0 / 4" + Nbsp + "000 replicates, each the average of 30 draws from the Poisson distribution: "
            + "the replicate means x̄ as filled bars, the normal density N(μ, σ²/n) as a dashed curve; below, the "
            + "source's probabilities as outlined markers.");

    [Fact]
    public void ChartSummary_OneObservation_ReadsSingleDraw() =>
        En.Lab03.ChartSummary(Lab03Distribution.Normal, 1, 1, 1, Lab03Show.Z)
            .ShouldStartWith("Histogram of 1 / 1 replicates, each a single draw from the Normal distribution: ");

    [Fact]
    public void StripLabels_AreStandardDeviationThenSkewnessPairsPerMode()
    {
        En.Lab03.StripStandardDeviation(Lab03Show.Z).ShouldBe("SD Z | 1");
        En.Lab03.StripSkewness(Lab03Show.Z).ShouldBe("Skew Z | γ₁/√n");
        En.Lab03.StripStandardDeviation(Lab03Show.Mean).ShouldBe("SD x̄ | σ/√n");
        En.Lab03.StripSkewness(Lab03Show.Mean).ShouldBe("Skew x̄ | γ₁/√n");
    }

    [Fact]
    public void ReplicatesProgress_ReadsReplicates() =>
        En.Lab03.ReplicatesProgress(1_200, 4_000).ShouldBe("1" + Nnbsp + "200 / 4" + Nnbsp + "000 replicates");

    // The paper section (spec Q-049; DEC-420, DEC-421).

    [Fact]
    public void Paper_IsYearParagraphsAndCitation()
    {
        // W1, E1: the year, the essay and the citation, verbatim from the copy file.
        var paper = En.Lab03.Paper;

        paper.Year.ShouldBe(1733);
        paper.Citation.ShouldBe(Lab03Text.PaperCitation);
        Lab03Text.PaperCitation.ShouldBe(
            "A. de Moivre, \"Approximatio ad summam terminorum binomii (a+b)ⁿ in seriem expansi\", "
            + "privately printed, London, 1733.");
        paper.Paragraphs.ShouldBeSameAs(En.Lab03.PaperParagraphs);
        paper.Paragraphs.ShouldBe(
        [
            "Abraham de Moivre, a French Protestant who had settled in London after leaving France, earned his "
            + "living by tutoring mathematics and solving problems for gamblers and insurers, and wrote The Doctrine "
            + "of Chances, the standard English book on probability. One problem resisted him: the chance that a few "
            + "thousand coin flips land heads within some range around half requires adding thousands of enormous "
            + "binomial terms, far beyond calculation by hand. He worked on it, on and off, for more than a decade.",
            "In 1733 he printed a short Latin paper, Approximatio ad summam terminorum binomii, An Approximation to "
            + "the Sum of the Terms of the Binomial, and gave it to friends. It showed that for many trials the "
            + "binomial probabilities follow a smooth bell-shaped curve, the one now called normal, whose width grows "
            + "with the square root of the number of trials, so that a sum of many terms becomes an area under the "
            + "curve. He added the result in English to the 1738 edition of his book.",
            "Laplace extended the result around 1810 from coin flips to sums of almost any independent quantities; "
            + "Lyapunov in 1901 and Lindeberg in 1922 proved it under general conditions, and Pólya named it the "
            + "central limit theorem in 1920. It is why averages of very different sources look normal once there are "
            + "enough draws. The lab averages draws from the source chosen, so a skewed or flat source can be watched "
            + "turning into a bell as the number of observations per replicate grows.",
        ]);
    }

    [Fact]
    public void PaperParagraphs_LengthsAndCount_AreWithinTheEssayBudget()
    {
        // E2 (DEC-419): two to three paragraphs of 70-130 words each, 220-330 words in all.
        var words = En.Lab03.PaperParagraphs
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
        foreach (var paragraph in En.Lab03.PaperParagraphs)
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
        foreach (var paragraph in En.Lab03.PaperParagraphs)
        {
            foreach (var symbol in new[] { "=", "√", "σ", "μ", "λ", "π", "⁰", "¹", "²", "³", "⁴", "⁵", "⁶", "⁷", "⁸", "⁹" })
            {
                paragraph.ShouldNotContain(symbol);
            }
        }
    }

    [Fact]
    public void Paper_IsInLatin()
    {
        // W2: de Moivre's paper is in Latin.
        En.Lab03.PaperLanguage.ShouldBe("in Latin");
    }
}
