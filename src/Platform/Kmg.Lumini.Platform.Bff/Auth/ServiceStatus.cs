using System.Net;

namespace Kmg.Lumini.Platform.Bff.Auth;

/// <summary>
/// How a route the BFF handles itself answers when the service refused: with the service's
/// own status.
/// </summary>
internal static class ServiceStatus
{
    /// <summary>
    /// The status the service decided - a refusal, a conflict, a bad request - rather than one
    /// re-derived from a message; 502 when there was no answer to pass on.
    /// </summary>
    public static IResult PassThrough(HttpStatusCode? status) =>
        TypedResults.StatusCode((int)(status ?? HttpStatusCode.BadGateway));
}
