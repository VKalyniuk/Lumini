using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB02's link notices (spec Q-011, Link; ENG-42): version first, then the rejected keys by LAB02's labels.
public class Lab02LinkNoticesTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const string RejectedLead = "Some settings in this link were not valid, so their default values are used: ";

    private static IReadOnlyList<LabNotice> NoticesFor(string query) =>
        Lab02LinkNotices.For(LabLink.Parse(Lab02.Definition, query), En.Lab, En.Lab02);

    [Fact]
    public void ParameterIdForKey_Lambda_FollowsTheDistribution()
    {
        var poisson = LabLink.Parse(Lab02.Definition, "dist=pois&lambda=-1");
        var exponential = LabLink.Parse(Lab02.Definition, "dist=exp&lambda=-1");

        Lab02LinkNotices.ParameterIdForKey("lambda", poisson.Values).ShouldBe(Lab02.PoissonRateId);
        Lab02LinkNotices.ParameterIdForKey("lambda", exponential.Values).ShouldBe(Lab02.ExponentialRateId);
        Lab02LinkNotices.For(poisson, En.Lab, En.Lab02).Single().Text.ShouldBe(RejectedLead + "Rate λ.");
        Lab02LinkNotices.For(exponential, En.Lab, En.Lab02).Single().Text.ShouldBe(RejectedLead + "Rate λ.");

        // A key no applying parameter has falls back to the first with it; s, t, v and unknown keys to null.
        var normal = LabLink.Parse(Lab02.Definition, "dist=normal");
        Lab02LinkNotices.ParameterIdForKey("lambda", normal.Values).ShouldBe(Lab02.ExponentialRateId);
        Lab02LinkNotices.ParameterIdForKey("s", normal.Values).ShouldBeNull();
    }

    [Fact]
    public void Lab02Rejected_ListsPanelLabelsInRejectedOrder()
    {
        var notices = NoticesFor("seqs=99&dist=cauchy&gamma=0&x0=9&n=0&s=zz");

        notices.Count.ShouldBe(1);
        notices[0].Kind.ShouldBe(LabNoticeKind.Rejected);
        var link = LabLink.Parse(Lab02.Definition, "seqs=99&dist=cauchy&gamma=0&x0=9&n=0&s=zz");
        var labels = link.RejectedKeys.Select(key => LabNotice.SharedKeyLabel(key, En.Lab) ?? En.Lab02.RejectedKeyLabel(key, Lab02LinkNotices.ParameterIdForKey(key, link.Values)));
        notices[0].Text.ShouldBe(En.Lab.RejectedNotice(labels));
        link.RejectedKeys.ShouldBe(["seqs", "gamma", "x0", "n", "s"]);
        notices[0].Text.ShouldBe(RejectedLead + "Sequences M, Scale γ, Location x₀, Observations n, Seed.");
    }

    [Fact]
    public void VersionDiffers_ComesFirst()
    {
        var notices = NoticesFor("seqs=99&v=7");

        notices.Select(n => n.Kind).ShouldBe([LabNoticeKind.Version, LabNoticeKind.Rejected]);
        notices[0].Text.ShouldBe(En.Lab.VersionNotice(7, EngineVersion.Current));
    }
}
