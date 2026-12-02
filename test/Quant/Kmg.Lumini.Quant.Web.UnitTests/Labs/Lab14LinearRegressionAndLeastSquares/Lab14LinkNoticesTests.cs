using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB14's link notices (spec Q-066, *Contracts*; ENG-42): version first, then the rejected keys by
// LAB14's panel labels.
public class Lab14LinkNoticesTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const string RejectedLead = "Some settings in this link were not valid, so their default values are used: ";

    [Fact]
    public void RejectedKeys_NameTheirLabels()
    {
        // Every parameter key maps to its parameter and names its panel label.
        foreach (var parameter in Lab14.Definition.Parameters)
        {
            Lab14LinkNotices.ParameterIdForKey(parameter.Key).ShouldBe(parameter.Id);
            En.Lab14.RejectedKeyLabel(parameter.Key, parameter.Id).ShouldBe(En.Lab14.ParameterLabel(parameter.Id));
        }

        Lab14LinkNotices.ParameterIdForKey("s").ShouldBeNull();
        Lab14LinkNotices.ParameterIdForKey("t").ShouldBeNull();
        Lab14LinkNotices.ParameterIdForKey("v").ShouldBeNull();

        // A b1 out of range and a noise that is not a number: one notice, in key order; the noise
        // key names "Noise s".
        var link = LabLink.Parse(Lab14.Definition, "b1=9&noise=x&n=20");
        link.RejectedKeys.ShouldBe(["b1", "noise"]);
        link.Values[Lab14.PointsId].ShouldBe(20);
        var notice = Lab14LinkNotices.For(link, En.Lab, En.Lab14).ShouldHaveSingleItem();
        notice.Kind.ShouldBe(LabNoticeKind.Rejected);
        notice.Text.ShouldBe(En.Lab.RejectedNotice(["True slope b₁", "Noise s"]));
        notice.Text.ShouldStartWith(RejectedLead);

        // The trial line, a view key and h name their labels too.
        var views = Lab14LinkNotices.For(LabLink.Parse(Lab14.Definition, "h=-1&c1=99&reverse=maybe"), En.Lab, En.Lab14);
        views.ShouldHaveSingleItem().Text.ShouldContain("Heteroskedasticity h");
        views[0].Text.ShouldContain("Slope c₁");
        views[0].Text.ShouldContain("Reverse regression (x on y)");

        // With a version notice first and the seed among the rejected keys.
        var versioned = LabLink.Parse(Lab14.Definition, "c0=x&s=zz&v=7");
        var notices = Lab14LinkNotices.For(versioned, En.Lab, En.Lab14);
        notices.Select(n => n.Kind).ShouldBe([LabNoticeKind.Version, LabNoticeKind.Rejected]);
        notices[0].Text.ShouldBe(En.Lab.VersionNotice(7, EngineVersion.Current));
        notices[1].Text.ShouldContain("Intercept c₀");
        notices[1].Text.ShouldContain(En.Lab.Seed);

        // A clean link has no notice; the largest n is no product limit.
        Lab14LinkNotices.For(LabLink.Parse(Lab14.Definition, "n=1000&extra=on&xo=6&yo=-15"), En.Lab, En.Lab14).ShouldBeEmpty();
        Should.Throw<ArgumentOutOfRangeException>(() => En.Lab14.RejectedKeyLabel("x", null));
    }
}
