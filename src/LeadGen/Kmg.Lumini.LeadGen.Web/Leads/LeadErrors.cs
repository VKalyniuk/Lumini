using System.Net;
using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.LeadGen.Web.Searches;

namespace Kmg.Lumini.LeadGen.Web.Leads;

/// <summary>What a Lead page offers after a request did not give it what it asked for.</summary>
public enum LeadRecovery
{
    /// <summary>The answer stands: nothing is retried and no retry is suggested.</summary>
    None = 0,

    /// <summary>A read that may answer differently next time: an explicit "Try again".</summary>
    Retry = 1,

    /// <summary>A 401: the session is asked for again, which signs the person out if it is gone.</summary>
    RefreshSession = 2,

    /// <summary>A 403: the caller's grants are asked for again; the session token stays.</summary>
    RefreshPermissions = 3,

    /// <summary>
    /// A change whose answer never arrived: it may have been made. Reloading what it changed, or
    /// an explicit later attempt - never a replay of the request.
    /// </summary>
    Reload = 4
}

/// <summary>A request's failure as a Lead page presents it: the words, and what it offers.</summary>
public sealed record LeadProblem(string Message, LeadRecovery Recovery);

/// <summary>
/// How a failed Lead request is answered, decided here so it is tested and every Lead view
/// answers alike (spec LG-009, R14).
/// </summary>
/// <remarks>
/// The answer is the service's envelope, not the transport: a <c>Result</c> that is not a
/// success is a failure whatever HTTP status carried it, and its own status decides. LG-006's
/// token policy then applies: only a 401 can end the session, a 403 refreshes the grants, and
/// neither the network nor a 403 costs the token. No recovery replays a POST, PUT or DELETE -
/// a write without a definitive refusal may have been committed, so it is reloaded instead.
/// </remarks>
public static class LeadErrors
{
    /// <summary>
    /// The status and the service's message of an answer that is not a success, from its envelope.
    /// </summary>
    /// <returns>
    /// <c>(null, null)</c> for a success, and for no envelope at all; otherwise the envelope's
    /// status, which may differ from the transport's, and its message.
    /// </returns>
    public static (HttpStatusCode? Status, string? Message) Read<T>(Result<T>? result) =>
        result is { IsSuccess: false } ? (result.StatusCode, result.ExceptionMessage) : (null, null);

    /// <summary>The status and the service's message a failed request carries when the SDK threw.</summary>
    /// <returns>The status, or <c>null</c> when no HTTP answer arrived.</returns>
    public static (HttpStatusCode? Status, string? Message) Read(Exception exception) =>
        SearchErrors.Read(exception);

    /// <summary>The problem a load of the Leads list ended in.</summary>
    public static LeadProblem ForList(HttpStatusCode? status) => status switch
    {
        HttpStatusCode.Unauthorized => new(LeadMessages.SessionEnded, LeadRecovery.RefreshSession),
        HttpStatusCode.Forbidden => new(LeadMessages.ListForbidden, LeadRecovery.RefreshPermissions),
        _ => new(LeadMessages.ListLoadFailed, LeadRecovery.Retry)
    };

    /// <summary>The problem a load of one lead ended in.</summary>
    /// <param name="status">
    /// The answer's status, or <c>null</c> when none arrived; <see cref="HttpStatusCode.NotFound"/>
    /// also stands for a success without a lead.
    /// </param>
    public static LeadProblem ForLead(HttpStatusCode? status) => status switch
    {
        HttpStatusCode.Unauthorized => new(LeadMessages.SessionEnded, LeadRecovery.RefreshSession),

        // An unknown id and one out of reach are answered alike: neither is said to exist.
        HttpStatusCode.Forbidden => new(LeadMessages.LeadUnavailable, LeadRecovery.RefreshPermissions),
        HttpStatusCode.NotFound => new(LeadMessages.LeadUnavailable, LeadRecovery.None),
        _ => new(LeadMessages.LeadLoadFailed, LeadRecovery.Retry)
    };

    /// <summary>The problem a save, update or delete of a lead ended in.</summary>
    /// <param name="status">The answer's status, or <c>null</c> when none arrived.</param>
    /// <param name="serviceMessage">The service's message, when the answer carried its envelope.</param>
    public static LeadProblem ForChange(HttpStatusCode? status, string? serviceMessage) => status switch
    {
        HttpStatusCode.Unauthorized => new(LeadMessages.SessionEnded, LeadRecovery.RefreshSession),
        HttpStatusCode.Forbidden => new(LeadMessages.ChangeForbidden, LeadRecovery.RefreshPermissions),
        HttpStatusCode.NotFound => new(LeadMessages.LeadUnavailable, LeadRecovery.None),
        HttpStatusCode.BadRequest or HttpStatusCode.UnprocessableEntity =>
            new(Text(serviceMessage) ?? LeadMessages.ChangeInvalid, LeadRecovery.None),
        HttpStatusCode.Conflict => new(Text(serviceMessage) ?? LeadMessages.ChangeConflict, LeadRecovery.None),

        // No answer, a fault, a gateway's timeout: the change may have been committed.
        null => new(LeadMessages.ChangeOutcomeUnknown, LeadRecovery.Reload),
        >= HttpStatusCode.InternalServerError => new(LeadMessages.ChangeOutcomeUnknown, LeadRecovery.Reload),

        // Any other refusal - also one carried by a transport success - is still a refusal.
        _ => new(LeadMessages.ChangeRefused, LeadRecovery.None)
    };

    private static string? Text(string? message) => string.IsNullOrWhiteSpace(message) ? null : message;
}
