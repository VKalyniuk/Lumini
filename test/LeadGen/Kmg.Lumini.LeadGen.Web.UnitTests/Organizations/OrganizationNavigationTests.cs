using Kmg.Lumini.LeadGen.Web.Auth;
using Kmg.Lumini.LeadGen.Web.Organizations;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Organizations;

// What follows a switch: a reload whenever the session moved, whatever the status.
public class OrganizationNavigationTests
{
    [Fact]
    public void AfterSwitch_WhenMoved_Reloads() =>
        OrganizationNavigation.AfterSwitch(SwitchResult.Accepted).ShouldBe(SwitchFollowUp.Reload);

    [Fact]
    public void AfterSwitch_WhenNotMovedWithNoMessage_Closes() =>
        OrganizationNavigation.AfterSwitch(SwitchResult.Refused(null)).ShouldBe(SwitchFollowUp.Close);

    [Fact]
    public void AfterSwitch_WhenNotMovedWithAMessage_ShowsIt() =>
        OrganizationNavigation.AfterSwitch(SwitchResult.Refused("That organization is no longer available to you."))
            .ShouldBe(SwitchFollowUp.ShowMessage);
}
