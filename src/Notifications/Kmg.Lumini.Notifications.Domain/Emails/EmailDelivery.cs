using System.Net.Mail;
using Kmg.Lumini.BuildingBlocks.Domain.Entities;

namespace Kmg.Lumini.Notifications.Domain.Emails;

/// <summary>
/// One email to one recipient: recorded when a handler asks for it, sent later by the delivery
/// relay, and kept as a record of what became of it.
/// </summary>
/// <remarks>
/// A delivery is <see cref="EmailDeliveryStatus.Pending"/> until the SMTP server accepts it
/// (<see cref="EmailDeliveryStatus.Sent"/>) or it fails for good
/// (<see cref="EmailDeliveryStatus.Failed"/>): refused outright, or out of attempts after transient
/// failures. Its subject and bodies are cleared the moment it is final - they will carry one-time
/// links, and a link has no business outliving the email that carried it (spec 023).
/// </remarks>
public sealed class EmailDelivery : AggregateRoot<EmailDeliveryId>
{
    /// <summary>The one address this email goes to.</summary>
    public string Recipient { get; private set; }

    /// <summary>The subject; <c>null</c> once the delivery is final.</summary>
    public string? Subject { get; private set; }

    /// <summary>The plain-text part every email has; <c>null</c> once the delivery is final.</summary>
    public string? TextBody { get; private set; }

    /// <summary>The optional HTML alternative; <c>null</c> when there is none, or once final.</summary>
    public string? HtmlBody { get; private set; }

    public EmailDeliveryStatus Status { get; private set; }

    /// <summary>How many sends have failed so far.</summary>
    public int Attempts { get; private set; }

    /// <summary>When the relay may try it next; meaningful only while it is pending.</summary>
    public DateTimeOffset NextAttemptAt { get; private set; }

    /// <summary>Why the last attempt failed, for diagnosis.</summary>
    public string? LastError { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? SentAt { get; private set; }

    public DateTimeOffset? FailedAt { get; private set; }

    private EmailDelivery(
        EmailDeliveryId id,
        string recipient,
        string subject,
        string textBody,
        string? htmlBody,
        DateTimeOffset now)
        : base(id)
    {
        Recipient = recipient;
        Subject = subject;
        TextBody = textBody;
        HtmlBody = htmlBody;
        Status = EmailDeliveryStatus.Pending;
        NextAttemptAt = now;
        CreatedAt = now;
    }

    // Required by EF Core to materialize the aggregate before setting its state.
    private EmailDelivery()
    {
        Recipient = null!;
    }

    /// <summary>Records an email to send, due at once.</summary>
    /// <exception cref="ArgumentException">
    /// The recipient is not one valid address, or the subject or the text body is empty.
    /// </exception>
    public static EmailDelivery Create(
        string recipient,
        string subject,
        string textBody,
        string? htmlBody,
        DateTimeOffset now)
    {
        var address = NormalizeRecipient(recipient);

        if (string.IsNullOrWhiteSpace(subject))
        {
            throw new ArgumentException("An email must have a subject.", nameof(subject));
        }

        // Every client can show plain text; HTML is the optional alternative.
        if (string.IsNullOrWhiteSpace(textBody))
        {
            throw new ArgumentException("An email must have a plain-text body.", nameof(textBody));
        }

        return new EmailDelivery(
            EmailDeliveryId.New(),
            address,
            subject.Trim(),
            textBody,
            string.IsNullOrWhiteSpace(htmlBody) ? null : htmlBody,
            now);
    }

    /// <summary>The server accepted the email: it is sent, and its content is cleared.</summary>
    /// <exception cref="InvalidOperationException">The delivery is not pending.</exception>
    public void MarkSent(DateTimeOffset now)
    {
        EnsurePending();

        Status = EmailDeliveryStatus.Sent;
        SentAt = now;
        ClearContent();
    }

    /// <summary>
    /// A send failed in a way that may pass: counts the attempt and keeps the error. Below
    /// <paramref name="maxAttempts"/> the delivery stays pending, due again after
    /// <paramref name="retryDelay"/>; at it, the delivery has failed.
    /// </summary>
    /// <exception cref="InvalidOperationException">The delivery is not pending.</exception>
    public void RecordTransientFailure(string error, DateTimeOffset now, TimeSpan retryDelay, int maxAttempts)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxAttempts, 1);
        EnsurePending();

        Attempts++;
        LastError = error;

        if (Attempts >= maxAttempts)
        {
            Fail(now);
            return;
        }

        NextAttemptAt = now + retryDelay;
    }

    /// <summary>The server refused the email for good: the delivery has failed, and is never retried.</summary>
    /// <exception cref="InvalidOperationException">The delivery is not pending.</exception>
    public void RecordPermanentFailure(string error, DateTimeOffset now)
    {
        EnsurePending();

        Attempts++;
        LastError = error;
        Fail(now);
    }

    /// <summary>
    /// How long to wait after the <paramref name="attempts"/>-th failed attempt: the initial delay,
    /// doubled for each attempt after the first.
    /// </summary>
    public static TimeSpan RetryDelay(int attempts, TimeSpan initialDelay)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(attempts, 1);

        return initialDelay * Math.Pow(2, attempts - 1);
    }

    private void Fail(DateTimeOffset now)
    {
        Status = EmailDeliveryStatus.Failed;
        FailedAt = now;
        ClearContent();
    }

    private void ClearContent()
    {
        Subject = null;
        TextBody = null;
        HtmlBody = null;
    }

    private void EnsurePending()
    {
        if (Status != EmailDeliveryStatus.Pending)
        {
            throw new InvalidOperationException($"The delivery {Id} is {Status}, not pending.");
        }
    }

    /// <summary>
    /// Whether <paramref name="recipient"/>, trimmed, is one bare address a delivery can be
    /// created for. Public so that a handler can decide before <see cref="Create"/> refuses: an
    /// address that can never be sent to is the handler's to drop, not the bus's to retry.
    /// </summary>
    /// <remarks>
    /// One bare address: a display name, a list or anything MailAddress would have to repair is
    /// refused, so what is stored is exactly where the email goes.
    /// </remarks>
    public static bool IsValidRecipient(string? recipient)
    {
        var trimmed = recipient?.Trim();

        return !string.IsNullOrEmpty(trimmed)
            && MailAddress.TryCreate(trimmed, out var address)
            && string.Equals(address.Address, trimmed, StringComparison.Ordinal);
    }

    private static string NormalizeRecipient(string recipient)
    {
        if (!IsValidRecipient(recipient))
        {
            throw new ArgumentException("The recipient must be one valid email address.", nameof(recipient));
        }

        return recipient.Trim();
    }
}
