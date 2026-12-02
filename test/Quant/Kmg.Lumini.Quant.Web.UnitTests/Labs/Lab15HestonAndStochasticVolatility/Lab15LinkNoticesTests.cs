using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB15's link notices (spec Q-069, *The per-lab contract*; ENG-42): version first, then the rejected
// keys by LAB15's labels, the keys not on the Smile panel by DEC-564's; s, t and v as LAB12's.
public class Lab15LinkNoticesTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const string RejectedLead = "Some settings in this link were not valid, so their default values are used: ";

    [Fact]
    public void RejectedKeys_NameTheirLabels()
    {
        // Every parameter key maps to its parameter and names its label.
        foreach (var parameter in Lab15.Definition.Parameters)
        {
            Lab15LinkNotices.ParameterIdForKey(parameter.Key).ShouldBe(parameter.Id);
            En.Lab15.RejectedKeyLabel(parameter.Key, parameter.Id).ShouldBe(En.Lab15.ParameterLabel(parameter.Id));
        }

        Lab15LinkNotices.ParameterIdForKey("s").ShouldBeNull();
        Lab15LinkNotices.ParameterIdForKey("t").ShouldBeNull();
        Lab15LinkNotices.ParameterIdForKey("v").ShouldBeNull();

        // The decided labels, the Paths tab's keys included (DEC-564).
        string[] keys =
            ["tab", "s0", "rate", "v0", "theta", "kappa", "xi", "rho", "maturity", "kstar", "paths", "steps"];
        keys.Select(key => LabNotice.SharedKeyLabel(key, En.Lab) ?? En.Lab15.RejectedKeyLabel(key, Lab15LinkNotices.ParameterIdForKey(key))).ShouldBe(
        [
            "Tab", "Spot S₀", "Rate r", "Initial variance v₀", "Long-run variance θ", "Mean reversion κ", "Vol of vol ξ",
            "Correlation ρ", "Longest maturity T", "Check strike K/S₀", "Monte Carlo paths", "Steps per year",
        ]);

        // A correlation out of range, a variance below its minimum and a tab that is not a choice:
        // one notice, in key order.
        var link = LabLink.Parse(Lab15.Definition, "tab=surface&v0=0&rho=2&xi=0.5");
        link.RejectedKeys.ShouldBe(["tab", "v0", "rho"]);
        link.Values[Lab15.VolOfVolId].ShouldBe(0.5);
        var notice = Lab15LinkNotices.For(link, En.Lab, En.Lab15).ShouldHaveSingleItem();
        notice.Kind.ShouldBe(LabNoticeKind.Rejected);
        notice.Text.ShouldBe(En.Lab.RejectedNotice(["Tab", "Initial variance v₀", "Correlation ρ"]));
        notice.Text.ShouldStartWith(RejectedLead);

        // With a version notice first and the seed among the rejected keys.
        var versioned = LabLink.Parse(Lab15.Definition, "kstar=9&s=zz&v=7");
        var notices = Lab15LinkNotices.For(versioned, En.Lab, En.Lab15);
        notices.Select(n => n.Kind).ShouldBe([LabNoticeKind.Version, LabNoticeKind.Rejected]);
        notices[0].Text.ShouldBe(En.Lab.VersionNotice(7, EngineVersion.Current));
        notices[1].Text.ShouldContain("Check strike K/S₀");
        notices[1].Text.ShouldContain(En.Lab.Seed);

        // A clean link has no notice.
        Lab15LinkNotices.For(LabLink.Parse(Lab15.Definition, "rho=0.6&xi=1.2&maturity=2"), En.Lab, En.Lab15).ShouldBeEmpty();
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab15.RejectedKeyLabel("x", null));
    }
}
