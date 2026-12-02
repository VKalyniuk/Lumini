using Kmg.Lumini.Access.Sdk;
using Kmg.Lumini.Access.Sdk.Credentials.Commands;
using Kmg.Lumini.BuildingBlocks.Bff.Infrastructure.Sessions;

namespace Kmg.Lumini.Platform.Bff.Auth;

/// <summary>
/// <c>POST /auth/reset-password</c>: somebody follows a password-reset link and chooses a new
/// password.
/// </summary>
/// <remarks>
/// Handled here rather than proxied because the request carries a password, and the credentials
/// resource is one nothing forwards. It needs no session - the person has forgotten their
/// password - and answers no session either: the page sends them to sign in with the new one.
/// Every session that user held belongs with the old password and ends now, as on any other
/// password change. A class of its own so that what it decides can be tested without a host.
/// </remarks>
internal static class ResetPassword
{
    public static async Task<IResult> HandleAsync(
        AuthEndpoints.ResetPasswordRequest request,
        ICredentialApi credentials,
        ISessionStore sessions,
        CancellationToken cancellationToken)
    {
        var reset = await credentials.ResetPasswordAsync(
            new ResetPasswordCommand { Token = request.Token, Password = request.Password },
            cancellationToken);

        if (reset is null || reset.IsFailure)
        {
            return ServiceStatus.PassThrough(reset?.StatusCode);
        }

        await sessions.RemoveForUserAsync(reset.Data, exceptSessionId: null, cancellationToken);

        return TypedResults.NoContent();
    }
}
