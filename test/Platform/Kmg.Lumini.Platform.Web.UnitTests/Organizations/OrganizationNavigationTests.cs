using Kmg.Lumini.Platform.Web.Auth;
using Kmg.Lumini.Platform.Web.Organizations;

namespace Kmg.Lumini.Platform.Web.UnitTests.Organizations;

// Where a delete goes: always the list, and with a reload only when the session stood in what
// was deleted, so the app reads again where the service now stands it.
// And what follows a switch: a reload whenever the session moved, whatever the status.
public class OrganizationNavigationTests
{
    private static readonly Guid Deleted = new("0a000000-0000-0000-0000-000000000002");
    private static readonly Guid Active = new("0a000000-0000-0000-0000-000000000001");

    [Fact]
    public void AfterDelete_OfTheActiveOrganization_GoesToTheListWithAReload()
    {
        OrganizationNavigation.AfterDelete(Deleted, Deleted).ShouldBe(("organizations", true));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AfterDelete_OfAnotherOrganization_GoesToTheListWithoutAReload(bool hasActiveOrganization)
    {
        OrganizationNavigation.AfterDelete(Deleted, hasActiveOrganization ? Active : null)
            .ShouldBe(("organizations", false));
    }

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
