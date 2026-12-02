using System.Text.Json;

namespace Kmg.Lumini.LeadGen.Web.Auth;

/// <summary>
/// One account form's submission: at most one in flight, and a form that is usable again
/// whichever way it ended (spec LG-028).
/// </summary>
/// <remarks>
/// The guard is taken synchronously, before the first await, so a second submit - a repeated
/// Enter, or a handler called without the disabled button - is refused rather than sent twice.
/// The network, a timeout and an answer that is not the JSON expected end in the message the page
/// supplies; anything else is a defect and propagates once the form is idle again. Nothing is
/// retried: a later submit is the user's. The callback and what it carries are never kept.
/// </remarks>
public sealed class AccountSubmissionState
{
    /// <summary>Whether a submission is pending; another submit is refused meanwhile.</summary>
    public bool IsBusy { get; private set; }

    /// <summary>What to show for the last submission; <c>null</c> when it worked or before any.</summary>
    public string? Message { get; private set; }

    /// <summary>
    /// Sends <paramref name="submit"/> unless one is pending, returning whether it completed with
    /// no message to show.
    /// </summary>
    /// <param name="submit">The page's request; answers the message to show, or <c>null</c> on success.</param>
    /// <param name="unavailableMessage">Shown when the request failed on the network, timed out or read malformed JSON.</param>
    /// <param name="clearSecrets">
    /// Run once for a dispatched submission however it ended, after the form is idle; never for a
    /// refused reentry, which would clear what the pending one is still sending.
    /// </param>
    public async Task<bool> RunAsync(Func<Task<string?>> submit, string unavailableMessage, Action? clearSecrets = null)
    {
        if (IsBusy)
        {
            return false;
        }

        IsBusy = true;
        Message = null;
        try
        {
            Message = await submit();
            return Message is null;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            Message = unavailableMessage;
            return false;
        }
        finally
        {
            IsBusy = false;
            clearSecrets?.Invoke();
        }
    }
}
