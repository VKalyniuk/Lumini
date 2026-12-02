using Kmg.Lumini.Notifications.Domain.Emails;

namespace Kmg.Lumini.Notifications.Application.Emails;

/// <summary>
/// Where a handler records an email to send. The delivery commits with the handler's other changes
/// and its inbox record; the relay sends it afterwards, so a handler never waits on a mail server.
/// </summary>
public interface IEmailDeliveryRepository
{
    void Add(EmailDelivery delivery);
}
