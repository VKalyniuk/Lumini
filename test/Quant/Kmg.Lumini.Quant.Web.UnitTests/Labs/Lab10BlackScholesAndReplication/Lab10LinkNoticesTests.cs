using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB10's link notices (spec Q-035, the copy's *Drafted at the start gate*; ENG-42): version first,
// then the rejected keys by LAB10's panel labels, units included; s, t and v as LAB09's.
public class Lab10LinkNoticesTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const string RejectedLead = "Some settings in this link were not valid, so their default values are used: ";

    [Fact]
    public void RejectedKeys_NameTheirLabels()
    {
        // Every parameter key, the Hedging tab's included, maps to its parameter and names its label.
        foreach (var parameter in Lab10.Definition.Parameters)
        {
            Lab10LinkNotices.ParameterIdForKey(parameter.Key).ShouldBe(parameter.Id);
            En.Lab10.RejectedKeyLabel(parameter.Key, parameter.Id).ShouldBe(En.Lab10.ParameterLabel(parameter.Id));
        }

        Lab10LinkNotices.ParameterIdForKey("s").ShouldBeNull();
        Lab10LinkNotices.ParameterIdForKey("t").ShouldBeNull();
        Lab10LinkNotices.ParameterIdForKey("v").ShouldBeNull();
        LabNotice.SharedKeyLabel("s", En.Lab).ShouldBe(En.Lab.Seed);
        LabNotice.SharedKeyLabel("t", En.Lab).ShouldBe(En.Lab.ProgressKeyLabel);
        LabNotice.SharedKeyLabel("v", En.Lab).ShouldBe(En.Lab.EngineVersionKeyLabel);

        // The decided labels (start gate).
        string[] keys = ["tab", "type", "s0", "strike", "maturity", "rate", "sigma", "mu", "paths", "measure", "hpaths", "rebal", "hvol", "sigmah", "cost"];
        keys.Select(key => LabNotice.SharedKeyLabel(key, En.Lab) ?? En.Lab10.RejectedKeyLabel(key, Lab10LinkNotices.ParameterIdForKey(key))).ShouldBe(
        [
            "Tab", "Option", "Spot S₀", "Strike K", "Maturity T (years)", "Rate r (%)", "Volatility σ (%)",
            "Expected return μ (%)", "Paths N", "Measure", "Paths M", "Rebalancing", "Hedge volatility",
            "Hedge volatility σₕ (%)", "Transaction cost κ (%)",
        ]);

        // A rate out of range (fractions: 20 % is 0.2) and an option that is not a choice: one
        // notice, in key order.
        var link = LabLink.Parse(Lab10.Definition, "type=swap&rate=0.2&paths=5000");
        link.RejectedKeys.ShouldBe(["type", "rate"]);
        link.Values[Lab10.PathsId].ShouldBe(5_000);
        var notice = Lab10LinkNotices.For(link, En.Lab, En.Lab10).ShouldHaveSingleItem();
        notice.Kind.ShouldBe(LabNoticeKind.Rejected);
        notice.Text.ShouldBe(En.Lab.RejectedNotice(["Option", "Rate r (%)"]));
        notice.Text.ShouldStartWith(RejectedLead);

        // With a version notice first and the seed among the rejected keys.
        var versioned = LabLink.Parse(Lab10.Definition, "sigma=-1&s=zz&v=7");
        var notices = Lab10LinkNotices.For(versioned, En.Lab, En.Lab10);
        notices.Select(n => n.Kind).ShouldBe([LabNoticeKind.Version, LabNoticeKind.Rejected]);
        notices[0].Text.ShouldBe(En.Lab.VersionNotice(7, EngineVersion.Current));
        notices[1].Text.ShouldContain("Volatility σ (%)");
        notices[1].Text.ShouldContain(En.Lab.Seed);

        // A clean link has no notice; the largest N is no product limit.
        Lab10LinkNotices.For(LabLink.Parse(Lab10.Definition, "tab=monte-carlo&paths=200000&measure=p"), En.Lab, En.Lab10).ShouldBeEmpty();
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab10.RejectedKeyLabel("x", null));
    }
}
