using System.Reflection;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Text;

// About's roadmap (spec Q-040, rule 5; DEC-239): with Carr-Madan available now, the Portfolio Lab
// is next and the stage after it is gone.
public class AboutTextTests
{
    private static readonly AboutText About = QuantText.For(QuantLanguage.En).About;

    private static readonly CatalogueText Catalogue = QuantText.For(QuantLanguage.En).Catalogue;

    [Fact]
    public void Next_IsThePortfolioLabAndThereIsNoAfterThat()
    {
        About.Next.ShouldBe("a Portfolio Lab for exploring long-term portfolios.");

        // Next names no built lab: a built lab moves from Next to Now (DEC-34).
        LabCatalogue.Built.ShouldAllBe(entry => !About.Next.Contains(Catalogue.Title(entry.Id), StringComparison.OrdinalIgnoreCase));
        About.Next.ShouldNotContain("Carr");

        // "After that" and its text are removed, with their About row.
        var members = typeof(AboutText).GetMembers(BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance).Select(member => member.Name);
        members.ShouldNotContain("AfterThatLabel");
        members.ShouldNotContain("AfterThat");
    }
}
