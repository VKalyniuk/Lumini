using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.LabEngine.Parameters;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// The one registry of built labs (spec Q-007, lab registry).
public class LabCatalogueTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private static readonly CatalogueText Catalogue = QuantText.For(QuantLanguage.En).Catalogue;

    public static TheoryData<string> BuiltIds => [.. LabCatalogue.Built.Select(entry => entry.Id)];

    [Fact]
    public void Built_IdsAndSlugsAreUnique()
    {
        LabCatalogue.Built.ShouldNotBeEmpty();
        LabCatalogue.Built.Select(entry => entry.Id).ShouldBeUnique();
        LabCatalogue.Built.Select(entry => entry.Slug).ShouldBeUnique();
    }

    [Fact]
    public void Lab01Entry_UsesEngineIdAndSlug()
    {
        var entry = LabCatalogue.Get(Lab01.Id);

        entry.Id.ShouldBe(Lab01.Id);
        entry.Slug.ShouldBe(Lab01.Slug);
        entry.Group.ShouldBe(LabGroup.ProbabilityAndStatistics);
        Catalogue.Title(entry.Id).ShouldBe("Distributions");
        Catalogue.Question(entry.Id).ShouldBe(
            "What does a sample from a distribution look like, and how does it approach the distribution's shape?");
        Catalogue.Prerequisites(entry.Id).ShouldBe("high-school algebra");
        entry.Minutes.ShouldBe(10);
        entry.HeroQuery.ShouldBe("v=1&s=3f9a01c2");
        LabCatalogue.Hero.ShouldBeSameAs(entry);
    }

    [Theory]
    [MemberData(nameof(BuiltIds))]
    public void Path_IsLabsSlashSlug(string id)
    {
        var entry = LabCatalogue.Get(id);

        entry.Path.ShouldBe("/labs/" + entry.Slug);
    }

    [Theory]
    [MemberData(nameof(BuiltIds))]
    public void HeroQuery_IsCanonicalFormatOfItsParsedState(string id)
    {
        var entry = LabCatalogue.Get(id);
        var definition = DefinitionOf(id);

        var parsed = LabLink.Parse(definition, entry.HeroQuery);

        parsed.RejectedKeys.ShouldBeEmpty();
        parsed.EngineVersionDiffers.ShouldBeFalse();
        LabLink.Format(definition, parsed.Values, parsed.Seed, parsed.Progress).ShouldBe(entry.HeroQuery);
    }

    [Fact]
    public void Get_UnknownId_Throws() =>
        Should.Throw<KeyNotFoundException>(() => LabCatalogue.Get("lab99"));

    [Fact]
    public void Groups_OnlyThoseWithBuiltLabs_InEnumOrder()
    {
        var expected = Enum.GetValues<LabGroup>()
            .Where(group => LabCatalogue.Built.Any(entry => entry.Group == group))
            .ToArray();

        LabCatalogue.Groups.ShouldBe(expected);
        LabCatalogue.Groups.ShouldBe([LabGroup.ProbabilityAndStatistics, LabGroup.QuantitativeFinance]);
        LabCatalogue.InGroup(LabGroup.ProbabilityAndStatistics).ShouldBe([LabCatalogue.Get(Lab01.Id), LabCatalogue.Get(Lab02.Id), LabCatalogue.Get(Lab03.Id), LabCatalogue.Get(Lab04.Id), LabCatalogue.Get(Lab05.Id), LabCatalogue.Get(Lab13.Id), LabCatalogue.Get(Lab14.Id), LabCatalogue.Get(Lab06.Id), LabCatalogue.Get(Lab07.Id)]);
        LabCatalogue.InGroup(LabGroup.QuantitativeFinance).ShouldBe([LabCatalogue.Get(Lab08.Id), LabCatalogue.Get(Lab09.Id), LabCatalogue.Get(Lab10.Id), LabCatalogue.Get(Lab11.Id), LabCatalogue.Get(Lab15.Id), LabCatalogue.Get(Lab12.Id)]);
    }

    [Fact]
    public void Groups_ListsQuantitativeFinanceAfterProbability()
    {
        // LAB08 opens the Quantitative Finance group after LAB07 (DEC-222).
        LabCatalogue.Groups.Count.ShouldBe(2);
        LabCatalogue.Groups[0].ShouldBe(LabGroup.ProbabilityAndStatistics);
        LabCatalogue.Groups[1].ShouldBe(LabGroup.QuantitativeFinance);
        Catalogue.GroupLabel(LabCatalogue.Groups[1]).ShouldBe("Quantitative Finance");
    }

    [Theory]
    [MemberData(nameof(BuiltIds))]
    public void Text_EachEntryHasTitleQuestionPrerequisitesAndTime(string id)
    {
        var entry = LabCatalogue.Get(id);

        Catalogue.Title(entry.Id).ShouldNotBeNullOrWhiteSpace();
        Catalogue.Question(entry.Id).ShouldNotBeNullOrWhiteSpace();
        Catalogue.Prerequisites(entry.Id).ShouldNotBeNullOrWhiteSpace();
        char.IsLower(Catalogue.Prerequisites(entry.Id)[0]).ShouldBeTrue("the prerequisites do not start with a lower-case letter");
        Catalogue.GroupLabel(entry.Group).ShouldNotBeNullOrWhiteSpace();
        Catalogue.MetaLine(entry).ShouldBe(
            "Prerequisites: " + Catalogue.Prerequisites(entry.Id) + " · About " + entry.Minutes + " min");
    }

    [Theory]
    [MemberData(nameof(BuiltIds))]
    public void Minutes_WithinFiveToFifteen(string id) =>
        LabCatalogue.Get(id).Minutes.ShouldBeInRange(5, 15);

    [Fact]
    public void Featured_IsBuiltLabsAtMostThree()
    {
        LabCatalogue.Featured.Count.ShouldBeLessThanOrEqualTo(3);
        LabCatalogue.Featured.ShouldBe(LabCatalogue.Built.Take(3).ToArray());
    }

    [Fact]
    public void Built_HasLab13AfterLab05() =>
        // The catalogue is a curriculum, not a timeline (DEC-449): LAB13 follows LAB05.
        LabCatalogue.Built.Select(entry => entry.Id).ShouldBe(
            [Lab01.Id, Lab02.Id, Lab03.Id, Lab04.Id, Lab05.Id, Lab13.Id, Lab14.Id, Lab06.Id, Lab07.Id, Lab08.Id, Lab09.Id, Lab10.Id, Lab11.Id, Lab15.Id, Lab12.Id]);

    [Fact]
    public void Lab02_HasPrerequisitesMinutesAndQuestion()
    {
        var entry = LabCatalogue.Get(Lab02.Id);

        entry.Slug.ShouldBe(Lab02.Slug);
        entry.Group.ShouldBe(LabGroup.ProbabilityAndStatistics);
        Catalogue.Title(entry.Id).ShouldBe("Law of large numbers");
        Catalogue.Question(entry.Id).ShouldBe("Why does the average of many draws settle down, and how fast?");
        Catalogue.Prerequisites(entry.Id).ShouldBe("high-school algebra; the Distributions lab helps");
        entry.Minutes.ShouldBe(10);
        entry.HeroQuery.ShouldBe("v=1&s=3f9a01c2");
        Catalogue.MetaLine(entry).ShouldBe("Prerequisites: high-school algebra; the Distributions lab helps · About 10 min");
    }

    [Fact]
    public void Lab03_HasPrerequisitesMinutesAndQuestion()
    {
        var entry = LabCatalogue.Get(Lab03.Id);

        entry.Slug.ShouldBe(Lab03.Slug);
        entry.Path.ShouldBe("/labs/central-limit-theorem");
        entry.Group.ShouldBe(LabGroup.ProbabilityAndStatistics);
        Catalogue.Title(entry.Id).ShouldBe("Central limit theorem");
        Catalogue.Question(entry.Id).ShouldBe("Why do averages of almost anything look normal?");
        Catalogue.Prerequisites(entry.Id).ShouldBe("high-school algebra; the Law of large numbers lab helps");
        entry.Minutes.ShouldBe(10);
        entry.HeroQuery.ShouldBe("v=1&s=3f9a01c2");
        Catalogue.MetaLine(entry).ShouldBe("Prerequisites: high-school algebra; the Law of large numbers lab helps · About 10 min");
    }

    [Fact]
    public void Lab04_HasPrerequisitesMinutesAndQuestion()
    {
        var entry = LabCatalogue.Get(Lab04.Id);

        entry.Slug.ShouldBe(Lab04.Slug);
        entry.Path.ShouldBe("/labs/estimation-and-confidence-intervals");
        entry.Group.ShouldBe(LabGroup.ProbabilityAndStatistics);
        Catalogue.Title(entry.Id).ShouldBe("Estimation and confidence intervals");
        Catalogue.Question(entry.Id).ShouldBe("What does \"95 % confidence\" actually promise?");
        Catalogue.Prerequisites(entry.Id).ShouldBe("high-school algebra; the Central limit theorem lab helps");
        entry.Minutes.ShouldBe(10);
        entry.HeroQuery.ShouldBe("v=1&s=3f9a01c2");
        Catalogue.MetaLine(entry).ShouldBe("Prerequisites: high-school algebra; the Central limit theorem lab helps · About 10 min");
    }

    [Fact]
    public void Lab05_HasPrerequisitesMinutesAndQuestion()
    {
        var entry = LabCatalogue.Get(Lab05.Id);

        entry.Slug.ShouldBe(Lab05.Slug);
        entry.Path.ShouldBe("/labs/hypothesis-tests");
        entry.Group.ShouldBe(LabGroup.ProbabilityAndStatistics);
        Catalogue.Title(entry.Id).ShouldBe("Hypothesis tests");
        Catalogue.Question(entry.Id).ShouldBe("What do significance level, false rejections and power mean?");
        Catalogue.Prerequisites(entry.Id).ShouldBe("high-school algebra; the Estimation and confidence intervals lab helps");
        entry.Minutes.ShouldBe(10);
        entry.HeroQuery.ShouldBe("v=1&s=3f9a01c2");
        Catalogue.MetaLine(entry).ShouldBe("Prerequisites: high-school algebra; the Estimation and confidence intervals lab helps · About 10 min");
    }

    [Fact]
    public void Lab06_HasPrerequisitesMinutesAndQuestion()
    {
        var entry = LabCatalogue.Get(Lab06.Id);

        entry.Slug.ShouldBe(Lab06.Slug);
        entry.Path.ShouldBe("/labs/random-walks");
        entry.Group.ShouldBe(LabGroup.ProbabilityAndStatistics);
        Catalogue.Title(entry.Id).ShouldBe("Random walks");
        Catalogue.Question(entry.Id).ShouldBe("How far does a random walk wander, and how predictable is the crowd of walks compared to one walk?");
        Catalogue.Prerequisites(entry.Id).ShouldBe("high-school algebra; the Central limit theorem lab helps");
        entry.Minutes.ShouldBe(10);
        entry.HeroQuery.ShouldBe("v=1&s=3f9a01c2");
        Catalogue.MetaLine(entry).ShouldBe("Prerequisites: high-school algebra; the Central limit theorem lab helps · About 10 min");
    }

    [Fact]
    public void Lab07_HasPrerequisitesMinutesAndQuestion()
    {
        var entry = LabCatalogue.Get(Lab07.Id);

        entry.Slug.ShouldBe(Lab07.Slug);
        entry.Path.ShouldBe("/labs/monte-carlo");
        entry.Group.ShouldBe(LabGroup.ProbabilityAndStatistics);
        Catalogue.Title(entry.Id).ShouldBe("Monte Carlo");
        Catalogue.Question(entry.Id).ShouldBe("How does randomness compute a deterministic number, and how accurate is it after N draws?");
        Catalogue.Prerequisites(entry.Id).ShouldBe("high-school algebra; the Law of large numbers lab helps");
        entry.Minutes.ShouldBe(10);
        entry.HeroQuery.ShouldBe("v=1&s=3f9a01c2&reps=1");
        Catalogue.MetaLine(entry).ShouldBe("Prerequisites: high-school algebra; the Law of large numbers lab helps · About 10 min");
    }

    [Fact]
    public void Lab07_HeroQueryWork_IsAtMostTheWorkWarningLevel()
    {
        // The card's state is computed, never the above-level stand-in (DEC-56): the main run alone
        // at the default N.
        var session = Lab07Session.Open(En, LabCatalogue.Get(Lab07.Id).HeroQuery);

        session.Parameters.Replicates.ShouldBe(1);
        session.WorkTotal.ShouldBe((long)session.Parameters.Points);
        session.WorkTotal.ShouldBeLessThanOrEqualTo(Lab07.WorkWarningLevel);
        session.ShowsWorkWarning.ShouldBeFalse();
    }

    [Fact]
    public void Lab08_IsQuantitativeFinanceWithPrerequisitesMinutesAndQuestion()
    {
        var entry = LabCatalogue.Get(Lab08.Id);

        entry.Slug.ShouldBe(Lab08.Slug);
        entry.Path.ShouldBe("/labs/bachelier-and-brownian-motion");
        entry.Group.ShouldBe(LabGroup.QuantitativeFinance);
        Catalogue.Title(entry.Id).ShouldBe("Bachelier and Brownian motion");
        Catalogue.Question(entry.Id).ShouldBe("What is Brownian motion, and what does a price model built on it look like?");
        Catalogue.Prerequisites(entry.Id).ShouldBe("first-year calculus and basic probability; the Random walks lab helps");
        entry.Minutes.ShouldBe(10);
        entry.HeroQuery.ShouldBe("v=1&s=3f9a01c2&paths=200");
        Catalogue.MetaLine(entry).ShouldBe(
            "Prerequisites: first-year calculus and basic probability; the Random walks lab helps · About 10 min");
    }

    [Fact]
    public void Lab09_IsQuantitativeFinanceWithPrerequisitesMinutesAndQuestion()
    {
        var entry = LabCatalogue.Get(Lab09.Id);

        entry.Slug.ShouldBe(Lab09.Slug);
        entry.Path.ShouldBe("/labs/sharpe-and-the-capm");
        entry.Group.ShouldBe(LabGroup.QuantitativeFinance);
        Catalogue.Title(entry.Id).ShouldBe("Sharpe and the CAPM");
        Catalogue.Question(entry.Id).ShouldBe(
            "What part of an asset's risk is market risk, what do α and β mean, and how well can we estimate them?");
        Catalogue.Prerequisites(entry.Id).ShouldBe("basic statistics (mean, variance, a straight-line fit); the Hypothesis tests lab helps");
        entry.Minutes.ShouldBe(10);
        entry.HeroQuery.ShouldBe("v=1&s=3f9a01c2");
        Catalogue.MetaLine(entry).ShouldBe(
            "Prerequisites: basic statistics (mean, variance, a straight-line fit); the Hypothesis tests lab helps · About 10 min");
    }

    [Fact]
    public void Lab10_IsQuantitativeFinanceWithPrerequisitesMinutesAndQuestion()
    {
        var entry = LabCatalogue.Get(Lab10.Id);

        entry.Slug.ShouldBe(Lab10.Slug);
        entry.Path.ShouldBe("/labs/black-scholes-and-replication");
        entry.Group.ShouldBe(LabGroup.QuantitativeFinance);
        Catalogue.Title(entry.Id).ShouldBe("Black–Scholes and replication");
        Catalogue.Question(entry.Id).ShouldBe(En.Catalogue.Lab10Question);
        Catalogue.Prerequisites(entry.Id).ShouldBe(
            "basic probability and the normal distribution; the Bachelier and Brownian motion lab helps");
        entry.Minutes.ShouldBe(15);

        // The card draws the Price tab (spec Q-036): the defaults with the catalogue's seed.
        entry.HeroQuery.ShouldBe("v=1&s=3f9a01c2");
        Lab10Session.Open(En, entry.HeroQuery).Tab.ShouldBe(Lab10Tab.Price);
        Catalogue.MetaLine(entry).ShouldBe(
            "Prerequisites: basic probability and the normal distribution; the Bachelier and Brownian motion lab helps · About 15 min");

        // After LAB09 in the Quantitative Finance group.
        LabCatalogue.InGroup(LabGroup.QuantitativeFinance).Select(lab => lab.Id).ShouldBe([Lab08.Id, Lab09.Id, Lab10.Id, Lab11.Id, Lab15.Id, Lab12.Id]);
    }

    [Fact]
    public void Lab11_IsQuantitativeFinanceWithPrerequisitesMinutesAndQuestion()
    {
        var entry = LabCatalogue.Get(Lab11.Id);

        entry.Slug.ShouldBe(Lab11.Slug);
        entry.Path.ShouldBe("/labs/dupire-and-local-volatility");
        entry.Group.ShouldBe(LabGroup.QuantitativeFinance);
        Catalogue.Title(entry.Id).ShouldBe("Dupire and local volatility");
        Catalogue.Question(entry.Id).ShouldBe(En.Catalogue.Lab11Question);
        Catalogue.Prerequisites(entry.Id).ShouldBe(
            "partial derivatives and implied volatility; the Black–Scholes and replication lab helps");
        entry.Minutes.ShouldBe(15);

        // The card draws the recovered heatmap (spec Q-038, rule 4): the defaults with the
        // catalogue's seed, seed-independent at noise 0.
        entry.HeroQuery.ShouldBe("v=1&s=3f9a01c2");
        var parameters = Lab11Session.Open(En, entry.HeroQuery).Parameters;
        parameters.Surface.ShouldBe(Lab11Surface.Recovered);
        parameters.Noise.ShouldBe(0);
        Catalogue.MetaLine(entry).ShouldBe(
            "Prerequisites: partial derivatives and implied volatility; the Black–Scholes and replication lab helps · About 15 min");

        // After LAB10 in the Quantitative Finance group.
        LabCatalogue.InGroup(LabGroup.QuantitativeFinance).Select(lab => lab.Id).ShouldBe([Lab08.Id, Lab09.Id, Lab10.Id, Lab11.Id, Lab15.Id, Lab12.Id]);
    }

    [Fact]
    public void Lab12_IsQuantitativeFinanceWithPrerequisitesMinutesAndQuestion()
    {
        var entry = LabCatalogue.Get(Lab12.Id);

        entry.Slug.ShouldBe(Lab12.Slug);
        entry.Path.ShouldBe("/labs/carr-madan-and-fft-pricing");
        entry.Group.ShouldBe(LabGroup.QuantitativeFinance);
        Catalogue.Title(entry.Id).ShouldBe("Carr–Madan and FFT pricing");
        Catalogue.Question(entry.Id).ShouldBe(En.Catalogue.Lab12Question);
        Catalogue.Prerequisites(entry.Id).ShouldBe(
            "first-year calculus, basic probability and complex numbers; the Black–Scholes and replication lab helps");
        entry.Minutes.ShouldBe(15);

        // The hero query (spec Q-040, rule 5; question 15): the defaults with the catalogue's seed and
        // 1 000 paths, within the work level, so the card's run fills at once; the card draws no
        // Monte Carlo.
        entry.HeroQuery.ShouldBe("v=1&s=3f9a01c2&paths=1000");
        var session = Lab12Session.Open(En, entry.HeroQuery);
        session.Parameters.Paths.ShouldBe(1_000);
        session.Parameters.Paths.ShouldBeLessThanOrEqualTo(Lab12.WorkWarningLevel);
        session.Notices.ShouldBeEmpty();
        Catalogue.MetaLine(entry).ShouldBe(
            "Prerequisites: first-year calculus, basic probability and complex numbers; the Black–Scholes and "
            + "replication lab helps · About 15 min");

        // Last in the Quantitative Finance group, after LAB15 (DEC-449).
        LabCatalogue.InGroup(LabGroup.QuantitativeFinance).Select(lab => lab.Id)
            .ShouldBe([Lab08.Id, Lab09.Id, Lab10.Id, Lab11.Id, Lab15.Id, Lab12.Id]);
    }

    [Fact]
    public void Lab13_IsProbabilityAndStatisticsWithPrerequisitesMinutesAndQuestion()
    {
        var entry = LabCatalogue.Get(Lab13.Id);

        entry.Slug.ShouldBe(Lab13.Slug);
        entry.Path.ShouldBe("/labs/joint-distributions-covariance-and-correlation");
        entry.Group.ShouldBe(LabGroup.ProbabilityAndStatistics);
        Catalogue.Title(entry.Id).ShouldBe("Joint distributions, covariance and correlation");
        Catalogue.Question(entry.Id).ShouldBe(
            "How do two random quantities move together, what do covariance and correlation measure, and what do they miss?");
        Catalogue.Prerequisites(entry.Id).ShouldBe("high-school algebra; the Distributions lab helps");
        entry.Minutes.ShouldBe(10);

        // The hero query (spec Q-064, rule 7): the defaults with the catalogue's seed, within the
        // work level, so the card's run fills at once.
        entry.HeroQuery.ShouldBe("v=1&s=3f9a01c2");
        var session = Lab13Session.Open(En, entry.HeroQuery);
        session.Parameters.Points.ShouldBeLessThanOrEqualTo(Lab13.WorkWarningLevel);
        Catalogue.MetaLine(entry).ShouldBe("Prerequisites: high-school algebra; the Distributions lab helps · About 10 min");

        // After LAB05 in the Probability and Statistics group.
        LabCatalogue.InGroup(LabGroup.ProbabilityAndStatistics).Select(lab => lab.Id)
            .ShouldBe([Lab01.Id, Lab02.Id, Lab03.Id, Lab04.Id, Lab05.Id, Lab13.Id, Lab14.Id, Lab06.Id, Lab07.Id]);
    }

    [Fact]
    public void Built_Lab14_FollowsLab13InProbabilityAndStatistics()
    {
        var entry = LabCatalogue.Get(Lab14.Id);

        entry.Slug.ShouldBe(Lab14.Slug);
        entry.Path.ShouldBe("/labs/linear-regression-and-least-squares");
        entry.Group.ShouldBe(LabGroup.ProbabilityAndStatistics);
        Catalogue.Title(entry.Id).ShouldBe("Linear regression and least squares");
        Catalogue.Question(entry.Id).ShouldBe(
            "Which straight line fits a cloud of points best, how sure can we be of its slope, and what can break it?");
        entry.Minutes.ShouldBe(12);

        // The hero query: the defaults with the catalogue's seed, within the work level, so the
        // card's run fills at once.
        entry.HeroQuery.ShouldBe("v=1&s=3f9a01c2");
        var session = Lab14Session.Open(En, entry.HeroQuery);
        session.Parameters.Points.ShouldBeLessThanOrEqualTo(Lab14.WorkWarningLevel);
        session.Shown.ShouldNotBeNull();

        // The catalogue is a curriculum, not a timeline (DEC-449): LAB14 follows LAB13.
        var ids = LabCatalogue.InGroup(LabGroup.ProbabilityAndStatistics).Select(lab => lab.Id).ToList();
        ids.IndexOf(Lab14.Id).ShouldBe(ids.IndexOf(Lab13.Id) + 1);
    }

    [Fact]
    public void Built_HasLab15BetweenLab11AndLab12()
    {
        // The catalogue is a curriculum, not a timeline (spec Q-070; DEC-449): LAB15 follows LAB11
        // and comes before LAB12.
        var ids = LabCatalogue.Built.Select(entry => entry.Id).ToList();

        ids.ShouldContain(Lab15.Id);
        ids.IndexOf(Lab15.Id).ShouldBe(ids.IndexOf(Lab11.Id) + 1);
        ids.IndexOf(Lab12.Id).ShouldBe(ids.IndexOf(Lab15.Id) + 1);
    }

    [Fact]
    public void Lab15_IsQuantitativeFinanceWithPrerequisitesMinutesAndQuestion()
    {
        var entry = LabCatalogue.Get(Lab15.Id);

        entry.Slug.ShouldBe(Lab15.Slug);
        entry.Path.ShouldBe("/labs/heston-and-stochastic-volatility");
        entry.Group.ShouldBe(LabGroup.QuantitativeFinance);
        Catalogue.Title(entry.Id).ShouldBe("Heston and stochastic volatility");
        Catalogue.Question(entry.Id).ShouldBe(
            "What happens to option prices when volatility is itself random, and which parameter shapes the "
            + "implied-volatility smile?");
        Catalogue.Prerequisites(entry.Id).ShouldBe(
            "option prices, implied volatility and Brownian motion; the Dupire and local volatility lab helps");
        entry.Minutes.ShouldBe(15);
        Catalogue.MetaLine(entry).ShouldBe(
            "Prerequisites: option prices, implied volatility and Brownian motion; the Dupire and local volatility "
            + "lab helps · About 15 min");

        // The hero query (Smile): the defaults with the catalogue's seed, on the Smile tab, so the
        // card's run fills at once.
        entry.HeroQuery.ShouldBe("v=1&s=3f9a01c2");
        var session = Lab15Session.Open(En, entry.HeroQuery);
        session.Parameters.Tab.ShouldBe(Lab15Tab.Smile);
        session.Shown.ShouldNotBeNull();
    }

    [Fact]
    public void Featured_IsUnchanged()
    {
        // Listing LAB15 changes neither "Start here" nor the hero (spec Q-070).
        LabCatalogue.Featured.Select(entry => entry.Id).ShouldBe([Lab01.Id, Lab02.Id, Lab03.Id]);
        LabCatalogue.Hero.Id.ShouldBe(Lab01.Id);
    }

    [Fact]
    public void Featured_IsStillLab01ToLab03() =>
        LabCatalogue.Featured.Select(entry => entry.Id).ShouldBe([Lab01.Id, Lab02.Id, Lab03.Id]);

    [Fact]
    public void Hero_IsStillLab01() =>
        LabCatalogue.Hero.Id.ShouldBe(Lab01.Id);

    private static LabDefinition DefinitionOf(string id) => id switch
    {
        Lab01.Id => Lab01.Definition,
        Lab02.Id => Lab02.Definition,
        Lab03.Id => Lab03.Definition,
        Lab04.Id => Lab04.Definition,
        Lab05.Id => Lab05.Definition,
        Lab06.Id => Lab06.Definition,
        Lab07.Id => Lab07.Definition,
        Lab08.Id => Lab08.Definition,
        Lab09.Id => Lab09.Definition,
        Lab10.Id => Lab10.Definition,
        Lab11.Id => Lab11.Definition,
        Lab12.Id => Lab12.Definition,
        Lab13.Id => Lab13.Definition,
        Lab14.Id => Lab14.Definition,
        Lab15.Id => Lab15.Definition,
        _ => throw new ArgumentOutOfRangeException(nameof(id), id, "Add the lab's definition here."),
    };
}
