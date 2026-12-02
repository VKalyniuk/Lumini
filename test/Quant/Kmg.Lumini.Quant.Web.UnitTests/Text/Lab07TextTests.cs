using System.Text.RegularExpressions;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Text;

// LAB07's copy (spec Q-024, "LAB07 copy"; DEC-167, DEC-168): the undefined reasons, the
// product-limit messages (DEC-59), the work warning (DEC-49), the Q-010 rule that presets and Try
// this promise no exact outcome, LAB07-4 in the Theory, the summary and the announcement.
public class Lab07TextTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const string Nnbsp = " ";

    // The group separator of a number in sans running text (DEC-183).
    private const string Nbsp = "\u00A0";

    private static readonly string[] Hedges = ["about", "About", "near", "≈"];

    [Fact]
    public void Undefined_NeedsOnePointAndTwoReplicates_AreVerbatim()
    {
        En.Lab07.Undefined(new NeedsAtLeastObservations(1)).ShouldBe("Needs at least 1 point.");
        En.Lab07.Undefined(new NeedsAtLeastObservations(2)).ShouldBe("Needs at least 2 replicates.");
        En.Lab07.NeedsOnePoint.ShouldBe("Needs at least 1 point.");
        En.Lab07.NeedsTwoReplicates.ShouldBe("Needs at least 2 replicates.");
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab07.Undefined(new NeedsAtLeastObservations(3)));
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab07.Undefined(new NoSpread()));
        Should.Throw<ArgumentNullException>(() => En.Lab07.Undefined(null!));

        // The engine's reasons read so: at k = 0 every estimate needs 1 point, the spread too even at
        // R = 1; at R = 1 and k >= 1 the spread needs 2 replicates.
        var run = new Lab07Run(new Lab07Parameters(20, Lab07Estimator.HitOrMiss, 1), Seed.Default);
        var start = run.Snapshot(0);
        En.Lab07.Undefined(start.Estimate.Reason!).ShouldBe("Needs at least 1 point.");
        En.Lab07.Undefined(start.AbsoluteError.Reason!).ShouldBe("Needs at least 1 point.");
        En.Lab07.Undefined(start.ReplicateStandardDeviation.Reason!).ShouldBe("Needs at least 1 point.");
        En.Lab07.Undefined(start.Theory.StandardErrorAt(0).Reason!).ShouldBe("Needs at least 1 point.");
        En.Lab07.Undefined(run.Snapshot(5).ReplicateStandardDeviation.Reason!).ShouldBe("Needs at least 2 replicates.");
    }

    [Fact]
    public void ProductLimitMessage_NamesTheOtherSizeAndTheMaximum()
    {
        En.Lab07.ProductLimitMessage(Lab07.PointsId, 1_000, 5_000).ShouldBe(
            "N × R must be at most 5" + Nbsp + "000" + Nbsp + "000: with R = 1" + Nbsp + "000, N can be at most 5"
            + Nbsp + "000.");
        En.Lab07.ProductLimitMessage(Lab07.ReplicatesId, 1_000_000, 5).ShouldBe(
            "N × R must be at most 5" + Nbsp + "000" + Nbsp + "000: with N = 1" + Nbsp + "000" + Nbsp
            + "000, R can be at most 5.");
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab07.ProductLimitMessage(Lab07.EstimatorId, 1, 1));

        // The symbols the input messages name.
        En.Lab07.ParameterLabelParts(Lab07.PointsId).ShouldBe(("Points", "N"));
        En.Lab07.ParameterLabelParts(Lab07.ReplicatesId).ShouldBe(("Replicates", "R"));
        En.Lab07.ReplicatesParameterTooltip.ShouldBe(
            "Independent runs of the same experiment; the main run is replicate 1.");
    }

    [Fact]
    public void WorkWarning_UsesTimesSignAndReadsPoints()
    {
        En.Lab07.WorkWarning(20_000, 5).ShouldBe("N × R = 100" + Nbsp + "000 points");
        En.Lab07.WorkWarning(100_000, 5).ShouldBe("N × R = 500" + Nbsp + "000 points");
        En.Lab07.WorkWarning(1_000_000, 5).ShouldBe($"N × R = {NumberFormat.Prose.WorkTotal(5_000_000)} points");
        En.Lab07.WorkWarning(1, 1).ShouldContain('×');
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab07.WorkWarning(-1, 1));
    }

    [Fact]
    public void TryThisAndPresets_PromiseNoExactOutcome()
    {
        foreach (var tryThis in Lab07.Definition.TryThis)
        {
            En.Lab07.TryThisTitle(tryThis.Id).ShouldNotBeNullOrWhiteSpace();
            var text = En.Lab07.TryThisText(tryThis.Id);
            text.ShouldNotContain("always");
            text.ShouldNotMatch(@"exactly\s+\d");

            // A predicted value (a ratio, a share) is hedged; the sizes are settings.
            foreach (Match value in Regex.Matches(text, @"\d+\.\d+|\d+\s?%|±\d+"))
            {
                var before = text[Math.Max(0, value.Index - 12)..value.Index];
                Hedges.ShouldContain(h => before.Contains(h, StringComparison.Ordinal), $"\"{value.Value}\" in {tryThis.Id}");
            }

            // Each text names the sizes the experiment sets.
            var n = tryThis.Values[Lab07.PointsId];
            text.ShouldContain(n.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture).Replace(',', '\u00A0'));
        }

        // A preset names the setting it applies, nothing it produces.
        foreach (var preset in Lab07.Definition.Presets)
        {
            var label = En.Lab07.PresetLabel(preset.Id);
            if (preset.Values.TryGetValue(Lab07.EstimatorId, out var estimator))
            {
                label.ShouldBe(En.Lab07.EstimatorName((Lab07Estimator)estimator));
            }

            if (preset.Values.TryGetValue(Lab07.PointsId, out var points))
            {
                label.ShouldStartWith(points.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture).Replace(',', '\u00A0')
                    + " points");
            }
        }

        En.Lab07.PresetLabel("many-points").ShouldBe("100" + Nbsp + "000 points, 1 replicate");
        En.Lab07.PresetLabel("few-points").ShouldBe("1" + Nbsp + "000 points");
        En.Lab07.TryThisTitle("try-switch-estimator").ShouldBe("Same points, smaller error");
        En.Lab07.TryThisText("try-switch-estimator").ShouldContain("becomes about 1.84 times narrower");
        En.Lab07.TryThisText("try-four-times-n").ShouldContain("the spread is about half as large");
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab07.PresetLabel("fair"));
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab07.TryThisTitle("try-one-vs-crowd"));
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab07.TryThisText("try-one-vs-crowd"));
    }

    [Fact]
    public void Explanation_SpreadIsDemonstratedByReplicatesNotGuaranteed()
    {
        En.Lab07.TheoryOneRun.ShouldBe(
            "One run cannot show its own accuracy. The standard error √(v/k) says how far π̂ typically lands from π "
            + "across many runs; a single run can be lucky or unlucky. The spread chart repeats the experiment R times "
            + "with independent points and shows where the estimates land: the accuracy is demonstrated by these "
            + "replicates, not guaranteed for any single run.");
        En.Lab07.Theory.ShouldBe([En.Lab07.TheoryVarianceReduction, En.Lab07.TheoryOneRun, En.Lab07.TheoryRate]);
        En.Lab07.Caveats.Count.ShouldBe(3);
        En.Lab07.Caveats[0].ShouldBe(
            "The band π ± 1.96·√(v/k) is where about 95 % of runs lie at k points - not a guarantee for this run. "
            + "Early on, a hit-or-miss estimate can only take values in steps of 4/k, so it jumps.");
        En.Lab07.Caveats[2].ShouldEndWith(
            "The main run is replicate 1, and it is among the R replicates in the spread.");
        En.Lab07.WhatYouSee.ShouldContain(
            "The spread chart shows the estimates of R independent replicates - the main run among them - at the same "
            + "number of points");
        En.Lab07.TheoryLead.ShouldEndWith("so both settle on π, and their error shrinks like 1/√k.");
        En.Formulas.Lab07Theory.Count.ShouldBe(6);
    }

    [Fact]
    public void Summary_HitOrMissMeanValueAndZeroVariants()
    {
        // Hit or miss, at k = 20 of N = 20 over 3 replicates.
        var hit = new Lab07Parameters(20, Lab07Estimator.HitOrMiss, 3);
        var snapshot = new Lab07Run(hit, Seed.Default).Snapshot(20);
        En.Lab07.ChartSummary(snapshot, hit).ShouldBe(
            $"20 / 20 points of the main run, estimating π by hit or miss: π̂ = {NumberFormat.Estimate(snapshot.Estimate)}, "
            + $"{NumberFormat.Estimate(snapshot.AbsoluteError)} from π, with standard error "
            + $"{NumberFormat.Estimate(snapshot.StandardError)}. The convergence of π̂ on a log scale inside the band "
            + "π ± 1.96·√(v/k), and the estimates of 3 replicates at 20 points each, with standard deviation "
            + $"{NumberFormat.Estimate(snapshot.ReplicateStandardDeviation)}.");

        // Mean value names its estimator; the same points give another π̂.
        var mean = hit with { Estimator = Lab07Estimator.MeanValue };
        var meanSnapshot = new Lab07Run(mean, Seed.Default).Snapshot(10);
        var meanSummary = En.Lab07.ChartSummary(meanSnapshot, mean);
        meanSummary.ShouldStartWith(
            $"10 / 20 points of the main run, estimating π by mean value: π̂ = {NumberFormat.Estimate(meanSnapshot.Estimate)}, ");
        meanSummary.ShouldContain("the estimates of 3 replicates at 10 points each");

        // At k = 0.
        var zero = new Lab07Run(hit, Seed.Default).Snapshot(0);
        En.Lab07.ChartSummary(zero, hit).ShouldBe(
            "No points yet: 0 / 20 points, estimating π by hit or miss over 3 replicates.");
        var big = new Lab07Parameters(20_000, Lab07Estimator.MeanValue, 5);
        En.Lab07.ChartSummary(new Lab07Run(big with { Points = 20 }, Seed.Default).Snapshot(0), big).ShouldBe(
            "No points yet: 0 / 20" + Nbsp + "000 points, estimating π by mean value over 5 replicates.");

        // One replicate is singular at k = 0.
        var one = new Lab07Parameters(20, Lab07Estimator.HitOrMiss, 1);
        En.Lab07.ChartSummary(new Lab07Run(one, Seed.Default).Snapshot(0), one).ShouldEndWith(" over 1 replicate.");
    }

    [Fact]
    public void Summary_AboveLevel_NamesProgressAndComputedInBrowser()
    {
        var parameters = new Lab07Parameters(1_000_000, Lab07Estimator.HitOrMiss, 5);
        En.Lab07.AboveLevelSummary(250_000, parameters).ShouldBe(
            "Too many points to compute in advance: 250" + Nbsp + "000 / 1" + Nbsp + "000" + Nbsp + "000 points in "
            + "each of 5 replicates are computed in your browser. Below: the quarter circle, the line π with its band, "
            + "and the normal curve of the spread.");
        En.Lab07.AboveLevelSummary(0, parameters).ShouldStartWith(
            "Too many points to compute in advance: 0 / 1" + Nbsp + "000" + Nbsp + "000 points in each of 5 replicates");
        En.Lab.AboveLevelReason.ShouldBe(En.Lab.AboveLevelReason);
        En.Lab.AboveLevelCaption.ShouldBe(En.Lab.AboveLevelCaption);
        En.Lab.Computing.ShouldBe(En.Lab.Computing);
    }

    [Fact]
    public void Announcement_NamesEveryPairWithItsTheory()
    {
        var parameters = new Lab07Parameters(20, Lab07Estimator.HitOrMiss, 3);
        var run = new Lab07Run(parameters, Seed.Default);
        var snapshot = run.Snapshot(20);
        var se = NumberFormat.EstimateSpoken(snapshot.Theory.StandardErrorAt(20), En.Lab07.Powers);

        En.Lab07.ReadoutAnnouncement(snapshot, parameters).ShouldBe(
            $"20 / 20 points. {snapshot.Hits} / 20 inside. "
            + $"Estimate π̂ {NumberFormat.EstimateSpoken(snapshot.Estimate, En.Lab07.Powers)}, π {NumberFormat.RealSpoken(Math.PI, En.Lab07.Powers)}. "
            + $"Error {NumberFormat.EstimateSpoken(snapshot.AbsoluteError, En.Lab07.Powers)}, standard error {se}. "
            + $"Spread over 3 replicates {NumberFormat.EstimateSpoken(snapshot.ReplicateStandardDeviation, En.Lab07.Powers)}, √(v/k) {se}.");
        NumberFormat.RealSpoken(Math.PI, En.Lab07.Powers).ShouldBe("3.142");

        // Under mean value the hits sentence is gone, and the standard error is mean value's.
        var mean = parameters with { Estimator = Lab07Estimator.MeanValue };
        var meanSnapshot = new Lab07Run(mean, Seed.Default).Snapshot(20);
        var meanText = En.Lab07.ReadoutAnnouncement(meanSnapshot, mean);
        meanText.ShouldStartWith("20 / 20 points. Estimate π̂ ");
        meanText.ShouldNotContain("inside");
        meanText.ShouldContain(
            $"standard error {NumberFormat.EstimateSpoken(Lab07Theory.For(mean).StandardErrorAt(20), En.Lab07.Powers)}.");

        // A provisional snapshot: the points and the theory at the progress, the hits at the prefix.
        var filling = new Lab07Run(new Lab07Parameters(20, Lab07Estimator.HitOrMiss, 3), Seed.Default);
        var provisional = Lab07Run.Unfilled(parameters, Seed.Default);
        provisional.Fill(8, int.MaxValue);
        var shown = provisional.Provisional(20);
        shown.Prefix.ShouldBe(8);
        var shownText = En.Lab07.ReadoutAnnouncement(shown, parameters);
        shownText.ShouldStartWith($"20 / 20 points. {shown.Hits} / 8 inside. ");
        shownText.ShouldContain($"standard error {se}.");
        filling.Snapshot(8).Hits.ShouldBe(shown.Hits);

        // At k = 0 every empirical value is "—" with no hits; the theory's standard error too.
        En.Lab07.ReadoutAnnouncement(run.Snapshot(0), parameters).ShouldBe(
            "0 / 20 points. Estimate π̂ —, π 3.142. Error —, standard error —. Spread over 3 replicates —, √(v/k) —.");

        // One point reads "1 / 1 point".
        var one = new Lab07Parameters(1, Lab07Estimator.HitOrMiss, 1);
        var oneText = En.Lab07.ReadoutAnnouncement(new Lab07Run(one, Seed.Default).Snapshot(1), one);
        oneText.ShouldStartWith("1 / 1 point. ");
        oneText.ShouldContain(" / 1 inside. ");
        En.Lab07.HitsLine(943, 1_200).ShouldBe("943 / 1" + Nnbsp + "200 inside");
        En.Lab07.PointsProgress(1_200, 20_000).ShouldBe("1" + Nnbsp + "200 / 20" + Nnbsp + "000 points");
    }

    [Fact]
    public void ChartSummary_OneReplicate_NamesTheNormalCurveAndWhyTheSpreadIsMissing()
    {
        var one = new Lab07Parameters(20, Lab07Estimator.HitOrMiss, 1);
        var snapshot = new Lab07Run(one, Seed.Default).Snapshot(20);

        En.Lab07.ChartSummary(snapshot, one).ShouldBe(
            $"20 / 20 points of the main run, estimating π by hit or miss: π̂ = {NumberFormat.Estimate(snapshot.Estimate)}, "
            + $"{NumberFormat.Estimate(snapshot.AbsoluteError)} from π, with standard error "
            + $"{NumberFormat.Estimate(snapshot.StandardError)}. The convergence of π̂ on a log scale inside the band "
            + "π ± 1.96·√(v/k), and the normal curve of the spread at 20 points; one replicate: the spread needs at "
            + "least 2.");
    }

    [Fact]
    public void ReadoutAnnouncement_OneReplicate_SaysTheSpreadNeedsTwo()
    {
        var one = new Lab07Parameters(20, Lab07Estimator.HitOrMiss, 1);
        var run = new Lab07Run(one, Seed.Default);
        var snapshot = run.Snapshot(20);
        var se = NumberFormat.EstimateSpoken(snapshot.Theory.StandardErrorAt(20), En.Lab07.Powers);

        En.Lab07.ReadoutAnnouncement(snapshot, one).ShouldEndWith(
            $"standard error {se}. Spread over 1 replicate: needs at least 2 replicates. √(v/k) {se}.");

        // At k = 0 the spread sentence is unchanged.
        En.Lab07.ReadoutAnnouncement(run.Snapshot(0), one).ShouldEndWith("Spread over 1 replicate —, √(v/k) —.");
    }

    [Fact]
    public void ChartSummaryAndSpreadCaption_OnePoint_PointIsSingular()
    {
        var parameters = new Lab07Parameters(20, Lab07Estimator.HitOrMiss, 3);
        var snapshot = new Lab07Run(parameters, Seed.Default).Snapshot(1);
        var summary = En.Lab07.ChartSummary(snapshot, parameters);
        summary.ShouldStartWith("1 / 20 points of the main run, ");
        summary.ShouldContain("the estimates of 3 replicates at 1 point each, with standard deviation ");

        var one = parameters with { Replicates = 1 };
        En.Lab07.ChartSummary(new Lab07Run(one, Seed.Default).Snapshot(1), one).ShouldEndWith(
            "the normal curve of the spread at 1 point; one replicate: the spread needs at least 2.");

        En.Lab07.SpreadCaption(5, 1).ShouldBe("5 replicates at 1 point each");
        En.Lab07.SpreadCaption(5, 2).ShouldBe("5 replicates at 2 points each");
    }

    // The paper section (spec Q-049; DEC-420, DEC-421).

    [Fact]
    public void Paper_IsYearParagraphsAndCitation()
    {
        // W1, E1: the year, the essay and the citation, verbatim from the copy file.
        var paper = En.Lab07.Paper;

        paper.Year.ShouldBe(1949);
        paper.Citation.ShouldBe(Lab07Text.PaperCitation);
        Lab07Text.PaperCitation.ShouldBe(
            "N. Metropolis, S. Ulam, \"The Monte Carlo method\", Journal of the American Statistical "
            + "Association 44(247), 1949.");
        paper.Paragraphs.ShouldBeSameAs(En.Lab07.PaperParagraphs);
        paper.Paragraphs.ShouldBe(
        [
            "Sampling had been used to estimate numbers long before computers: in 1777 Buffon described dropping a "
            + "needle onto ruled floorboards, and others later used his needle to estimate π. But the idea stayed a "
            + "curiosity until the 1940s, when physicists at Los Alamos needed to know how neutrons travel through "
            + "matter, a problem with too many random steps for any formula. Each neutron scatters, is absorbed or "
            + "splits a nucleus, and the chances of each step depend on its speed and on what it meets.",
            "Stanislaw Ulam, recovering from an illness in 1946 and playing solitaire, wondered whether the chance "
            + "of winning was easier to find by playing many games than by counting. With John von Neumann he turned "
            + "the idea into a way of following thousands of simulated neutrons on the new electronic computer ENIAC, "
            + "and Nicholas Metropolis suggested the name Monte Carlo, after the casino. Their 1949 paper set out the "
            + "method in general: estimate a quantity as the average of many random trials, with an error that can "
            + "itself be estimated from the trials.",
            "Monte Carlo methods spread to physics, engineering, finance and statistics as computers grew faster, "
            + "and the Metropolis algorithm of 1953 extended them to distributions known only up to a constant. Their "
            + "strength is that the error shrinks at the same rate whatever the number of dimensions; their weakness "
            + "is that halving it takes four times the points. The lab estimates π from random points in a square, by "
            + "hit or miss and by mean value, so the error can be seen shrinking as the points grow.",
        ]);
    }

    [Fact]
    public void PaperParagraphs_LengthsAndCount_AreWithinTheEssayBudget()
    {
        // E2 (DEC-419): two to three paragraphs of 70-130 words each, 220-330 words in all.
        var words = En.Lab07.PaperParagraphs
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
        foreach (var paragraph in En.Lab07.PaperParagraphs)
        {
            paragraph.ShouldNotContain("http", Case.Insensitive);
            paragraph.ShouldNotContain("www.", Case.Insensitive);
            paragraph.ShouldNotContain("doi", Case.Insensitive);
        }
    }

    [Fact]
    public void PaperParagraphs_HoldNoFormulaSymbols()
    {
        // E3 (DEC-423): no formula symbol, except the constant π named as a word on its own, the
        // lab's on-screen term, never next to /, ± or · (product-owner).
        foreach (var paragraph in En.Lab07.PaperParagraphs)
        {
            Regex.Matches(paragraph, "π").Count.ShouldBe(Regex.Matches(paragraph, @"(?<=\s)π(?=[\s.,;])").Count);
            foreach (var symbol in new[] { "=", "√", "σ", "μ", "λ", "⁰", "¹", "²", "³", "⁴", "⁵", "⁶", "⁷", "⁸", "⁹" })
            {
                paragraph.ShouldNotContain(symbol);
            }
        }
    }
}
