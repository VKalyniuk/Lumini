namespace Kmg.Lumini.Notifications.Application.Emails;

/// <summary>How a send went: accepted, failed in a way that may pass, or refused for good.</summary>
public abstract record EmailSendResult
{
    private EmailSendResult()
    {
    }

    /// <summary>The server accepted the email.</summary>
    public static EmailSendResult Sent { get; } = new SentResult();

    /// <summary>
    /// The send failed and may succeed later - a 4xx reply, or a server that could not be reached.
    /// <paramref name="serverUnreachable"/> says it was the server itself, not this email: the relay
    /// then ends the pass rather than wait out the timeout for every email after it.
    /// </summary>
    public static EmailSendResult TransientFailure(string reason, bool serverUnreachable) =>
        new Transient(reason, serverUnreachable);

    /// <summary>The server refused this email for good - a 5xx reply, such as no such mailbox.</summary>
    public static EmailSendResult PermanentFailure(string reason) => new Permanent(reason);

    public sealed record SentResult : EmailSendResult;

    public sealed record Transient(string Reason, bool ServerUnreachable) : EmailSendResult;

    public sealed record Permanent(string Reason) : EmailSendResult;
}
