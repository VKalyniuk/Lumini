using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.Text;

/// <summary>
/// The catalogue's strings (spec Q-007, lab registry and catalogue <c>/labs</c>), verbatim: the
/// page's title, description, heading and intro, the group labels, the card's meta line and
/// each built lab's display strings, read by lab id (spec Q-059, R14); a lab page reads its title
/// and question here, their one home (spec Q-060, R2). Strings the whole site
/// shares are in <see cref="SiteText"/>. The class is English; a translation is a subclass that
/// overrides every virtual member (spec Q-059, R11).
/// </summary>
public class CatalogueText
{
    /// <summary>The <c>/labs</c> document title.</summary>
    public virtual string PageTitle => "Labs - Quant";

    /// <summary>The <c>/labs</c> meta description.</summary>
    public virtual string Description =>
        "All Quant labs: interactive models of probability, statistics and quantitative finance, each with its "
        + "prerequisites and estimated time.";

    /// <summary>The <c>/labs</c> h1.</summary>
    public virtual string Heading => "Labs";

    /// <summary>The <c>/labs</c> intro.</summary>
    public virtual string Intro =>
        "Each lab is one model you can play with. Change a parameter and the picture responds at once; press play and "
        + "watch the randomness build up. Every lab says what you need to know before you start.";

    /// <summary>The visually hidden label of a card's prerequisites.</summary>
    public virtual string PrerequisitesLabel => "Prerequisites";

    /// <summary>The visually hidden label of a card's estimated time.</summary>
    public virtual string EstimatedTimeLabel => "Estimated time";

    // LAB01's entry (doc 4, product-owner).

    /// <summary>LAB01's title.</summary>
    public virtual string Lab01Title => "Distributions";

    /// <summary>LAB01's question.</summary>
    public virtual string Lab01Question =>
        "What does a sample from a distribution look like, and how does it approach the distribution's shape?";

    /// <summary>LAB01's prerequisites, starting lower-case as the meta line shows them.</summary>
    public virtual string Lab01Prerequisites => "high-school algebra";

    // LAB02's entry (doc 4; DEC-52, product-owner).

    /// <summary>LAB02's title.</summary>
    public virtual string Lab02Title => "Law of large numbers";

    /// <summary>LAB02's question.</summary>
    public virtual string Lab02Question => "Why does the average of many draws settle down, and how fast?";

    /// <summary>LAB02's prerequisites, starting lower-case as the meta line shows them (DEC-52).</summary>
    public virtual string Lab02Prerequisites => "high-school algebra; the Distributions lab helps";

    // LAB03's entry (spec Q-014, Card copy; DEC-59, DEC-71, product-owner).

    /// <summary>LAB03's title.</summary>
    public virtual string Lab03Title => "Central limit theorem";

    /// <summary>LAB03's question.</summary>
    public virtual string Lab03Question => "Why do averages of almost anything look normal?";

    /// <summary>LAB03's prerequisites, starting lower-case as the meta line shows them (DEC-59).</summary>
    public virtual string Lab03Prerequisites => "high-school algebra; the Law of large numbers lab helps";

    // LAB04's entry (spec Q-017, LAB04 copy, Card; DEC-75, DEC-91, product-owner).

    /// <summary>LAB04's title.</summary>
    public virtual string Lab04Title => "Estimation and confidence intervals";

    /// <summary>LAB04's question.</summary>
    public virtual string Lab04Question => "What does \"95 % confidence\" actually promise?";

    /// <summary>LAB04's prerequisites, starting lower-case as the meta line shows them (DEC-75).</summary>
    public virtual string Lab04Prerequisites => "high-school algebra; the Central limit theorem lab helps";

    // LAB05's entry (spec Q-020, LAB05 copy, Card; DEC-122, product-owner).

    /// <summary>LAB05's title.</summary>
    public virtual string Lab05Title => "Hypothesis tests";

    /// <summary>LAB05's question.</summary>
    public virtual string Lab05Question => "What do significance level, false rejections and power mean?";

    /// <summary>LAB05's prerequisites, starting lower-case as the meta line shows them (DEC-122).</summary>
    public virtual string Lab05Prerequisites => "high-school algebra; the Estimation and confidence intervals lab helps";

    // LAB06's entry (spec Q-022, LAB06 copy, Card; DEC-147, product-owner).

    /// <summary>LAB06's title.</summary>
    public virtual string Lab06Title => "Random walks";

    /// <summary>LAB06's question.</summary>
    public virtual string Lab06Question =>
        "How far does a random walk wander, and how predictable is the crowd of walks compared to one walk?";

    /// <summary>LAB06's prerequisites, starting lower-case as the meta line shows them (DEC-147).</summary>
    public virtual string Lab06Prerequisites => "high-school algebra; the Central limit theorem lab helps";

    // LAB07's entry (spec Q-024, LAB07 copy, Card; DEC-169, product-owner).

    /// <summary>LAB07's title.</summary>
    public virtual string Lab07Title => "Monte Carlo";

    /// <summary>LAB07's question: the full header question (DEC-91, DEC-122).</summary>
    public virtual string Lab07Question =>
        "How does randomness compute a deterministic number, and how accurate is it after N draws?";

    /// <summary>LAB07's prerequisites, starting lower-case as the meta line shows them (DEC-169).</summary>
    public virtual string Lab07Prerequisites => "high-school algebra; the Law of large numbers lab helps";

    // LAB08's entry (spec Q-029, LAB08 copy, Card; DEC-206, DEC-222, product-owner).

    /// <summary>LAB08's title.</summary>
    public virtual string Lab08Title => "Bachelier and Brownian motion";

    /// <summary>LAB08's question: the full header question.</summary>
    public virtual string Lab08Question =>
        "What is Brownian motion, and what does a price model built on it look like?";

    /// <summary>LAB08's prerequisites, starting lower-case as the meta line shows them (DEC-206).</summary>
    public virtual string Lab08Prerequisites => "first-year calculus and basic probability; the Random walks lab helps";

    // LAB09's entry (spec Q-031, LAB09 copy, Card; DEC-239, Q-030 *Open questions* 7).

    /// <summary>LAB09's title.</summary>
    public virtual string Lab09Title => "Sharpe and the CAPM";

    /// <summary>LAB09's question: the full header question.</summary>
    public virtual string Lab09Question =>
        "What part of an asset's risk is market risk, what do α and β mean, and how well can we estimate them?";

    /// <summary>LAB09's prerequisites, starting lower-case as the meta line shows them.</summary>
    public virtual string Lab09Prerequisites =>
        "basic statistics (mean, variance, a straight-line fit); the Hypothesis tests lab helps";

    // LAB10's entry (spec Q-036 copy, *Catalogue card and About*; DEC-239).

    /// <summary>LAB10's title.</summary>
    public virtual string Lab10Title => "Black–Scholes and replication";

    /// <summary>LAB10's question: the full header question.</summary>
    public virtual string Lab10Question =>
        "Why does an option have a unique price that does not depend on the expected return, and what happens when "
        + "hedging is not continuous?";

    /// <summary>LAB10's prerequisites, starting lower-case as the meta line shows them.</summary>
    public virtual string Lab10Prerequisites =>
        "basic probability and the normal distribution; the Bachelier and Brownian motion lab helps";

    // LAB11's entry (spec Q-038 copy, *Card*; DEC-239).

    /// <summary>LAB11's title.</summary>
    public virtual string Lab11Title => "Dupire and local volatility";

    /// <summary>LAB11's question: the full header question.</summary>
    public virtual string Lab11Question =>
        "How can a whole surface of option prices be turned back into a volatility that depends on time and price, and "
        + "why is that fragile?";

    /// <summary>LAB11's prerequisites, starting lower-case as the meta line shows them.</summary>
    public virtual string Lab11Prerequisites =>
        "partial derivatives and implied volatility; the Black–Scholes and replication lab helps";

    // LAB12's entry (spec Q-040 copy, *Card*; DEC-239).

    /// <summary>LAB12's title.</summary>
    public virtual string Lab12Title => "Carr–Madan and FFT pricing";

    /// <summary>LAB12's question: the full header question.</summary>
    public virtual string Lab12Question =>
        "How can a whole strip of option prices be computed at once from a characteristic function, and what controls "
        + "its accuracy?";

    /// <summary>LAB12's prerequisites, starting lower-case as the meta line shows them.</summary>
    public virtual string Lab12Prerequisites =>
        "first-year calculus, basic probability and complex numbers; the Black–Scholes and replication lab helps";

    // LAB13's entry (spec Q-064 copy, *Card*; DEC-449).

    /// <summary>LAB13's title.</summary>
    public virtual string Lab13Title => "Joint distributions, covariance and correlation";

    /// <summary>LAB13's question: the full header question.</summary>
    public virtual string Lab13Question =>
        "How do two random quantities move together, what do covariance and correlation measure, and what do they "
        + "miss?";

    /// <summary>LAB13's prerequisites, starting lower-case as the meta line shows them.</summary>
    public virtual string Lab13Prerequisites => "high-school algebra; the Distributions lab helps";

    // LAB14's entry (spec Q-066 copy, *Card*; DEC-449, DEC-455).

    /// <summary>LAB14's title.</summary>
    public virtual string Lab14Title => "Linear regression and least squares";

    /// <summary>LAB14's question: the full header question.</summary>
    public virtual string Lab14Question =>
        "Which straight line fits a cloud of points best, how sure can we be of its slope, and what can break it?";

    /// <summary>LAB14's prerequisites, starting lower-case as the meta line shows them.</summary>
    public virtual string Lab14Prerequisites =>
        "basic statistics (mean, variance, hypothesis tests); the Joint distributions, covariance and correlation lab "
        + "helps";

    // LAB15's entry: the title (spec Q-069, *Catalogue title and Methodology in es/uk*; DEC-561), the
    // question and prerequisites (spec Q-070 copy, *Card*; DEC-449, DEC-455).

    /// <summary>LAB15's title.</summary>
    public virtual string Lab15Title => "Heston and stochastic volatility";

    /// <summary>LAB15's question: the full header question.</summary>
    public virtual string Lab15Question =>
        "What happens to option prices when volatility is itself random, and which parameter shapes the "
        + "implied-volatility smile?";

    /// <summary>LAB15's prerequisites, starting lower-case as the meta line shows them.</summary>
    public virtual string Lab15Prerequisites =>
        "option prices, implied volatility and Brownian motion; the Dupire and local volatility lab helps";

    // The group labels.

    /// <summary>The h2 label of <see cref="LabGroup.ProbabilityAndStatistics"/>.</summary>
    public virtual string ProbabilityAndStatisticsLabel => "Probability & Statistics";

    /// <summary>The h2 label of <see cref="LabGroup.QuantitativeFinance"/>.</summary>
    public virtual string QuantitativeFinanceLabel => "Quantitative Finance";

    /// <summary>The estimated time as a card shows it: "About 10 min".</summary>
    public virtual string Time(int minutes) => $"About {minutes} min";

    /// <summary>The h2 label of <paramref name="group"/>.</summary>
    public string GroupLabel(LabGroup group) => group switch
    {
        LabGroup.ProbabilityAndStatistics => ProbabilityAndStatisticsLabel,
        LabGroup.QuantitativeFinance => QuantitativeFinanceLabel,
        _ => throw new ArgumentOutOfRangeException(nameof(group), group, null),
    };

    /// <summary>The title of the built lab with id <paramref name="labId"/> (spec Q-059, R14).</summary>
    /// <exception cref="ArgumentOutOfRangeException">No built lab has that id.</exception>
    public string Title(string labId) => labId switch
    {
        Lab01.Id => Lab01Title,
        Lab02.Id => Lab02Title,
        Lab03.Id => Lab03Title,
        Lab04.Id => Lab04Title,
        Lab05.Id => Lab05Title,
        Lab06.Id => Lab06Title,
        Lab07.Id => Lab07Title,
        Lab08.Id => Lab08Title,
        Lab09.Id => Lab09Title,
        Lab10.Id => Lab10Title,
        Lab11.Id => Lab11Title,
        Lab12.Id => Lab12Title,
        Lab13.Id => Lab13Title,
        Lab14.Id => Lab14Title,
        Lab15.Id => Lab15Title,
        _ => throw UnknownLab(labId),
    };

    /// <summary>The question of the built lab with id <paramref name="labId"/> (spec Q-059, R14).</summary>
    /// <exception cref="ArgumentOutOfRangeException">No built lab has that id.</exception>
    public string Question(string labId) => labId switch
    {
        Lab01.Id => Lab01Question,
        Lab02.Id => Lab02Question,
        Lab03.Id => Lab03Question,
        Lab04.Id => Lab04Question,
        Lab05.Id => Lab05Question,
        Lab06.Id => Lab06Question,
        Lab07.Id => Lab07Question,
        Lab08.Id => Lab08Question,
        Lab09.Id => Lab09Question,
        Lab10.Id => Lab10Question,
        Lab11.Id => Lab11Question,
        Lab12.Id => Lab12Question,
        Lab13.Id => Lab13Question,
        Lab14.Id => Lab14Question,
        Lab15.Id => Lab15Question,
        _ => throw UnknownLab(labId),
    };

    /// <summary>The prerequisites of the built lab with id <paramref name="labId"/> (spec Q-059, R14).</summary>
    /// <exception cref="ArgumentOutOfRangeException">No built lab has that id.</exception>
    public string Prerequisites(string labId) => labId switch
    {
        Lab01.Id => Lab01Prerequisites,
        Lab02.Id => Lab02Prerequisites,
        Lab03.Id => Lab03Prerequisites,
        Lab04.Id => Lab04Prerequisites,
        Lab05.Id => Lab05Prerequisites,
        Lab06.Id => Lab06Prerequisites,
        Lab07.Id => Lab07Prerequisites,
        Lab08.Id => Lab08Prerequisites,
        Lab09.Id => Lab09Prerequisites,
        Lab10.Id => Lab10Prerequisites,
        Lab11.Id => Lab11Prerequisites,
        Lab12.Id => Lab12Prerequisites,
        Lab13.Id => Lab13Prerequisites,
        Lab14.Id => Lab14Prerequisites,
        Lab15.Id => Lab15Prerequisites,
        _ => throw UnknownLab(labId),
    };

    /// <summary>The card's meta line: "Prerequisites: high-school algebra · About 10 min".</summary>
    public string MetaLine(LabEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return PrerequisitesLabel + ": " + Prerequisites(entry.Id) + SiteText.Separator + Time(entry.Minutes);
    }

    private static ArgumentOutOfRangeException UnknownLab(string labId) =>
        new(nameof(labId), labId, "No built lab has that id.");
}
