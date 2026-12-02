using Kmg.Lumini.Notifications.Application.Emails;
using MimeKit;

namespace Kmg.Lumini.Notifications.Infrastructure.Emails;

/// <summary>Turns an <see cref="EmailMessage"/> into the MIME message the SMTP server receives.</summary>
/// <remarks>
/// The sender is always <c>Email:From</c>: an <see cref="EmailMessage"/> has no sender of its own.
/// The plain-text part is always there; with an HTML body the two become a
/// <c>multipart/alternative</c>, and the recipient's client picks the one it shows.
/// </remarks>
internal static class EmailComposer
{
    public static MimeMessage Compose(EmailMessage message, EmailOptions options)
    {
        var mime = new MimeMessage();
        mime.From.Add(MailboxAddress.Parse(options.From));
        mime.To.Add(MailboxAddress.Parse(message.To));
        mime.Subject = message.Subject;

        var body = new BodyBuilder { TextBody = message.TextBody };
        if (!string.IsNullOrWhiteSpace(message.HtmlBody))
        {
            body.HtmlBody = message.HtmlBody;
        }

        mime.Body = body.ToMessageBody();

        return mime;
    }
}
