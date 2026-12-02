using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Text;

// LAB01's copy: the paper section (spec Q-049, W1, E1-E3; DEC-419, DEC-421, DEC-423).
public class Lab01TextTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    // Spec Q-060, R2: Lab01Text labels parameter keys only; s, t and v are LabText's, which the
    // link-notice helper reads.
    [Fact]
    public void RejectedKeyLabel_SharedKey_Throws()
    {
        foreach (var key in new[] { "s", "t", "v" })
        {
            Should.Throw<ArgumentOutOfRangeException>(() => En.Lab01.RejectedKeyLabel(key, null));
            Should.Throw<ArgumentOutOfRangeException>(() => En.Lab01.RejectedKeyLabel(key, Lab01.MuId));
        }

        En.Lab01.RejectedKeyLabel("lambda", Lab01.PoissonRateId).ShouldBe(En.Lab01.ParameterLabel(Lab01.PoissonRateId));
    }

    // The paper section (spec Q-049; DEC-420, DEC-421).

    [Fact]
    public void Paper_IsYearParagraphsAndCitation()
    {
        // W1, E1: the year, the essay and the citation, verbatim from the copy file.
        var paper = En.Lab01.Paper;

        paper.Year.ShouldBe(1895);
        paper.Citation.ShouldBe(Lab01Text.PaperCitation);
        Lab01Text.PaperCitation.ShouldBe(
            "K. Pearson, \"Contributions to the mathematical theory of evolution. II. Skew variation in "
            + "homogeneous material\", Philosophical Transactions of the Royal Society of London A 186, 1895.");
        paper.Paragraphs.ShouldBeSameAs(En.Lab01.PaperParagraphs);
        paper.Paragraphs.ShouldBe(
        [
            "In the late nineteenth century the normal curve was taken as the shape of almost every set of "
            + "measurements, from the heights of soldiers to the errors of astronomers. Biologists gathering data on "
            + "evolution, such as Walter Weldon with his measurements of crabs from the Bay of Naples, kept finding "
            + "counts that were lopsided or had two humps, which the normal curve could not describe. Karl Pearson, a "
            + "mathematician at University College London, took up the problem in a series of memoirs he called "
            + "Contributions to the Mathematical Theory of Evolution.",
            "The second memoir, of 1895, proposed a family of curves wide enough to fit skewed data as well as "
            + "symmetric. Each curve is chosen by matching a few summary numbers of the sample - its mean, its spread "
            + "and its lopsidedness - and Pearson sorted the curves into types by the shapes they take. He fitted "
            + "them to observed frequency tables, drawn as bars over intervals, and set each curve against its bars. "
            + "In a footnote he explained that he had introduced the word histogram in his lectures for exactly this "
            + "kind of chart.",
            "The Pearson curves spread quickly through biology and later economics, and the method of moments he "
            + "used to choose them stayed in use for decades, although Ronald Fisher later showed that maximum "
            + "likelihood usually picks the parameters better. The question underneath - how closely a sample's bars "
            + "follow a curve - led Pearson in 1900 to the chi-squared test of fit. In the lab, a larger sample from "
            + "the chosen distribution shows the bars of the histogram settling onto the curve drawn over them.",
        ]);
    }

    [Fact]
    public void PaperParagraphs_LengthsAndCount_AreWithinTheEssayBudget()
    {
        // E2 (DEC-419): two to three paragraphs of 70-130 words each, 220-330 words in all.
        var words = En.Lab01.PaperParagraphs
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
        foreach (var paragraph in En.Lab01.PaperParagraphs)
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
        foreach (var paragraph in En.Lab01.PaperParagraphs)
        {
            foreach (var symbol in new[] { "=", "√", "σ", "μ", "λ", "π", "⁰", "¹", "²", "³", "⁴", "⁵", "⁶", "⁷", "⁸", "⁹" })
            {
                paragraph.ShouldNotContain(symbol);
            }
        }
    }
}
