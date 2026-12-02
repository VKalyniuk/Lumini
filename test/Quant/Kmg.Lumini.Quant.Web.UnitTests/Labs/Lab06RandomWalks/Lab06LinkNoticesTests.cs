using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB06's link notices (spec Q-022, *Plain C# types*; ENG-42, DEC-59): version first, then the
// rejected keys by LAB06's panel labels, a paths over the product limit among them.
public class Lab06LinkNoticesTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const string RejectedLead = "Some settings in this link were not valid, so their default values are used: ";

    [Fact]
    public void RejectedP_NamesUpProbabilityLabel()
    {
        var link = LabLink.Parse(Lab06.Definition, "p=1.5&steps=200");

        link.RejectedKeys.ShouldBe(["p"]);
        link.Values[Lab06.UpProbabilityId].ShouldBe(Lab06.Definition.Parameter(Lab06.UpProbabilityId).Default);
        var notice = Lab06LinkNotices.For(link, En.Lab, En.Lab06).ShouldHaveSingleItem();
        notice.Kind.ShouldBe(LabNoticeKind.Rejected);
        notice.Text.ShouldBe(RejectedLead + "Up-probability p.");
        Lab06LinkNotices.ParameterIdForKey("p").ShouldBe(Lab06.UpProbabilityId);
        Lab06LinkNotices.ParameterIdForKey("s").ShouldBeNull();
        Lab06LinkNotices.For(LabLink.Parse(Lab06.Definition, "p=0.55"), En.Lab, En.Lab06).ShouldBeEmpty();

        // With a version notice first and the seed among the rejected keys.
        var versioned = LabLink.Parse(Lab06.Definition, "p=-1&s=zz&v=7");
        var notices = Lab06LinkNotices.For(versioned, En.Lab, En.Lab06);
        notices.Select(n => n.Kind).ShouldBe([LabNoticeKind.Version, LabNoticeKind.Rejected]);
        notices[0].Text.ShouldBe(En.Lab.VersionNotice(7, EngineVersion.Current));
        notices[1].Text.ShouldContain("Up-probability p");
        notices[1].Text.ShouldContain(En.Lab.Seed);
    }

    [Fact]
    public void DroppedPaths_OverProductLimit_NamesPathsLabel()
    {
        // Over the product limit (DEC-59, R4): steps = 10 000 keeps, paths = 1 000 falls back to its default.
        var overLimit = LabLink.Parse(Lab06.Definition, "steps=10000&paths=1000");

        overLimit.RejectedKeys.ShouldBe(["paths"]);
        overLimit.Values[Lab06.StepsId].ShouldBe(10_000);
        overLimit.Values[Lab06.PathsId].ShouldBe(Lab06.Definition.Parameter(Lab06.PathsId).Default);
        var notice = Lab06LinkNotices.For(overLimit, En.Lab, En.Lab06).ShouldHaveSingleItem();
        notice.Kind.ShouldBe(LabNoticeKind.Rejected);
        notice.Text.ShouldBe(RejectedLead + "Paths M.");
        Lab06LinkNotices.ParameterIdForKey("paths").ShouldBe(Lab06.PathsId);
    }

    [Fact]
    public void DroppedSteps_OverProductLimit_NamesStepsLabel()
    {
        // No LAB06 link can drop steps (Q-022 *Open questions* 13), so this is the text a dropped
        // steps key would name: the key maps to its parameter and its panel label.
        Lab06LinkNotices.ParameterIdForKey("steps").ShouldBe(Lab06.StepsId);
        En.Lab06.RejectedKeyLabel("steps", Lab06LinkNotices.ParameterIdForKey("steps")).ShouldBe("Steps K");
        En.Lab.RejectedNotice([En.Lab06.RejectedKeyLabel("steps", Lab06.StepsId)])
            .ShouldBe(RejectedLead + "Steps K.");
    }
}
