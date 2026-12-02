namespace Kmg.Lumini.Notifications.Application.Emails;

/// <summary>
/// Hands one email to the mail server. The port the delivery relay sends through; the SMTP
/// implementation lives in Infrastructure, so nothing here knows which server or library it is.
/// </summary>
/// <remarks>
/// It reports how a send went rather than throwing: a refusal for good and a failure that may pass
/// are handled differently. A sender that throws anyway is treated as if the server could not be
/// reached.
/// </remarks>
public interface IEmailSender
{
    Task<EmailSendResult> SendAsync(EmailMessage message, CancellationToken cancellationToken);
}
