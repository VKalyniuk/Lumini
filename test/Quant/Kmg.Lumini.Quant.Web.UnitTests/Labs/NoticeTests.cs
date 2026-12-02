using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// The link notices (spec Q-006, Notices; ENG-42): version first, then the rejected keys by label.
// The failure notices, their order, Dismiss focus and the render check (spec Q-054).
public class NoticeTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const string RejectedLead = "Some settings in this link were not valid, so their default values are used: ";

    private static IReadOnlyList<LabNotice> NoticesFor(string query) =>
        Lab01LinkNotices.For(LabLink.Parse(Lab01.Definition, query), En.Lab, En.Lab01);

    [Fact]
    public void Rejected_ListsPanelLabelsInRejectedOrder()
    {
        var notices = NoticesFor("bins=5&mu=99&sigma=0");

        notices.Count.ShouldBe(1);
        notices[0].Kind.ShouldBe(LabNoticeKind.Rejected);
        notices[0].Text.ShouldBe(RejectedLead + "Bins, Mean μ, Std. deviation σ.");
    }

    [Fact]
    public void Rejected_SharedKeyLambda_NamesTheApplyingRate()
    {
        var poisson = LabLink.Parse(Lab01.Definition, "dist=pois&lambda=-1");
        var exponential = LabLink.Parse(Lab01.Definition, "dist=exp&lambda=-1");

        Lab01LinkNotices.ParameterIdForKey("lambda", poisson.Values).ShouldBe(Lab01.PoissonRateId);
        Lab01LinkNotices.ParameterIdForKey("lambda", exponential.Values).ShouldBe(Lab01.ExponentialRateId);
        Lab01LinkNotices.For(poisson, En.Lab, En.Lab01).Single().Text.ShouldBe(RejectedLead + "Rate λ.");
        Lab01LinkNotices.For(exponential, En.Lab, En.Lab01).Single().Text.ShouldBe(RejectedLead + "Rate λ.");
    }

    [Fact]
    public void Rejected_SeedProgressVersion_UseTheirNames()
    {
        var notices = NoticesFor("v=x&s=zz&t=-1");

        notices.Single().Text.ShouldBe(RejectedLead + "Engine version, Seed, Progress.");
    }

    [Fact]
    public void Version_NamesLinkAndCurrentVersion()
    {
        var notices = NoticesFor("v=7");

        notices.Single().Kind.ShouldBe(LabNoticeKind.Version);
        notices[0].Text.ShouldBe(
            "This link was made with a different version of Quant's simulation engine "
            + $"(v7; this page uses v{EngineVersion.Current}). Your settings are kept, but the random sample may "
            + "differ from the one the sender saw.");
    }

    [Fact]
    public void VersionDiffers_ComesFirst()
    {
        var notices = NoticesFor("mu=99&v=7");

        notices.Select(n => n.Kind).ShouldBe([LabNoticeKind.Version, LabNoticeKind.Rejected]);
        notices[0].Text.ShouldBe(En.Lab.VersionNotice(7, EngineVersion.Current));
    }

    private static readonly LabNotice VersionNotice = new(LabNoticeKind.Version, "version");

    private static readonly LabNotice RejectedNotice = new(LabNoticeKind.Rejected, "rejected");

    [Fact]
    public void Partial_Text_IsFallbackSentence()
    {
        LabNotice.Partial(En.Lab).Kind.ShouldBe(LabNoticeKind.Partial);
        LabNotice.Partial(En.Lab).Text.ShouldBe(
            "Partial result: the calculation could not finish for these values. "
            + "Showing the last complete view; change a value to try again.");
    }

    [Fact]
    public void NoResult_Text_IsFallbackSentence()
    {
        LabNotice.NoResult(En.Lab).Kind.ShouldBe(LabNoticeKind.NoResult);
        LabNotice.NoResult(En.Lab).Text.ShouldBe(
            "No result: the calculation could not finish for these values; change a value to try again.");
    }

    [Fact]
    public void StageStopped_Text_IsReloadSentence()
    {
        LabNotice.StageStopped(En.Lab).Kind.ShouldBe(LabNoticeKind.StageStopped);
        LabNotice.StageStopped(En.Lab).Text.ShouldBe("The interactive view stopped working. Reload the page to try again.");
    }

    [Fact]
    public void Shown_NothingAdded_ReturnsLinkNoticesInstance()
    {
        IReadOnlyList<LabNotice> link = [VersionNotice, RejectedNotice];

        LabNotice.Shown(link, startFailed: false, stageStopped: false, partial: false, noResult: false, En.Lab)
            .ShouldBeSameAs(link);
    }

    [Fact]
    public void Shown_StartFailed_AppendsStartFailureAfterLinkNotices()
    {
        var shown = LabNotice.Shown([VersionNotice, RejectedNotice], true, false, false, false, En.Lab);

        shown.ShouldBe([VersionNotice, RejectedNotice, LabNotice.StartFailure(En.Lab)]);
    }

    [Fact]
    public void Shown_Partial_AppendsPartialLast()
    {
        var shown = LabNotice.Shown([RejectedNotice], false, false, true, false, En.Lab);

        shown.ShouldBe([RejectedNotice, LabNotice.Partial(En.Lab)]);
    }

    [Fact]
    public void Shown_NoResult_AppendsNoResultLast()
    {
        var shown = LabNotice.Shown([VersionNotice], false, false, false, true, En.Lab);

        shown.ShouldBe([VersionNotice, LabNotice.NoResult(En.Lab)]);
    }

    [Fact]
    public void Shown_StartFailedAndPartial_OrdersLinkThenStartFailureThenPartial()
    {
        var shown = LabNotice.Shown([VersionNotice], true, false, true, false, En.Lab);

        shown.ShouldBe([VersionNotice, LabNotice.StartFailure(En.Lab), LabNotice.Partial(En.Lab)]);
    }

    [Fact]
    public void Shown_StageStoppedAndPartial_ShowsStageStoppedOnly()
    {
        var shown = LabNotice.Shown([VersionNotice], false, true, true, false, En.Lab);

        shown.ShouldBe([VersionNotice, LabNotice.StageStopped(En.Lab)]);
    }

    [Fact]
    public void Shown_StageStoppedAndNoResult_ShowsStageStoppedOnly()
    {
        var shown = LabNotice.Shown([], false, true, false, true, En.Lab);

        shown.ShouldBe([LabNotice.StageStopped(En.Lab)]);
    }

    [Fact]
    public void Dismissible_NewKinds_AreFalse()
    {
        LabNotice.Partial(En.Lab).Dismissible.ShouldBeFalse();
        LabNotice.NoResult(En.Lab).Dismissible.ShouldBeFalse();
        LabNotice.StageStopped(En.Lab).Dismissible.ShouldBeFalse();
    }

    [Fact]
    public void Dismissible_LinkAndStartFailureKinds_AreTrue()
    {
        VersionNotice.Dismissible.ShouldBeTrue();
        RejectedNotice.Dismissible.ShouldBeTrue();
        LabNotice.StartFailure(En.Lab).Dismissible.ShouldBeTrue();
    }

    [Fact]
    public void FocusAfterDismiss_DismissibleAfter_ReturnsNext()
    {
        IReadOnlyList<LabNotice> shown = [VersionNotice, RejectedNotice, LabNotice.StartFailure(En.Lab), LabNotice.Partial(En.Lab)];

        LabNotice.FocusAfterDismiss(shown, RejectedNotice).ShouldBe(LabNotice.StartFailure(En.Lab));
    }

    [Fact]
    public void FocusAfterDismiss_OnlyPartialAfter_ReturnsPreviousDismissible()
    {
        IReadOnlyList<LabNotice> shown = [VersionNotice, RejectedNotice, LabNotice.Partial(En.Lab)];

        LabNotice.FocusAfterDismiss(shown, RejectedNotice).ShouldBe(VersionNotice);
    }

    [Fact]
    public void FocusAfterDismiss_NoDismissibleLeft_ReturnsNull()
    {
        IReadOnlyList<LabNotice> shown = [RejectedNotice, LabNotice.Partial(En.Lab)];

        LabNotice.FocusAfterDismiss(shown, RejectedNotice).ShouldBeNull();
    }

    [Fact]
    public void SameSequence_NewListEqualNotices_ReturnsTrue()
    {
        IReadOnlyList<LabNotice> a = [VersionNotice, LabNotice.Partial(En.Lab)];
        IReadOnlyList<LabNotice> b = [new(LabNoticeKind.Version, "version"), LabNotice.Partial(En.Lab)];

        LabNotice.SameSequence(a, b).ShouldBeTrue();
    }

    [Fact]
    public void SameSequence_PartialAdded_ReturnsFalse()
    {
        IReadOnlyList<LabNotice> link = [VersionNotice];

        LabNotice.SameSequence(link, LabNotice.Shown(link, false, false, true, false, En.Lab)).ShouldBeFalse();
    }

    [Fact]
    public void SameSequence_SameNoticesOtherOrder_ReturnsFalse()
    {
        LabNotice.SameSequence([VersionNotice, RejectedNotice], [RejectedNotice, VersionNotice]).ShouldBeFalse();
    }

    [Fact]
    public void SameSequence_BothEmpty_ReturnsTrue()
    {
        LabNotice.SameSequence([], new List<LabNotice>()).ShouldBeTrue();
    }
}
