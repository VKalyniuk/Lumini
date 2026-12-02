using System.Text.RegularExpressions;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Text;

// LAB04's copy (spec Q-017, "LAB04 copy"; DEC-88..DEC-90): the undefined reason, the work warning
// (DEC-49), the Q-010 rule that presets and Try this promise no exact outcome, LAB04-3 and LAB04-4
// in the Theory, the announcement, the summary and the method helper line.
public class Lab04TextTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const string Nbsp = " ";

    private static readonly string[] Hedges = ["about", "almost", "towards", "around", "≈"];

    // A value that is a setting or a fixed constant, not a predicted outcome: the slider's ends,
    // the nominal level and z₀.₉₇₅.
    private static readonly string[] Settings = ["0.5", "0.999", "0.95", "1.96"];

    [Fact]
    public void Undefined_NeedsOneReplicate_IsVerbatim()
    {
        En.Lab04.Undefined(new NeedsAtLeastObservations(1)).ShouldBe("Needs at least 1 replicate.");
        En.Lab04.NeedsOneReplicate.ShouldBe("Needs at least 1 replicate.");
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab04.Undefined(new NoSpread()));
    }

    [Fact]
    public void WorkWarning_UsesTimesSignAndReadsDraws()
    {
        En.Lab04.WorkWarning(10, 200).ShouldBe("n × R = 2" + Nbsp + "000 draws");
        En.Lab04.WorkWarning(100, 2_000).ShouldBe("n × R = 200" + Nbsp + "000 draws");
    }

    [Fact]
    public void TryThisAndPresets_PromiseNoExactOutcome()
    {
        foreach (var tryThis in Lab04.Definition.TryThis)
        {
            En.Lab04.TryThisTitle(tryThis.Id).ShouldNotBeNullOrWhiteSpace();
            var text = En.Lab04.TryThisText(tryThis.Id);
            text.ShouldNotContain("always");

            // "exactly" names when a colour changes, never a value.
            text.ShouldNotMatch(@"exactly\s+\d");

            // A predicted value (a coverage) is hedged; settings and constants are exact.
            foreach (Match value in Regex.Matches(text, @"\d+\.\d+|\d+\s?%"))
            {
                if (Settings.Contains(value.Value))
                {
                    continue;
                }

                var before = text[Math.Max(0, value.Index - 12)..value.Index];
                Hedges.ShouldContain(h => before.Contains(h, StringComparison.Ordinal), $"\"{value.Value}\" in {tryThis.Id}");
            }
        }

        // A preset names the level it sets, nothing it produces.
        foreach (var preset in Lab04.Definition.Presets)
        {
            var percent = preset.Values[Lab04.ConfidenceId] * 100;
            En.Lab04.PresetLabel(preset.Id).ShouldBe($"{percent:0} % confidence");
        }

        En.Lab04.TryThisText("try-naive-z").ShouldContain("about 0.81");
        En.Lab04.TryThisText("try-large-n").ShouldContain("about 0.947");
    }

    [Fact]
    public void Explanation_StatesACompletedIntervalEitherCoversOrNot()
    {
        En.Lab04.TheoryProcedure.ShouldStartWith(
            "The confidence level is a promise about the procedure, not about one interval.");
        En.Lab04.TheoryProcedure.ShouldContain("a completed interval either contains μ or it does not");
        En.Lab04.TheoryProcedure.ShouldContain("none is 95 % right");
        En.Lab04.Theory.ShouldBe([En.Lab04.TheoryProcedure, En.Lab04.TheoryTAgainstZ, En.Lab04.TheoryVariance]);
    }

    [Fact]
    public void Theory_ShowsNoIntervalForTheVariance()
    {
        En.Lab04.TheoryVariance.ShouldContain(
            "These are averages of point estimates, not an interval: the lab builds no confidence interval for σ²");

        // The only interval among the formulas is the mean's, x̄ ± q·s/√n; σ² appears only as an expectation.
        var formulas = En.Formulas.Lab04Theory.Select(f => f.Value).ToArray();
        formulas.Count(f => f.Contains('±', StringComparison.Ordinal)).ShouldBe(1);
        En.Formulas.ConfidenceInterval.Value.ShouldContain("<mo>±</mo>");
        En.Formulas.ConfidenceInterval.Value.ShouldStartWith(
            "<math xmlns=\"http://www.w3.org/1998/Math/MathML\" display=\"block\"><mrow><mover accent=\"true\"><mi>x</mi>");
        formulas.ShouldBe(new[]
        {
            En.Formulas.Lab04SampleMean, En.Formulas.UnbiasedSampleVariance, En.Formulas.BiasedSampleVariance,
            En.Formulas.ConfidenceInterval, En.Formulas.StudentTQuantile, En.Formulas.NaiveZQuantile, En.Formulas.ExpectedWidth,
            En.Formulas.C4, En.Formulas.ExpectedUnbiasedVariance, En.Formulas.ExpectedBiasedVariance,
        }.Select(f => f.Value));
    }

    [Fact]
    public void Announcement_NamesEveryPairWithItsTheory()
    {
        var parameters = Lab04Parameters.From(Lab04.Definition.Defaults());
        var run = new Lab04Run(parameters, Seed.Default);
        var snapshot = run.Snapshot(120);
        var theory = snapshot.Theory;

        var text = En.Lab04.ReadoutAnnouncement(snapshot, 200);

        text.ShouldStartWith("120 / 200 replicates. Coverage ");
        text.ShouldContain($", {snapshot.Covered} / 120 cover μ, Theoretical coverage 0.9500. ");
        text.ShouldContain($"Mean width {NumberFormat.Real(snapshot.MeanWidth.Value)}, E[width] "
            + $"{NumberFormat.Real(theory.ExpectedWidth)}. ");
        text.ShouldContain($"Mean s²ₙ₋₁ {NumberFormat.Real(snapshot.MeanUnbiasedVariance.Value)}, σ² 1.000. ");
        text.ShouldEndWith($"Mean s²ₙ {NumberFormat.Real(snapshot.MeanBiasedVariance.Value)}, (n − 1)σ²/n 0.9000.");

        // Below 1 replicate every empirical value is "—" and there are no counts; the theory stays.
        var none = En.Lab04.ReadoutAnnouncement(run.Snapshot(0), 200);
        none.ShouldBe(
            "0 / 200 replicates. Coverage —, Theoretical coverage 0.9500. Mean width —, E[width] "
            + $"{NumberFormat.Real(theory.ExpectedWidth)}. Mean s²ₙ₋₁ —, σ² 1.000. Mean s²ₙ —, (n − 1)σ²/n 0.9000.");
    }

    [Fact]
    public void Summary_AtZeroAndAtOneOrMore()
    {
        En.Lab04.ChartSummary(1_200, 2_000, 10, 0.95, Lab04Method.StudentT, 1_140, 0.95).ShouldBe(
            "The last 100 of 1" + Nbsp + "200 / 2" + Nbsp + "000 confidence intervals, each from 10 draws at confidence "
            + "0.9500 with the Student t quantile, as horizontal lines around a dashed vertical line at μ; 1" + Nbsp
            + "140 of 1" + Nbsp + "200 cover μ and each miss is marked in the miss column. Below, the running coverage "
            + "against the theoretical coverage 0.9500 with its band, and the running means of s²ₙ₋₁ and s²ₙ against σ² "
            + "and (n − 1)σ²/n.");

        // {shown} is min(r, 100).
        En.Lab04.ChartSummary(7, 200, 3, 0.95, Lab04Method.NaiveZ, 5, 0.8086)
            .ShouldStartWith("The last 7 of 7 / 200 confidence intervals, each from 3 draws at confidence 0.9500 with the "
                + "naive z quantile, ");

        En.Lab04.ChartSummary(0, 200, 10, 0.999, Lab04Method.NaiveZ, 0, 0.9963).ShouldBe(
            "No intervals yet: 0 / 200 replicates, each from 10 draws at confidence 0.9990 with the naive z quantile. "
            + "Below, the theoretical coverage 0.9963 with its band, and the variance lines σ² and (n − 1)σ²/n.");
    }

    [Fact]
    public void Summary_AboveLevel_NamesProgressAndComputedInBrowser()
    {
        // DEC-94: the DEC-54 state's sentence, at any progress, with no interval named.
        var summary = En.Lab04.AboveLevelSummary(100, 1_001, 100, 0.95, Lab04Method.StudentT, 0.95);
        summary.ShouldBe(
            "Too many draws to compute in advance: 100 / 1" + Nbsp + "001 replicates, each from 100 draws at confidence "
            + "0.9500 with the Student t quantile, are computed in your browser. Below, the theoretical coverage 0.9500 "
            + "with its band, and the variance lines σ² and (n − 1)σ²/n.");
        summary.ShouldContain("100 / 1" + Nbsp + "001");
        summary.ShouldNotContain("cover μ");

        En.Lab04.AboveLevelSummary(0, 2_000, 60, 0.999, Lab04Method.NaiveZ, 0.9963)
            .ShouldStartWith("Too many draws to compute in advance: 0 / 2" + Nbsp + "000 replicates, each from 60 draws at "
                + "confidence 0.9990 with the naive z quantile, are computed in your browser.");
    }

    [Fact]
    public void MethodHelper_FollowsTheChoice()
    {
        En.Lab04.MethodHelper(Lab04Method.StudentT).ShouldBe("q = t₁₋α/₂, n−1 - allows for σ being estimated by s.");
        En.Lab04.MethodHelper(Lab04Method.NaiveZ).ShouldBe("q = z₁₋α/₂ - treats s as if it were σ.");
        En.Lab04.TheoreticalCoverageTooltip(Lab04Method.StudentT).ShouldBe(
            "With the t quantile the procedure covers μ with probability exactly 1 − α, for every n, μ and σ.");
        En.Lab04.TheoreticalCoverageTooltip(Lab04Method.NaiveZ).ShouldStartWith("With the z quantile and an estimated σ");
        En.Lab04.ParameterLabelParts(Lab04.ConfidenceId).ShouldBe(("Confidence", "1 − α"));
        En.Lab04.ParameterLabelParts(Lab04.MethodId).ShouldBe(("Method", (string?)null));

        foreach (var parameter in Lab04.Definition.Parameters)
        {
            var (name, symbol) = En.Lab04.ParameterLabelParts(parameter.Id);
            (symbol is null ? name : name + " " + symbol).ShouldBe(En.Lab04.ParameterLabel(parameter.Id));
        }
    }

    // The paper section (spec Q-049; DEC-420, DEC-421).

    [Fact]
    public void Paper_IsYearParagraphsAndCitation()
    {
        // W1, E1: the year, the essay and the citation, verbatim from the copy file.
        var paper = En.Lab04.Paper;

        paper.Year.ShouldBe(1937);
        paper.Citation.ShouldBe(Lab04Text.PaperCitation);
        Lab04Text.PaperCitation.ShouldBe(
            "J. Neyman, \"Outline of a theory of statistical estimation based on the classical theory "
            + "of probability\", Philosophical Transactions of the Royal Society of London A 236, 1937.");
        paper.Paragraphs.ShouldBeSameAs(En.Lab04.PaperParagraphs);
        paper.Paragraphs.ShouldBe(
        [
            "By the 1930s statisticians routinely reported an estimate with a margin around it, but what the margin "
            + "meant was disputed. William Gosset, writing as Student in 1908, had shown how to allow for the extra "
            + "uncertainty when the spread itself is estimated from a small sample, the Student t that the lab "
            + "offers. Ronald Fisher read such ranges as fiducial probabilities about the unknown value itself, a "
            + "reading many found hard to pin down.",
            "Jerzy Neyman, a Polish statistician then at University College London, gave the margin a meaning that "
            + "needs no belief about the unknown value. In his 1937 paper a confidence interval is a rule that builds "
            + "an interval from the data so that, over repeated samples, it covers the true value with a stated "
            + "frequency, such as 95 times in 100. The promise is about the method, not about any one interval: once "
            + "computed, a given interval either covers the true mean or it does not.",
            "Neyman moved to Berkeley in 1938 and built one of the leading statistics departments there. His "
            + "frequency reading became the standard one in textbooks and in reported results, though mistaking it "
            + "for a probability about the unknown value is still a common error. The lab builds interval after "
            + "interval from new samples, so the share that covers the true mean can be watched settling near the "
            + "confidence chosen, and the naive z intervals can be seen falling short for small samples.",
        ]);
    }

    [Fact]
    public void PaperParagraphs_LengthsAndCount_AreWithinTheEssayBudget()
    {
        // E2 (DEC-419): two to three paragraphs of 70-130 words each, 220-330 words in all.
        var words = En.Lab04.PaperParagraphs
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
        foreach (var paragraph in En.Lab04.PaperParagraphs)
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
        foreach (var paragraph in En.Lab04.PaperParagraphs)
        {
            foreach (var symbol in new[] { "=", "√", "σ", "μ", "λ", "π", "⁰", "¹", "²", "³", "⁴", "⁵", "⁶", "⁷", "⁸", "⁹" })
            {
                paragraph.ShouldNotContain(symbol);
            }
        }
    }
}
