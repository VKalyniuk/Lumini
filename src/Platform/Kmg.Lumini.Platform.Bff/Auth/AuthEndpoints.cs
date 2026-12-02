using System.Security.Cryptography;
using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.Access.Sdk;
using Kmg.Lumini.Access.Sdk.ActiveOrganizations.Commands;
using Kmg.Lumini.Access.Sdk.Credentials.Commands;
using Kmg.Lumini.BuildingBlocks.Bff.Infrastructure.Sessions;
using Microsoft.AspNetCore.RateLimiting;

namespace Kmg.Lumini.Platform.Bff.Auth;

/// <summary>
/// The routes the BFF handles itself. Outside <c>/api/*</c>, which exists to be forwarded.
/// </summary>
internal static class AuthEndpoints
{
    /// <summary>What a browser posts to sign in.</summary>
    public sealed record SignInRequest(string Email, string Password);

    /// <summary>
    /// What it gets back: the session token to present as a bearer from now on, and whether the
    /// first thing to do is change the password.
    /// </summary>
    public sealed record SignInResponse(string Token, bool MustChangePassword);

    /// <summary>What somebody posts to replace their own password.</summary>
    public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);

    /// <summary>What somebody posts to replace the address they sign in with.</summary>
    public sealed record ChangeEmailRequest(string CurrentPassword, string NewEmail);

    /// <summary>What the invitation page posts: the token from the link and the chosen password.</summary>
    public sealed record AcceptInvitationRequest(string Token, string Password);

    /// <summary>What the forgot-password page posts: the address to send a reset link to.</summary>
    public sealed record ForgotPasswordRequest(string Email);

    /// <summary>What the reset page posts: the token from the link and the new password.</summary>
    public sealed record ResetPasswordRequest(string Token, string Password);

    /// <summary>What an administrator posts to give somebody else a password.</summary>
    public sealed record SetPasswordRequest(string Password);

    /// <summary>What somebody posts to stand in another organization.</summary>
    public sealed record SetActiveOrganizationRequest(Guid OrganizationId);

    /// <summary>What the client needs to know before it renders anything.</summary>
    public sealed record SessionResponse(bool SignedIn, bool MustChangePassword);

    public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/auth");

        group.MapGet("/session", Session);
        group.MapPost("/sign-in", SignInAsync).RequireRateLimiting(ConfigureAuth.SignInPolicy);
        group.MapPost("/sign-out", SignOutAsync);

        // Handled here rather than proxied, which is the whole reason the credential routes
        // are on a resource nothing forwards: this is where a password change and the
        // session revocation that belongs with it happen together.
        group.MapPost("/change-password", ChangePasswordAsync);
        group.MapPost("/change-email", ChangeEmailAsync);
        group.MapPost("/users/{userId:guid}/password", SetPasswordAsync);

        // Anonymous: the person following the link has no password yet, so the token is the
        // proof, and the route is limited like sign-in.
        group.MapPost("/invitation", AcceptInvitation.HandleAsync).RequireRateLimiting(ConfigureAuth.InvitationPolicy);

        // Anonymous too: the person has forgotten their password. Both share one bucket, limited
        // like sign-in, so asking for links cannot use up attempts at following one elsewhere.
        group.MapPost("/forgot-password", RequestPasswordReset.HandleAsync).RequireRateLimiting(ConfigureAuth.PasswordResetPolicy);
        group.MapPost("/reset-password", ResetPassword.HandleAsync).RequireRateLimiting(ConfigureAuth.PasswordResetPolicy);

        // Handled here for the same reason: the service remembers the switch and this route
        // moves the session, together, and its resource is one nothing forwards.
        group.MapPost("/active-organization", SetActiveOrganizationAsync);
    }

    // Answered rather than inferred from a refusal: a client that had to provoke a 403 in
    // order to learn what to render would also have to treat every other 403 as ambiguous.
    private static IResult Session(CurrentSession current) =>
        Results.Ok(new SessionResponse(
            SignedIn: current.Value is not null,
            MustChangePassword: current.Value?.MustChangePassword ?? false));

    private static async Task<IResult> SignInAsync(
        SignInRequest request,
        ICredentialApi credentials,
        ISessionStore sessions,
        BffOptions options,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var verified = await credentials.VerifyAsync(
            new VerifyCredentialCommand
            {
                Email = request.Email,
                Password = request.Password,
                ApplicationId = options.ApplicationId
            },
            cancellationToken);

        // One answer for every failure - unknown address, wrong password, throttled - because
        // the service deliberately makes them indistinguishable and the edge must not undo
        // that by being more helpful.
        if (verified is null || verified.IsFailure || verified.Data is null)
        {
            return Results.Unauthorized();
        }

        var caller = verified.Data;

        // The password was right and the person is a member of nothing here. Answered apart
        // from the 401 above, because it reveals only that the password was right, to somebody
        // who typed it, and a 401 would tell them a working password is wrong. No session and
        // no token: entering an application is being a member of it.
        if (caller.ActiveOrganizationId is null)
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        var session = SessionPolicy.Start(
            sessionId: Guid.NewGuid(),
            userId: caller.UserId,
            applicationId: options.ApplicationId,
            issuer: caller.Issuer,
            subject: caller.Subject,
            mustChangePassword: caller.MustChangePassword,
            activeOrganizationId: caller.ActiveOrganizationId,
            now: clock.GetUtcNow());

        // Drawn here, not in SessionToken, so everything that decides about a token stays
        // deterministic. Only the hash is stored: the token leaves this process in the
        // response and nowhere else.
        var token = SessionToken.Encode(RandomNumberGenerator.GetBytes(SessionToken.ByteLength));

        await sessions.AddAsync(session, SessionToken.Hash(token)!, cancellationToken);

        return Results.Ok(new SignInResponse(token, caller.MustChangePassword));
    }

    private static async Task<IResult> SignOutAsync(
        ISessionStore sessions,
        CurrentSession current,
        CancellationToken cancellationToken)
    {
        // Ended server-side, not just forgotten by the browser: a token somebody copied
        // before signing out would otherwise keep working until it expired. Nothing to clear
        // on the response - the browser forgets its own token.
        if (current.Value is not null)
        {
            await sessions.RemoveAsync(current.Value.Id, cancellationToken);
        }

        return Results.NoContent();
    }

    private static async Task<IResult> ChangePasswordAsync(
        ChangePasswordRequest request,
        ICredentialApi credentials,
        ISessionStore sessions,
        CurrentSession current,
        CancellationToken cancellationToken)
    {
        if (current.Value is null)
        {
            return Results.Unauthorized();
        }

        var changed = await credentials.ChangePasswordAsync(
            new ChangePasswordCommand
            {
                CurrentPassword = request.CurrentPassword,
                NewPassword = request.NewPassword
            },
            cancellationToken);

        if (changed is null || changed.IsFailure)
        {
            return Failure(changed);
        }

        // The domain event cannot reach this process, so ending the other sessions is this
        // route's own job - and because the session store is shared, one delete covers every
        // application rather than this one.
        await sessions.RemoveForUserAsync(current.Value.UserId, current.Value.Id, cancellationToken);
        await sessions.ClearMustChangePasswordAsync(current.Value.Id, cancellationToken);

        return Results.NoContent();
    }

    private static async Task<IResult> ChangeEmailAsync(
        ChangeEmailRequest request,
        ICredentialApi credentials,
        CurrentSession current,
        CancellationToken cancellationToken)
    {
        if (current.Value is null)
        {
            return Results.Unauthorized();
        }

        var changed = await credentials.ChangeEmailAsync(
            new ChangeEmailCommand { CurrentPassword = request.CurrentPassword, NewEmail = request.NewEmail },
            cancellationToken);

        // Sessions are untouched: they are keyed by person, and nothing about them refers to
        // the handle that just moved.
        return changed is null || changed.IsFailure ? Failure(changed) : Results.NoContent();
    }

    private static async Task<IResult> SetPasswordAsync(
        Guid userId,
        SetPasswordRequest request,
        ICredentialApi credentials,
        ISessionStore sessions,
        CurrentSession current,
        CancellationToken cancellationToken)
    {
        if (current.Value is null)
        {
            return Results.Unauthorized();
        }

        var set = await credentials.SetInitialPasswordAsync(
            userId,
            new SetInitialPasswordCommand { UserId = userId, Password = request.Password },
            cancellationToken);

        if (set is null || set.IsFailure)
        {
            return Failure(set);
        }

        // The case administrators reset passwords in is the one where an account is believed
        // compromised, so every session that person holds ends now rather than when it
        // happens to expire.
        await sessions.RemoveForUserAsync(userId, exceptSessionId: null, cancellationToken);

        return Results.NoContent();
    }

    private static async Task<IResult> SetActiveOrganizationAsync(
        SetActiveOrganizationRequest request,
        IActiveOrganizationApi activeOrganization,
        ISessionStore sessions,
        CurrentSession current,
        CancellationToken cancellationToken)
    {
        if (current.Value is null)
        {
            return Results.Unauthorized();
        }

        var set = await activeOrganization.SetAsync(
            new SetActiveOrganizationCommand { OrganizationId = request.OrganizationId },
            cancellationToken);

        // Moved only once the service has accepted: a session moved first would stand where the
        // service then refused, and every request after would quietly fall back to the
        // membership's organization.
        if (set is null || set.IsFailure)
        {
            return Failure(set);
        }

        // The next caller token is minted from this, so the next request stands there.
        await sessions.SetActiveOrganizationAsync(current.Value.Id, request.OrganizationId, cancellationToken);

        return Results.NoContent();
    }

    // The service already decided what this was - a refusal, a conflict, a bad request - so
    // the status travels back rather than being re-derived from a message.
    private static IResult Failure(Result? result) => ServiceStatus.PassThrough(result?.StatusCode);
}
