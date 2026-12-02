using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB11's link notices (spec Q-038, *Plain C# types*; ENG-42): version first, then the rejected keys
// by LAB11's panel labels, units included; s, t and v as LAB10's.
public class Lab11LinkNoticesTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const string RejectedLead = "Some settings in this link were not valid, so their default values are used: ";

    [Fact]
    public void RejectedKeys_NameTheirLabels()
    {
        // Every parameter key maps to its parameter and names its label.
        foreach (var parameter in Lab11.Definition.Parameters)
        {
            Lab11LinkNotices.ParameterIdForKey(parameter.Key).ShouldBe(parameter.Id);
            En.Lab11.RejectedKeyLabel(parameter.Key, parameter.Id).ShouldBe(En.Lab11.ParameterLabel(parameter.Id));
        }

        Lab11LinkNotices.ParameterIdForKey("s").ShouldBeNull();
        Lab11LinkNotices.ParameterIdForKey("t").ShouldBeNull();
        Lab11LinkNotices.ParameterIdForKey("v").ShouldBeNull();
        LabNotice.SharedKeyLabel("s", En.Lab).ShouldBe(En.Lab.Seed);
        LabNotice.SharedKeyLabel("t", En.Lab).ShouldBe(En.Lab.ProgressKeyLabel);
        LabNotice.SharedKeyLabel("v", En.Lab).ShouldBe(En.Lab.EngineVersionKeyLabel);

        // The decided labels.
        string[] keys = ["sigma0", "skew", "curv", "slope", "noise", "smooth", "tstar", "surface"];
        keys.Select(key => LabNotice.SharedKeyLabel(key, En.Lab) ?? En.Lab11.RejectedKeyLabel(key, Lab11LinkNotices.ParameterIdForKey(key))).ShouldBe(
        [
            "Base volatility σ₀", "Skew s", "Curvature c", "Term slope τ (per year)", "Quote noise ε (price units)",
            "Smoothing bandwidth h (strike units)", "Maturity slice T* (years)", "Surface",
        ]);

        // A volatility out of range (fractions: 70 % is 0.7) and a surface that is not a choice: one
        // notice, in key order.
        var link = LabLink.Parse(Lab11.Definition, "sigma0=0.7&surface=volume&noise=0.01");
        link.RejectedKeys.ShouldBe(["sigma0", "surface"]);
        link.Values[Lab11.NoiseId].ShouldBe(0.01);
        var notice = Lab11LinkNotices.For(link, En.Lab, En.Lab11).ShouldHaveSingleItem();
        notice.Kind.ShouldBe(LabNoticeKind.Rejected);
        notice.Text.ShouldBe(En.Lab.RejectedNotice(["Base volatility σ₀", "Surface"]));
        notice.Text.ShouldStartWith(RejectedLead);

        // With a version notice first and the seed among the rejected keys.
        var versioned = LabLink.Parse(Lab11.Definition, "smooth=-1&s=zz&v=7");
        var notices = Lab11LinkNotices.For(versioned, En.Lab, En.Lab11);
        notices.Select(n => n.Kind).ShouldBe([LabNoticeKind.Version, LabNoticeKind.Rejected]);
        notices[0].Text.ShouldBe(En.Lab.VersionNotice(7, EngineVersion.Current));
        notices[1].Text.ShouldContain("Smoothing bandwidth h (strike units)");
        notices[1].Text.ShouldContain(En.Lab.Seed);

        // A clean link has no notice.
        Lab11LinkNotices.For(LabLink.Parse(Lab11.Definition, "noise=0.05&smooth=10&surface=error"), En.Lab, En.Lab11).ShouldBeEmpty();
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab11.RejectedKeyLabel("x", null));
    }
}
