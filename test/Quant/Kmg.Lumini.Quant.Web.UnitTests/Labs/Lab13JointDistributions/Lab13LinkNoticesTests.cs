using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB13's link notices (spec Q-064, *Plain C# types*; ENG-42): version first, then the rejected keys
// by LAB13's panel labels.
public class Lab13LinkNoticesTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const string RejectedLead = "Some settings in this link were not valid, so their default values are used: ";

    [Fact]
    public void RejectedKeys_NameTheirLabels()
    {
        // Every parameter key maps to its parameter and names its panel label.
        foreach (var parameter in Lab13.Definition.Parameters)
        {
            Lab13LinkNotices.ParameterIdForKey(parameter.Key).ShouldBe(parameter.Id);
            En.Lab13.RejectedKeyLabel(parameter.Key, parameter.Id).ShouldBe(En.Lab13.ParameterLabel(parameter.Id));
        }

        Lab13LinkNotices.ParameterIdForKey("s").ShouldBeNull();
        Lab13LinkNotices.ParameterIdForKey("t").ShouldBeNull();
        Lab13LinkNotices.ParameterIdForKey("v").ShouldBeNull();

        // A rho out of range and a sigma_x that is not a number: one notice, in key order.
        var link = LabLink.Parse(Lab13.Definition, "rho=1.5&sx=x&n=20");
        link.RejectedKeys.ShouldBe(["rho", "sx"]);
        link.Values[Lab13.PointsId].ShouldBe(20);
        var notice = Lab13LinkNotices.For(link, En.Lab, En.Lab13).ShouldHaveSingleItem();
        notice.Kind.ShouldBe(LabNoticeKind.Rejected);
        notice.Text.ShouldBe(En.Lab.RejectedNotice(["Correlation ρ", "Scale σₓ"]));
        notice.Text.ShouldStartWith(RejectedLead);

        // The family, a view key and the slice centre name their labels too.
        var views = Lab13LinkNotices.For(LabLink.Parse(Lab13.Definition, "family=cubic&z=maybe&x0=9"), En.Lab, En.Lab13);
        views.ShouldHaveSingleItem().Text.ShouldContain("Family");
        views[0].Text.ShouldContain("Show the independent pair (Z₁, Z₂)");
        views[0].Text.ShouldContain("Slice centre x₀ (in units of σₓ)");

        // With a version notice first and the seed among the rejected keys.
        var versioned = LabLink.Parse(Lab13.Definition, "sy=-1&s=zz&v=7");
        var notices = Lab13LinkNotices.For(versioned, En.Lab, En.Lab13);
        notices.Select(n => n.Kind).ShouldBe([LabNoticeKind.Version, LabNoticeKind.Rejected]);
        notices[0].Text.ShouldBe(En.Lab.VersionNotice(7, EngineVersion.Current));
        notices[1].Text.ShouldContain("Scale σᵧ");
        notices[1].Text.ShouldContain(En.Lab.Seed);

        // A clean link has no notice; the largest n is no product limit.
        Lab13LinkNotices.For(LabLink.Parse(Lab13.Definition, "n=5000&family=student-t"), En.Lab, En.Lab13).ShouldBeEmpty();
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab13.RejectedKeyLabel("x", null));
    }
}
