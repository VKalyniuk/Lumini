namespace Kmg.Lumini.Platform.Web.Auth;

/// <summary>
/// What came of asking to switch organization: whether the service moved the session, and the
/// message to show when it did not.
/// </summary>
/// <remarks>
/// Said rather than inferred. Reading "moved" off the status afterwards cannot tell a switch
/// accepted from a page that holds nothing from a refusal that refreshed to one.
/// </remarks>
/// <param name="Moved">Whether the service accepted the switch.</param>
/// <param name="Message">
/// What to show when it did not move; <c>null</c> when it moved, or when there is nothing to say
/// because the state already refreshed to where the user now stands.
/// </param>
public sealed record SwitchResult(bool Moved, string? Message)
{
    public static SwitchResult Accepted { get; } = new(true, null);

    public static SwitchResult Refused(string? message) => new(false, message);
}
