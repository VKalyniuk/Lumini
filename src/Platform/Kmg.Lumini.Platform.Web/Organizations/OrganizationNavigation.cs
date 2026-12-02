using Kmg.Lumini.Platform.Web.Auth;
using Kmg.Lumini.Platform.Web.Components;

namespace Kmg.Lumini.Platform.Web.Organizations;

/// <summary>What the switcher does once a switch has been asked for.</summary>
public enum SwitchFollowUp
{
    /// <summary>The session moved: reload, so everything is read again from where it stands now.</summary>
    Reload,

    /// <summary>Nothing moved, and there is something to say: show it and stay open.</summary>
    ShowMessage,

    /// <summary>Nothing moved and nothing to say: the state already refreshed, so just close.</summary>
    Close
}

/// <summary>The organization pages' addresses, where a delete goes, and what follows a switch.</summary>
public static class OrganizationNavigation
{
    public static readonly EntityRoutes Routes = new("organizations");

    /// <summary>
    /// After a delete, back to the list. Deleting the organization the session stands in
    /// reloads the app, as a switch does: the service then stands the session elsewhere, and
    /// everything shown, the switcher's name included, has to be read again.
    /// </summary>
    public static (string Path, bool ForceLoad) AfterDelete(Guid deletedId, Guid? activeOrganizationId) =>
        (Routes.List, deletedId == activeOrganizationId);

    /// <summary>
    /// What follows a switch, decided from whether the session moved and never from the status:
    /// a switch accepted from the no-access page moves the session as surely as one from any
    /// other, and has to reload as surely.
    /// </summary>
    public static SwitchFollowUp AfterSwitch(SwitchResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        if (result.Moved)
        {
            return SwitchFollowUp.Reload;
        }

        return result.Message is null ? SwitchFollowUp.Close : SwitchFollowUp.ShowMessage;
    }
}
