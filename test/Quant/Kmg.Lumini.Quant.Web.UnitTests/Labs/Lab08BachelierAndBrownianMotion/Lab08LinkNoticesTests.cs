using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB08's link notices (spec Q-029, *Plain C# types*; ENG-42): version first, then the rejected keys
// by LAB08's panel labels, units included.
public class Lab08LinkNoticesTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const string RejectedLead = "Some settings in this link were not valid, so their default values are used: ";

    [Fact]
    public void RejectedKeys_NameTheirLabels()
    {
        // Every parameter key maps to its parameter and names its panel label.
        foreach (var parameter in Lab08.Definition.Parameters)
        {
            Lab08LinkNotices.ParameterIdForKey(parameter.Key).ShouldBe(parameter.Id);
            En.Lab08.RejectedKeyLabel(parameter.Key, parameter.Id).ShouldBe(En.Lab08.ParameterLabel(parameter.Id));
        }

        Lab08LinkNotices.ParameterIdForKey("s").ShouldBeNull();
        Lab08LinkNotices.ParameterIdForKey("t").ShouldBeNull();
        Lab08LinkNotices.ParameterIdForKey("v").ShouldBeNull();

        // A volatility out of range and a drift that is not a number: one notice, in key order.
        var link = LabLink.Parse(Lab08.Definition, "sigma=60&nu=x&steps=500");
        link.RejectedKeys.ShouldBe(["sigma", "nu"]);
        link.Values[Lab08.StepsId].ShouldBe(500);
        var notice = Lab08LinkNotices.For(link, En.Lab, En.Lab08).ShouldHaveSingleItem();
        notice.Kind.ShouldBe(LabNoticeKind.Rejected);
        notice.Text.ShouldBe(En.Lab.RejectedNotice(["Volatility σ (price/√yr)", "Drift ν (price/yr)"]));
        notice.Text.ShouldStartWith(RejectedLead);

        // A view key and the horizon name their labels too.
        var views = Lab08LinkNotices.For(LabLink.Parse(Lab08.Definition, "gbm=maybe&horizon=9"), En.Lab, En.Lab08);
        views.ShouldHaveSingleItem().Text.ShouldContain("GBM overlay");
        views[0].Text.ShouldContain("Horizon T (years)");

        // With a version notice first and the seed among the rejected keys.
        var versioned = LabLink.Parse(Lab08.Definition, "s0=-1&s=zz&v=7");
        var notices = Lab08LinkNotices.For(versioned, En.Lab, En.Lab08);
        notices.Select(n => n.Kind).ShouldBe([LabNoticeKind.Version, LabNoticeKind.Rejected]);
        notices[0].Text.ShouldBe(En.Lab.VersionNotice(7, EngineVersion.Current));
        notices[1].Text.ShouldContain("Initial price S₀");
        notices[1].Text.ShouldContain(En.Lab.Seed);

        // A clean link has no notice; the largest sizes are no product limit.
        Lab08LinkNotices.For(LabLink.Parse(Lab08.Definition, "steps=1000&paths=5000"), En.Lab, En.Lab08).ShouldBeEmpty();
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab08.RejectedKeyLabel("x", null));
    }
}
