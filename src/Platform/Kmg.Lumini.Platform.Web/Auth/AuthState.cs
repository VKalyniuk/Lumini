using System.Net;
using System.Net.Http.Json;
using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.Access.Sdk;
using Kmg.Lumini.Access.Sdk.Roles;

namespace Kmg.Lumini.Platform.Web.Auth;

/// <summary>Where this browser stands.</summary>
public enum AuthStatus
{
    /// <summary>Not asked yet.</summary>
    Unknown = 0,

    /// <summary>Nobody is signed in here.</summary>
    SignedOut = 1,

    /// <summary>Signed in, but somebody else chose this password and it has to be replaced.</summary>
    MustChangePassword = 2,

    /// <summary>
    /// Signed in, and holding nothing where the session stands, or a member of nothing in this
    /// application. With a membership the active organization is kept, so the user can switch away.
    /// </summary>
    NoAccess = 3,

    /// <summary>Signed in and able to work.</summary>
    Ready = 4
}

/// <summary>
/// The client's view of the session, asked for once per load and kept until something
/// changes it.
/// </summary>
/// <remarks>
/// Two questions, deliberately answered by two different places. Whether there is a session
/// at all is the BFF's to answer, from the token this browser holds. Whether the person can do
/// anything here is the Access service's, from the grants on <c>/api/users/me</c> - an empty
/// set of effective accesses is what "no access" means, rather than anything the edge could
/// know.
/// <para>
/// The token is forgotten only when the BFF says the session behind it is gone: a sign-out,
/// <c>signedIn: false</c>, or a 401. Any other failure - a refusal, a fault, the network - says
/// something went wrong, not that the session ended, and dropping a live token over it would
/// sign somebody out for a server's bad minute.
/// </para>
/// </remarks>
public sealed class AuthState(
    HttpClient http,
    IUserApi users,
    ISessionTokenStore tokens,
    IActiveOrganizationBroadcast broadcast)
{
    /// <summary>The named client for the BFF's own <c>/auth/*</c> routes.</summary>
    public const string HttpClientName = "bff";

    public AuthStatus Status { get; private set; } = AuthStatus.Unknown;

    public string? Email { get; private set; }

    /// <summary>
    /// Where the service stands the user now, while they are able to work or hold nothing there;
    /// <c>null</c> without a membership in this application and in every other status. Decided by
    /// the service, not by this client: it is what the gate uses.
    /// </summary>
    public Guid? ActiveOrganizationId { get; private set; }

    /// <summary>The name of <see cref="ActiveOrganizationId"/>, for showing where the user stands.</summary>
    public string? ActiveOrganizationName { get; private set; }

    // What the caller may do, while they are able to work; empty in every other status.
    private IReadOnlyList<RoleAccessDto> accesses = [];

    public event Action? Changed;

    /// <summary>
    /// Whether the organization switcher is offered: while the user is able to work, and while
    /// they hold nothing where they stand but have a membership to switch within - so somebody
    /// who switched, or landed, where they hold nothing can move to where they hold something.
    /// </summary>
    public bool CanSwitchOrganization =>
        Status == AuthStatus.Ready
        || (Status == AuthStatus.NoAccess && ActiveOrganizationId is not null);

    /// <summary>
    /// Whether the caller's grants cover <paramref name="access"/> over
    /// <paramref name="entityType"/>, for deciding which controls to show. <see cref="AccessType.Write"/>
    /// covers <see cref="AccessType.Read"/>.
    /// </summary>
    /// <remarks>
    /// A convenience, not a check: the service still decides every request, and may refuse
    /// one this allowed - a grant is held over the caller's reach, not over every target.
    /// </remarks>
    public bool Can(EntityType entityType, AccessType access) =>
        accesses.Any(grant =>
            grant.EntityTypeAccessId == (int)entityType
            && (grant.Access == access || grant.Access == AccessType.Write));

    public async Task RefreshAsync()
    {
        using var response = await http.GetAsync("auth/session");

        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            SignedOut();
            return;
        }

        response.EnsureSuccessStatusCode();
        var session = await response.Content.ReadFromJsonAsync<SessionResponse>();

        if (session is null || !session.SignedIn)
        {
            SignedOut();
            return;
        }

        if (session.MustChangePassword)
        {
            Set(AuthStatus.MustChangePassword, Email);
            return;
        }

        var me = await users.GetCurrentAsync();
        var current = me?.Data;

        if (current is null)
        {
            // Shown as signed out either way, as it always was. Only a 401 also costs the
            // token: anything else may answer differently on the next attempt.
            if (me?.StatusCode == HttpStatusCode.Unauthorized)
            {
                tokens.Remove();
            }

            Set(AuthStatus.SignedOut, email: null);
            return;
        }

        // No organization to stand in means no membership in this application, and every gated
        // request will be refused: the same screen as holding no grant at all. Where the service
        // stands a member who holds nothing is kept, so the switcher can move them.
        if (current.EffectiveAccesses.Count == 0 || current.ActiveOrganizationId is null)
        {
            Set(AuthStatus.NoAccess, current.Email, current.ActiveOrganizationId, current.ActiveOrganizationName);
            return;
        }

        Set(AuthStatus.Ready, current.Email, current.ActiveOrganizationId, current.ActiveOrganizationName, current.EffectiveAccesses);
    }

    /// <summary>Signs in, returning the message to show when it did not work.</summary>
    public async Task<string?> SignInAsync(string email, string password)
    {
        using var response = await http.PostAsJsonAsync("auth/sign-in", new { Email = email, Password = password });

        if (response.StatusCode == HttpStatusCode.TooManyRequests)
        {
            return "Too many attempts from here. Wait a minute and try again.";
        }

        if (response.StatusCode == HttpStatusCode.Forbidden)
        {
            // Only ever answered to a correct password: the person exists and is simply not a
            // member of this application, which is worth saying rather than blaming the password.
            return "You have no access to this application.";
        }

        if (!response.IsSuccessStatusCode)
        {
            // One message for every failure, because the service answers the same way for an
            // unknown address and a wrong password, and saying more here would undo that.
            return "That email address and password do not match.";
        }

        var signedIn = await response.Content.ReadFromJsonAsync<SignInResponse>();

        if (!string.IsNullOrEmpty(signedIn?.Token))
        {
            tokens.Set(signedIn.Token);
        }

        await RefreshAsync();

        return null;
    }

    /// <summary>Replaces the caller's own password, returning the message to show on refusal.</summary>
    public async Task<string?> ChangePasswordAsync(string currentPassword, string newPassword)
    {
        using var response = await http.PostAsJsonAsync(
            "auth/change-password",
            new { CurrentPassword = currentPassword, NewPassword = newPassword });

        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            SignedOut();
            return "You are no longer signed in. Sign in again to change your password.";
        }

        if (response.StatusCode == HttpStatusCode.Forbidden)
        {
            return "That is not your current password.";
        }

        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            return "That password is too short. Twelve characters or more.";
        }

        if (!response.IsSuccessStatusCode)
        {
            return "The password could not be changed.";
        }

        await RefreshAsync();

        return null;
    }

    /// <summary>
    /// Moves the session to another organization, saying whether it moved and the message to show
    /// when it did not. What the caller does next is <c>OrganizationNavigation.AfterSwitch</c>'s.
    /// </summary>
    public async Task<SwitchResult> SwitchOrganizationAsync(Guid organizationId)
    {
        HttpResponseMessage response;
        try
        {
            response = await http.PostAsJsonAsync("auth/active-organization", new { OrganizationId = organizationId });
        }
        catch (HttpRequestException)
        {
            return SwitchResult.Refused("The organization could not be switched.");
        }

        using (response)
        {
            if (response.IsSuccessStatusCode)
            {
                // Only once the service accepted: a refused switch moved nothing, so nobody else
                // has anything to catch up on.
                broadcast.Announce(organizationId);
                return SwitchResult.Accepted;
            }

            switch (response.StatusCode)
            {
                case HttpStatusCode.Unauthorized:
                    SignedOut();
                    return SwitchResult.Refused("You are no longer signed in.");

                case HttpStatusCode.Forbidden:
                    // No membership left in this application: asking again lands on NoAccess,
                    // which says so, instead of leaving a page whose every request will be refused.
                    await RefreshAsync();
                    return SwitchResult.Refused(null);

                case HttpStatusCode.NotFound:
                    return SwitchResult.Refused("That organization is no longer available to you.");

                case HttpStatusCode.Conflict:
                    return SwitchResult.Refused("Your organizations changed at the same time. Try again.");

                default:
                    return SwitchResult.Refused("The organization could not be switched.");
            }
        }
    }

    public async Task SignOutAsync()
    {
        try
        {
            // Sent while the token is still held, because the handler reads it at send time:
            // the BFF can only end the session this request names.
            using var response = await http.PostAsync("auth/sign-out", content: null);
        }
        catch (HttpRequestException)
        {
            // The server may keep the session until it expires; this browser forgets it now.
        }
        finally
        {
            SignedOut();
        }
    }

    private void SignedOut()
    {
        tokens.Remove();
        Set(AuthStatus.SignedOut, email: null);
    }

    // The grants are only ever set together with Ready, and the active organization with Ready or
    // NoAccess, so every other status clears them.
    private void Set(
        AuthStatus status,
        string? email,
        Guid? activeOrganizationId = null,
        string? activeOrganizationName = null,
        IReadOnlyList<RoleAccessDto>? grants = null)
    {
        Status = status;
        Email = email;
        ActiveOrganizationId = activeOrganizationId;
        ActiveOrganizationName = activeOrganizationName;
        accesses = grants ?? [];
        Changed?.Invoke();
    }

    private sealed record SessionResponse(bool SignedIn, bool MustChangePassword);

    private sealed record SignInResponse(string? Token, bool MustChangePassword);
}
