using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB05's link notices (spec Q-020, *Plain C# types*; ENG-42, DEC-59): version first, then the
// rejected keys by LAB05's panel labels, a reps over the product limit among them.
public class Lab05LinkNoticesTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const string RejectedLead = "Some settings in this link were not valid, so their default values are used: ";

    [Fact]
    public void RejectedAlpha_NamesSignificanceLevelLabel()
    {
        var link = LabLink.Parse(Lab05.Definition, "alpha=0.6&n=20");

        link.RejectedKeys.ShouldBe(["alpha"]);
        link.Values[Lab05.AlphaId].ShouldBe(Lab05.Definition.Parameter(Lab05.AlphaId).Default);
        var notice = Lab05LinkNotices.For(link, En.Lab, En.Lab05).ShouldHaveSingleItem();
        notice.Kind.ShouldBe(LabNoticeKind.Rejected);
        notice.Text.ShouldBe(RejectedLead + "Significance level α.");
        Lab05LinkNotices.ParameterIdForKey("alpha").ShouldBe(Lab05.AlphaId);
        Lab05LinkNotices.ParameterIdForKey("s").ShouldBeNull();
        Lab05LinkNotices.For(LabLink.Parse(Lab05.Definition, "alpha=0.01"), En.Lab, En.Lab05).ShouldBeEmpty();
    }

    [Fact]
    public void RejectedFamily_NamesFamilySizeLabel()
    {
        var link = LabLink.Parse(Lab05.Definition, "family=0&s=zz&v=7");

        var notices = Lab05LinkNotices.For(link, En.Lab, En.Lab05);

        notices.Select(n => n.Kind).ShouldBe([LabNoticeKind.Version, LabNoticeKind.Rejected]);
        notices[0].Text.ShouldBe(En.Lab.VersionNotice(7, EngineVersion.Current));
        var labels = link.RejectedKeys.Select(key => LabNotice.SharedKeyLabel(key, En.Lab) ?? En.Lab05.RejectedKeyLabel(key, Lab05LinkNotices.ParameterIdForKey(key)));
        notices[1].Text.ShouldBe(En.Lab.RejectedNotice(labels));
        notices[1].Text.ShouldContain("Family size m");
        notices[1].Text.ShouldContain(En.Lab.Seed);
        Lab05LinkNotices.ParameterIdForKey("family").ShouldBe(Lab05.FamilySizeId);
    }

    [Fact]
    public void DroppedReps_OverProductLimit_NamesReplicatesLabel()
    {
        // Over the product limit (DEC-59, R5): n = 500 keeps, reps = 10 000 falls back to its default.
        var overLimit = LabLink.Parse(Lab05.Definition, "n=500&reps=10000");

        overLimit.RejectedKeys.ShouldBe(["reps"]);
        overLimit.Values[Lab05.ObservationsId].ShouldBe(500);
        overLimit.Values[Lab05.ReplicatesId].ShouldBe(Lab05.Definition.Parameter(Lab05.ReplicatesId).Default);
        var notice = Lab05LinkNotices.For(overLimit, En.Lab, En.Lab05).ShouldHaveSingleItem();
        notice.Kind.ShouldBe(LabNoticeKind.Rejected);
        notice.Text.ShouldBe(RejectedLead + "Replicates R.");
    }
}
