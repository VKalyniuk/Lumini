using Kmg.Lumini.LeadGen.Web.Auth;

namespace Kmg.Lumini.LeadGen.Web.Organizations;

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

/// <summary>What follows a switch.</summary>
/// <remarks>
/// LeadGen has no organization pages, so Platform's organization routes and its after-delete
/// navigation are not ported.
/// </remarks>
public static class OrganizationNavigation
{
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
