using System.Globalization;
using Microsoft.JSInterop;

namespace Kmg.Lumini.LeadGen.Web.Auth;

/// <summary>
/// Announces a switch by writing <c>localStorage</c>, which raises the browser's
/// <c>storage</c> event in every other tab of this origin - never in the tab that wrote it.
/// <c>wwwroot/js/active-organization.js</c> listens for it and reloads.
/// </summary>
/// <remarks>
/// The value carries the instant as well as the organization. The event fires only when the
/// value changes, and without the instant two switches to the same organization - away and back
/// from another tab - would write the same value and the second would reach nobody.
/// </remarks>
public sealed class LocalStorageActiveOrganizationBroadcast(IJSRuntime js, TimeProvider time) : IActiveOrganizationBroadcast
{
    public const string Key = "lumini.leadgen.activeOrganization";

    private readonly IJSInProcessRuntime runtime = (IJSInProcessRuntime)js;

    public void Announce(Guid organizationId)
    {
        var instant = time.GetUtcNow().ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture);

        try
        {
            runtime.InvokeVoid("localStorage.setItem", Key, $"{organizationId:D}:{instant}");
        }
        catch (JSException)
        {
            // Storage blocked by the browser: the other tabs catch up on their next load.
        }
    }
}
