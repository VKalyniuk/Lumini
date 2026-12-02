using System.Text.RegularExpressions;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Text;

// LAB06's copy (spec Q-022, "LAB06 copy"; DEC-144..DEC-146): the undefined reasons, the
// product-limit messages (DEC-59), the work warning (DEC-49), the Q-010 rule that presets and Try
// this promise no exact outcome, LAB06-2 in the Theory, the summary and the announcement.
public class Lab06TextTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const string Nnbsp = " ";

    // The group separator of a number in sans running text (DEC-183).
    private const string Nbsp = "\u00A0";

    private static readonly string[] Hedges = ["about", "About", "near", "≈"];

    // A value that is a setting or a fixed constant, not a predicted outcome: the up-probabilities
    // and the drift per step 2p - 1 at p = 0.55.
    private static readonly string[] Settings = ["0.5", "0.55", "0.45", "0.75", "0.9", "0.1"];

    [Fact]
    public void Undefined_NeedsOneStepAndTwoPaths_AreVerbatim()
    {
        En.Lab06.ForUndefined(new NeedsAtLeastObservations(1)).ShouldBe("Needs at least 1 step.");
        En.Lab06.ForUndefined(new NeedsAtLeastObservations(2)).ShouldBe("Needs at least 2 paths.");
        En.Lab06.NeedsOneStep.ShouldBe("Needs at least 1 step.");
        En.Lab06.NeedsTwoPaths.ShouldBe("Needs at least 2 paths.");
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab06.ForUndefined(new NeedsAtLeastObservations(3)));
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab06.ForUndefined(new NoSpread()));

        // The engine's reasons read so: at k = 0 every estimate needs 1 step, even at M = 1; at
        // M = 1 and k >= 1 the variance needs 2 paths.
        var run = new Lab06Run(new Lab06Parameters(0.5, 20, 1), Seed.Default);
        var start = run.Snapshot(0);
        En.Lab06.ForUndefined(start.Mean.Reason!).ShouldBe("Needs at least 1 step.");
        En.Lab06.ForUndefined(start.Variance.Reason!).ShouldBe("Needs at least 1 step.");
        En.Lab06.ForUndefined(start.PositiveShare.Reason!).ShouldBe("Needs at least 1 step.");
        En.Lab06.ForUndefined(run.Snapshot(5).Variance.Reason!).ShouldBe("Needs at least 2 paths.");
    }

    [Fact]
    public void ProductLimitMessage_NamesTheOtherSizeAndTheMaximum()
    {
        En.Lab06.ProductLimitMessage(Lab06.StepsId, 600, 8_333).ShouldBe(
            "K × M must be at most 5" + Nbsp + "000" + Nbsp + "000 steps: with M = 600, K can be at most 8" + Nbsp
            + "333.");
        En.Lab06.ProductLimitMessage(Lab06.PathsId, 10_000, 500).ShouldBe(
            "K × M must be at most 5" + Nbsp + "000" + Nbsp + "000 steps: with K = 10" + Nbsp
            + "000, M can be at most 500.");
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab06.ProductLimitMessage(Lab06.UpProbabilityId, 1, 1));
    }

    [Fact]
    public void WorkWarning_UsesTimesSignAndReadsSteps()
    {
        En.Lab06.WorkWarning(500, 500).ShouldBe("K × M = 250" + Nbsp + "000 steps");
        En.Lab06.WorkWarning(1_000, 500).ShouldBe("K × M = 500" + Nbsp + "000 steps");
        En.Lab06.WorkWarning(10_000, 500).ShouldBe($"K × M = {NumberFormat.Prose.WorkTotal(5_000_000)} steps");
        En.Lab06.WorkWarning(1, 1).ShouldContain('×');
    }

    [Fact]
    public void TryThisAndPresets_PromiseNoExactOutcome()
    {
        foreach (var tryThis in Lab06.Definition.TryThis)
        {
            En.Lab06.TryThisTitle(tryThis.Id).ShouldNotBeNullOrWhiteSpace();
            var text = En.Lab06.TryThisText(tryThis.Id);
            text.ShouldNotContain("always");
            text.ShouldNotMatch(@"exactly\s+\d");

            // A predicted value (a share, a spread) is hedged; settings and constants are exact.
            foreach (Match value in Regex.Matches(text, @"\d+\.\d+|\d+\s?%|±\d+"))
            {
                if (Settings.Contains(value.Value))
                {
                    continue;
                }

                var before = text[Math.Max(0, value.Index - 12)..value.Index];
                Hedges.ShouldContain(h => before.Contains(h, StringComparison.Ordinal), $"\"{value.Value}\" in {tryThis.Id}");
            }
        }

        // A preset names the p it sets, nothing it produces.
        foreach (var preset in Lab06.Definition.Presets)
        {
            var p = preset.Values[Lab06.UpProbabilityId];
            En.Lab06.PresetLabel(preset.Id).ShouldEndWith($"(p = {NumberFormat.Plain(p)})");
        }

        En.Lab06.PresetLabel("fair").ShouldBe("Fair coin (p = 0.5)");
        En.Lab06.TryThisTitle("try-sqrt-spread").ShouldBe("Spread grows like √k");
        En.Lab06.TryThisText("try-one-vs-crowd").ShouldContain("about 95 % of the walks lie inside the band");
        En.Lab06.TryThisText("try-drift-wins").ShouldContain("the band reaches about ±140 around it");
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab06.PresetLabel("no-effect"));
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab06.TryThisTitle("try-false-rejections"));
    }

    [Fact]
    public void Explanation_AllPathsCount()
    {
        En.Lab06.TheoryCrowd.ShouldBe(
            "One walk against the crowd. A single walk is unpredictable: after many steps it can be far above or below "
            + "0, and it may stay on one side for a long time. The crowd is predictable: the mean of M walks is "
            + "typically close to k(2p − 1), their variance close to 4kp(1 − p), and the distribution of their "
            + "positions close to the binomial probabilities. Every readout and both small charts use all M walks, not "
            + "only those drawn.");
        En.Lab06.Theory.ShouldBe([En.Lab06.TheorySpread, En.Lab06.TheoryCrowd, En.Lab06.TheoryArcsine]);
        En.Lab06.Caveats.Count.ShouldBe(5);
        En.Lab06.Caveats[1].ShouldBe(
            "At most 200 walks are drawn, to keep the chart readable; the readouts and both small charts count every "
            + "walk.");
        En.Lab06.WhatYouSee.ShouldContain("the position chart shows where all M walks are at the current step");
        En.Formulas.Lab06Theory.Count.ShouldBe(7);
    }

    [Fact]
    public void Summary_ZeroStepsAndFairVariants()
    {
        // Fair, more than 200 paths: the drawn clause and the arcsine clause.
        var fair = new Lab06Parameters(0.5, 500, 500);
        En.Lab06.ChartSummary(120, fair, Lab06Theory.For(fair), 0.324, 240).ShouldBe(
            "500 random walks of 120 / 500 steps with up-probability p = 0.5000; the first 200 drawn, with the expected "
            + "position k(2p − 1) and a band of two standard deviations. At step 120 their mean position is 0.3240 "
            + "against 0.000, and 240 of 500 are above 0. Below, the distribution of their positions against the "
            + "binomial probabilities, and the share of steps each walk spent above 0 against the arcsine law.");

        // Off p = 0.5 the arcsine clause is gone.
        var drift = new Lab06Parameters(0.55, 500, 500);
        var driftSummary = En.Lab06.ChartSummary(100, drift, Lab06Theory.For(drift), 9.5, 410);
        driftSummary.ShouldContain(
            "At step 100 their mean position is 9.500 against 10.00, and 410 of 500 are above 0.");
        driftSummary.ShouldEndWith("and the share of steps each walk spent above 0.");
        driftSummary.ShouldNotContain("arcsine");

        // At k = 0.
        En.Lab06.ChartSummary(0, fair, Lab06Theory.For(fair), 0, 0).ShouldBe(
            "No steps yet: 500 random walks of 0 / 500 steps with up-probability p = 0.5000, all at 0. The expected "
            + "position k(2p − 1) and its band are drawn over the steps to come.");
    }

    [Fact]
    public void Summary_FewPaths_OmitsFirstDrawnClause()
    {
        var few = new Lab06Parameters(0.5, 300, 50);
        var summary = En.Lab06.ChartSummary(300, few, Lab06Theory.For(few), -1.2, 22);
        summary.ShouldStartWith(
            "50 random walks of 300 / 300 steps with up-probability p = 0.5000; with the expected position k(2p − 1)");
        summary.ShouldNotContain("drawn");

        // At exactly 200 every path is drawn, so the clause is still omitted; at 201 it is there.
        var all200 = new Lab06Parameters(0.5, 20, 200);
        En.Lab06.ChartSummary(10, all200, Lab06Theory.For(all200), 0, 80).ShouldNotContain("drawn");
        var over = new Lab06Parameters(0.5, 20, 201);
        En.Lab06.ChartSummary(10, over, Lab06Theory.For(over), 0, 80).ShouldContain("; the first 200 drawn, with");
    }

    [Fact]
    public void Summary_AboveLevel_NamesSizesAndComputedInBrowser()
    {
        var parameters = new Lab06Parameters(0.5, 2_000, 500);
        En.Lab06.AboveLevelSummary(100, parameters).ShouldBe(
            "Too many steps to compute in advance: 500 walks of 2" + Nbsp + "000 steps with up-probability p = 0.5000 "
            + "are computed in your browser. Shown meanwhile: the expected position and its band, and the binomial "
            + "probabilities at step 100.");
        En.Lab06.AboveLevelSummary(0, parameters).ShouldEndWith("the binomial probabilities at step 0.");
        En.Lab.AboveLevelReason.ShouldBe(En.Lab.AboveLevelReason);
        En.Lab.AboveLevelCaption.ShouldBe(En.Lab.AboveLevelCaption);
    }

    [Fact]
    public void ReadoutAnnouncement_UkENotation_SpeaksUkrainianWords()
    {
        // At p = 0.01 the theory's P(S20 > 0) is about 1.7e-17, read in E notation; a uk text
        // method speaks it with its own templates (spec Q-061, R4, R5).
        var uk = QuantText.For(QuantLanguage.Uk).Lab06;
        var snapshot = new Lab06Run(new Lab06Parameters(0.01, 20, 10), Seed.Default).Snapshot(20);
        var probability = snapshot.Theory.PositiveShareAt(20);
        NumberFormat.Real(probability).ShouldContain("e");

        var text = uk.ReadoutAnnouncement(snapshot);

        text.ShouldContain(NumberFormat.RealSpoken(probability, uk.Powers));
        text.ShouldContain(" помножене на 10 у степені мінус ");
        text.ShouldNotContain("times");
        text.ShouldNotContain("power");
    }

    [Fact]
    public void Announcement_NamesEveryPairWithItsTheory()
    {
        var parameters = new Lab06Parameters(0.5, 20, 10);
        var run = new Lab06Run(parameters, Seed.Default);
        var snapshot = run.Snapshot(20);
        var theory = snapshot.Theory;

        En.Lab06.ReadoutAnnouncement(snapshot).ShouldBe(
            $"20 / 20 steps. Mean position {NumberFormat.EstimateSpoken(snapshot.Mean, En.Lab06.Powers)}, "
            + $"E[Sₖ] {NumberFormat.RealSpoken(theory.MeanAt(20), En.Lab06.Powers)}. "
            + $"Variance of positions {NumberFormat.EstimateSpoken(snapshot.Variance, En.Lab06.Powers)}, "
            + $"Var(Sₖ) {NumberFormat.RealSpoken(theory.VarianceAt(20), En.Lab06.Powers)}. "
            + $"Share above 0 {NumberFormat.EstimateSpoken(snapshot.PositiveShare, En.Lab06.Powers)}, {snapshot.PositiveCount} / 10 paths, "
            + $"P(Sₖ > 0) {NumberFormat.RealSpoken(theory.PositiveShareAt(20), En.Lab06.Powers)}.");

        // At k = 0 every empirical value is "—" with no counts; the theory stays.
        En.Lab06.ReadoutAnnouncement(run.Snapshot(0)).ShouldBe(
            $"0 / 20 steps. Mean position —, E[Sₖ] {NumberFormat.RealSpoken(0, En.Lab06.Powers)}. Variance of positions —, "
            + $"Var(Sₖ) {NumberFormat.RealSpoken(0, En.Lab06.Powers)}. Share above 0 —, P(Sₖ > 0) {NumberFormat.RealSpoken(0, En.Lab06.Powers)}.");

        // At M = 1 only the variance is "—"; one step reads "1 / 1 step".
        var one = new Lab06Run(new Lab06Parameters(0.5, 1, 1), Seed.Default).Snapshot(1);
        var text = En.Lab06.ReadoutAnnouncement(one);
        text.ShouldStartWith("1 / 1 step. Mean position ");
        text.ShouldContain(". Variance of positions —, Var(Sₖ) ");
        text.ShouldContain($", {one.PositiveCount} / 1 path, P(Sₖ > 0) ");
        En.Lab06.PathsAboveZero(312, 500).ShouldBe("312 / 500 paths above 0");
    }

    [Fact]
    public void Summary_OnePath_UsesSingular()
    {
        // At M = 1 the noun and the words tied to it are singular; the drawn clause is never there.
        var one = new Lab06Parameters(0.5, 500, 1);
        En.Lab06.ChartSummary(120, one, Lab06Theory.For(one), 4, 1).ShouldBe(
            "1 random walk of 120 / 500 steps with up-probability p = 0.5000; with the expected position "
            + "k(2p − 1) and a band of two standard deviations. At step 120 its mean position is 4.000 against "
            + "0.000, and 1 of 1 is above 0. Below, the distribution of its position against the binomial "
            + "probabilities, and the share of steps it spent above 0 against the arcsine law.");

        // At k = 0.
        En.Lab06.ChartSummary(0, one, Lab06Theory.For(one), 0, 0).ShouldBe(
            "No steps yet: 1 random walk of 0 / 500 steps with up-probability p = 0.5000, at 0. The expected "
            + "position k(2p − 1) and its band are drawn over the steps to come.");

        // At M = 2 the plural stays.
        var two = new Lab06Parameters(0.5, 500, 2);
        En.Lab06.ChartSummary(120, two, Lab06Theory.For(two), 4, 1).ShouldContain(
            "2 random walks of 120 / 500 steps");
        En.Lab06.ChartSummary(0, two, Lab06Theory.For(two), 0, 0).ShouldContain(", all at 0. ");
    }

    [Fact]
    public void ShareLine_OnePath_UsesSingular()
    {
        En.Lab06.PathsAboveZero(0, 1).ShouldBe("0 / 1 path above 0");
        En.Lab06.PathsAboveZero(1, 1).ShouldBe("1 / 1 path above 0");
        En.Lab06.PathsAboveZero(1, 2).ShouldBe("1 / 2 paths above 0");
    }

    [Fact]
    public void Announcement_OnePath_UsesSingular()
    {
        var one = new Lab06Run(new Lab06Parameters(0.5, 20, 1), Seed.Default).Snapshot(20);
        var text = En.Lab06.ReadoutAnnouncement(one);
        text.ShouldContain($", {one.PositiveCount} / 1 path, P(Sₖ > 0) ");
        text.ShouldNotContain("paths");
    }

    [Fact]
    public void AboveLevelSummary_OnePath_UsesIs()
    {
        var one = new Lab06Parameters(0.5, 2_000, 1);
        En.Lab06.AboveLevelSummary(100, one).ShouldBe(
            "Too many steps to compute in advance: 1 walk of 2" + Nbsp + "000 steps with up-probability p = 0.5000 "
            + "is computed in your browser. Shown meanwhile: the expected position and its band, and the binomial "
            + "probabilities at step 100.");
    }

    // The paper section (spec Q-049; DEC-420, DEC-421).

    [Fact]
    public void Paper_IsYearParagraphsAndCitation()
    {
        // W1, E1: the year, the essay and the citation, verbatim from the copy file.
        var paper = En.Lab06.Paper;

        paper.Year.ShouldBe(1905);
        paper.Citation.ShouldBe(Lab06Text.PaperCitation);
        Lab06Text.PaperCitation.ShouldBe("K. Pearson, \"The problem of the random walk\", Nature 72(1865), 1905.");
        paper.Paragraphs.ShouldBeSameAs(En.Lab06.PaperParagraphs);
        paper.Paragraphs.ShouldBe(
        [
            "In the summer of 1905 Karl Pearson, working on how mosquitoes might carry malaria through a forest, "
            + "needed to know how far a creature that moves at random travels. He put the question to the readers of "
            + "Nature in a short letter headed The problem of the random walk: a man walks a fixed distance, turns in "
            + "a random direction, walks the same distance again, and so on; what is the chance that after many such "
            + "steps he is within a given distance of where he began?",
            "Lord Rayleigh replied in the next issue that he had solved the same problem in 1880, for sound waves "
            + "of one pitch and random phase: after many steps the distance from the start is spread in a bell shape "
            + "whose width grows with the square root of the number of steps. Pearson drew the lesson that in open "
            + "country the most probable place to find a drunken man who can still keep on his feet is somewhere near "
            + "his starting point.",
            "The random walk became one of the central models of probability. Bachelier had used the same idea for "
            + "prices five years before, Einstein used it that same year for particles in a liquid, and in 1921 "
            + "George Pólya proved that a walker on a line or a flat grid is sure to return home, while in three "
            + "dimensions it may not. The lab moves each walk up or down one step at a time, so a single walk can be "
            + "seen wandering while the crowd of walks spreads like the square root of the steps.",
        ]);
    }

    [Fact]
    public void PaperParagraphs_LengthsAndCount_AreWithinTheEssayBudget()
    {
        // E2 (DEC-419): two to three paragraphs of 70-130 words each, 220-330 words in all.
        var words = En.Lab06.PaperParagraphs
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
        foreach (var paragraph in En.Lab06.PaperParagraphs)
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
        foreach (var paragraph in En.Lab06.PaperParagraphs)
        {
            foreach (var symbol in new[] { "=", "√", "σ", "μ", "λ", "π", "⁰", "¹", "²", "³", "⁴", "⁵", "⁶", "⁷", "⁸", "⁹" })
            {
                paragraph.ShouldNotContain(symbol);
            }
        }
    }
}
