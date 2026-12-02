using System.Net;
using System.Text.Json;
using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Refit;

namespace Kmg.Lumini.LeadGen.Web.Searches;

/// <summary>What a Search page offers after a request did not give it what it asked for.</summary>
public enum SearchRecovery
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
    /// A run whose answer never arrived: it may have run. View history, or an explicit new
    /// search later - never a replay of the request.
    /// </summary>
    CheckHistory = 4
}

/// <summary>A request's failure as a Search page presents it: the words, and what it offers.</summary>
public sealed record SearchProblem(string Message, SearchRecovery Recovery);

/// <summary>
/// How a failed Search request is answered, decided here so it is tested (spec LG-007, R13,
/// R15, R16).
/// </summary>
/// <remarks>
/// LG-006's token policy: only a 401 can end the session, a 403 refreshes the grants, and
/// neither the network nor a 403 costs the token - the page only asks <c>AuthState</c> again.
/// A run is a paid request that may have been committed even when its answer is lost, so a
/// run without a definitive refusal is never retried: it offers the history instead. The
/// service's own message for a refusal is kept as it is, because it names the rule - a
/// validation, the daily quota or the initial monthly allowance.
/// </remarks>
public static class SearchErrors
{
    /// <summary>The status and the service's message a failed request carries, from either way the SDK reports it.</summary>
    /// <returns>
    /// The status, or <c>null</c> when no HTTP answer arrived; the message when the answer
    /// carried the service's envelope.
    /// </returns>
    public static (HttpStatusCode? Status, string? Message) Read(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        return exception is ApiException api ? (api.StatusCode, EnvelopeMessage(api.Content)) : (null, null);
    }

    /// <summary>The problem a run ended in, for a run whose answer was not a stored search.</summary>
    /// <param name="status">The answer's status, or <c>null</c> when none arrived.</param>
    /// <param name="serviceMessage">The service's message, when the answer carried its envelope.</param>
    public static SearchProblem ForRun(HttpStatusCode? status, string? serviceMessage) => status switch
    {
        HttpStatusCode.Unauthorized => new(SearchMessages.SessionEnded, SearchRecovery.RefreshSession),
        HttpStatusCode.Forbidden => new(SearchMessages.RunForbidden, SearchRecovery.RefreshPermissions),
        HttpStatusCode.BadRequest or HttpStatusCode.UnprocessableEntity =>
            new(Text(serviceMessage) ?? SearchMessages.RunInvalid, SearchRecovery.None),

        // Both quota refusals are 409s that create no search: the service's words, no retry
        // advice, and nothing about another change having won (spec LG-007, R15).
        HttpStatusCode.Conflict => new(Text(serviceMessage) ?? SearchMessages.RunRefused, SearchRecovery.None),

        // No answer, a fault, a gateway timeout: the run may have been stored and counted.
        _ => new(SearchMessages.RunOutcomeUnknown, SearchRecovery.CheckHistory)
    };

    /// <summary>The problem a read of a search or the history ended in.</summary>
    /// <param name="status">
    /// The answer's status, or <c>null</c> when none arrived or it carried no envelope;
    /// <see cref="HttpStatusCode.NotFound"/> also stands for a success without a search.
    /// </param>
    public static SearchProblem ForLoad(HttpStatusCode? status) => status switch
    {
        HttpStatusCode.Unauthorized => new(SearchMessages.SessionEnded, SearchRecovery.RefreshSession),

        // An unknown id and one out of reach both answer 403: neither is said to exist.
        HttpStatusCode.Forbidden => new(SearchMessages.SearchUnavailable, SearchRecovery.RefreshPermissions),
        HttpStatusCode.NotFound => new(SearchMessages.SearchUnavailable, SearchRecovery.None),
        _ => new(SearchMessages.LoadFailed, SearchRecovery.Retry)
    };

    private static string? Text(string? message) => string.IsNullOrWhiteSpace(message) ? null : message;

    // The service's envelope, when the body is one; anything else - a proxy's page, nothing -
    // carries no message of the service's.
    private static string? EnvelopeMessage(string? content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<Result<object>>(content, JsonSerializerOptions.Web)?.ExceptionMessage;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
