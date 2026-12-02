using Kmg.Lumini.Access.Sdk;
using Kmg.Lumini.Access.Sdk.Credentials.Commands;
using Kmg.Lumini.BuildingBlocks.Bff.Infrastructure.Sessions;

namespace Kmg.Lumini.Platform.Bff.Auth;

/// <summary>
/// <c>POST /auth/invitation</c>: somebody follows an invitation link and chooses their password.
/// </summary>
/// <remarks>
/// Handled here rather than proxied because the request carries a password, and the credentials
/// resource is one nothing forwards. It needs no session - the person has no password yet - and
/// answers no session either: the page sends them to sign in with the password they just chose.
/// Whatever sessions that user held belong with the old password and end now, as on any other
/// password change. A class of its own, unlike the other <c>/auth</c> routes, so that what it
/// decides can be tested without a host.
/// </remarks>
internal static class AcceptInvitation
{
    public static async Task<IResult> HandleAsync(
        AuthEndpoints.AcceptInvitationRequest request,
        ICredentialApi credentials,
        ISessionStore sessions,
        CancellationToken cancellationToken)
    {
        var accepted = await credentials.AcceptInvitationAsync(
            new AcceptInvitationCommand { Token = request.Token, Password = request.Password },
            cancellationToken);

        if (accepted is null || accepted.IsFailure)
        {
            return ServiceStatus.PassThrough(accepted?.StatusCode);
        }

        await sessions.RemoveForUserAsync(accepted.Data, exceptSessionId: null, cancellationToken);

        return TypedResults.NoContent();
    }
}
