using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// The label of a rejected LAB01 link key (ENG-42; spec Q-060, R2): a key every lab shares is
// labelled from LabText by the link-notice helper, a parameter key from Lab01Text.
public class Lab01LinkNoticesTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    [Fact]
    public void RejectedKeyLabel_SeedKey_ReadsLabTextSeed()
    {
        var values = Lab01.Definition.Defaults();

        Lab01LinkNotices.RejectedKeyLabel("s", values, new FakeLabText(), En.Lab01).ShouldBe("Semilla");
        Lab01LinkNotices.RejectedKeyLabel("t", values, new FakeLabText(), En.Lab01).ShouldBe("Progreso");
        Lab01LinkNotices.RejectedKeyLabel("v", values, new FakeLabText(), En.Lab01).ShouldBe("Version");

        // A parameter key names its panel label.
        Lab01LinkNotices.RejectedKeyLabel(Lab01.Definition.Parameter(Lab01.MuId).Key, values, new FakeLabText(), En.Lab01)
            .ShouldBe(En.Lab01.ParameterLabel(Lab01.MuId));

        // The notice for a link with a rejected seed reads the same label.
        var link = LabLink.Parse(Lab01.Definition, "s=zz");
        Lab01LinkNotices.For(link, En.Lab, En.Lab01)
            .ShouldContain(notice => notice.Kind == LabNoticeKind.Rejected && notice.Text.Contains(En.Lab.Seed, StringComparison.Ordinal));
    }

    private sealed class FakeLabText : LabText
    {
        public override string Seed => "Semilla";

        public override string ProgressKeyLabel => "Progreso";

        public override string EngineVersionKeyLabel => "Version";
    }
}
