using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB03's link notices (spec Q-014, Contracts; ENG-42, DEC-59): version first, then the rejected
// keys by LAB03's panel labels.
public class Lab03LinkNoticesTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const string RejectedLead = "Some settings in this link were not valid, so their default values are used: ";

    [Fact]
    public void ParameterIdForKey_Lambda_FollowsTheSource()
    {
        var poisson = LabLink.Parse(Lab03.Definition, "dist=pois&lambda=-1");
        var exponential = LabLink.Parse(Lab03.Definition, "dist=exp&lambda=-1");

        Lab03LinkNotices.ParameterIdForKey("lambda", poisson.Values).ShouldBe(Lab03.PoissonRateId);
        Lab03LinkNotices.ParameterIdForKey("lambda", exponential.Values).ShouldBe(Lab03.ExponentialRateId);
        Lab03LinkNotices.For(poisson, En.Lab, En.Lab03).Single().Text.ShouldBe(RejectedLead + "Rate λ.");
        Lab03LinkNotices.For(exponential, En.Lab, En.Lab03).Single().Text.ShouldBe(RejectedLead + "Rate λ.");

        // A key no applying parameter has falls back to the first with it; s, t, v and unknown keys to null.
        var normal = LabLink.Parse(Lab03.Definition, "dist=normal");
        Lab03LinkNotices.ParameterIdForKey("lambda", normal.Values).ShouldBe(Lab03.ExponentialRateId);
        Lab03LinkNotices.ParameterIdForKey("s", normal.Values).ShouldBeNull();
        Lab03LinkNotices.For(normal, En.Lab, En.Lab03).ShouldBeEmpty();
    }

    [Fact]
    public void RejectedReps_NamesReplicatesLabel()
    {
        // Over the product limit (DEC-59): n = 500 keeps, reps = 20 000 falls back to its default.
        var overLimit = LabLink.Parse(Lab03.Definition, "n=500&reps=20000");

        overLimit.RejectedKeys.ShouldBe(["reps"]);
        overLimit.Values[Lab03.ReplicatesId].ShouldBe(Lab03.Definition.Parameter(Lab03.ReplicatesId).Default);
        var notices = Lab03LinkNotices.For(overLimit, En.Lab, En.Lab03);
        notices.Single().Kind.ShouldBe(LabNoticeKind.Rejected);
        notices.Single().Text.ShouldBe(RejectedLead + "Replicates R.");

        // Out of range, and in rejected order with the other keys; version first.
        var mixed = LabLink.Parse(Lab03.Definition, "reps=0&n=0&s=zz&v=7");
        var mixedNotices = Lab03LinkNotices.For(mixed, En.Lab, En.Lab03);
        mixedNotices.Select(n => n.Kind).ShouldBe([LabNoticeKind.Version, LabNoticeKind.Rejected]);
        mixedNotices[0].Text.ShouldBe(En.Lab.VersionNotice(7, EngineVersion.Current));
        var labels = mixed.RejectedKeys.Select(key =>
            LabNotice.SharedKeyLabel(key, En.Lab) ?? En.Lab03.RejectedKeyLabel(key, Lab03LinkNotices.ParameterIdForKey(key, mixed.Values)));
        mixedNotices[1].Text.ShouldBe(En.Lab.RejectedNotice(labels));
        mixedNotices[1].Text.ShouldContain("Replicates R");
        mixedNotices[1].Text.ShouldContain("Observations per replicate n");
    }
}
