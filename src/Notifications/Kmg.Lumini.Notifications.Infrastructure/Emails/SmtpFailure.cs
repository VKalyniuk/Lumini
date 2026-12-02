using Kmg.Lumini.Notifications.Application.Emails;
using MailKit.Net.Smtp;

namespace Kmg.Lumini.Notifications.Infrastructure.Emails;

/// <summary>Decides what a failed SMTP send means for the delivery.</summary>
/// <remarks>
/// A reply from the server carries the verdict: a 5xx refuses this email for good (no such mailbox,
/// message rejected), a 4xx asks to try later. Anything else - a refused connection, a timeout, a
/// broken TLS handshake, a failed login - means the server could not be used at all, which is
/// transient and says nothing about this particular email, so the relay ends its pass.
/// </remarks>
internal static class SmtpFailure
{
    public static EmailSendResult Classify(Exception exception) => exception switch
    {
        SmtpCommandException { StatusCode: var status } when (int)status >= 500 =>
            EmailSendResult.PermanentFailure(Reason(exception)),
        SmtpCommandException =>
            EmailSendResult.TransientFailure(Reason(exception), serverUnreachable: false),
        _ => EmailSendResult.TransientFailure(Reason(exception), serverUnreachable: true),
    };

    // The server's reply, or the exception's message; never the email itself.
    private static string Reason(Exception exception) => exception switch
    {
        SmtpCommandException command => $"{(int)command.StatusCode} {command.Message}",
        _ => $"{exception.GetType().Name}: {exception.Message}",
    };
}
