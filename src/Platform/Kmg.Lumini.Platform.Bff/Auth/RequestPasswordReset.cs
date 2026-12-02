using System.Net;
using Kmg.Lumini.Access.Sdk;
using Kmg.Lumini.Access.Sdk.Credentials.Commands;

namespace Kmg.Lumini.Platform.Bff.Auth;

/// <summary>
/// <c>POST /auth/forgot-password</c>: somebody asks for a password-reset link to be emailed.
/// </summary>
/// <remarks>
/// Anonymous and rate-limited, and it touches no session. The answer must not tell who has an
/// account, and Access keeps it that way for every outcome it decides. But a race only an
/// eligible address can run into - a request losing to a completion (409), or two first requests
/// for one address colliding on the primary key (500) - would answer differently, so every
/// refusal but a bad request becomes 204 here (spec 025, OQ9). It is logged by status alone,
/// never the address; the person asks again if no email comes. A class of its own so that what
/// it decides can be tested without a host.
/// </remarks>
internal static class RequestPasswordReset
{
    public static async Task<IResult> HandleAsync(
        AuthEndpoints.ForgotPasswordRequest request,
        ICredentialApi credentials,
        ILoggerFactory loggers,
        CancellationToken cancellationToken)
    {
        var requested = await credentials.RequestPasswordResetAsync(
            new RequestPasswordResetCommand { Email = request.Email },
            cancellationToken);

        if (requested is null)
        {
            return ServiceStatus.PassThrough(null);
        }

        // An empty or over-long address says nothing about anybody, so it is answered as it is.
        if (requested.IsFailure && requested.StatusCode == HttpStatusCode.BadRequest)
        {
            return ServiceStatus.PassThrough(requested.StatusCode);
        }

        if (requested.IsFailure)
        {
            loggers.CreateLogger(typeof(RequestPasswordReset).FullName!).LogWarning(
                "A password-reset request was refused by the Access service with {StatusCode}; answered 204.",
                (int)requested.StatusCode);
        }

        return TypedResults.NoContent();
    }
}
