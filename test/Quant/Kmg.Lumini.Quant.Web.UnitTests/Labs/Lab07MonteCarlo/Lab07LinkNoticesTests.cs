using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB07's link notices (spec Q-024, *Plain C# types*; ENG-42, DEC-59): version first, then the
// rejected keys by LAB07's panel labels, a reps over the product limit among them.
public class Lab07LinkNoticesTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const string RejectedLead = "Some settings in this link were not valid, so their default values are used: ";

    [Fact]
    public void RejectedEstimator_NamesEstimatorLabel()
    {
        var link = LabLink.Parse(Lab07.Definition, "est=both&n=2000");

        link.RejectedKeys.ShouldBe(["est"]);
        link.Values[Lab07.EstimatorId].ShouldBe(Lab07.Definition.Parameter(Lab07.EstimatorId).Default);
        link.Values[Lab07.PointsId].ShouldBe(2_000);
        var notice = Lab07LinkNotices.For(link, En.Lab, En.Lab07).ShouldHaveSingleItem();
        notice.Kind.ShouldBe(LabNoticeKind.Rejected);
        notice.Text.ShouldBe(RejectedLead + "Estimator.");
        Lab07LinkNotices.ParameterIdForKey("est").ShouldBe(Lab07.EstimatorId);
        Lab07LinkNotices.ParameterIdForKey("s").ShouldBeNull();
        Lab07LinkNotices.For(LabLink.Parse(Lab07.Definition, "est=mean"), En.Lab, En.Lab07).ShouldBeEmpty();

        // With a version notice first and the seed among the rejected keys.
        var versioned = LabLink.Parse(Lab07.Definition, "est=x&s=zz&v=7");
        var notices = Lab07LinkNotices.For(versioned, En.Lab, En.Lab07);
        notices.Select(n => n.Kind).ShouldBe([LabNoticeKind.Version, LabNoticeKind.Rejected]);
        notices[0].Text.ShouldBe(En.Lab.VersionNotice(7, EngineVersion.Current));
        notices[1].Text.ShouldContain("Estimator");
        notices[1].Text.ShouldContain(En.Lab.Seed);
    }

    [Fact]
    public void DroppedReps_OverProductLimit_NamesReplicatesLabel()
    {
        // Over the product limit (DEC-59, R5): n = 10 000 keeps, reps = 1 000 falls back to its default.
        var overLimit = LabLink.Parse(Lab07.Definition, "n=10000&reps=1000");

        overLimit.RejectedKeys.ShouldBe(["reps"]);
        overLimit.Values[Lab07.PointsId].ShouldBe(10_000);
        overLimit.Values[Lab07.ReplicatesId].ShouldBe(Lab07.Definition.Parameter(Lab07.ReplicatesId).Default);
        var notice = Lab07LinkNotices.For(overLimit, En.Lab, En.Lab07).ShouldHaveSingleItem();
        notice.Kind.ShouldBe(LabNoticeKind.Rejected);
        notice.Text.ShouldBe(RejectedLead + "Replicates R.");
        Lab07LinkNotices.ParameterIdForKey("reps").ShouldBe(Lab07.ReplicatesId);
    }

    [Fact]
    public void DroppedN_OverProductLimit_NamesPointsLabel()
    {
        // No LAB07 link can drop n at the default reps 5 (Q-024 *Open questions* 16): n = 1 000 000
        // alone is at the limit and kept. So this is the text a dropped n key would name: the key
        // maps to its parameter and its panel label.
        var alone = LabLink.Parse(Lab07.Definition, "n=1000000");
        alone.RejectedKeys.ShouldBeEmpty();
        Lab07LinkNotices.For(alone, En.Lab, En.Lab07).ShouldBeEmpty();

        Lab07LinkNotices.ParameterIdForKey("n").ShouldBe(Lab07.PointsId);
        En.Lab07.RejectedKeyLabel("n", Lab07LinkNotices.ParameterIdForKey("n")).ShouldBe("Points N");
        En.Lab.RejectedNotice([En.Lab07.RejectedKeyLabel("n", Lab07.PointsId)])
            .ShouldBe(RejectedLead + "Points N.");
    }
}
