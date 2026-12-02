namespace Kmg.Lumini.Platform.Web.Auth;

/// <summary>
/// Tells the browser's other tabs that this one moved the session to another organization.
/// </summary>
/// <remarks>
/// Tabs of one browser share one session token, so they share one session: once the service has
/// accepted a switch, every tab stands in the new organization whatever it still shows. A tab
/// left showing the old one would let somebody act somewhere other than where the screen says.
/// An interface so that when a switch is announced can be tested without a JavaScript runtime.
/// </remarks>
public interface IActiveOrganizationBroadcast
{
    void Announce(Guid organizationId);
}
