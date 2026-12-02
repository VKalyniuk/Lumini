using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Text;

// LAB13's copy (spec Q-064, "Q-064 - LAB13 page copy"): the undefined reasons (*Readouts*), LAB13-6
// in the Theory, the presets and Try this, the paper header, the card in every language, and the
// island text (*Island text*): tooltips, progress row, strip, announcement, summaries, names, legend.
public class Lab13TextTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private static readonly Lab13Parameters Defaults = new(Lab13Family.Normal, 0.6, 1, 1, 500, 1, false, true);

    [Fact]
    public void Undefined_Reasons_AreVerbatim()
    {
        En.Lab13.ForUndefined(new NeedsAtLeastObservations(2)).ShouldBe("Needs at least 2 points.");
        En.Lab13.ForUndefined(new NeedsAtLeastObservations(1), inSlice: true).ShouldBe("Needs at least 1 point in the slice.");
        En.Lab13.ForUndefined(new NeedsAtLeastObservations(2), inSlice: true).ShouldBe("Needs at least 2 points in the slice.");
        En.Lab13.ForUndefined(new SingularCovariance()).ShouldBe("The sample covariance is singular.");
        En.Lab13.ForUndefined(new NoSpread()).ShouldBe("No spread in the points.");
        En.Lab13.SliceTheoryUnavailable.ShouldBe("Theory not available for this family");

        // Outside the slice no one-point reason exists: every sample value needs two points.
        En.Lab13.ForUndefined(new NeedsAtLeastObservations(1)).ShouldBe("Needs at least 2 points.");

        // The slice flag only matters for the counts.
        En.Lab13.ForUndefined(new NoSpread(), inSlice: true).ShouldBe("No spread in the points.");
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab13.ForUndefined(new NeedsAtLeastObservations(3)));
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab13.ForUndefined(new NoFiniteMean()));
        Should.Throw<ArgumentNullException>(() => En.Lab13.ForUndefined(null!));

        // The engine's reasons read so: k = 0 and k = 1 need two points, an empty slice one point in
        // it, and two points make a singular sample covariance.
        var run = new Lab13Run(Defaults with { Points = 20 }, Seed.Default);
        var start = run.Snapshot(0);
        En.Lab13.ForUndefined(start.Covariance.Reason!).ShouldBe("Needs at least 2 points.");
        En.Lab13.ForUndefined(run.Snapshot(1).Correlation.Reason!).ShouldBe("Needs at least 2 points.");
        start.SliceCount.ShouldBe(0);
        En.Lab13.ForUndefined(start.SliceMean.Reason!, inSlice: true).ShouldBe("Needs at least 1 point in the slice.");
        En.Lab13.ForUndefined(start.SliceStandardDeviation.Reason!, inSlice: true).ShouldBe("Needs at least 2 points in the slice.");
        var two = run.Snapshot(2);
        two.Covariance.IsDefined.ShouldBeTrue();
        En.Lab13.ForUndefined(two.SampleL22.Reason!).ShouldBe("The sample covariance is singular.");
    }

    [Fact]
    public void Theory_StatesLinearOnlyNormalIndependenceAndPsd()
    {
        // LAB13-6: correlation measures linear dependence only; rho = 0 means independence for the
        // bivariate normal, not in general; every covariance matrix is positive semidefinite.
        En.Lab13.TheoryLead.ShouldContain("Correlation measures linear dependence only");
        En.Lab13.TheoryLead.ShouldContain("For the bivariate normal, ρ = 0 means independence; in general it does not.");
        En.Lab13.TheoryLead.ShouldContain("as the parabola family shows");
        En.Lab13.TheoryMatrices.ShouldContain("Every covariance matrix is positive semidefinite");
        En.Lab13.TheoryMatrices.ShouldContain("L·Lᵀ = Σ");
        En.Lab13.Theory.ShouldBe([En.Lab13.TheoryMatrices]);

        En.Lab13.TheoryLead.ShouldBe(
            "Covariance is the average product of the two deviations from their means: positive when they tend to be "
            + "large together, negative when one is large as the other is small. Its size depends on the units; "
            + "dividing by both standard deviations gives the correlation ρ, between −1 and 1, which does not. "
            + "Correlation measures linear dependence only: two quantities can be tightly linked and still have "
            + "correlation 0, as the parabola family shows. For the bivariate normal, ρ = 0 means independence; in "
            + "general it does not. Anscombe's four data sets of 1973 make the same point: equal correlations, "
            + "entirely different pictures.");
        En.Lab13.TheoryMatrices.ShouldBe(
            "The covariance matrix Σ collects both variances and the covariance. Every covariance matrix is positive "
            + "semidefinite: no combination of the variables has negative variance. In two dimensions any ρ between "
            + "−1 and 1 is allowed, but three correlations can be impossible together: 0.9 between A and B and "
            + "between B and C, yet −0.9 between A and C, describes no data at all. The Cholesky factor L is the "
            + "lower-triangular matrix with L·Lᵀ = Σ; multiplying a pair of independent standard normals by L gives "
            + "a pair with covariance Σ, which is how correlated normals are made.");

        // The formulas: seven, the sample r with the n-ary sum sign and never the matrix letter.
        var formulas = En.Formulas.Lab13Theory;
        formulas.Count.ShouldBe(7);
        formulas[^1].ShouldBe(En.Formulas.Lab13SampleCorrelation);
        En.Formulas.Lab13SampleCorrelation.Value.ShouldContain("<mo>∑</mo>");
        En.Formulas.Lab13SampleCorrelation.Value.ShouldNotContain("Σ");
        En.Formulas.Lab13CovarianceMatrix.Value.ShouldContain("Σ");
        En.Formulas.Lab13Theory.ShouldAllBe(formula => En.Formulas.All.Contains(formula));

        // The caveats, verbatim.
        En.Lab13.Caveats.ShouldBe(
        [
            "Every family has means 0 and variances σₓ² and σᵧ², so only the shape of the dependence differs.",
            "The Student t family has heavy tails: a few pairs far out move the sample covariance a lot, the "
            + "correlation less.",
            "Changing a model value transforms the same random draws; more points add new ones at the end.",
            "Dots beyond the chart's edges are not drawn but counted under it; the readouts use every point.",
            "The slice's theory is the value at x₀, the band's centre; the band has a width, so the sample settles "
            + "slightly away from it.",
        ]);
    }

    [Fact]
    public void TryThisAndPresets_AreVerbatim()
    {
        Lab13.Definition.Presets.Select(p => En.Lab13.PresetLabel(p.Id)).ShouldBe(
        [
            "Independent (ρ = 0)", "Strong positive (ρ = 0.8)", "Negative (ρ = −0.6)", "Heavy tails (Student t, ρ = 0.6)",
        ]);

        Lab13.Definition.TryThis.Select(t => En.Lab13.TryThisTitle(t.Id)).ShouldBe(
        [
            "Units change covariance", "Same r, different picture", "Zero is not independent",
            "Correlation out of nothing", "Knowing X narrows Y", "Watch L act", "Almost one dimension",
        ]);
        Lab13.Definition.TryThis.Select(t => En.Lab13.TryThisText(t.Id)).ShouldBe(
        [
            "σₓ doubles: the covariance doubles too, while r does not move. Correlation is covariance without the units.",
            "The mixture family has the same theoretical ρ = 0.6 as the default, but most pairs are independent; a "
                + "small far cluster creates the whole correlation.",
            "Y is X² plus noise: knowing X tells you a lot about Y, yet r is near 0. Correlation sees straight lines only.",
            "Twenty independent pairs: r is often 0.2 or more in size, by chance. Raise Points n and watch it settle "
                + "near 0.",
            "With ρ = 0.8 the pairs near x₀ = 2 have Y centred near 1.6 and spread by 0.6 instead of 1.",
            "These are the independent pairs (σₓZ₁, σᵧZ₂). Turn the switch off: every dot moves to L·(Z₁, Z₂) and "
                + "the circle becomes an ellipse.",
            "At ρ = 0.99 the lower-right entry of L is about 0.14: the pairs nearly lie on a line, and Σ is close to "
                + "singular.",
        ]);

        // Try this names the panel's label "Points n".
        En.Lab13.TryThisText("try-small-sample").ShouldContain(En.Lab13.ParameterLabel(Lab13.PointsId));
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab13.PresetLabel("typical"));
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab13.TryThisTitle("try-sml"));
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab13.TryThisText("try-sml"));
    }

    [Fact]
    public void Paper_IsYearEssayAndCitation()
    {
        var paper = En.Lab13.Paper;

        paper.Year.ShouldBe(1888);
        paper.Citation.ShouldBe(Lab13Text.PaperCitation);
        paper.Citation.ShouldBe(
            "F. Galton, \"Co-relations and their measurement, chiefly from anthropometric data\", Proceedings of the "
            + "Royal Society of London 45, 1888.");
        paper.CitationLanguage.ShouldBe("en");
        paper.Paragraphs.ShouldBeSameAs(En.Lab13.PaperParagraphs);
        paper.Paragraphs.ShouldBe(
        [
            "In the 1880s Francis Galton ran an anthropometric laboratory in London where visitors paid a few pence to "
            + "have their height, arm span, grip and other features measured. He had already studied how the heights "
            + "of children relate to those of their parents, and found that unusually tall parents tend to have "
            + "children who are tall, but less unusually so. He called this regression. The question that followed "
            + "was more general: how closely do two measurements of the same person go together?",
            "In a paper read to the Royal Society in December 1888 Galton gave an answer. He measured each feature in "
            + "units of its own spread, so that height and forearm length became comparable, and found that the line "
            + "relating them then had one slope that worked in both directions. That single number, between no "
            + "relation and a perfect one, he called the index of co-relation. Karl Pearson later gave it the "
            + "formula used today, the product-moment correlation.",
            "Pearson used it to study heredity, and in 1904 Charles Spearman built a theory of intelligence on "
            + "correlations between test scores. Correlation became one of the most used numbers in science, and one "
            + "of the most misread. It measures how well a straight line describes two quantities together, nothing "
            + "more. The lab draws pairs with the same correlation from very different shapes, and pairs with no "
            + "correlation at all that are still tied to each other.",
        ]);

        // DEC-419, DEC-423: no formula, no symbol and no address in the essay.
        foreach (var paragraph in paper.Paragraphs)
        {
            paragraph.ShouldNotContain("http", Case.Insensitive);
            foreach (var symbol in new[] { "ρ", "σ", "Σ", "=", "∑" })
            {
                paragraph.ShouldNotContain(symbol);
            }
        }

        En.Lab13.Description.ShouldBe(
            "Draw pairs of random values, watch how they move together, and see what covariance and correlation "
            + "measure - and what they miss.");
    }

    [Fact]
    public void Card_IsVerbatimInEveryLanguage()
    {
        var en = QuantText.For(QuantLanguage.En).Catalogue;
        var es = QuantText.For(QuantLanguage.Es).Catalogue;
        var uk = QuantText.For(QuantLanguage.Uk).Catalogue;

        en.Title(Lab13.Id).ShouldBe("Joint distributions, covariance and correlation");
        en.Question(Lab13.Id).ShouldBe(
            "How do two random quantities move together, what do covariance and correlation measure, and what do they miss?");
        en.Prerequisites(Lab13.Id).ShouldBe("high-school algebra; the Distributions lab helps");

        es.Title(Lab13.Id).ShouldBe("Distribuciones conjuntas, covarianza y correlación");
        es.Question(Lab13.Id).ShouldBe(
            "¿Cómo varían juntas dos magnitudes aleatorias, qué miden la covarianza y la correlación, y qué se les escapa?");
        es.Prerequisites(Lab13.Id).ShouldBe("álgebra de secundaria; ayuda el laboratorio Distribuciones");

        uk.Title(Lab13.Id).ShouldBe("Спільні розподіли, коваріація і кореляція");
        uk.Question(Lab13.Id).ShouldBe(
            "Як дві випадкові величини змінюються разом, що вимірюють коваріація і кореляція і чого вони не помічають?");
        uk.Prerequisites(Lab13.Id).ShouldBe("шкільна алгебра; допоможе лабораторія «Розподіли»");

        // The card's prerequisites name LAB01 by its title in each language.
        es.Prerequisites(Lab13.Id).ShouldContain(es.Lab01Title);
        uk.Prerequisites(Lab13.Id).ShouldContain(uk.Lab01Title);
    }

    [Fact]
    public void IslandText_IsVerbatim()
    {
        var text = En.Lab13;
        text.PowerOfTenSpoken.ShouldBe("{0} times 10 to the power {1}");
        text.NegativePowerOfTenSpoken.ShouldBe("{0} times 10 to the power minus {1}");
        text.WorkWarning(10_000).ShouldBe("n = 10 000 points");
        Should.Throw<ArgumentOutOfRangeException>(() => text.WorkWarning(-1));

        text.Points.ShouldBe("Points");
        text.PointsTooltip.ShouldBe("Pairs drawn so far and the sample size n. Every readout uses all of them.");
        text.PointsProgress(250, 500).ShouldBe($"{NumberFormat.Progress(250, 500)} points");

        text.CovarianceTooltip.ShouldBe(
            "Sample covariance of X and Y, the average product of their deviations from the means, with divisor k − 1. "
            + "Always of the correlated pairs, also when the independent pair is shown.");
        text.TrueCovarianceTooltip.ShouldBe("The true covariance ρσₓσᵧ; 0 for the parabola family.");
        text.CorrelationTooltip.ShouldBe(
            "Sample correlation: the covariance divided by both sample standard deviations. Between −1 and 1, and the "
            + "same in any units.");
        text.TrueCorrelationTooltip.ShouldBe("The true correlation ρ; 0 for the parabola family.");
        text.VarianceXTooltip.ShouldBe("Sample variance of X, with divisor k − 1.");
        Lab13Text.TrueVarianceXTooltip.ShouldBe("σₓ².");
        text.VarianceYTooltip.ShouldBe("Sample variance of Y, with divisor k − 1.");
        Lab13Text.TrueVarianceYTooltip.ShouldBe("σᵧ².");
        text.SliceCountTooltip.ShouldBe("Points whose X lies in the shaded band, within 0.25σₓ of its centre x₀σₓ.");
        text.SliceCountNoTheory.ShouldBe("A count has no theory value.");
        text.SliceMeanTooltip.ShouldBe("Mean of Y over the points in the slice.");
        text.TrueSliceMeanTooltip.ShouldBe(
            "The normal family's conditional mean at the band's centre, ρσᵧx₀; 0 for the independent pair.");
        text.SliceSdTooltip.ShouldBe(
            "Standard deviation of Y over the points in the slice, with divisor (points in the slice) − 1.");
        text.TrueSliceSdTooltip.ShouldBe(
            "The normal family's conditional standard deviation, σᵧ√(1 − ρ²); σᵧ for the independent pair.");
        text.SigmaTooltip.ShouldBe("Sample variances on the diagonal, sample covariance off it. Always of the correlated pairs.");
        text.TrueSigmaTooltip.ShouldBe("σₓ² and σᵧ² on the diagonal, ρσₓσᵧ off it.");
        text.CholeskyTooltip.ShouldBe("The lower-triangular matrix L with L·Lᵀ equal to the sample Σ.");
        text.TrueCholeskyTooltip.ShouldBe("σₓ and 0 in the first row, ρσᵧ and σᵧ√(1 − ρ²) in the second.");

        text.StripPoints.ShouldBe("Points");
        Lab13Text.StripCorrelation.ShouldBe("r | ρ");
        text.StripSlice.ShouldBe("In the slice");

        text.FamilyInProse(Lab13Family.Normal).ShouldBe("normal");
        text.FamilyInProse(Lab13Family.StudentT).ShouldBe("Student t");
        text.FamilyInProse(Lab13Family.Mixture).ShouldBe("mixture");
        text.FamilyInProse(Lab13Family.Parabola).ShouldBe("parabola");
        Should.Throw<ArgumentOutOfRangeException>(() => text.FamilyInProse((Lab13Family)9));

        text.StageChartLabel.ShouldBe(
            "Pairs (X, Y) as a scatter, with the histograms of X and of Y along its edges, the covariance ellipses and "
            + "the slice band");
        text.SliceChartLabel.ShouldBe(
            "Histogram of Y for the points with X near x₀, with the normal family's theoretical density");
        text.CanvasLabel.ShouldBe("Pairs with their marginal histograms, and Y in the slice");

        text.LegendScatterGroup.ShouldBe("Scatter");
        text.LegendPoints.ShouldBe("Pairs (dots)");
        text.LegendSlicePoints.ShouldBe("Pairs in the slice");
        text.LegendBand.ShouldBe("Slice band (shaded)");
        text.LegendMarginals.ShouldBe("Histograms of X and of Y");
        text.LegendEllipses.ShouldBe("Covariance ellipses, about 39 % and 86 % (dashed)");
        text.LegendSliceGroup.ShouldBe("Slice");
        text.LegendSample.ShouldBe("Sample");
        text.LegendTheory.ShouldBe("Theory (normal family)");

        // The summaries (DEC-54 above the level), with the ellipses on at the defaults.
        const string ellipses = " The dashed covariance ellipses hold about 39 % and 86 % of the pairs.";
        text.ChartSummary(500, Defaults, Estimate.Of(0.61234), 42).ShouldBe(
            "500 pairs (X, Y) from the normal family, true ρ = 0.6, σₓ = 1 and σᵧ = 1, with sample correlation "
            + "r = 0.6123 and the histograms of X and of Y along the top and the right. Below, the histogram of Y for "
            + "the 42 points with X near 1.00." + ellipses);
        text.ChartSummary(0, Defaults, Estimate.Undefined(new NeedsAtLeastObservations(2)), 0).ShouldBe(
            "No points yet: the empty scatter of the normal family, true ρ = 0.6, is drawn." + ellipses);
        text.AboveLevelSummary(Defaults with { Points = 5_000 }).ShouldBe(
            "Too many points to compute in advance: 5 000 points are computed in your browser. Shown meanwhile: "
            + "the axes for the normal family, true ρ = 0.6." + ellipses);
        text.EllipsesSentence(Defaults).ShouldBe(ellipses);
        text.IndependentSentence(Defaults with { ShowsIndependent = true }).ShouldBe(
            " The independent pair (Z₁, Z₂) is shown; covariance, r and the matrices still read the correlated pairs.");
    }

    [Fact]
    public void SliceHeading_Centre_IsThreeSignificantDigitsWithoutTrailingZerosAsOnTheCanvas()
    {
        // As joint.js jointSliceHeading fills it: toPrecision(3), then plainProse (review V8).
        En.Lab13.SliceHeading(1.0).ShouldBe("Y for X near 1");
        En.Lab13.SliceHeading(-2.5).ShouldBe("Y for X near −2.5");
        En.Lab13.SliceHeading(1.23456).ShouldBe("Y for X near 1.23");
        En.Lab13.SliceHeading(0.04999).ShouldBe("Y for X near 0.05");
        En.Lab13.SliceHeading(1234.5).ShouldBe("Y for X near 1 230");
        En.Lab13.SliceHeading(-0.0).ShouldBe("Y for X near 0");
        En.Lab13.SliceHeading(double.NaN).ShouldBe("Y for X near ");
    }

    [Fact]
    public void Summary_SingularPointEmptySliceAndSentences()
    {
        var text = En.Lab13;
        var r = Estimate.Undefined(new NeedsAtLeastObservations(2));
        var plain = Defaults with { ShowsEllipses = false };

        // One pair, one point in the slice; an undefined r reads "—".
        text.ChartSummary(1, plain, r, 1).ShouldBe(
            "1 pair (X, Y) from the normal family, true ρ = 0.6, σₓ = 1 and σᵧ = 1, with sample correlation r = — "
            + "and the histograms of X and of Y along the top and the right. Below, the histogram of Y for the "
            + "1 point with X near 1.00.");

        // An empty slice; the band's centre is x0 times sigma_x at 3 significant digits.
        text.ChartSummary(3, plain with { ScaleX = 2, SliceCentre = -1.25 }, Estimate.Of(0.5), 0).ShouldEndWith(
            $"Below, no points with X near {NumberFormat.Prose.Real(-2.5, 3)} yet.");

        // The parabola's true rho is 0 whatever rho holds, and it draws no ellipses.
        var parabola = Defaults with { Family = Lab13Family.Parabola };
        text.ChartSummary(0, parabola, r, 0).ShouldBe(
            "No points yet: the empty scatter of the parabola family, true ρ = 0, is drawn.");
        text.EllipsesSentence(parabola).ShouldBeEmpty();

        // The independent view follows the ellipses' sentence; a stored switch outside the normal
        // family shows no independent pair.
        var independent = Defaults with { ShowsIndependent = true };
        text.AboveLevelSummary(independent).ShouldEndWith(
            "true ρ = 0.6. The dashed covariance ellipses hold about 39 % and 86 % of the pairs. The independent pair "
            + "(Z₁, Z₂) is shown; covariance, r and the matrices still read the correlated pairs.");
        text.IndependentSentence(independent with { Family = Lab13Family.StudentT }).ShouldBeEmpty();
        text.IndependentSentence(Defaults).ShouldBeEmpty();
    }

    [Fact]
    public void Announcement_NamesEveryValueWithItsTheory()
    {
        var text = En.Lab13;
        var powers = text.Powers;
        var run = new Lab13Run(Defaults with { Points = 200 }, Seed.Default);
        var snapshot = run.Snapshot(200);
        var theory = snapshot.Theory;
        snapshot.SliceCount.ShouldBeGreaterThan(1);

        text.ReadoutAnnouncement(snapshot, 200).ShouldBe(
            $"200 of 200 points. Covariance {NumberFormat.EstimateSpoken(snapshot.Covariance, powers)}, true "
            + $"{NumberFormat.RealSpoken(theory.Covariance, powers)}. Correlation r "
            + $"{NumberFormat.EstimateSpoken(snapshot.Correlation, powers)}, true ρ {NumberFormat.RealSpoken(0.6, powers)}. "
            + $"{snapshot.SliceCount} points in the slice, mean of Y {NumberFormat.EstimateSpoken(snapshot.SliceMean, powers)}, "
            + $"theory {NumberFormat.RealSpoken(theory.SliceMean!.Value, powers)}.");

        // An empty slice at k = 0: every sample value reads "—".
        text.ReadoutAnnouncement(run.Snapshot(0), 200).ShouldBe(
            $"0 of 200 points. Covariance —, true {NumberFormat.RealSpoken(theory.Covariance, powers)}. Correlation r —, "
            + $"true ρ {NumberFormat.RealSpoken(0.6, powers)}. 0 points in the slice, mean of Y —, theory "
            + $"{NumberFormat.RealSpoken(theory.SliceMean!.Value, powers)}.");

        // One point in the slice is singular.
        var one = Enumerable.Range(1, 200).Select(run.Snapshot).First(s => s.SliceCount == 1);
        text.ReadoutAnnouncement(one, 200).ShouldContain(
            $". 1 point in the slice, mean of Y {NumberFormat.EstimateSpoken(one.SliceMean, powers)}, theory ");

        // Outside the normal family the slice has no theory: its clause is left out.
        var student = new Lab13Run(Defaults with { Family = Lab13Family.StudentT, Points = 50 }, Seed.Default).Snapshot(50);
        student.Theory.HasSliceTheory.ShouldBeFalse();
        text.ReadoutAnnouncement(student, 50).ShouldEndWith(
            $" in the slice, mean of Y {NumberFormat.EstimateSpoken(student.SliceMean, powers)}.");
        text.ReadoutAnnouncement(student, 50).ShouldNotContain("theory");
        Should.Throw<ArgumentNullException>(() => text.ReadoutAnnouncement(null!, 1));
    }
}
