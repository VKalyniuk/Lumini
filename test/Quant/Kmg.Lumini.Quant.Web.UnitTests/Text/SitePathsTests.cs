using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Text;

// The shell's paths in every language (spec Q-059, R4, R8): English unprefixed, Spanish and
// Ukrainian under their prefix, the same path after it.
public class SitePathsTests
{
    [Fact]
    public void For_EsAndUk_SitePathsCarryPrefix()
    {
        SitePaths.For(QuantLanguage.Es, SitePaths.LabsPath).ShouldBe("/es/labs");
        SitePaths.For(QuantLanguage.Uk, SitePaths.AboutPath).ShouldBe("/uk/about");
        SitePaths.For(QuantLanguage.Es, SitePaths.MethodologyPath).ShouldBe("/es/methodology");
        SitePaths.For(QuantLanguage.Uk, SitePaths.RoadmapPath).ShouldBe("/uk/about#roadmap");
        SitePaths.For(QuantLanguage.Es, "/labs/distributions?v=1&s=3f9a01c2").ShouldBe("/es/labs/distributions?v=1&s=3f9a01c2");

        // The home page is the bare prefix.
        SitePaths.For(QuantLanguage.Es, SitePaths.HomePath).ShouldBe("/es");
        SitePaths.For(QuantLanguage.Uk, "/?v=1").ShouldBe("/uk?v=1");

        // English is unprefixed.
        SitePaths.For(QuantLanguage.En, SitePaths.LabsPath).ShouldBe("/labs");
        SitePaths.For(QuantLanguage.En, SitePaths.HomePath).ShouldBe("/");

        Should.Throw<ArgumentException>(() => SitePaths.For(QuantLanguage.Es, "labs"));
    }
}
