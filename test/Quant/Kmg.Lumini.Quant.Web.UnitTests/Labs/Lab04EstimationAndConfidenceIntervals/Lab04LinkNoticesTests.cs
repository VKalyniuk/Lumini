using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB04's link notices (spec Q-017, *Plain C# types*; ENG-42): version first, then the rejected
// keys by LAB04's panel labels.
public class Lab04LinkNoticesTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const string RejectedLead = "Some settings in this link were not valid, so their default values are used: ";

    [Fact]
    public void RejectedConf_NamesConfidenceLabel()
    {
        var link = LabLink.Parse(Lab04.Definition, "conf=1.5&n=20");

        link.RejectedKeys.ShouldBe(["conf"]);
        link.Values[Lab04.ConfidenceId].ShouldBe(Lab04.Definition.Parameter(Lab04.ConfidenceId).Default);
        var notice = Lab04LinkNotices.For(link, En.Lab, En.Lab04).ShouldHaveSingleItem();
        notice.Kind.ShouldBe(LabNoticeKind.Rejected);
        notice.Text.ShouldBe(RejectedLead + "Confidence 1 − α.");
        Lab04LinkNotices.ParameterIdForKey("conf").ShouldBe(Lab04.ConfidenceId);
    }

    [Fact]
    public void RejectedMethod_NamesMethodLabel()
    {
        var link = LabLink.Parse(Lab04.Definition, "method=w&s=zz&v=7");

        var notices = Lab04LinkNotices.For(link, En.Lab, En.Lab04);

        notices.Select(n => n.Kind).ShouldBe([LabNoticeKind.Version, LabNoticeKind.Rejected]);
        notices[0].Text.ShouldBe(En.Lab.VersionNotice(7, EngineVersion.Current));
        var labels = link.RejectedKeys.Select(key => LabNotice.SharedKeyLabel(key, En.Lab) ?? En.Lab04.RejectedKeyLabel(key, Lab04LinkNotices.ParameterIdForKey(key)));
        notices[1].Text.ShouldBe(En.Lab.RejectedNotice(labels));
        notices[1].Text.ShouldContain("Method");
        notices[1].Text.ShouldContain(En.Lab.Seed);
        Lab04LinkNotices.ParameterIdForKey("method").ShouldBe(Lab04.MethodId);
        Lab04LinkNotices.ParameterIdForKey("s").ShouldBeNull();
        Lab04LinkNotices.For(LabLink.Parse(Lab04.Definition, "method=z"), En.Lab, En.Lab04).ShouldBeEmpty();
    }
}
