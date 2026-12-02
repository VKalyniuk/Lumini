using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB09's link notices (spec Q-031, *Plain C# types*; ENG-42): version first, then the rejected keys
// by LAB09's panel labels, units included.
public class Lab09LinkNoticesTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const string RejectedLead = "Some settings in this link were not valid, so their default values are used: ";

    [Fact]
    public void RejectedKeys_NameTheirLabels()
    {
        // Every parameter key maps to its parameter and names its panel label.
        foreach (var parameter in Lab09.Definition.Parameters)
        {
            Lab09LinkNotices.ParameterIdForKey(parameter.Key).ShouldBe(parameter.Id);
            En.Lab09.RejectedKeyLabel(parameter.Key, parameter.Id).ShouldBe(En.Lab09.ParameterLabel(parameter.Id));
        }

        Lab09LinkNotices.ParameterIdForKey("s").ShouldBeNull();
        Lab09LinkNotices.ParameterIdForKey("t").ShouldBeNull();
        Lab09LinkNotices.ParameterIdForKey("v").ShouldBeNull();

        // A market mean out of range (fractions: 5 % is 0.05) and a beta that is not a number: one
        // notice, in key order.
        var link = LabLink.Parse(Lab09.Definition, "mx=0.05&beta=x&n=240");
        link.RejectedKeys.ShouldBe(["mx", "beta"]);
        link.Values[Lab09.PeriodsId].ShouldBe(240);
        var notice = Lab09LinkNotices.For(link, En.Lab, En.Lab09).ShouldHaveSingleItem();
        notice.Kind.ShouldBe(LabNoticeKind.Rejected);
        notice.Text.ShouldBe(En.Lab.RejectedNotice(["Market mean excess return mₓ (% per month)", "True beta β"]));
        notice.Text.ShouldStartWith(RejectedLead);

        // The view key and the periods name their labels too.
        var views = Lab09LinkNotices.For(LabLink.Parse(Lab09.Definition, "raw=maybe&n=5000"), En.Lab, En.Lab09);
        views.ShouldHaveSingleItem().Text.ShouldContain("Show raw returns (add R_f)");
        views[0].Text.ShouldContain("Periods n (months)");

        // With a version notice first and the seed among the rejected keys.
        var versioned = LabLink.Parse(Lab09.Definition, "rf=-1&s=zz&v=7");
        var notices = Lab09LinkNotices.For(versioned, En.Lab, En.Lab09);
        notices.Select(n => n.Kind).ShouldBe([LabNoticeKind.Version, LabNoticeKind.Rejected]);
        notices[0].Text.ShouldBe(En.Lab.VersionNotice(7, EngineVersion.Current));
        notices[1].Text.ShouldContain("Risk-free rate R_f (% per month)");
        notices[1].Text.ShouldContain(En.Lab.Seed);

        // A clean link has no notice; the largest n is no product limit.
        Lab09LinkNotices.For(LabLink.Parse(Lab09.Definition, "n=2000&raw=on"), En.Lab, En.Lab09).ShouldBeEmpty();
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab09.RejectedKeyLabel("x", null));
    }
}
