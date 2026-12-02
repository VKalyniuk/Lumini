using Kmg.Lumini.Notifications.Application.Emails;
using MailKit.Net.Smtp;
using MailKit.Security;

namespace Kmg.Lumini.Notifications.Infrastructure.Emails;

/// <summary>Sends an email to the configured SMTP server over MailKit.</summary>
/// <remarks>
/// One connection per email: at the volume Lumini sends, keeping a connection open would buy
/// nothing and add a state to manage. No protocol logger is attached, so the SMTP conversation -
/// which carries the email's content - is never logged. A failure is classified by
/// <see cref="SmtpFailure"/>, not thrown.
/// </remarks>
internal sealed class SmtpEmailSender(SmtpOptions smtp, EmailOptions email) : IEmailSender
{
    public async Task<EmailSendResult> SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        var mime = EmailComposer.Compose(message, email);

        try
        {
            using var client = new SmtpClient { Timeout = (int)smtp.Timeout.TotalMilliseconds };

            await client.ConnectAsync(smtp.Host, smtp.Port, SocketOptions(smtp.Security), cancellationToken);
            if (!string.IsNullOrEmpty(smtp.Username))
            {
                await client.AuthenticateAsync(smtp.Username, smtp.Password ?? string.Empty, cancellationToken);
            }

            await client.SendAsync(mime, cancellationToken);
            await client.DisconnectAsync(quit: true, cancellationToken);

            return EmailSendResult.Sent;
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            return SmtpFailure.Classify(exception);
        }
    }

    private static SecureSocketOptions SocketOptions(SmtpSecurity security) => security switch
    {
        SmtpSecurity.None => SecureSocketOptions.None,
        SmtpSecurity.SslOnConnect => SecureSocketOptions.SslOnConnect,
        _ => SecureSocketOptions.StartTls,
    };
}
