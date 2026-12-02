using System.Text.RegularExpressions;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Text;

// LAB05's copy (spec Q-020, "LAB05 copy"; DEC-119..DEC-121): the undefined reasons, the
// product-limit messages (DEC-59), the work warning (DEC-49), the Q-010 rule that presets and Try
// this promise no exact outcome, LAB05-3 and LAB05-2 in the Theory, the summary, the
// announcement and the alpha helper line.
public class Lab05TextTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const string Nbsp = " ";

    private static readonly string[] Hedges = ["about", "About", "near", "≈"];

    // A value that is a setting or a fixed constant, not a predicted outcome: the levels, the
    // effects, the per-test probabilities and the critical values ±1.96 and ±2.58.
    private static readonly string[] Settings = ["0.05", "0.01", "0.95", "0.2", "0.5", "1.96", "2.58"];

    private static Lab05Parameters Parameters(double mu = 0, int replicates = 200, int familySize = 20) =>
        new(0, mu, 1, 20, 0.05, replicates, familySize);

    [Fact]
    public void Undefined_NeedsOneReplicateAndMForAFamily_AreVerbatim()
    {
        En.Lab05.Undefined(new NeedsAtLeastObservations(1)).ShouldBe("Needs at least 1 replicate.");
        En.Lab05.NeedsOneReplicate.ShouldBe("Needs at least 1 replicate.");
        En.Lab05.FamilyUndefined(new NeedsAtLeastObservations(20)).ShouldBe("Needs at least 20 replicates for one family.");
        En.Lab05.FamilyUndefined(new NeedsAtLeastObservations(1)).ShouldBe("Needs at least 1 replicate for one family.");
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab05.Undefined(new NoSpread()));
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab05.FamilyUndefined(new NoSpread()));

        // The engine's reasons read so: at r = 0 the rate and p-value need 1, the family share m.
        var snapshot = new Lab05Run(Parameters(), Seed.Default).Snapshot(0);
        En.Lab05.Undefined(snapshot.RejectionRate.Reason!).ShouldBe("Needs at least 1 replicate.");
        En.Lab05.Undefined(snapshot.LatestPValue.Reason!).ShouldBe("Needs at least 1 replicate.");
        En.Lab05.FamilyUndefined(snapshot.FamilyRate.Reason!).ShouldBe("Needs at least 20 replicates for one family.");
    }

    [Fact]
    public void Theory_FamilyRate_IsTwoFormulasUnderH0AndAtMu()
    {
        En.Formulas.Lab05Theory.Select(f => f.Value).ShouldBe(new[]
        {
            En.Formulas.Lab05TestStatistic, En.Formulas.Lab05Rejection, En.Formulas.Lab05PValue, En.Formulas.Lab05Delta,
            En.Formulas.Lab05Power, En.Formulas.Lab05Level, En.Formulas.Lab05FamilyRateNull, En.Formulas.Lab05FamilyRateAtMu,
        }.Select(f => f.Value));

        const string Lead =
            "<math xmlns=\"http://www.w3.org/1998/Math/MathML\" display=\"block\"><mrow><mtable class=\"quant-formula-lines\" displaystyle=\"true\"><mtr><mtd>"
            + "<mi>P</mi><mo>(</mo>"
            + "<mtext>at least one of</mtext><mspace width=\"0.25em\"></mspace><mi>m</mi>"
            + "<mspace width=\"0.25em\"></mspace><mtext>tests rejects</mtext><mo>|</mo>";

        // The relation sign starts the second, indented line (spec Q-027, rule 12).
        const string SecondLine = "<mtr><mtd><mspace width=\"1em\"></mspace><mo>=</mo><mn>1</mn><mo>−</mo>";
        const string Tail = "</mtd></mtr></mtable></mrow></math>";

        // P(at least one of m tests rejects | H₀) = 1 − (1 − α)ᵐ.
        En.Formulas.Lab05FamilyRateNull.Value.ShouldBe(
            Lead + "<msub><mi mathvariant=\"normal\">H</mi><mn>0</mn></msub><mo>)</mo></mtd></mtr>"
            + SecondLine + "<msup><mrow><mo>(</mo><mn>1</mn><mo>−</mo><mi>α</mi><mo>)</mo></mrow><mi>m</mi></msup>" + Tail);

        // P(at least one of m tests rejects | μ) = 1 − (1 − power(μ))ᵐ.
        En.Formulas.Lab05FamilyRateAtMu.Value.ShouldBe(
            Lead + "<mi>μ</mi><mo>)</mo></mtd></mtr>" + SecondLine
            + "<msup><mrow><mo>(</mo><mn>1</mn><mo>−</mo><mtext>power</mtext><mo>(</mo><mi>μ</mi><mo>)</mo><mo>)</mo></mrow>"
            + "<mi>m</mi></msup>" + Tail);

        // The single formula with "with p = α when μ = μ₀ and p = power(μ) otherwise" is gone.
        En.Formulas.Lab05Theory.ShouldAllBe(f => !f.Value.Contains("otherwise", StringComparison.Ordinal));
    }

    [Fact]
    public void ProductLimitMessage_NamesTheOtherSizeAndTheMaximum()
    {
        En.Lab05.ProductLimitMessage(Lab05.ObservationsId, 10_000, 200).ShouldBe(
            "n × R must be at most 2" + Nbsp + "000" + Nbsp + "000: with R = 10" + Nbsp + "000, n can be at most 200.");
        En.Lab05.ProductLimitMessage(Lab05.ReplicatesId, 500, 4_000).ShouldBe(
            "n × R must be at most 2" + Nbsp + "000" + Nbsp + "000: with n = 500, R can be at most 4" + Nbsp + "000.");
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab05.ProductLimitMessage(Lab05.AlphaId, 1, 1));
    }

    [Fact]
    public void WorkWarning_UsesTimesSignAndReadsDraws()
    {
        En.Lab05.WorkWarning(25, 1_000).ShouldBe("n × R = 25" + Nbsp + "000 draws");
        En.Lab05.WorkWarning(50, 10_000).ShouldBe("n × R = 500" + Nbsp + "000 draws");
        En.Lab05.WorkWarning(200, 10_000).ShouldBe($"n × R = {NumberFormat.WorkTotal(2_000_000)} draws");
    }

    [Fact]
    public void TryThisAndPresets_PromiseNoExactOutcome()
    {
        foreach (var tryThis in Lab05.Definition.TryThis)
        {
            En.Lab05.TryThisTitle(tryThis.Id).ShouldNotBeNullOrWhiteSpace();
            var text = En.Lab05.TryThisText(tryThis.Id);
            text.ShouldNotContain("always");
            text.ShouldNotMatch(@"exactly\s+\d");

            // A predicted value (a rate, a power, a share) is hedged; settings and constants are exact.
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

        // A preset names the effect it sets (d = mu with mu0 0 and sigma 1), nothing it produces.
        foreach (var preset in Lab05.Definition.Presets)
        {
            var mu = preset.Values[Lab05.MuId];
            var label = En.Lab05.PresetLabel(preset.Id);
            if (mu == 0)
            {
                label.ShouldBe("No effect");
            }
            else
            {
                label.ShouldEndWith($"effect (d = {NumberFormat.Plain(mu)})");
            }
        }

        En.Lab05.TryThisTitle("try-alpha-tradeoff").ShouldBe("A stricter α costs power");
        En.Lab05.TryThisText("try-small-effect").ShouldContain("the power is about 0.17");
        En.Lab05.TryThisText("try-family-of-20").ShouldContain("1 − 0.95²⁰, about 0.64");
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab05.PresetLabel("conf-95"));
    }

    [Fact]
    public void Explanation_SeparatesOneTestFromAFamily()
    {
        En.Lab05.TheoryFamilies.ShouldStartWith(
            "One test and many tests. α is the level of one test: when H₀ is true, a single test rejects it with "
            + "probability α.");
        En.Lab05.TheoryFamilies.ShouldContain(
            "the probability that at least one of them rejects is 1 − (1 − α)ᵐ - about 0.64 for 20 tests at α = 0.05");
        En.Lab05.TheoryFamilies.ShouldContain("Bonferroni's, for example, tests each hypothesis at α/m.");
        En.Lab05.Theory.ShouldBe(
            [En.Lab05.TheoryPower, En.Lab05.TheoryFamilies, En.Lab05.TheoryPValue, En.Lab05.TheoryNewSample]);
    }

    [Fact]
    public void Explanation_EveryReplicateIsANewSample()
    {
        En.Lab05.TheoryNewSample.ShouldBe(
            "Every replicate is a new test on a new sample: its n observations are its own and are never shared with "
            + "another replicate, so the rates count separate experiments. Testing one growing sample again and again "
            + "until it rejects - peeking - is a different procedure, and its false rejection rate is larger than α.");
        En.Lab05.WhatYouSee.ShouldStartWith("Each replicate draws n new observations");
        En.Lab05.Caveats.Count.ShouldBe(6);
        En.Lab05.Caveats[2].ShouldContain("share draws and are not independent repetitions of each other");
    }

    [Fact]
    public void TryThisTextAndCaveats_GroupedNumbers_GroupWithNoBreakSpace()
    {
        // A grouped number in sans text is grouped with U+00A0, so it never breaks across lines (DEC-183).
        En.Lab05.TryThisText("try-false-rejections").ShouldContain("the 1" + Nbsp + "000 tests");
        En.Lab05.TryThisText("try-family-of-20").ShouldContain("now 2" + Nbsp + "000 tests");
        En.Lab05.Caveats[0].ShouldContain("r = 1" + Nbsp + "000 and");
        foreach (var text in Lab05.Definition.TryThis.Select(tryThis => En.Lab05.TryThisText(tryThis.Id)).Concat(En.Lab05.Caveats))
        {
            Regex.IsMatch(text, @"\d \d{3}(?!\d)").ShouldBeFalse(text);
        }
    }

    [Fact]
    public void Summary_NullTrueAndNoFamilyVariants()
    {
        // Off H0 with complete families.
        var effect = new Lab05Parameters(0, 0.5, 1, 25, 0.05, 1_000, 20);
        En.Lab05.ChartSummary(1_000, effect, Lab05Theory.For(effect), 710, 50, 49).ShouldBe(
            "1" + Nbsp + "000 / 1" + Nbsp + "000 tests of H₀: μ = 0.000 at level α = 0.05000, each on 25 new draws with "
            + "σ = 1.000 known, while the true mean is 0.5000. Their statistics Z as bars, against the dashed curve "
            + "N(0, 1) and the dotted curve N(Δ, 1) with Δ = 2.500, and the rejection regions beyond ±1.960 shaded; 710 "
            + "of 1" + Nbsp + "000 reject H₀. Below, the power curve with the empirical rate at μ, and 50 complete "
            + "families of 20 tests, 49 of them with at least one rejection.");

        // Under H0 the dotted curve is not named; with no complete family the last clause says so.
        var nullTrue = new Lab05Parameters(0, 0, 1, 25, 0.05, 1_000, 20);
        En.Lab05.ChartSummary(12, nullTrue, Lab05Theory.For(nullTrue), 1, 0, 0).ShouldBe(
            "12 / 1" + Nbsp + "000 tests of H₀: μ = 0.000 at level α = 0.05000, each on 25 new draws with σ = 1.000 "
            + "known, while the true mean is 0.000. Their statistics Z as bars, against the dashed curve N(0, 1) which Z "
            + "follows here, since H₀ is true, and the rejection regions beyond ±1.960 shaded; 1 of 12 reject H₀. Below, "
            + "the power curve with the empirical rate at μ, and no complete family of 20 tests yet.");

        // At r = 0.
        En.Lab05.ChartSummary(0, nullTrue, Lab05Theory.For(nullTrue), 0, 0, 0).ShouldBe(
            "No tests yet: 0 / 1" + Nbsp + "000 tests of H₀: μ = 0.000 at level α = 0.05000, each on 25 draws with "
            + "σ = 1.000 known, while the true mean is 0.000. The curves N(0, 1) and N(Δ, 1) with Δ = 0.000, and the "
            + "rejection regions beyond ±1.960; below, the power curve and families of 20 tests.");
    }

    // Spec Q-045, L5a(b): Delta beyond the axis is named in the true label and the summary.
    [Fact]
    public void TrueBeyondLabel_DeltaThirteen_ReadsTrueDelta()
    {
        En.Lab05.TrueBeyondLabel(13).ShouldBe("true: Δ = 13.00");
    }

    [Fact]
    public void ChartSummary_DeltaTen_NoBeyondClause()
    {
        // n 25, mu 2: Delta 10, past the clamp but inside the axis [-4, 12].
        var parameters = new Lab05Parameters(0, 2, 1, 25, 0.05, 200, 20);
        var beyond = Lab05ChartModel.TrueLabelBeyondFor(10, Lab05ChartModel.AxesFor(parameters));

        beyond.ShouldBe(0);
        En.Lab05.ChartSummary(200, parameters, Lab05Theory.For(parameters), 200, 10, 10, beyond)
            .ShouldNotContain("beyond the axis");
        En.Lab05.ChartSummary(0, parameters, Lab05Theory.For(parameters), 0, 0, 0, beyond)
            .ShouldNotContain("beyond the axis");
    }

    [Fact]
    public void ChartSummary_DeltaThirteen_SaysTrueDistributionBeyondAxis()
    {
        // n 25, mu 2.6: Delta 13, right of the axis [-4, 12].
        var parameters = new Lab05Parameters(0, 2.6, 1, 25, 0.05, 200, 20);
        var theory = Lab05Theory.For(parameters);
        var beyond = Lab05ChartModel.TrueLabelBeyondFor(theory.Delta, Lab05ChartModel.AxesFor(parameters));

        beyond.ShouldBe(1);
        En.Lab05.ChartSummary(200, parameters, theory, 200, 10, 10, beyond).ShouldContain(
            "and the dotted curve N(Δ, 1) with Δ = 13.00 (the true distribution lies beyond the axis at Δ = 13.00), and the "
            + "rejection regions");
        En.Lab05.ChartSummary(0, parameters, theory, 0, 0, 0, beyond)
            .ShouldContain("the true distribution lies beyond the axis at Δ = 13.00");
    }

    [Fact]
    public void Summary_AboveLevel_NamesProgressAndComputedInBrowser()
    {
        var parameters = new Lab05Parameters(0, 0.2, 1, 200, 0.01, 10_000, 20);
        var summary = En.Lab05.AboveLevelSummary(100, parameters, Lab05Theory.For(parameters));
        summary.ShouldBe(
            "Too many draws to compute in advance: 100 / 10" + Nbsp + "000 tests, each on 200 draws at level "
            + "α = 0.01000, are computed in your browser. Shown meanwhile: the curves N(0, 1) and N(Δ, 1) with the "
            + "rejection regions beyond ±2.576, and the power curve.");
        summary.ShouldNotContain("reject H₀");

        En.Lab05.AboveLevelSummary(0, parameters, Lab05Theory.For(parameters))
            .ShouldStartWith("Too many draws to compute in advance: 0 / 10" + Nbsp + "000 tests, each on 200 draws");
    }

    [Fact]
    public void Announcement_NamesEveryPairWithItsTheory()
    {
        // Under H0: "False rejection rate … α …" and "Families with a false rejection … 1 − (1 − α)ᵐ …".
        var run = new Lab05Run(Parameters(), Seed.Default);
        var snapshot = run.Snapshot(120);
        var latest = run.Test(119);
        var text = En.Lab05.ReadoutAnnouncement(snapshot, 200, latest.Rejected);

        text.ShouldBe(
            $"120 / 200 replicates. False rejection rate {NumberFormat.Real(snapshot.RejectionRate.Value)}, "
            + $"{snapshot.Rejections} / 120 rejected, α 0.05000. Families with a false rejection "
            + $"{NumberFormat.Real(snapshot.FamilyRate.Value)}, {snapshot.FamilyRejections} / 6 families, "
            + $"1 − (1 − α)ᵐ {NumberFormat.Real(snapshot.Theory.ExpectedFamilyRate)}. Latest p-value "
            + $"{NumberFormat.Real(latest.PValue)}, {(latest.Rejected ? "rejected" : "not rejected")}.");

        // Off H0: "Empirical power … Power …" and "Families with at least one rejection … 1 − (1 − power)ᵐ …".
        var effectRun = new Lab05Run(Parameters(mu: 0.5), Seed.Default);
        var effect = En.Lab05.ReadoutAnnouncement(effectRun.Snapshot(40), 200, effectRun.Test(39).Rejected);
        effect.ShouldContain($". Empirical power {NumberFormat.Real(effectRun.Snapshot(40).RejectionRate.Value)}, ");
        effect.ShouldContain($", Power {NumberFormat.Real(effectRun.Snapshot(40).Theory.Power)}. ");
        effect.ShouldContain(". Families with at least one rejection ");
        effect.ShouldContain($", 1 − (1 − power)ᵐ {NumberFormat.Real(effectRun.Snapshot(40).Theory.ExpectedFamilyRate)}. ");

        // Below 1 replicate every empirical value is "—" with no counts and no decision; the theory stays.
        En.Lab05.ReadoutAnnouncement(run.Snapshot(0), 200, null).ShouldBe(
            "0 / 200 replicates. False rejection rate —, α 0.05000. Families with a false rejection —, "
            + $"1 − (1 − α)ᵐ {NumberFormat.Real(snapshot.Theory.ExpectedFamilyRate)}. Latest p-value —.");

        // Below m the family share alone is "—", without counts.
        var few = En.Lab05.ReadoutAnnouncement(run.Snapshot(5), 200, run.Test(4).Rejected);
        few.ShouldContain(". Families with a false rejection —, 1 − (1 − α)ᵐ ");
        few.ShouldContain(" / 5 rejected, ");

        // A p-value below the floor is never read as an "e".
        En.Lab05.PValue(1e-120).ShouldBe("< 1e−99");
        En.Lab05.PValueSpoken(1e-120).ShouldBe("less than 1 times 10 to the power minus 99");
        En.Lab05.PValue(0.3711).ShouldBe("0.3711");
    }

    [Fact]
    public void AlphaHelper_IsRejectWhenAbsZOverCToFourSignificantDigits()
    {
        En.Lab05.AlphaHelper(Lab05Theory.For(Parameters()).CriticalValue).ShouldBe("Reject H₀ when |Z| > 1.960");
        var strict = new Lab05Parameters(0, 0, 1, 20, 0.01, 200, 20);
        En.Lab05.AlphaHelper(Lab05Theory.For(strict).CriticalValue).ShouldBe("Reject H₀ when |Z| > 2.576");
        var loose = new Lab05Parameters(0, 0, 1, 20, 0.5, 200, 20);
        En.Lab05.AlphaHelper(Lab05Theory.For(loose).CriticalValue).ShouldBe("Reject H₀ when |Z| > 0.6745");
    }

    // The paper section (spec Q-049; DEC-420, DEC-421).

    [Fact]
    public void Paper_IsYearParagraphsAndCitation()
    {
        // W1, E1: the year, the essay and the citation, verbatim from the copy file.
        var paper = En.Lab05.Paper;

        paper.Year.ShouldBe(1933);
        paper.Citation.ShouldBe(Lab05Text.PaperCitation);
        Lab05Text.PaperCitation.ShouldBe(
            "J. Neyman, E. S. Pearson, \"On the problem of the most efficient tests of statistical "
            + "hypotheses\", Philosophical Transactions of the Royal Society of London A 231, 1933.");
        paper.Paragraphs.ShouldBeSameAs(En.Lab05.PaperParagraphs);
        paper.Paragraphs.ShouldBe(
        [
            "Tests of significance, as Ronald Fisher set them out in his 1925 book for research workers, asked one "
            + "question: would the data be surprising if a hypothesis were true? A small enough probability counted "
            + "against the hypothesis. But a test built only that way says nothing about what happens when the "
            + "hypothesis is false, and different tests of the same hypothesis could disagree, with no rule for "
            + "choosing among them, other than a statistician's sense of what was reasonable.",
            "Jerzy Neyman and Egon Pearson, the son of Karl Pearson, worked on an answer from the late 1920s, by "
            + "letter and in visits between Warsaw and London. In their 1933 paper a test can err in two ways: "
            + "rejecting a true hypothesis, whose rate the significance level fixes in advance, and keeping a false "
            + "one. The power of a test is its chance of rejecting when a stated alternative is true. Their lemma "
            + "shows which test has the greatest power at a given significance level, by comparing how likely the "
            + "data are under each hypothesis.",
            "Their framework became the basis for planning experiments, from choosing a sample large enough for the "
            + "power wanted to clinical trials that fix both error rates before they begin. Fisher rejected it, and "
            + "the dispute between the two views lasted for decades; textbooks today often blend them. The lab runs "
            + "many tests of the same hypothesis, so the share of false rejections can be seen matching the "
            + "significance level when there is no effect, and the power can be seen rising with more data.",
        ]);
    }

    [Fact]
    public void PaperParagraphs_LengthsAndCount_AreWithinTheEssayBudget()
    {
        // E2 (DEC-419): two to three paragraphs of 70-130 words each, 220-330 words in all.
        var words = En.Lab05.PaperParagraphs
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
        foreach (var paragraph in En.Lab05.PaperParagraphs)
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
        foreach (var paragraph in En.Lab05.PaperParagraphs)
        {
            foreach (var symbol in new[] { "=", "√", "σ", "μ", "λ", "π", "⁰", "¹", "²", "³", "⁴", "⁵", "⁶", "⁷", "⁸", "⁹" })
            {
                paragraph.ShouldNotContain(symbol);
            }
        }
    }
}
