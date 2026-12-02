using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB12's link notices (spec Q-040, *Plain C# types*; ENG-42): version first, then the rejected keys
// by LAB12's panel labels, units included; s, t and v as LAB11's.
public class Lab12LinkNoticesTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const string RejectedLead = "Some settings in this link were not valid, so their default values are used: ";

    [Fact]
    public void RejectedKeys_NameTheirLabels()
    {
        // Every parameter key maps to its parameter and names its label.
        foreach (var parameter in Lab12.Definition.Parameters)
        {
            Lab12LinkNotices.ParameterIdForKey(parameter.Key).ShouldBe(parameter.Id);
            En.Lab12.RejectedKeyLabel(parameter.Key, parameter.Id).ShouldBe(En.Lab12.ParameterLabel(parameter.Id));
        }

        Lab12LinkNotices.ParameterIdForKey("s").ShouldBeNull();
        Lab12LinkNotices.ParameterIdForKey("t").ShouldBeNull();
        Lab12LinkNotices.ParameterIdForKey("v").ShouldBeNull();
        LabNotice.SharedKeyLabel("s", En.Lab).ShouldBe(En.Lab.Seed);
        LabNotice.SharedKeyLabel("t", En.Lab).ShouldBe(En.Lab.ProgressKeyLabel);
        LabNotice.SharedKeyLabel("v", En.Lab).ShouldBe(En.Lab.EngineVersionKeyLabel);

        // The decided labels.
        string[] keys = ["s0", "rate", "sigma", "maturity", "n", "eta", "damping", "quad", "interp", "paths", "kstar"];
        keys.Select(key => LabNotice.SharedKeyLabel(key, En.Lab) ?? En.Lab12.RejectedKeyLabel(key, Lab12LinkNotices.ParameterIdForKey(key))).ShouldBe(
        [
            "Spot S₀", "Rate r (%)", "Volatility σ (%)", "Maturity T (years)", "Grid size N", "Frequency step η",
            "Damping a", "Quadrature", "Interpolation", "Monte Carlo paths", "Strike for the integrand K* (× S₀)",
        ]);

        // A volatility out of range (fractions: 150 % is 1.5), a damping below its minimum and a
        // quadrature that is not a choice: one notice, in key order.
        var link = LabLink.Parse(Lab12.Definition, "sigma=1.5&damping=0&quad=gauss&eta=0.5");
        link.RejectedKeys.ShouldBe(["sigma", "damping", "quad"]);
        link.Values[Lab12.FrequencyStepId].ShouldBe(0.5);
        var notice = Lab12LinkNotices.For(link, En.Lab, En.Lab12).ShouldHaveSingleItem();
        notice.Kind.ShouldBe(LabNoticeKind.Rejected);
        notice.Text.ShouldBe(En.Lab.RejectedNotice(["Volatility σ (%)", "Damping a", "Quadrature"]));
        notice.Text.ShouldStartWith(RejectedLead);

        // With a version notice first and the seed among the rejected keys.
        var versioned = LabLink.Parse(Lab12.Definition, "n=17&s=zz&v=7");
        var notices = Lab12LinkNotices.For(versioned, En.Lab, En.Lab12);
        notices.Select(n => n.Kind).ShouldBe([LabNoticeKind.Version, LabNoticeKind.Rejected]);
        notices[0].Text.ShouldBe(En.Lab.VersionNotice(7, EngineVersion.Current));
        notices[1].Text.ShouldContain("Grid size N");
        notices[1].Text.ShouldContain(En.Lab.Seed);

        // A clean link has no notice.
        Lab12LinkNotices.For(LabLink.Parse(Lab12.Definition, "n=10&quad=trapezoid&kstar=1.25"), En.Lab, En.Lab12).ShouldBeEmpty();
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab12.RejectedKeyLabel("x", null));
    }
}
